using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Threading;
using IFLife;
using UnityEngine;

public static class PlaytestLanSetup {
    const BindingFlags InstanceMembers=BindingFlags.Instance|BindingFlags.NonPublic;

    public static void Tests(){
        var hostObject=new GameObject("LAN playtest host");
        var clientObject=new GameObject("LAN playtest guest");
        hostObject.SetActive(false);
        clientObject.SetActive(false);
        var hostApp=hostObject.AddComponent<IFLifeApp>();
        var guestApp=clientObject.AddComponent<IFLifeApp>();
        try{
            TestJoinHandshake(hostApp,guestApp);
            Require(NetworkSessionManager.IsLanAdapter(NetworkInterfaceType.Wireless80211,"Wi-Fi","Intel Wireless")&&
                NetworkSessionManager.IsLanAdapter(NetworkInterfaceType.Ethernet,"이더넷","Realtek PCIe Ethernet")&&
                !NetworkSessionManager.IsLanAdapter(NetworkInterfaceType.Ethernet,"VirtualBox Host-Only Network","VirtualBox")&&
                !NetworkSessionManager.IsLanAdapter(NetworkInterfaceType.Tunnel,"VPN","WireGuard"),"physical LAN adapter selection");
            using(var host=new NetworkSessionManager())
            using(var first=new NetworkSessionManager())
            using(var second=new NetworkSessionManager())
            using(var survivor=new NetworkSessionManager())
            using(var newcomer=new NetworkSessionManager())
            using(var finalGuest=new NetworkSessionManager()){
                host.Host(0);
                var game=TestGame();
                LoadNetworkView(hostApp,host,game,false);
                game.Add("방장",0,0);
                Join(hostApp,host,first,"첫 참가자",1,0,2);
                Join(hostApp,host,second,"둘째 참가자",2,1,3);
                Join(hostApp,host,survivor,"남은 참가자",3,2,4);
                Require(game.s.players[3].goal==2,"join loses the selected goal");

                first.Dispose();
                second.Dispose();
                WaitFor(()=>host.inbox.Count(m=>m.text=="DISCONNECTED")==2,()=>{},"queued lobby departures");
                Pump(hostApp,host);
                Require(game.s.players.Select(p=>p.name).SequenceEqual(new[]{"방장","남은 참가자"}),
                    "two queued departures must remove their own seats");
                var compact=AwaitState(survivor,s=>s.state.players.Count==2);
                Require(compact.player==1&&compact.state.players[compact.player].name=="남은 참가자",
                    "surviving socket did not receive the compacted player index");

                Join(hostApp,host,newcomer,"새 참가자",1,1,3);
                Join(hostApp,host,finalGuest,"마지막 참가자",2,2,4);
                foreach(var p in game.s.players)p.ready=true;
                Require(game.StartPositionGame(),"refilled room cannot start");
                Invoke(hostApp,"BroadcastNetworkState");
                var playing=AwaitState(newcomer,s=>s.state.running&&s.state.positionProgress);
                Require(playing.player==2,"refilled room changed the wrong seat");
                CheckSharedEvents(hostApp,host,newcomer,game);

                game.s.phase="ending";
                game.s.running=false;
                int lastSerial=game.s.serial;
                survivor.Dispose();
                WaitFor(()=>!game.s.players[1].connected,()=>Pump(hostApp,host),"in-game disconnect");
                Require(game.s.players.Count==4,"in-game disconnect removed recorded player");
                Invoke(hostApp,"RetryCurrentMatch");
                var ending=AwaitState(newcomer,s=>s.state.phase=="ending");
                var lobby=AwaitState(newcomer,s=>s.state.phase=="lobby");
                Require(ending.state.players.Count==4&&lobby.player==1&&lobby.state.players.Count==3&&
                    lobby.state.players[lobby.player].name=="새 참가자"&&lobby.state.players[lobby.player].goal==1,
                    "rematch must finish prior snapshot and retain the correct connected identity");
                Require(game.s.serial>lastSerial&&game.s.players.All(p=>p.connected&&!p.ready)&&
                    !game.StartPositionGame(),"rematch must clear readiness and preserve command progress");

                game.s.phase="rolling";
                game.s.running=true;
                Invoke(hostApp,"BroadcastNetworkState");
                var rolling=AwaitState(newcomer,s=>s.state.phase=="rolling");
                var guestGame=TestGame();
                guestGame.s=rolling.state;
                LoadNetworkView(guestApp,newcomer,guestGame,true);
                Set(guestApp,"diceAwaitingResult",true);
                Set(guestApp,"boardOnly",true);
                Require((bool)typeof(IFLifeApp).GetProperty("DiceVisible",InstanceMembers).GetValue(guestApp),
                    "test did not enter the dice modal");
                host.Dispose();
                WaitFor(()=>!(bool)Get(guestApp,"started"),()=>Pump(guestApp,newcomer),"lost rolling host");
                Require(Get(guestApp,"net")==null&&!(bool)Get(guestApp,"boardOnly")&&
                    !(bool)typeof(IFLifeApp).GetProperty("DiceVisible",InstanceMembers).GetValue(guestApp)&&
                    ((string)Get(guestApp,"notice")).Contains("끊겼습니다"),"host loss did not return the guest to the menu");
            }
            Debug.Log("IF LIFE LAN PLAYTEST PASSED: join/cancel/reject, departures, rematch, community vote and result, chat and reactions, shared turning result, and host loss during dice.");
        }finally{
            UnityEngine.Object.DestroyImmediate(clientObject);
            UnityEngine.Object.DestroyImmediate(hostObject);
        }
    }

