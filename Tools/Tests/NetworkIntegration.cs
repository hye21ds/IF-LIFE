using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using IFLife;

public static class NetworkIntegration
{
    static string Encode(RoomMessage value){using(var stream=new MemoryStream()){new DataContractJsonSerializer(typeof(RoomMessage)).WriteObject(stream,value);return Encoding.UTF8.GetString(stream.ToArray());}}
    static RoomMessage Decode(string value){using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(value)))return (RoomMessage)new DataContractJsonSerializer(typeof(RoomMessage)).ReadObject(stream);}
    static void Require(bool condition,string reason){if(!condition)throw new Exception("Network integration: "+reason);}
    static RoomMessage Command(RoomAuthority room,string kind,int revision=0,int choice=0){return new RoomMessage{kind=kind,protocol=RoomAuthority.Protocol,roomId=room.RoomId,revision=revision,choice=choice};}
    public static void Run(Catalog catalog,Func<RoomMessage,string> encode=null,Func<string,RoomMessage> decode=null)
    {
        encode=encode??Encode;decode=decode??Decode;
        var reserved=new TcpListener(IPAddress.Loopback,0);reserved.Start();int port=((IPEndPoint)reserved.LocalEndpoint).Port;reserved.Stop();
        using(var server=new RoomTransport()){
            var clients=new[]{new RoomTransport(),new RoomTransport(),new RoomTransport()};
            try{
                var room=new RoomAuthority(catalog,"test-content",()=>0,"호스트",0,31);
                room.Reply=(peer,message)=>server.Send(peer,encode(message));server.Host(port);
                foreach(var client in clients)client.Connect("127.0.0.1",port);
                var ids=new string[3];var views=new RoomMessage[3];var sent=new[]{-1,-1,-1};
                bool readySent=false,started=false;var elapsed=Stopwatch.StartNew();
                Action pump=()=>{
                    RoomTransport.Incoming input;bool dirty=false;
                    while(server.Inbox.TryDequeue(out input)){
                        if(input.kind==IncomingKind.Connected){room.Connected(input.peer);dirty=true;}
                        else if(input.kind==IncomingKind.Disconnected){room.Disconnected(input.peer);dirty=true;}
                        else if(input.kind==IncomingKind.Message){room.Handle(input.peer,decode(input.text));dirty=true;}
                    }
                    int oldRevision=room.Game.State.revision;room.Tick();dirty|=oldRevision!=room.Game.State.revision;
                    if(dirty){var frame=encode(room.Snapshot());foreach(var player in room.Game.State.players)if(player.id!="host")Require(server.Send(player.id,frame),"snapshot queued");}
                    for(int i=0;i<clients.Length;i++)while(clients[i].Inbox.TryDequeue(out input)){
                        if(input.kind!=IncomingKind.Message)continue;
                        var packet=decode(input.text);
                        if(packet.kind=="welcome"){
                            ids[i]=packet.id;var join=Command(room,"join");join.name="참가자"+i;join.goal=i%3;join.avatar=i+1;join.contentVersion="test-content";
                            Require(clients[i].Send("server",encode(join)),"join queued");
                        }else if(packet.kind=="state")views[i]=packet;
                        else if(packet.kind=="error")throw new Exception(packet.text);
                    }
                };
                while(elapsed.Elapsed.TotalSeconds<20){
                    pump();
                    if(room.Game.State.players.Count==4&&!readySent){
                        Require(room.Handle("host",Command(room,"ready")),"host ready");
                        for(int i=0;i<3;i++)clients[i].Send("server",encode(Command(room,"ready")));
                        readySent=true;
                    }
                    if(readySent&&!started&&room.Game.State.players.All(p=>p.ready)){
                        Require(room.Handle("host",Command(room,"start")),"start");started=true;
                        // Publish the state changed directly by the local host.
                        server.Broadcast(encode(room.Snapshot()));
                    }
                    if(!started){Thread.Sleep(2);continue;}
                    var s=room.Game.State;
                    if(s.finished){server.Broadcast(encode(room.Snapshot()));pump();if(views.All(v=>v!=null&&v.state.finished))break;Thread.Sleep(2);continue;}
                    if(s.rewardOwner=="host"){Require(room.Handle("host",Command(room,"replaceItem",s.revision,-1)),"host reward decision");server.Broadcast(encode(room.Snapshot()));}
                    else if(s.rewardOwner==""&&(s.community||s.players[s.turn].id=="host")){
                        if(!s.community||s.votes[0]<0){
                            int choice=s.community?1:Choose(s,0);
                            Require(room.Handle("host",Command(room,s.community?"vote":"choose",s.revision,choice)),"host selection");
                            server.Broadcast(encode(room.Snapshot()));
                        }
                    }
                    for(int i=0;i<3;i++){
                        var view=views[i];if(view==null||!view.state.started||view.state.finished||view.state.revision==sent[i])continue;
                        var remote=view.state;
                        if(remote.rewardOwner==ids[i]){clients[i].Send("server",encode(Command(room,"replaceItem",remote.revision,-1)));sent[i]=remote.revision;}
                        else if(remote.rewardOwner==""&&(remote.community||remote.players[remote.turn].id==ids[i])){
                            clients[i].Send("server",encode(Command(room,remote.community?"vote":"choose",remote.revision,remote.community?1:Choose(remote,i+1))));sent[i]=remote.revision;
                        }
                    }
                    Thread.Sleep(2);
                }
                Require(room.Game.State.finished,"four-player room reaches ending within timeout");
                Require(views.All(v=>v!=null&&v.state.finished),"all clients see final snapshot");
                foreach(var view in views){Require(view.state.revision==room.Game.State.revision,"matching final revisions");Require(view.state.players.All(p=>p.history.Count==15),"15 decisions per player");
                    Require(view.state.players.Single(p=>p.id=="host").avatar==0,"host avatar remains selected");
                    for(int i=0;i<ids.Length;i++)Require(view.state.players.Single(p=>p.id==ids[i]).avatar==i+1,"remote avatar synchronized through ending");
                    for(int i=0;i<4;i++)Require(view.state.players[i].ending==room.Game.State.players[i].ending&&view.state.players[i].money==room.Game.State.players[i].money,"matching player results");}
            }finally{foreach(var client in clients)client.Dispose();}
        }
        // The host clock must not restart when items/social messages change revision or feed.
        double now=0;var timed=new RoomAuthority(catalog,"v",()=>now,"host",0,1);timed.Connected("remote");
        var register=Command(timed,"join");register.name="remote";register.contentVersion="v";register.avatar=AvatarCatalog.Count;
        Require(!timed.Handle("remote",register)&&timed.Game.State.players.Count==1,"invalid avatar rejected at join");
        register.avatar=2;Require(timed.Handle("remote",register),"registered peer");
        var remotePlayer=timed.Game.State.players[1];
        Require(remotePlayer.avatar==2,"avatar selected before join");
        timed.Handle("host",Command(timed,"ready"));timed.Handle("remote",Command(timed,"ready"));
        Require(!timed.Handle("remote",Command(timed,"avatar",choice:-1))&&remotePlayer.ready,"invalid selection leaves ready status intact");
        Require(timed.Handle("remote",Command(timed,"avatar",choice:2))&&remotePlayer.ready,"same avatar leaves ready status intact");
        Require(timed.Handle("remote",Command(timed,"avatar",choice:3))&&remotePlayer.avatar==3&&!remotePlayer.ready,"valid change clears own ready status");
        Require(timed.Game.State.players[0].ready&&!timed.Handle("host",Command(timed,"start")),"changed player needs to ready again");
        timed.Handle("remote",Command(timed,"ready"));timed.Handle("host",Command(timed,"start"));
        Require(!timed.Handle("remote",Command(timed,"avatar",choice:1))&&remotePlayer.avatar==3,"avatar locked during gameplay");
        int revision=timed.Game.State.revision;now=10;
        var item=timed.Game.State.players[0].items[0];Require(timed.Handle("host",Command(timed,"item",revision,item)),"item accepted");
        Require(Math.Abs(timed.Snapshot().secondsLeft-10)<0.01,"item does not restart timer");
        now=21;timed.Tick();Require(timed.Game.State.turn==1,"deadline advances turn");
        var bad=Command(timed,"choose",timed.Game.State.revision,0);bad.protocol=999;Require(!timed.Handle("remote",bad),"wrong protocol rejected");
        var emote=Command(timed,"emote");emote.text="응원";Require(timed.Handle("host",emote),"emote accepted");Require(timed.Snapshot().emotes.Length==1,"emote visible");
        now=25;Require(timed.Snapshot().emotes.Length==0,"emote expires after three seconds");
        timed.Disconnected("remote");timed.Tick();Require(timed.Game.State.turn==0,"disconnected player auto-selects");
        Console.WriteLine("PASS: four-player TCP complete match, consistent snapshots, avatars, protocol, timers, emotes and disconnect.");
    }
    static int Choose(GameState state,int player)
    {return state.card.id=="B01"?player%3:state.card.id=="B02"?player%3:state.card.defaultChoice;}
}
