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
            CheckTwoPlayerEndingOverLan(hostApp,guestApp);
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
                CheckReservedRollAndExchange(hostApp,host,newcomer,game);
                CheckCombinedChoiceReward(hostApp,host,newcomer,game);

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
            Debug.Log("IF LIFE LAN PLAYTEST PASSED: join/cancel/reject, departures, rematch, community, roll reservation, item exchange, combined choice reward, shared turning and host loss during dice.");
        }finally{
            UnityEngine.Object.DestroyImmediate(clientObject);
            UnityEngine.Object.DestroyImmediate(hostObject);
        }
    }

    static void CheckTwoPlayerEndingOverLan(IFLifeApp hostApp,IFLifeApp guestApp){
        using(var host=new NetworkSessionManager()){
            host.Host(0);
            var game=TestGame();
            game.rng=new System.Random(132);
            game.Add("방장",0,0);
            LoadNetworkView(hostApp,host,game,false);
            Set(guestApp,"game",TestGame());
            Set(guestApp,"playerName","게스트");
            Set(guestApp,"previewAvatar",1);
            Set(guestApp,"previewGoal",1);
            Set(guestApp,"qaMode",true);
            var guest=StartJoin(guestApp,host.Port);
            try{
                WaitFor(()=>(bool)Get(guestApp,"started"),
                    ()=>{Pump(hostApp,host);Pump(guestApp,guest);},"two-player ending room join");
                Invoke(guestApp,"Send","ready",0,"",-1);
                WaitFor(()=>game.s.players[1].ready,()=>Pump(hostApp,host),"guest ready");
                Invoke(hostApp,"Send","ready",0,"",0);
                Invoke(hostApp,"StartGame");
                Require(game.s.running&&game.s.phase=="choice"&&game.s.card=="B01","two-player room did not start");

                void SyncGuest(Func<LifeGame,bool> condition=null){
                    Invoke(hostApp,"BroadcastNetworkState");
                    WaitFor(()=>guestApp.Game.s.serial==game.s.serial&&guestApp.Game.s.phase==game.s.phase&&
                        (condition==null||condition(guestApp.Game)),
                        ()=>Pump(guestApp,guest),"guest receives "+game.s.phase+" at "+game.s.serial);
                }

                bool guestChoseOpening=false,guestChoseRetirement=false;
                bool sharedWalk=false,sharedFestival=false,sharedFestivalPreparation=false;
                int remainingSteps=1200;
                SyncGuest();
                while(game.s.phase!="ending"&&remainingSteps-->0){
                    Require(game.s.phase!="review"&&game.s.card!="B12","an obsolete review prompt blocked the match");
                    if(!sharedFestivalPreparation&&game.CanShareFestivalIntent(1)){
                        SyncGuest();
                        int serial=game.s.serial;
                        var beforeFestivalPreparation=(int[])game.s.players[1].stats.Clone();
                        Invoke(guestApp,"Send","festival-intent",LifeGame.FestivalStage,"",-1);
                        WaitFor(()=>game.FestivalIntentFor(1)==LifeGame.FestivalStage,()=>Pump(hostApp,host),
                            "guest sends a tentative festival role during the regular turns");
                        Invoke(hostApp,"BroadcastNetworkState");
                        WaitFor(()=>guestApp.Game.FestivalIntentFor(1)==LifeGame.FestivalStage,()=>Pump(guestApp,guest),
                            "the advisory role is published to the guest");
                        Require(game.s.serial==serial&&game.s.players[1].stats.SequenceEqual(beforeFestivalPreparation),
                            "festival preparation must not advance the turn or apply costs");
                        sharedFestivalPreparation=true;
                    }
                    if(game.s.phase=="choice"&&game.s.turn==1&&game.s.card=="B01"&&!guestChoseOpening){
                        SyncGuest();
                        int opening=guestApp.Game.DefaultChoiceIndex(guestApp.Game.content.Get("B01"));
                        Invoke(guestApp,"Send","choose",opening,"",-1);
                        WaitFor(()=>game.s.phase=="result",()=>Pump(hostApp,host),"guest's first decision reaches the host");
                        guestChoseOpening=true;
                        continue;
                    }
                    if(game.s.phase=="retirement"&&!guestChoseRetirement){
                        SyncGuest();
                        int retirement=game.content.Get("G131").defaultChoice;
                        Invoke(hostApp,"Send","retire",retirement,"",0);
                        Invoke(hostApp,"BroadcastNetworkState");
                        WaitFor(()=>guestApp.Game.RetirementReady(0),()=>Pump(guestApp,guest),"guest sees the host is ready");
                        Require(guestApp.Game.s.retirementChoices.Length==0&&game.s.players.All(player=>player.goalFinishStats==null),
                            "a partial retirement must expose readiness without ballots or frozen scores");
                        Invoke(guestApp,"Send","retire",retirement,"",-1);
                        WaitFor(()=>game.s.phase=="ending",()=>Pump(hostApp,host),"guest's retirement reveals both results");
                        guestChoseRetirement=true;
                        continue;
                    }
                    if(game.s.phase=="social"&&game.FestivalActive){
                        SyncGuest();
                        Require(sharedFestivalPreparation&&game.s.votes.All(vote=>vote==-1)&&
                            game.FestivalIntentFor(1)==LifeGame.FestivalStage,
                            "the earlier preference carries over as advice while all real votes are still open");
                        int hostRole=game.CanVoteFestival(0,LifeGame.FestivalMarket)&&game.CanVoteFestival(1,LifeGame.FestivalStage)
                            ?LifeGame.FestivalMarket:LifeGame.FestivalStage;
                        int guestRole=1-hostRole;
                        Require(game.CanVoteFestival(1,guestRole),"guest can afford a complementary festival role");
                        Require(game.Vote(0,hostRole),"host can take a festival role");
                        Invoke(guestApp,"Send","vote",guestRole,"",-1);
                        WaitFor(()=>game.s.votes[1]==guestRole,()=>Pump(hostApp,host),"guest takes a complementary festival role");
                        game.Tick(0);
                        Require(game.s.phase=="social-result"&&game.s.festivalSucceeded&&game.s.communityParticipants.SequenceEqual(new[]{0,1}),
                            "the two distinct roles resolve one festival");
                        SyncGuest();
                        sharedFestival=true;
                    }
                    if(game.s.phase=="social"&&game.WalkActive){
                        SyncGuest();
                        Require(game.Vote(0,LifeGame.WalkGuide),"host guides the neighborhood walk");
                        Invoke(hostApp,"BroadcastNetworkState");
                        WaitFor(()=>guestApp.Game.s.votes[0]==LifeGame.WalkGuide,()=>Pump(guestApp,guest),"guest sees who chose to guide");
                        Invoke(guestApp,"Send","vote",LifeGame.WalkGuide,"",-1);
                        WaitFor(()=>game.s.votes[1]==LifeGame.WalkGuide,()=>Pump(hostApp,host),"guest can change from a matching role");
                        game.Tick(0);
                        Require(game.s.phase=="social","both guides leave time to find a recorder");
                        Invoke(guestApp,"Send","vote",LifeGame.WalkPhoto,"",-1);
                        WaitFor(()=>game.s.votes[1]==LifeGame.WalkPhoto,()=>Pump(hostApp,host),"guest records the walk");
                        game.Tick(0);
                        Require(game.s.phase=="social-result"&&game.s.communityParticipants.SequenceEqual(new[]{0,1})&&
                            game.s.communityOutcomes[1].role==LifeGame.WalkPhoto,
                            "both players participated in the same walk");
                        SyncGuest();
                        sharedWalk=true;
                    }
                    float deadline=game.s.itemPopupRemaining>0?game.s.itemPopupRemaining:game.s.remaining;
                    game.Tick(Math.Max(deadline,.1f));
                }
                Require(guestChoseOpening&&sharedWalk&&sharedFestival&&guestChoseRetirement&&game.UsesGoalRanking&&game.s.phase=="ending"&&
                    game.s.players.All(player=>player.boardComplete&&LifeGame.EndingUnlocked(player)&&
                        player.goalFinishStats?.Length==5&&game.RaceRank(player)>0),
                    "both network players must finish the board, lock their personal goal and unlock their endings");
                SyncGuest();
                Require((int)Get(guestApp,"me")==1&&!guestApp.Game.s.running&&
                    guestApp.Game.s.players.Select(player=>player.finalEndingId).SequenceEqual(game.s.players.Select(player=>player.finalEndingId))&&
                    guestApp.Game.UsesGoalRanking&&
                    guestApp.Game.s.players.Select(guestApp.Game.RaceRank).SequenceEqual(game.s.players.Select(game.RaceRank))&&
                    guestApp.Game.s.players.Select(guestApp.Game.FinalGoalPercentText).SequenceEqual(game.s.players.Select(game.FinalGoalPercentText))&&
                    guestApp.Game.s.players[1].goalFinishStats.SequenceEqual(game.s.players[1].goalFinishStats)&&
                    guestApp.Game.s.players.All(player=>LifeGame.SharedEndingMemory(player)?.festivalEvent==true)&&
                    guestApp.Game.s.players[0].history.Any(entry=>entry.card=="C02"&&entry.index==LifeGame.WalkGuide&&entry.tags.Contains("community")&&entry.cause.Contains("게스트"))&&
                    guestApp.Game.s.players[1].history.Any(entry=>entry.card=="C02"&&entry.index==LifeGame.WalkPhoto&&entry.tags.Contains("community")&&entry.cause.Contains("방장")),
                    "the final snapshot must give both seats their endings and their real shared memory");
                Require(game.UsesStoryEpilogue&&game.CanChooseEpilogue(0)&&game.CanChooseEpilogue(1),
                    "both seats get a story choice after scoring");
                var results=game.s.players.Select(player=>(int[])player.goalFinishStats.Clone()).ToArray();
                var stats=game.s.players.Select(player=>(int[])player.stats.Clone()).ToArray();
                var ranks=game.s.players.Select(game.RaceRank).ToArray();
                var endingIds=game.s.players.Select(player=>player.finalEndingId).ToArray();
                bool ResultsUnchanged(Session state)=>state.players.Select((player,seat)=>
                    player.goalFinishStats.SequenceEqual(results[seat])&&player.stats.SequenceEqual(stats[seat])&&
                    player.finalEndingId==endingIds[seat]).All(value=>value);

                Invoke(hostApp,"Send","retry",0,"",0);
                Require(game.s.phase=="ending"&&game.CanChooseEpilogue(0)&&game.CanChooseEpilogue(1),
                    "the host cannot rush pending story choices");
                string hostStory=game.PreviewPersonalEndingScene(game.s.players[0],1).Title;
                string guestStory=guestApp.Game.PreviewPersonalEndingScene(guestApp.Game.s.players[1],2).Title;
                Invoke(hostApp,"Send","epilogue",1,"",0);
                SyncGuest(view=>!view.CanChooseEpilogue(0)&&view.CanChooseEpilogue(1));
                Require(guestApp.Game.EpilogueStatus(0)=="완료"&&guestApp.Game.EpilogueStatus(1)=="선택 중"&&
                    guestApp.Game.ChosenPersonalEndingScene(guestApp.Game.s.players[0]).Title==hostStory,
                    "the guest sees the host's exact choice and completion without losing their own turn");

                Invoke(guestApp,"Send","epilogue",2,"",-1);
                WaitFor(()=>game.CanRetryCurrentMatch,()=>Pump(hostApp,host),"guest completes their story via TCP");
                SyncGuest(view=>view.CanRetryCurrentMatch);
                Require(game.EpilogueStatus(1)=="완료"&&game.ChosenPersonalEndingScene(game.s.players[1]).Title==guestStory&&
                    guestApp.Game.EpilogueStatus(1)=="완료"&&guestApp.Game.ChosenPersonalEndingScene(guestApp.Game.s.players[1]).Title==guestStory&&
                    ResultsUnchanged(game.s)&&ResultsUnchanged(guestApp.Game.s)&&
                    game.s.players.Select(game.RaceRank).SequenceEqual(ranks)&&guestApp.Game.s.players.Select(guestApp.Game.RaceRank).SequenceEqual(ranks),
                    "story choices match on both displays while career endings, statistics and rankings stay immutable");

                Invoke(guestApp,"Send","retry",0,"",-1);
                const string ping="게스트 재경기 확인";
                Invoke(guestApp,"Send","chat",0,ping,-1);
                WaitFor(()=>game.s.conversation.Any(entry=>entry.text==ping),()=>Pump(hostApp,host),"process both guest retry and following chat");
                Require(game.s.phase=="ending"&&game.CanRetryCurrentMatch,"a guest cannot start a rematch after both choices are complete");

                int finalSerial=game.s.serial;
                Invoke(hostApp,"Send","retry",0,"",0);
                var settled=AwaitState(guest,packet=>packet.state.phase=="ending"&&packet.state.epiloguePendingMask==0);
                var lobby=AwaitState(guest,packet=>packet.state.phase=="lobby");
                Require(settled.state.serial==finalSerial&&ResultsUnchanged(settled.state)&&
                    settled.state.players[0].history.Any(entry=>entry.choice==hostStory)&&
                    settled.state.players[1].history.Any(entry=>entry.choice==guestStory),
                    "the final settled ending with both story records travels before the new lobby");
                Require(lobby.player==1&&lobby.state.serial>finalSerial&&
                    lobby.state.players.Select(player=>player.name).SequenceEqual(new[]{"방장","게스트"})&&
                    lobby.state.players.All(player=>player.connected&&!player.ready)&&
                    game.s.phase=="lobby"&&game.s.players.Count==2,
                    "the host rematch keeps both sockets and clears readiness");
                Debug.Log("IF LIFE TWO-PLAYER ENDING PASSED: localhost, coordinated walk, festival preparation/votes, sealed retirement, synchronized story choices, immutable ranks and guarded rematch.");
            }finally{
                Invoke(guestApp,"ReturnHome");
                Invoke(hostApp,"ReturnHome");
            }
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

    static void CheckReservedRollAndExchange(IFLifeApp app,NetworkSessionManager host,NetworkSessionManager guest,LifeGame game){
        var state=game.s;
        var player=state.players[2];
        state.phase="roll";
        state.turn=0;
        state.serial++;
        state.boardMoveSerial=0;
        player.position=12;
        player.positionRolls=3;
        state.players[0].positionRolls=3;

        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="reserve-roll",player=0,serial=state.serial-1,sequence=4,value=1}));
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="chat",sequence=5,text="예약 테스트 확인"}));
        WaitFor(()=>state.chat.Any(line=>line.Contains("예약 테스트 확인")),()=>Pump(app,host),"stale reservation passed through the transport");
        Require(!game.HasRollReservation(2),"a previous-turn reservation changed the current seat");
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="reserve-roll",player=0,serial=state.serial,sequence=6,value=1}));
        WaitFor(()=>game.HasRollReservation(2),()=>Pump(app,host),"guest reservation is accepted for its own seat");
        Invoke(app,"BroadcastNetworkState");
        var reserved=AwaitState(guest,packet=>packet.state.rollReservationMask!=0).state;
        Require(reserved.rollReservationMask==(1<<2)&&reserved.players[2].position==12&&reserved.turn==0,
            "the host shares only the reservation, with no early movement");

        state.turn=2;
        state.serial++;
        state.remaining=LifeGame.RollDecisionSeconds-1;
        player.stats=new[]{18,25,10,21,26};
        player.items.Clear();
        player.items.Add(2);
        player.items.Add(2);
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="item-exchange",serial=state.serial,sequence=7,value=0,text="2:1"}));
        WaitFor(()=>player.itemExchangeUsed,()=>Pump(app,host),"guest applies the item exchange before the reserved roll");
        Invoke(app,"BroadcastNetworkState");
        var exchanged=AwaitState(guest,packet=>packet.state.players[2].itemExchangeUsed).state;
        Require(exchanged.players[2].stats.SequenceEqual(new[]{18,22,10,24,26})&&exchanged.players[2].items.Count==1&&
            exchanged.rollReservationMask==0&&exchanged.phase=="roll"&&exchanged.players[2].position==12,
            "the exchange applies once, consumes only the chosen card, and restores manual rolling");
        game.DismissItemCard();
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="item-exchange",serial=state.serial,sequence=8,value=0,text="2:1"}));
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="chat",sequence=9,text="중복 교환 확인"}));
        WaitFor(()=>state.chat.Any(line=>line.Contains("중복 교환 확인")),()=>Pump(app,host),"duplicate exchange passed through the transport");
        Require(player.items.Count==1&&player.stats.SequenceEqual(exchanged.players[2].stats),"a new packet cannot repeat the same match exchange");
    }

    static void CheckCombinedChoiceReward(IFLifeApp app,NetworkSessionManager host,NetworkSessionManager guest,LifeGame game){
        var state=game.s;
        var player=state.players[2];
        state.turn=2;
        int serial=++state.serial;
        state.phase="choice";
        state.stage=3;
        state.card="J_JOB01_3";
        state.positionChoices=1;
        player.position=19;
        player.route="취업";
        player.careerId="JOB01";
        player.items.Clear();
        player.items.AddRange(new[]{0,1,2});
        var hostBag=state.players[0].items.ToArray();
        Require(game.Choose(0)&&game.ShowsChoiceAndRewardTogether,"full-bag encounter uses one deadline on the host");
        int reward=game.pendingItem;
        Invoke(app,"BroadcastNetworkState");
        var combined=AwaitState(guest,packet=>packet.state.serial==serial).state;
        Require(combined.choiceResultPending&&combined.rewardItem==reward&&combined.remaining==LifeGame.ChoiceRewardSeconds,
            "guest gets the same outcome and pending reward together");

        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="reward",player=0,serial=serial-1,sequence=10,value=1}));
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="chat",sequence=11,text="가방 이전 차례 확인"}));
        WaitFor(()=>state.chat.Any(line=>line.Contains("가방 이전 차례 확인")),()=>Pump(app,host),"stale reward reaches the host");
        Require(game.ShowsChoiceAndRewardTogether&&player.items.SequenceEqual(new[]{0,1,2}),"stale reward keeps the prompt and bag intact");
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="reward",player=0,serial=serial,sequence=12,value=1}));
        WaitFor(()=>state.serial>serial,()=>Pump(app,host),"one guest action settles the combined result");
        Invoke(app,"BroadcastNetworkState");
        var applied=AwaitState(guest,packet=>packet.state.serial>serial).state;
        Require(!applied.choiceResultPending&&applied.rewardItem<0&&applied.players[2].items.SequenceEqual(new[]{0,2,reward})&&
            applied.players[0].items.SequenceEqual(hostBag),"the guest's own bag is the only bag that changes");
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
        guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="join",text=name,value=avatar,goal=goal,protocolVersion=IFLifeApp.LanProtocolVersion}));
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
