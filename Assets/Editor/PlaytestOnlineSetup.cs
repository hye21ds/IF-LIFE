using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using IFLife;
using UnityEngine;

public static class PlaytestOnlineSetup {
    const BindingFlags InstanceMembers=BindingFlags.Instance|BindingFlags.NonPublic;
    const int RoomSize=4;

    sealed class View {
        public GameObject Object;
        public IFLifeApp App;
        public RelayGameTransport Transport;
        public LifeGame Game=>App.Game;
    }

    public static void Tests(){
        var views=new List<View>();
        var names=new[]{"방장","별이","하늘","나래"};
        try{
            var host=AddView(views,names[0],0);
            ushort port=host.Transport.OpenTestHost();
            Require(port!=0&&host.Transport.HostOpen,"localhost room did not bind");
            CheckRejectedJoin(views,port,IFLifeApp.LanProtocolVersion-1,"같은 버전");
            Require(host.Game.s.players.Count==1,"an incompatible guest occupied a room slot");

            for(int seat=1;seat<RoomSize;seat++){
                var guest=AddView(views,names[seat],seat);
                guest.Transport.ConnectTestHost(port);
                WaitFor(()=>Get<bool>(guest.App,"started"),()=>Pump(views),"welcome and state for seat "+seat);
                Require(Get<bool>(guest.App,"lanWelcomeReceived")&&Get<int>(guest.App,"me")==seat&&
                    guest.Game.s.players[seat].name==names[seat]&&guest.Game.s.players[seat].goal==seat%3&&
                    guest.Game.s.players[seat].avatar==seat,"join did not preserve seat, name, avatar or goal");
            }

            Sync(views,game=>game.s.players.Count==RoomSize);
            CheckRejectedJoin(views,port,IFLifeApp.LanProtocolVersion,"정원 4명");
            Require(host.Game.s.players.Select(player=>player.name).SequenceEqual(names),"a fifth guest occupied a full room");
            CheckLargeSnapshotOrder(views);

            ReadyAndStart(views);
            string firstMatch=host.Game.s.matchId;
            Require(Guid.TryParseExact(firstMatch,"N",out _),"host did not assign a stable match ID");
            CheckClockUpdate(views);
            PlayMatch(views);
            CheckEndingAndRematch(views,names,firstMatch);
            CheckHostLoss(views);
            Debug.Log("IF LIFE ONLINE PLAYTEST PASSED: localhost UTP, four seats, version/capacity, ordered UTF-8 snapshots over 64 KiB, clocks, shared play, retirement, endings, rematch and host loss.");
        }finally{
            for(int seat=views.Count-1;seat>=0;seat--){
                views[seat].Transport.Dispose();
                UnityEngine.Object.DestroyImmediate(views[seat].Object);
            }
        }
    }

    static View AddView(List<View> views,string name,int seat){
        var view=new View{Object=new GameObject("Online playtest seat "+seat),Transport=new RelayGameTransport()};
        views.Add(view);
        view.Object.SetActive(false);
        view.App=view.Object.AddComponent<IFLifeApp>();
        var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        var game=new LifeGame(content){rng=new System.Random(132)};
        Set(view.App,"game",game);
        Set(view.App,"net",view.Transport);
        Set(view.App,"network",true);
        Set(view.App,"client",seat!=0);
        Set(view.App,"started",seat==0);
        Set(view.App,"qaMode",true);
        Set(view.App,"playerName",name);
        Set(view.App,"previewAvatar",seat);
        Set(view.App,"previewGoal",seat%3);
        var syncField=typeof(IFLifeApp).GetField("onlineStateSync",InstanceMembers);
        syncField.SetValue(view.App,Activator.CreateInstance(syncField.FieldType,true));
        if(seat==0)game.Add(name,0,0);
        return view;
    }