    static void CheckSharedEvents(IFLifeApp app,NetworkSessionManager host,NetworkSessionManager guest,LifeGame game){
        var state=game.s;
        state.phase="social";
        state.card="C01";
        state.remaining=15;
        state.votes=Enumerable.Repeat(-1,state.players.Count).ToArray();
        foreach(var player in state.players)player.stats[0]=20;
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="vote",player=0,serial=state.serial,sequence=1,value=0}));
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="chat",sequence=2,text="같이 참여해요"}));
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="reaction",sequence=3,value=1}));
        WaitFor(()=>state.votes[2]==0&&state.conversation.Any(entry=>entry.kind=="reaction"),()=>Pump(app,host),"guest community vote, chat, and reaction");
        Require(state.votes[0]==-1,"guest vote overrode the host's choice");
        Require(game.Vote(0,0)&&game.Vote(1,1)&&game.Vote(3,1),"remaining community votes");
        game.Tick(0);
        Invoke(app,"BroadcastNetworkState");
        var community=AwaitState(guest,packet=>packet.state.phase=="social-result").state;
        Require(community.communityParticipants.SequenceEqual(new[]{0,2})&&
            community.communityOutcomes[2].joined&&community.communityOutcomes[2].effect.Contains("인간관계 +3")&&
            community.players[2].history.Any(entry=>entry.card=="C01"&&entry.cause.Contains("방장"))&&
            community.conversation.Any(entry=>entry.playerName=="새 참가자"&&entry.text=="같이 참여해요")&&
            community.conversation.Any(entry=>entry.playerName=="새 참가자"&&entry.kind=="reaction"),
            "the guest did not receive the activity members, actual effect, history, and reactions");

        state.turn=0;
        state.phase="roulette";
        game.SpinTurning();
        Invoke(app,"BroadcastNetworkState");
        var first=AwaitState(guest,packet=>packet.state.phase=="roulette-result"&&packet.state.turn==0).state;
        Require(first.turningResultSpin&&first.sharedTurningIndex>=0,"the first host draw did not animate on the guest");
        state.turn=2;
        state.phase="roulette";
        game.SpinTurning();
        Invoke(app,"BroadcastNetworkState");
        var second=AwaitState(guest,packet=>packet.state.phase=="roulette-result"&&packet.state.turn==2).state;
        Require(!second.turningResultSpin&&second.turningIndex==first.turningIndex&&second.players[2].personalTurningDone,
            "the guest did not receive the same result without a new spin");
    }

    static void TestJoinHandshake(IFLifeApp hostApp,IFLifeApp guestApp){
        using(var host=new NetworkSessionManager()){
            host.Host(0);
            var game=TestGame();
            game.Add("방장",0,0);
            LoadNetworkView(hostApp,host,game,false);
            Set(guestApp,"game",TestGame());
            Set(guestApp,"playerName","자동 입장 검사");
            Set(guestApp,"previewAvatar",3);
            Set(guestApp,"previewGoal",2);
            var pending=StartJoin(guestApp,host.Port);
            WaitFor(()=>(bool)Get(guestApp,"started"),()=>{Pump(hostApp,host);Pump(guestApp,pending);},"async lobby approval");
            var player=guestApp.Game.s.players[1];
            Require(player.name=="자동 입장 검사"&&player.avatar==3&&player.goal==2&&
                (string)Get(guestApp,"notice")=="","async approval retains choices and clears connecting notice");
            Invoke(guestApp,"ReturnHome");
            WaitFor(()=>game.s.players.Count==1,()=>Pump(hostApp,host),"async participant leaves");

            pending=StartJoin(guestApp,host.Port);
            WaitFor(()=>((string)Get(guestApp,"notice")).Contains("입장을 요청"),()=>Pump(guestApp,pending),"transport connected before approval");
            Invoke(guestApp,"LeavePendingLanRoom","방 참가를 취소했습니다.");
            WaitFor(()=>host.inbox.Count(message=>message.text=="DISCONNECTED")>0,()=>{},"cancelled handshake socket closure");
            Pump(hostApp,host);
            Require(game.s.players.Count==1&&Get(guestApp,"net")==null&&!(bool)Get(guestApp,"started"),
                "cancelled handshake must not occupy a place or enter the lobby");

            game.s.phase="choice";
            pending=StartJoin(guestApp,host.Port);
            WaitFor(()=>Get(guestApp,"net")==null,()=>{Pump(hostApp,host);Pump(guestApp,pending);},"room rejection");
            Require(!(bool)Get(guestApp,"started")&& ((string)Get(guestApp,"notice")).Contains("이미 시작한 방"),
                "rejected guest must return to the menu with the rejection reason");
        }
    }

    static NetworkSessionManager StartJoin(IFLifeApp app,int port){
        Invoke(app,"BeginLanJoin","127.0.0.1",port);
        Require(!(bool)Get(app,"started")&&((string)Get(app,"notice")).Contains("연결하는 중"),"join should begin without blocking or entering the lobby");
        return (NetworkSessionManager)Get(app,"net");
    }

    static LifeGame TestGame(){
        return new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));
    }

    static void Join(IFLifeApp app,NetworkSessionManager host,NetworkSessionManager guest,string name,int avatar,int goal,int count){
        guest.Connect("127.0.0.1",host.Port);
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="join",text=name,value=avatar,goal=goal}));
        WaitFor(()=>app.Game.s.players.Count==count,()=>Pump(app,host),"join "+name);
        var state=AwaitState(guest,s=>s.state.players.Count==count);
        Require(state.player==count-1&&state.state.players[state.player].name==name,"join did not assign the expected player");
    }

    static Packet AwaitState(NetworkSessionManager net,Func<Packet,bool> condition,Action tick=null){
        Packet match=null;
        WaitFor(()=>match!=null,()=>{
            tick?.Invoke();
            while(net.inbox.TryDequeue(out var incoming)){
                if(!incoming.text.StartsWith("{",StringComparison.Ordinal))continue;
                var packet=JsonUtility.FromJson<Packet>(incoming.text);
                if(packet.type=="state"&&packet.hasPlayerIndex&&packet.state!=null&&condition(packet)){
                    match=packet;
                    break;
                }
            }
        },"state broadcast");
        return match;
    }

    static void LoadNetworkView(IFLifeApp app,NetworkSessionManager transport,LifeGame game,bool isClient){
        Set(app,"game",game);
        Set(app,"net",transport);
        Set(app,"network",true);
        Set(app,"client",isClient);
        Set(app,"started",true);
        Set(app,"qaMode",true);
    }

    static void Pump(IFLifeApp app,NetworkSessionManager net){
        while(Get(app,"net")==net&&net.inbox.TryDequeue(out var message))Invoke(app,"Receive",message);
    }

    static void WaitFor(Func<bool> complete,Action tick,string operation){
        var until=DateTime.UtcNow.AddSeconds(4);
        while(!complete()&&DateTime.UtcNow<until){tick();Thread.Sleep(5);}
        Require(complete(),"timed out: "+operation);
    }

    static void Set(IFLifeApp app,string name,object value){typeof(IFLifeApp).GetField(name,InstanceMembers).SetValue(app,value);}
    static object Get(IFLifeApp app,string name){return typeof(IFLifeApp).GetField(name,InstanceMembers).GetValue(app);}
    static void Invoke(IFLifeApp app,string name,params object[] args){typeof(IFLifeApp).GetMethod(name,InstanceMembers).Invoke(app,args);}
    static void Require(bool value,string context){if(!value)throw new Exception("LAN PLAYTEST: "+context);}
}
