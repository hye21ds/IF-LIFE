using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace IFLife {
// Unity Transport is polled on the main thread. The game handles the same packets as LAN.
public sealed class RelayGameTransport : NetworkSessionManager {
    const int FrameBytes=1000;
    public const int MaxMessageBytes=512*1024;
    const int MaxQueuedBytes=MaxMessageBytes*3;
    const int MaxOpenConnections=8;
    static readonly UTF8Encoding WireEncoding=new UTF8Encoding(false,true);

    sealed class RelayPeer : Peer {
        public NetworkConnection connection;
        public readonly Queue<byte[]> outgoing=new Queue<byte[]>();
        public int sendOffset,queuedBytes,receiveOffset;
        public byte[] receiving;
        public double closeAt;
    }

    readonly List<RelayPeer> links=new List<RelayPeer>();
    NetworkDriver driver;
    NetworkPipeline reliable;
    bool cloudRelay,disposed;

    public bool HostOpen=>!disposed&&driver.IsCreated&&host&&
        (!cloudRelay||driver.GetRelayConnectionStatus()==RelayConnectionStatus.Established);

    public void OpenRelayHost(RelayServerData data){
        cloudRelay=true;
        CreateDriver(data);
        Listen(NetworkEndpoint.AnyIpv4);
    }

    public void ConnectRelay(RelayServerData data){
        cloudRelay=true;
        CreateDriver(data);
        SetServer(driver.Connect());
    }

#if UNITY_EDITOR
    // Local route for testing framing, connection lifecycle, and the actual game protocol.
    public ushort OpenTestHost(){
        CreateDriver(null);
        Listen(NetworkEndpoint.LoopbackIpv4);
        return driver.GetLocalEndpoint().Port;
    }

    public void ConnectTestHost(ushort port){
        CreateDriver(null);
        SetServer(driver.Connect(NetworkEndpoint.LoopbackIpv4.WithPort(port)));
    }
#endif

    void CreateDriver(RelayServerData? relay){
        if(disposed||driver.IsCreated)throw new InvalidOperationException("The online connection is already in use.");
        var settings=new NetworkSettings(Allocator.Temp);
        try{
            settings.WithNetworkConfigParameters(disconnectTimeoutMS:12000);
            settings.WithReliableStageParameters(windowSize:64);
            if(relay.HasValue){
                var value=relay.Value;
                settings.WithRelayParameters(ref value);
            }
            driver=NetworkDriver.Create(settings);
        }finally{settings.Dispose();}
        reliable=driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
    }

    void Listen(NetworkEndpoint endpoint){
        if(driver.Bind(endpoint)!=0||driver.Listen()!=0)throw new IOException("Could not start the online room.");
        host=true;
    }

    void SetServer(NetworkConnection connection){
        if(!connection.IsCreated)throw new IOException("Could not connect to the online room.");
        server=Track(connection);
    }

    RelayPeer Track(NetworkConnection connection){
        var peer=new RelayPeer{connection=connection};
        links.Add(peer);
        AddPeer(peer);
        return peer;
    }

    public override void Pump(){
        if(disposed||!driver.IsCreated)return;
        driver.ScheduleUpdate().Complete();
        if(cloudRelay&&driver.GetRelayConnectionStatus()==RelayConnectionStatus.AllocationInvalid){
            PostTransportEvent("ONLINE_FAILED",error:"온라인 중계 연결이 종료됐습니다.");
            driver.Dispose();
            driver=default;
            return;
        }
        if(host){
            NetworkConnection accepted;
            while((accepted=driver.Accept()).IsCreated){
                if(links.Count<MaxOpenConnections)Track(accepted);
                else driver.Disconnect(accepted);
            }
        }
        NetworkEvent.Type type;
        while((type=driver.PopEvent(out var connection,out var stream))!=NetworkEvent.Type.Empty){
            var peer=links.Find(item=>item.connection.Equals(connection));
            if(peer==null)continue;
            switch(type){
                case NetworkEvent.Type.Connect:
                    if(!host)PostTransportEvent("CONNECTED",peer);
                    break;
                case NetworkEvent.Type.Data:
                    if(!peer.closed&&!ReadFrame(peer,stream))Drop(peer,true);
                    break;
                case NetworkEvent.Type.Disconnect:
                    Drop(peer,false);
                    break;
            }
        }
        for(int i=links.Count-1;i>=0;i--)Flush(links[i]);
        driver.ScheduleFlushSend().Complete();
    }

    bool ReadFrame(RelayPeer peer,DataStreamReader reader){
        if(reader.Length<=sizeof(int)*2||reader.Length>sizeof(int)*2+FrameBytes)return false;
        int length=reader.ReadInt();
        int offset=reader.ReadInt();
        int count=reader.Length-sizeof(int)*2;
        if(length<=0||length>MaxMessageBytes||offset!=peer.receiveOffset||count>length-offset)return false;
        if(offset==0)peer.receiving=new byte[length];
        if(peer.receiving==null||peer.receiving.Length!=length)return false;
        for(int i=0;i<count;i++)peer.receiving[offset+i]=reader.ReadByte();
        peer.receiveOffset+=count;
        if(peer.receiveOffset!=length)return true;
        try{inbox.Enqueue(new Incoming{peer=peer,text=WireEncoding.GetString(peer.receiving)});}
        catch(DecoderFallbackException){return false;}
        peer.receiving=null;
        peer.receiveOffset=0;
        return true;
    }

    public override void Send(Peer peer,string text){
        if(disposed||!driver.IsCreated||!(peer is RelayPeer destination)||destination.closed||string.IsNullOrEmpty(text))return;
        int count=Encoding.UTF8.GetByteCount(text);
        if(count>MaxMessageBytes||destination.queuedBytes+count>MaxQueuedBytes){
            Drop(destination,true);
            return;
        }
        destination.outgoing.Enqueue(Encoding.UTF8.GetBytes(text));
        destination.queuedBytes+=count;
    }

    void Flush(RelayPeer peer){
        for(int sent=0;sent<48&&peer.outgoing.Count>0;sent++){
            byte[] message=peer.outgoing.Peek();
            int count=Math.Min(FrameBytes,message.Length-peer.sendOffset);
            int status=driver.BeginSend(reliable,peer.connection,out var writer,count+sizeof(int)*2);
            if(status==0){
                writer.WriteInt(message.Length);
                writer.WriteInt(peer.sendOffset);
                for(int i=0;i<count;i++)writer.WriteByte(message[peer.sendOffset+i]);
                status=driver.EndSend(writer);
            }
            if(status==(int)Unity.Networking.Transport.Error.StatusCode.NetworkSendQueueFull)break;
            if(status<=0){Drop(peer,true);return;}
            peer.sendOffset+=count;
            if(peer.sendOffset!=message.Length)continue;
            peer.outgoing.Dequeue();
            peer.queuedBytes-=message.Length;
            peer.sendOffset=0;
        }
        if(peer.closed&&(peer.outgoing.Count==0&&Time.realtimeSinceStartupAsDouble>=peer.closeAt||
            Time.realtimeSinceStartupAsDouble>=peer.closeAt+2))Drop(peer,true);
    }

    public override void ClosePeer(Peer peer){
        if(!(peer is RelayPeer link)){base.ClosePeer(peer);return;}
        link.closed=true;
        // Give the reliable join rejection a chance to reach the guest before closing.
        link.closeAt=Time.realtimeSinceStartupAsDouble+.6;
    }

    void Drop(RelayPeer peer,bool disconnect){
        if(!links.Remove(peer))return;
        peer.closed=true;
        if(disconnect&&driver.IsCreated)driver.Disconnect(peer.connection);
        ForgetPeer(peer);
        PostTransportEvent("DISCONNECTED",peer);
    }

    public override void Dispose(){
        if(disposed)return;
        disposed=true;
        if(driver.IsCreated){
            foreach(var peer in links)driver.Disconnect(peer.connection);
            driver.ScheduleUpdate().Complete();
            driver.Dispose();
            driver=default;
        }
        links.Clear();
        base.Dispose();
    }
}
}