    static void CheckRejectedJoin(List<View> views,ushort port,int version,string reason){
        using(var probe=new RelayGameTransport()){
            probe.ConnectTestHost(port);
            Packet error=null;
            WaitFor(()=>error!=null,()=>{
                Pump(views);
                probe.Pump();
                while(probe.inbox.TryDequeue(out var message)){
                    if(message.transportEvent){
                        if(message.text=="CONNECTED")probe.Send(probe.server,JsonUtility.ToJson(new Packet{
                            type="join",text="입장 확인",protocolVersion=version
                        }));
                        else if(message.text=="DISCONNECTED")Require(error!=null,"rejection was lost before disconnecting the guest");
                        continue;
                    }
                    var packet=JsonUtility.FromJson<Packet>(message.text);
                    Require(packet.type!="welcome","a rejected guest got a welcome packet");
                    if(packet.type=="error")error=packet;
                }
            },"rejected join: "+reason);
            Require(error.text.Contains(reason),"wrong join rejection: "+error.text);
        }
    }

    static void CheckLargeSnapshotOrder(List<View> views){
        var snapshot=views[0].Game.s;
        string large=new string('한',24000)+" · 끝";
        const string after="긴 기록 뒤에 도착";
        Require(Encoding.UTF8.GetByteCount(large)>ushort.MaxValue,"test payload is not large enough");
        snapshot.feed.Add(large);
        Invoke(views[0].App,"BroadcastNetworkState");
        snapshot.feed.Remove(large);
        snapshot.feed.Add(after);
        Invoke(views[0].App,"BroadcastNetworkState");

        var receivedLarge=new bool[RoomSize];
        var receivedNext=new bool[RoomSize];
        WaitFor(()=>receivedNext.Skip(1).All(value=>value),()=>Pump(views,seat=>{
            if(seat==0)return;
            var feed=views[seat].Game.s.feed;
            if(feed.Contains(large))receivedLarge[seat]=true;
            if(!feed.Contains(after))return;
            Require(receivedLarge[seat],"a small snapshot arrived ahead of the full UTF-8 snapshot at seat "+seat);
            receivedNext[seat]=true;
        }),"ordered large and small snapshots");
        snapshot.feed.Remove(after);
    }

    static void ReadyAndStart(List<View> views){
        foreach(var view in views)Send(view,"ready");
        var host=views[0];
        WaitFor(()=>host.Game.s.players.All(player=>player.ready),()=>Pump(views),"four ready messages");
        Sync(views,game=>game.s.players.All(player=>player.ready));
        Invoke(host.App,"StartGame");
        Require(host.Game.s.running&&host.Game.s.phase=="choice"&&host.Game.s.card=="B01","four-player room did not start");
        Sync(views,game=>game.s.matchId==host.Game.s.matchId);
    }

    static void CheckClockUpdate(List<View> views){
        var host=views[0];
        var snapshots=views.Skip(1).Select(view=>view.Game.s).ToArray();
        host.Game.s.remaining-=1;
        float expected=host.Game.s.remaining;
        Sync(views,game=>Math.Abs(game.s.remaining-expected)<0.01f);
        Require(views.Skip(1).Select((view,index)=>ReferenceEquals(snapshots[index],view.Game.s)).All(value=>value),
            "a clock-only change unnecessarily replaced a full snapshot");
    }

    static void PlayMatch(List<View> views){
        var game=views[0].Game;
        var opening=new bool[RoomSize];
        bool walked=false,festival=false,retired=false;
        for(int step=0;step<1200&&game.s.phase!="ending";step++){
            int seat=game.s.turn;
            if(game.s.phase=="choice"&&game.s.card=="B01"&&seat>0&&!opening[seat]){
                Sync(views);
                int choice=game.DefaultChoiceIndex(game.content.Get("B01"),game.s.players[seat]);
                Send(views[seat],"choose",choice);
                WaitFor(()=>game.s.phase=="result",()=>Pump(views),"opening choice from guest "+seat);
                opening[seat]=true;
            }else if(game.s.phase=="social"&&game.WalkActive){
                var roles=new[]{LifeGame.WalkGuide,LifeGame.WalkPhoto,LifeGame.WalkGuide,LifeGame.WalkPhoto};
                VoteTogether(views,roles);
                Require(game.s.communityParticipants.SequenceEqual(Enumerable.Range(0,RoomSize)),"four shared walk roles did not resolve together");
                walked=true;
            }else if(game.s.phase=="social"&&game.FestivalActive){
                var seats=Enumerable.Range(0,RoomSize);
                var pair=(from market in seats where game.CanVoteFestival(market,LifeGame.FestivalMarket)
                          from stage in seats where stage!=market&&game.CanVoteFestival(stage,LifeGame.FestivalStage)
                          select new {market,stage}).FirstOrDefault();
                Require(pair!=null,"the board did not leave two affordable festival roles");
                var roles=seats.Select(player=>player==pair.market?LifeGame.FestivalMarket:
                    player==pair.stage?LifeGame.FestivalStage:LifeGame.FestivalRest).ToArray();
                VoteTogether(views,roles);
                Require(game.s.festivalSucceeded&&game.s.communityParticipants.Contains(pair.market)&&
                    game.s.communityParticipants.Contains(pair.stage),"complementary festival votes did not resolve together");
                festival=true;
            }else if(game.s.phase=="retirement"){
                RetireTogether(views);
                retired=true;
            }else if(game.s.phase=="roll"){
                // Use a fixed legal roll so this protocol test does not need the rendered dice scene.
                game.Roll(6);
            }else{
                Require(game.s.phase!="review"&&game.s.phase!="lobby","an unexpected phase blocked the board");
                float deadline=game.s.itemPopupRemaining>0?game.s.itemPopupRemaining:game.s.remaining;
                game.Tick(Math.Max(deadline,.1f));
            }
        }

        Require(game.s.phase=="ending"&&opening.Skip(1).All(choice=>choice)&&walked&&festival&&retired,
            "did not finish all four routes, network opening choices and shared events: "+game.s.phase+" / "+game.s.card);
    }

