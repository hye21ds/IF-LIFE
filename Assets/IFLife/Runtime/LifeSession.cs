using System;
using System.Collections.Generic;
using UnityEngine;

namespace IFLife
{
    [Serializable] public class RoomMessage
    {
        public string kind,id,name,text;public int goal,revision,choice;public GameState state;
    }
    public sealed class LifeSession : MonoBehaviour
    {
        public GameState View {get;private set;}
        public string LocalId {get;private set;}="";
        public string Status {get;private set;}="Not connected";
        public bool IsHost {get;private set;}
        public float SecondsLeft {get{return Mathf.Max(0,deadline-Time.realtimeSinceStartup);}}
        RoomTransport transport;LifeGame game;float deadline,nextBroadcast;string timedPhase="";
        string pendingName;int pendingGoal;
        readonly Dictionary<string,float> socialTimes=new Dictionary<string,float>();
        public void Host(string name,int goal,int port)
        {
            Close();var content=Resources.Load<TextAsset>("IFLife/Cards");
            if(content==null)throw new InvalidOperationException("IFLife/Cards.json is missing.");
            game=new LifeGame(new Catalog(JsonUtility.FromJson<CatalogData>(content.text)),Environment.TickCount);game.Join("host",name,goal);LocalId="host";
            transport=new RoomTransport();transport.Host(port);IsHost=true;View=game.State;Status="Hosting on "+port;
        }
        public void Join(string address,int port,string name,int goal)
        {Close();pendingName=name;pendingGoal=goal;transport=new RoomTransport();transport.Connect(address,port);Status="Connecting";}
        public void Command(string kind,int choice=0,string text="")
        {
            var m=new RoomMessage{kind=kind,choice=choice,text=text,revision=View==null?0:View.revision};
            if(IsHost)Handle("host",m);else if(transport!=null)transport.Send("server",JsonUtility.ToJson(m));
        }
        void Update()
        {
            if(transport==null)return;
            RoomTransport.Incoming incoming;int processed=0;
            while(processed++<64&&transport.Inbox.TryDequeue(out incoming))
            {
                if(incoming.text=="!connected"){transport.Send(incoming.peer,JsonUtility.ToJson(new RoomMessage{kind="welcome",id=incoming.peer}));continue;}
                if(incoming.text.StartsWith("!")){
                    if(IsHost)game.Disconnect(incoming.peer);else {Status=incoming.text;LocalId="";}
                    continue;
                }
                try{
                    var m=JsonUtility.FromJson<RoomMessage>(incoming.text);if(m==null)continue;
                    if(IsHost)Handle(incoming.peer,m);
                    else if(m.kind=="welcome"){
                        LocalId=m.id;transport.Send("server",JsonUtility.ToJson(new RoomMessage{kind="join",name=pendingName,goal=pendingGoal}));
                    }else if(m.kind=="state"){View=m.state;Status="Connected";}
                }catch(Exception e){Status="Rejected message: "+e.GetType().Name;}
            }
            if(IsHost&&game.State.started&&!game.State.finished)
            {
                string phase=game.State.stage+":"+game.State.round+":"+game.State.turn+":"+game.State.community;
                if(phase!=timedPhase){timedPhase=phase;deadline=Time.realtimeSinceStartup+(game.State.community?15:20);}
                var p=game.State.players[game.State.turn];
                if(Time.realtimeSinceStartup>=deadline||(!game.State.community&&!p.connected))game.Timeout();
            }
            if(IsHost){View=game.State;if(Time.realtimeSinceStartup>=nextBroadcast){nextBroadcast=Time.realtimeSinceStartup+0.1f;transport.Broadcast(JsonUtility.ToJson(new RoomMessage{kind="state",state=View}));}}
        }
        void Handle(string peer,RoomMessage m)
        {
            try{
                if(m.kind=="join"){game.Join(peer,m.name,m.goal);return;}
                var p=game.State.players.Find(x=>x.id==peer);if(p==null||!p.connected)return;
                switch(m.kind){
                    case "ready":game.Ready(peer);break;
                    case "start":if(peer=="host")game.Start();break;
                    case "choose":game.Choose(peer,m.revision,m.choice);break;
                    case "vote":game.Vote(peer,m.revision,m.choice);break;
                    case "item":game.UseItem(peer,m.revision,m.choice);break;
                    case "chat":case "emote":
                        if(string.IsNullOrWhiteSpace(m.text)||m.text.Length>60)return;
                        if(m.kind=="emote"&&Array.IndexOf(Emotes,m.text)<0)return;
                        float previous;if(socialTimes.TryGetValue(peer,out previous)&&Time.realtimeSinceStartup-previous<2)return;
                        socialTimes[peer]=Time.realtimeSinceStartup;game.Log(p.name+": "+m.text);break;
                }
            }catch(Exception e){Status=e.Message;}
        }
        public static readonly string[] Emotes={"박수","축하","응원","놀람","슬픔","고민"};
        public void Close(){if(transport!=null)transport.Dispose();transport=null;game=null;View=null;IsHost=false;LocalId="";timedPhase="";socialTimes.Clear();}
        void OnDestroy(){Close();}
    }
}
