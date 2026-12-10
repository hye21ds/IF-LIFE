using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace IFLife {
// Transport only: all game decisions are performed on Unity's main thread by the host.
public class NetworkSessionManager : IDisposable {
    public class Peer { public TcpClient tcp; public StreamWriter writer; public int player=-1,lastSequence; public volatile bool closed; }
    public class Incoming { public Peer peer; public string text, error; public bool transportEvent; }
    public readonly ConcurrentQueue<Incoming> inbox=new ConcurrentQueue<Incoming>();
    readonly List<Peer> peers=new List<Peer>(); TcpListener listener; TcpClient connectingClient; volatile bool stopping;
    public bool host; public Peer server; public int Port {get{return ((IPEndPoint)listener.LocalEndpoint).Port;}}
    public virtual void Pump(){}

    protected Peer AddPeer(Peer peer){lock(peers)peers.Add(peer);return peer;}
    protected void PostTransportEvent(string text,Peer peer=null,string error=null){
        if(!stopping)inbox.Enqueue(new Incoming{peer=peer,text=text,error=error,transportEvent=true});
    }
    public void Host(int port=24740){
        host=true;
        listener=new TcpListener(IPAddress.Any,port);
        listener.Start();
        new Thread(AcceptClients){IsBackground=true}.Start();
    }

    void AcceptClients(){
        while(!stopping){
            TcpClient tcp;
            try{tcp=listener.AcceptTcpClient();}
            catch(SocketException){return;}
            catch(ObjectDisposedException){return;}
            catch(InvalidOperationException){return;}
            try{Attach(tcp);}
            catch(SocketException){tcp.Close();}
            catch(InvalidOperationException){tcp.Close();}
            catch(OperationCanceledException){return;}
        }
    }
    public void Connect(string ip,int port=24740){
        try{
            var task=ConnectAsync(ip,port);
            if(!task.Wait(4000))throw new IOException("연결 시간이 초과되었습니다.");
        }catch{Dispose();throw;}
    }

    public void BeginConnect(string ip,int port=24740){
        _=ReportConnectionAsync(ip,port);
    }

    async Task ReportConnectionAsync(string ip,int port){
        try{
            await ConnectAsync(ip,port).ConfigureAwait(false);
            PostTransportEvent("CONNECTED",server);
        }catch(SocketException error){
            PostTransportEvent("CONNECT_FAILED",error:
                error.SocketErrorCode==SocketError.ConnectionRefused?"방장이 방을 열었는지 확인해주세요.":"방 코드와 Wi-Fi/LAN 연결을 확인해주세요.");
        }catch(Exception){
            PostTransportEvent("CONNECT_FAILED",error:"방 코드와 Wi-Fi/LAN 연결을 확인해주세요.");
        }
    }

    async Task ConnectAsync(string ip,int port){
        host=false;
        var tcp=new TcpClient(AddressFamily.InterNetwork);
        try{
            lock(peers){
                if(stopping||connectingClient!=null||server!=null)throw new InvalidOperationException("연결을 다시 시작해주세요.");
                connectingClient=tcp;
            }
            await tcp.ConnectAsync(ip,port).ConfigureAwait(false);
            lock(peers)server=Attach(tcp);
        }catch{tcp.Close();throw;}
        finally{
            lock(peers)if(connectingClient==tcp)connectingClient=null;
        }
    }

    Peer Attach(TcpClient tcp){
        Peer p;
        lock(peers){
            if(stopping){tcp.Close();throw new OperationCanceledException();}
            tcp.NoDelay=true;
            tcp.SendTimeout=1000;
            p=new Peer{tcp=tcp,writer=new StreamWriter(tcp.GetStream(),new UTF8Encoding(false)){AutoFlush=true}};
            peers.Add(p);
        }
        new Thread(()=>{
            try{
                using(var r=new StreamReader(tcp.GetStream(),Encoding.UTF8)){
                    string line;
                    while(!stopping&&(line=r.ReadLine())!=null){
                        if(line.Length>262144)break;
                        if(!stopping)inbox.Enqueue(new Incoming{peer=p,text=line});
                    }
                }
            }catch{}
            finally{
                p.closed=true;
                tcp.Close();
                PostTransportEvent("DISCONNECTED",p);
            }
        }){IsBackground=true}.Start();
        return p;
    }
    public virtual void Send(Peer p,string text){
        if(p==null||p.closed)return;
        try{lock(p.writer)p.writer.WriteLine(text);}
        catch{p.closed=true;p.tcp.Close();}
    }
    public void SendToPlayers(Func<int,string> messageForPlayer){
        Peer[] joined;
        lock(peers)joined=peers.FindAll(p=>p.player>=0&&!p.closed).ToArray();
        foreach(var p in joined)Send(p,messageForPlayer(p.player));
    }
    public void RemapPlayers(int[] newIndices){
        lock(peers)foreach(var p in peers)if(p.player>=0)
            p.player=p.player<newIndices.Length?newIndices[p.player]:-1;
    }
    public void ForgetPeer(Peer peer){lock(peers)peers.Remove(peer);}
    public virtual void ClosePeer(Peer peer){peer.closed=true;peer.tcp?.Close();}
    public virtual void Dispose(){
        stopping=true;
        listener?.Stop();
        lock(peers){
            connectingClient?.Close();
            foreach(var p in peers)ClosePeer(p);
        }
    }

    public static string[] GetLanAddresses(){
        var candidates=new List<(string address,bool gateway,bool linkLocal)>();
        try{
            foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces()){
                if(adapter.OperationalStatus!=OperationalStatus.Up||!IsLanAdapter(adapter.NetworkInterfaceType,adapter.Name,adapter.Description))continue;
                var properties=adapter.GetIPProperties();
                bool hasGateway=properties.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork&&!g.Address.Equals(IPAddress.Any));
                foreach(var entry in properties.UnicastAddresses){
                    var ip=entry.Address;
                    if(ip.AddressFamily!=AddressFamily.InterNetwork||IPAddress.IsLoopback(ip)||ip.Equals(IPAddress.Any))continue;
                    var bytes=ip.GetAddressBytes();
                    candidates.Add((ip.ToString(),hasGateway,bytes[0]==169&&bytes[1]==254));
                }
            }
        }catch(NetworkInformationException){ /* An adapter can disappear while it is being enumerated. */ }
        return candidates.OrderBy(candidate=>candidate.linkLocal).ThenByDescending(candidate=>candidate.gateway)
            .Select(candidate=>candidate.address).Distinct().ToArray();
    }

    public static bool IsLanAdapter(NetworkInterfaceType type,string name,string description){
        if(type!=NetworkInterfaceType.Ethernet&&type!=NetworkInterfaceType.GigabitEthernet&&
            type!=NetworkInterfaceType.FastEthernetFx&&type!=NetworkInterfaceType.FastEthernetT&&type!=NetworkInterfaceType.Wireless80211)return false;
        string identity=name+" "+description;
        string[] virtualAdapters={"VirtualBox","VMware","Virtual","Hyper-V","vEthernet","WSL","VPN","TAP-Windows","Tailscale","WireGuard","Bluetooth"};
        return !virtualAdapters.Any(marker=>identity.IndexOf(marker,StringComparison.OrdinalIgnoreCase)>=0);
    }
}
[Serializable] public class Packet {
    public string type,text;
    public int player,value,serial,sequence,goal,protocolVersion,stateRevision;
    public bool hasPlayerIndex;
    public Session state;
    public MatchClocks clocks;
}
}