    static void VoteTogether(List<View> views,int[] roles){
        var game=views[0].Game;
        Sync(views);
        for(int seat=0;seat<RoomSize;seat++)Send(views[seat],"vote",roles[seat]);
        WaitFor(()=>game.s.votes.SequenceEqual(roles),()=>Pump(views),"four community role votes");
        game.Tick(0);
        Require(game.s.phase=="social-result","all roles were sent but no shared result opened");
        Sync(views,guest=>guest.s.communityParticipants.SequenceEqual(game.s.communityParticipants)&&
            guest.s.communityOutcomes.Select(outcome=>outcome.role).SequenceEqual(roles));
    }

    static void RetireTogether(List<View> views){
        var game=views[0].Game;
        Sync(views);
        var card=game.content.Get(game.s.card);
        var choices=game.s.players.Select(player=>game.DefaultChoiceIndex(card,player)).ToArray();
        Require(choices.All(choice=>choice>=0),"a retirement option is unavailable");
        Send(views[0],"retire",choices[0]);
        Sync(views,guest=>guest.RetirementReady(0));
        Require(views.Skip(1).All(guest=>(guest.Game.s.retirementChoices?.Length??0)==0&&
            guest.Game.s.players.All(player=>(player.goalFinishStats?.Length??0)==0)),"a pending retirement exposed votes or frozen scores");
        for(int seat=1;seat<RoomSize;seat++)Send(views[seat],"retire",choices[seat]);
        WaitFor(()=>game.s.phase=="ending",()=>Pump(views),"three guest retirement choices");
        Require(game.s.players.Select((player,seat)=>player.history.Any(entry=>entry.card==card.id&&entry.index==choices[seat]))
            .All(value=>value),"the final settlement missed a player's choice");
    }

    static void CheckEndingAndRematch(List<View> views,string[] names,string firstMatch){
        var game=views[0].Game;
        Require(game.UsesStoryEpilogue&&game.s.players.All(player=>player.boardComplete&&LifeGame.EndingUnlocked(player)&&
            player.goalFinishStats?.Length==5&&game.RaceRank(player)>0),"a player finished without an ending or rank");
        var ranks=game.s.players.Select(game.RaceRank).ToArray();
        var endingIds=game.s.players.Select(player=>player.finalEndingId).ToArray();
        string[] goals=game.s.players.Select(game.FinalGoalPercentText).ToArray();
        bool SameResults(LifeGame other)=>other.s.matchId==firstMatch&&
            other.s.players.Select(player=>player.finalEndingId).SequenceEqual(endingIds)&&
            other.s.players.Select(other.RaceRank).SequenceEqual(ranks)&&
            other.s.players.Select(other.FinalGoalPercentText).SequenceEqual(goals);
        Sync(views,SameResults);
        Require(views.All(view=>view.Game.s.players.All(player=>view.Game.SharedEndingMemories(player)
            .Any(entry=>entry.card=="C02"&&entry.communityOccurrence>0))),"a shared walk was missing from a player's ending history");

        var options=new[]{1,2,0,1};
        var titles=game.s.players.Select((player,seat)=>game.PreviewPersonalEndingScene(player,options[seat]).Title).ToArray();
        for(int seat=0;seat<RoomSize;seat++)Send(views[seat],"epilogue",options[seat]);
        WaitFor(()=>game.CanRetryCurrentMatch,()=>Pump(views),"four personal ending choices");
        Sync(views,other=>other.CanRetryCurrentMatch&&SameResults(other)&&
            other.s.players.Select(player=>other.ChosenPersonalEndingScene(player).Title).SequenceEqual(titles));

        const string ping="게스트 재경기 검사";
        Send(views[3],"retry");
        Send(views[3],"chat",text:ping);
        WaitFor(()=>game.s.conversation.Any(entry=>entry.text==ping),()=>Pump(views),"guest rematch and trailing chat");
        Require(game.s.phase=="ending","a guest started a rematch");
        int finalSerial=game.s.serial;
        Send(views[0],"retry");
        Sync(views,other=>other.s.phase=="lobby"&&other.s.players.Count==RoomSize);
        Require(views.Select((view,seat)=>Get<int>(view.App,"me")==seat&&view.Game.s.serial>finalSerial&&
            view.Game.s.players.Select(player=>player.name).SequenceEqual(names)&&
            view.Game.s.players.All(player=>player.connected&&!player.ready)).All(value=>value),"rematch changed a connected seat or kept ready flags");
        ReadyAndStart(views);
        Require(!string.IsNullOrEmpty(game.s.matchId)&&game.s.matchId!=firstMatch,"new match inherited the prior match ID");
    }

    static void CheckHostLoss(List<View> views){
        var guests=views.Skip(1).ToArray();
        foreach(var guest in guests)Set(guest.App,"boardOnly",true);
        views[0].Transport.Dispose();
        WaitFor(()=>guests.All(guest=>Get<NetworkSessionManager>(guest.App,"net")==null),()=>Pump(views),
            "the three guests receive host loss during the rematch");
        Require(guests.All(guest=>!Get<bool>(guest.App,"started")&&!Get<bool>(guest.App,"boardOnly")&&
            Get<string>(guest.App,"notice").Contains("끊겼습니다")),"host loss did not return all guests to the menu");
    }

    static void Sync(List<View> views,Func<LifeGame,bool> condition=null){
        var host=views[0];
        Invoke(host.App,"BroadcastNetworkState");
        WaitFor(()=>views.Skip(1).All(view=>view.Game.s.phase==host.Game.s.phase&&view.Game.s.serial==host.Game.s.serial&&
            (condition==null||condition(view.Game))),()=>Pump(views),"room snapshot: "+host.Game.s.phase+" / "+host.Game.s.serial);
    }

    static void Pump(List<View> views,Action<int> received=null){
        for(int seat=0;seat<views.Count;seat++){
            var view=views[seat];
            view.Transport.Pump();
            while(Get<NetworkSessionManager>(view.App,"net")==view.Transport&&view.Transport.inbox.TryDequeue(out var message)){
                Invoke(view.App,"Receive",message);
                received?.Invoke(seat);
            }
        }
    }

    static void WaitFor(Func<bool> complete,Action pump,string operation){
        var timer=System.Diagnostics.Stopwatch.StartNew();
        while(!complete()&&timer.Elapsed.TotalSeconds<6){
            pump();
            if(!complete())Thread.Sleep(2);
        }
        Require(complete(),"timed out: "+operation);
    }

    static void Set(IFLifeApp app,string name,object value)=>typeof(IFLifeApp).GetField(name,InstanceMembers).SetValue(app,value);
    static T Get<T>(IFLifeApp app,string name)=>(T)typeof(IFLifeApp).GetField(name,InstanceMembers).GetValue(app);
    static void Invoke(IFLifeApp app,string name,params object[] args)=>typeof(IFLifeApp).GetMethod(name,InstanceMembers).Invoke(app,args);
    static void Send(View view,string type,int value=0,string text="")=>Invoke(view.App,"Send",type,value,text,-1);
    static void Require(bool value,string problem){if(!value)throw new Exception("ONLINE PLAYTEST: "+problem);}
}
