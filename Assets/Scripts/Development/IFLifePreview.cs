using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 개발용 화면 검수와 캡처
public partial class IFLifeApp {
    bool previewGuestEntry;
    System.Collections.IEnumerator SavePreview(){yield return new WaitForSecondsRealtime(2);yield return new WaitForEndOfFrame();var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);t.Apply();string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/runtime-preview.png"));File.WriteAllBytes(path,t.EncodeToPNG());Destroy(t);Debug.Log("IF LIFE preview saved: "+path);}

    public static void CompletePreviewMatch(LifeGame model)=>AdvancePreviewTo(model,"ending");

    static void AdvancePreviewTo(LifeGame model,string target,bool shareWalk=false,bool diverseCareers=false){
        int remainingSteps=1000;
        while(model.s.phase!=target&&remainingSteps-->0){
            if(!AdvancePreviewStep(model,shareWalk,diverseCareers))break;
        }
        if(model.s.phase!=target)throw new InvalidOperationException("Preview could not reach "+target+": "+model.s.phase);
    }

    static bool AdvancePreviewStep(LifeGame model,bool shareWalk=false,bool diverseCareers=false){
        var state=model.s;
        if(state.itemPopupRemaining>0){
            model.DismissItemCard();
            return true;
        }
        switch(state.phase){
            case "roll":
            case "rolling":model.Roll(3,4);return true;
            case "choice":
                if(diverseCareers&&state.card=="B02"&&model.Choose(state.turn%3))return true;
                model.Tick(state.remaining);
                return state.phase!="choice";
            case "result":
                if(state.choiceResultPending)return model.ConfirmChoiceResult();
                if(model.pendingItem>=0)model.ResolveReward(-1);
                else model.Next();
                return true;
            case "reward":model.ResolveReward(-1);return true;
            case "social":
                for(int i=0;i<state.players.Count;i++){
                    if(state.votes[i]>=0)continue;
                    if(model.FestivalActive){
                        int role=i%2;
                        if(!shareWalk||!model.Vote(i,role))model.Vote(i,LifeGame.FestivalRest);
                        continue;
                    }
                    if(model.WalkActive){
                        model.Vote(i,shareWalk?i%2:LifeGame.WalkRest);
                        continue;
                    }
                    bool joins=shareWalk&&state.card=="C02"&&model.Vote(i,0);
                    if(!joins)model.Vote(i,1);
                }
                model.ResolveSocial(showResult:true);
                return true;
            case "social-result":model.Tick(state.remaining);return true;
            case "retirement-arrival":model.Tick(0);return true;
            case "retirement":model.Tick(state.remaining);return true;
            case "navigation-route":return model.SelectNavigationRoute(0);
            case "career":return model.SelectCareer(0);
            case "roulette":model.SpinTurning();return true;
            case "roulette-result":model.NextTurning();return true;
            case "growth":return model.Grow(0);
            case "review":return model.CompleteReview();
            default:return false;
        }
    }

    void PrepareEndingPreview(int playerCount,bool lanGuest=false,bool showHistory=false){
        string[] previewNames={
            "산들바람을따라걷는하늘빛","푸른도시의기록을쓰는바다","별빛따라새로운길을그린봄","따뜻한마음을나누는초록빛"
        };
        string[] careerIds={"JOB01","JOB08","JOB10","JOB12"};
        string[] expectedEndingIds={"END_JOB01_3","END_JOB08_1","END_JOB10_GENERAL","END_JOB12_3"};
        int[][] finalStats={new[]{20,20,20,20,20},new[]{40,30,10,10,10},new[]{19,25,18,24,14},new[]{11,23,15,25,26}};
        int[] goals={2,0,1,1};
        int[] finishRounds={6,7,6,10};
        for(int i=game.s.players.Count;i<playerCount;i++){
            game.Add(previewNames[i],i,goals[i]);
            game.s.players[i].ready=true;
        }
        StartGame();
        for(int i=0;i<playerCount;i++){
            var p=game.s.players[i];
            var career=game.careers.careers.First(job=>job.id==careerIds[i]);
            p.name=previewNames[i];
            p.careerId=career.id;
            p.route=career.route;
            p.stats=finalStats[i];
            p.goal=goals[i];
            p.goalFinishStats=(int[])p.stats.Clone();
            if(i==0)p.goalFinishStats[2]=12;
            p.position=27+i;
            p.furthestBoardStage=5;
            p.boardComplete=p.personalTurningDone=p.finalReview=true;
            p.review=i%2==0?"사람":"기회";
            p.growthFinishStep=i+1;
            p.growthFinishRound=finishRounds[i];
            p.growthFinishStage=4;
            p.growthFinishReason="인생의 마지막 선택";
            p.history.Clear();
            p.history.Add(new History { card="B01",title="첫 여름방학",choice="새로운 사람을 만나고 도시의 여러 장소를 천천히 돌아봤다",effect="행복 +5" });
            p.history.Add(new History { card="B02",title="나만의 진로를 고르다",choice=career.route });
            p.history.Add(new History { card=career.id,title="첫 직업을 정한 날",choice=career.name });
            if(i==0||i==3){
                p.history.Add(new History { card="J_"+career.id+"_2",title="한 번에 감당하기 어려워진 일",choice="도움을 요청하고 잠시 휴식했다",effect="건강 -7",tags=new[]{"crisis"} });
                p.history.Add(new History { card="J_"+career.id+"_3",title="원래 계획을 손보고 다시 시작하다",choice="함께 일하는 사람들과 속도를 조율하고 작은 목표부터 달성했다",effect="건강 +5 · 행복 +5",tags=new[]{"retry"} });
            }else if(i==1){
                p.history.Add(new History { card="J_"+career.id+"_2",title="도시 밖에서 들어온 사업 제안",choice="팀을 꾸려 새로운 시장에 진출했다",effect="돈 +10",tags=new[]{"expansion"} });
            }else{
                p.history.Add(new History { card="J_"+career.id+"_2",title="실험실 밖에서 만난 질문",choice="처음 세운 연구 계획을 계속 검토했다",effect="지식 +5" });
            }
            p.history.Add(new History { card="C03",title="오랜 친구와의 모임",choice="마지막으로 함께한 모임을 기억하기로 했다",effect="인간관계 +3" });
            p.history.Add(new History {
                card="B12",title="마지막 인생 회고",
                choice=i%2==0?"함께한 사람을 돌아본다":"한 걸음 더 나아가게 해 준 기회를 기억한다",
                cause="대학생활부터 여기까지 이어진 선택과, 선택마다 적어 둔 기억을 천천히 한 장씩 펼쳐 본다."
            });
            p.finalEndingId=game.ResolveCareerEnding(p).id;
            if(p.finalEndingId!=expectedEndingIds[i])
                throw new InvalidOperationException("Unexpected ending preview outcome: "+p.finalEndingId);
        }
        var s=game.s;
        s.phase="ending";
        s.stage=5;
        s.running=false;
        s.turningDone=true;
        endingSelectionInitialized=false;
        showEndingHistory=false;
        historyScroll=Vector2.zero;
        if(lanGuest){
            // Simulate the guest presentation with no socket and no host updates.
            network=client=true;
            me=playerCount-1;
        }else if(showHistory){
            selectedPlayer=playerCount-1;
            endingSelectionInitialized=showEndingHistory=true;
        }
    }

    void PrepareCareerEndingCopyReview(bool showCafe){
        StartGame();
        string[] endingIds={"END_JOB08_2","END_JOB05_2"};
        string[] reviewNames={"혜나","종서"};
        for(int i=0;i<endingIds.Length;i++){
            var player=game.s.players[i];
            var ending=game.AllEndings.First(outcome=>outcome.id==endingIds[i]);
            player.name=reviewNames[i];
            player.careerId=ending.careerId;
            player.route=ending.route;
            player.stats=(int[])ending.fixtureStats.Clone();
            player.goalFinishStats=(int[])player.stats.Clone();
            player.position=LifeGame.Ends[5];
            player.furthestBoardStage=5;
            player.boardComplete=player.finalReview=true;
            player.history.Clear();
            foreach(string cardId in new[]{"B01","J_"+ending.careerId+"_3","J_"+ending.careerId+"_4"}){
                var card=game.content.Get(cardId);
                var choice=card.choices[1];
                player.history.Add(new History{card=cardId,title=card.title,index=1,choice=choice.text,tags=choice.tags});
            }
            player.finalEndingId=game.ResolveCareerEnding(player).id;
            var story=game.DescribeEnding(player,game.GetEnding(player));
            if(player.finalEndingId!=ending.id||story.Evidence!=player.history.Last()||story.Line==ending.description)
                throw new InvalidOperationException("Career ending review did not use the actual career decision: "+ending.id);
        }
        game.s.stage=5;
        game.s.running=false;
        game.s.phase="ending";
        InitializeEndingPresentation(game.s.players.Count);
        SelectEndingPlayer(showCafe?1:0);
    }

    IEnumerator ReviewScreens(){
        string[] allScreens={"01-main","02-lobby","03-board","04-event","05-followup","06-social","07-inventory","08-ending","09-records","10-settings","11-chat","12-four-player-social","13-help","14-player","15-reward","16-result","17-four-ending","18-four-lobby","19-board-full","20-characters-four","21-characters-growth","22-characters-community","23-character-aged","24-characters-reactions","25-conversation-all","26-conversation-chat","27-conversation-reaction","28-conversation-empty","29-conversation-history","30-item-book","31-item-health","32-item-hobby","33-item-social","34-item-money","35-item-discount-ready","36-item-discount-used","37-dice-popup-rolling","38-dice-popup-result","39-negative-warning","40-board-walk","41-career-choice","42-final-growth","43-final-review","44-career-ending","45-turning-wheel","46-negative-bag","47-four-pawn-stack","48-three-ending","49-four-ending-lan-guest","50-four-ending-history","51-four-ending-chat","52-four-ending-general"};
        string[] gameplayScreens={"53-community-vote-chat","54-community-result","55-first-wheel","56-shared-wheel","57-career-callback","58-community-ending","59-docked-goal"};
        string[] journeyScreens={"60-guest-entry","61-first-choice-result","62-first-dice","63-last-tile","64-leave-match","65-deferred-story","66-retirement-at-cap","67-journal-retirement","68-ending-two-host","69-ending-two-guest","70-ending-shared-scene","71-ending-achievement","72-ending-relations","73-board-landing-effect","74-ending-ceremony-winner","75-ending-ceremony-tie","76-turning-reveal","77-growth-milestone","78-festival-roles","79-festival-success","80-retirement-shared","81-festival-ending","82-personal-epilogue","83-quick-dice","84-project-fork","85-opening-memory","86-stretch-ceremony","87-festival-adjustment","88-walk-coordination","89-walk-together","90-finish-waiting","91-story-finished","92-walk-four-local","93-walk-effect-detail","94-second-shared-memory","95-festival-intentions","96-career-at-cap","97-neighbor-gathering"};
        string[] args=Environment.GetCommandLineArgs();
        int gate=Array.IndexOf(args,"-qa-window-ready");
        if(gate>=0){
            if(gate+1>=args.Length){
                Application.Quit(2);
                yield break;
            }
            float deadline=Time.realtimeSinceStartup+25;
            while(!File.Exists(args[gate+1])&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!File.Exists(args[gate+1])){
                Debug.LogError("UI review window was not placed.");
                Application.Quit(3);
                yield break;
            }
        }
        int filter=Array.IndexOf(args,"-qa-ui-only");
        string[] preparationScreens={"98-roll-reserved","99-reserved-countdown","100-festival-planning-journal","101-bag-exchange","102-lan-lobby","103-hobby-health-trade","104-choice-details","105-combined-reward","106-repeat-dice-rolling","107-board-item-event","108-board-item-replacement","109-repeat-dice-motion-late","110-happiness-relationship-choice","111-balanced-five-stat-choice","112-balanced-five-stat-details","113-item-guide","114-ending-ceo-copy","115-ending-cafe-copy"};
        var screens=allScreens.Concat(gameplayScreens).Concat(journeyScreens).Concat(preparationScreens).ToArray();
        if(filter>=0){
            string[] names=filter+1<args.Length?args[filter+1].Split(',').Select(name=>name.Trim()).Where(name=>name.Length>0).ToArray():Array.Empty<string>();
            screens=screens.Where(screen=>names.Any(name=>screen.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
            if(screens.Length==0){
                Debug.LogError("No UI review names matched. Usage: -qa-ui -qa-ui-only ending,43-final-review");
                Application.Quit(2);
                yield break;
            }
        }
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/ui-review"));Directory.CreateDirectory(root);
        foreach(string name in screens){
            CloseMatchOverlay();
            ResetPhysicalDice();
            chatOpen=boardOnly=previewGuestEntry=false;
            endingSelectionInitialized=false;
            growthMilestoneNames="";
            SetupLocal();
            if(gameplayScreens.Contains(name))PrepareGameplayRevisionPreview(name);
            else if(journeyScreens.Contains(name))PrepareJourneyReview(name);
            else if(preparationScreens.Contains(name))PrepareNextRoundReview(name);
            else if(name=="08-ending")PrepareEndingPreview(2);
            else if(name=="48-three-ending")PrepareEndingPreview(3);
            else if(name=="17-four-ending"||name=="49-four-ending-lan-guest"||name=="50-four-ending-history")
                PrepareEndingPreview(4,name=="49-four-ending-lan-guest",name=="50-four-ending-history");
            else if(name=="51-four-ending-chat"||name=="52-four-ending-general"){
                PrepareEndingPreview(4);
                InitializeEndingPresentation(4);
                if(name=="51-four-ending-chat"){
                    chatOpen=true;
                    conversationTab=1;
                    endingChatSpeaker=2;
                    game.RecordConversation("chat",game.s.players[1],"마지막 선택이 서로 달라서 기억에 남네요.");
                }else{
                    SelectEndingPlayer(2);
                    if(!game.s.players[selectedPlayer].finalEndingId.EndsWith("_GENERAL",StringComparison.Ordinal))
                        throw new InvalidOperationException("General ending preview has a different result.");
                }
            }
            else if(name=="01-main")started=false;
            else{
                if(name=="18-four-lobby"||name=="20-characters-four"||name=="22-characters-community"||name=="24-characters-reactions"||name=="47-four-pawn-stack"){game.Add("하늘",2,2);game.Add("나래",3,0);game.s.players[2].ready=true;game.s.players[3].ready=true;}
                if(name=="02-lobby"||name=="18-four-lobby"){
                    notice="";
                    yield return CaptureReviewScreen(root,name);
                    continue;
                }
                StartGame();if(name=="04-event"){game.s.round=1;game.s.phase="choice";game.s.card="B01";}
                if(name=="42-final-growth"||name=="43-final-review"){
                    game.rng=new System.Random(132);
                    AdvancePreviewTo(game,"ending");
                    if(name=="42-final-growth"){
                        game.s.phase="growth";
                        game.s.running=true;
                        game.s.remaining=20;
                        game.Current.stats=new[]{17,20,14,19,18};
                        game.Current.reflectionCount=0;
                        game.Current.finalReview=false;
                    }
                }else if(name.StartsWith("41-")||name.StartsWith("44-")||name.StartsWith("45-")){
                    game.s.stage=2;foreach(var p in game.s.players){p.route="취업";p.careerId=name.StartsWith("41-")?"":"JOB01";}
                    game.s.phase=name.StartsWith("41-")?"career":name.StartsWith("45-")?"roulette":"ending";
                    if(name.StartsWith("44-"))foreach(var p in game.s.players){p.stats=new[]{15,15,20,20,30};p.finalReview=true;p.history.Add(new History{title="동료와 협력",choice="함께 성장",tags=new[]{"relations"}});p.finalEndingId=game.ResolveCareerEnding(p).id;}
                }
                if(name=="40-board-walk"){game.s.stage=2;game.Current.position=9;game.s.phase="roll";game.Roll(2,3);UpdateBoardMovement();}
                if(name=="46-negative-bag"||name=="39-negative-warning"){
                    game.s.stage=1;game.Current.position=5;game.Current.route="취업";
                    game.s.positionPrelude=false;game.s.phase="roll";game.rng=new System.Random(0);game.Roll(3);
                    if(!NegativeEventVisible)throw new InvalidOperationException("The event example did not draw a penalty.");
                    if(name=="46-negative-bag"){game.Next();OpenInventory();negativeBagTab=true;}
                }
                if(name=="05-followup"){game.s.stage=1;game.Current.vacation="근무";game.s.phase="choice";game.s.card="G05";}
                if(name=="06-social"||name=="12-four-player-social"){if(name.StartsWith("12")){game.s.players.Add(new Player{name="하늘",avatar=2,ready=true});game.s.players.Add(new Player{name="나래",avatar=3,ready=true});}game.s.phase="social";game.s.card="C01";game.s.votes=Enumerable.Repeat(-1,game.s.players.Count).ToArray();game.s.remaining=15;}
                if(name=="07-inventory"){game.Current.items=new List<int>{0,4,5};OpenInventory();selectedItem=0;}
                if(name=="09-records"){showRecords=true;ReadRecords();}if(name=="10-settings")settings=true;
                if(name=="11-chat"||name.Contains("conversation-")){
                    chatOpen=true;conversationTab=name.StartsWith("26")?1:name.StartsWith("27")?2:0;chatScroll=Vector2.zero;conversationPinned=false;game.s.stage=2;game.s.phase="choice";game.s.card="B03";game.s.players[0].route=game.s.players[1].route="취업";game.s.players[0].position=14;game.s.players[1].position=15;
                    if(!name.StartsWith("28")){game.RecordConversation("record",game.s.players[1],"적응부터 시작한다  /  건강 +5 · 행복 +5");game.RecordConversation("reaction",game.s.players[0],"축하");game.RecordConversation("chat",game.s.players[1],"첫 업무니까 천천히 해봐! 함께 선택해보자.");game.RecordConversation("record",game.s.players[0],"동아리 활동에 참여  /  건강 -5 · 인간관계 +10");}
                    if(name.StartsWith("29"))for(int i=0;i<35;i++)game.RecordConversation("chat",game.s.players[i%2],"지난 대화 "+i+" · 스크롤을 올려 이전 메시지를 확인합니다.");
                }
                if(name=="13-help")helpOpen=true;if(name=="14-player")inspectedPlayer=0;if(name=="19-board-full")boardOnly=true;
                if(name=="47-four-pawn-stack"){
                    foreach(Player player in game.s.players){player.position=8;player.furthestBoardStage=1;}
                    game.s.stage=1;game.s.positionPrelude=false;game.s.phase="roll";boardOnly=true;
                }
                if(name=="15-reward"){game.Current.items=new List<int>{0,1,4};game.s.phase="reward";game.s.pendingPlayer=game.Current.name;game.pendingItem=2;game.s.remaining=20;}
                if(name=="16-result"){game.Roll(3);game.Choose(game.content.Get(game.s.card).defaultChoice);}
                if(name=="20-characters-four"||name=="24-characters-reactions"){
                    game.s.stage=2;string[] routes={"취업","창업","진학",""};for(int i=0;i<4;i++){game.s.players[i].position=14+i*2;game.s.players[i].route=routes[i];if(name.StartsWith("24")){game.s.players[i].reaction=reactions[i];game.s.players[i].reactionUntil=3;}}
                }
                if(name=="21-characters-growth"){
                    UpdateCharacterPresentation();game.s.stage=1;foreach(var p in game.s.players)p.position=7;UpdateCharacterPresentation();float first=growthStarted;UpdateCharacterPresentation();if(growthStarted!=first)throw new Exception("Repeated stage snapshot restarted growth");
                }
                if(name=="22-characters-community"){game.s.stage=2;game.s.phase="social";game.s.card="C02";game.s.votes=new[]{0,1,0,1};}
                if(name.StartsWith("37-")||name.StartsWith("38-")){
                    ResetPhysicalDice();
                    reduceMotion=false;
                    game.s.positionPrelude=false;
                    game.s.phase="roll";
                    BeginPhysicalRoll();
                    if(name.StartsWith("38-")){
                        while(game.s.phase=="rolling")yield return null;
                        Debug.Log("DICE LIVE RESULT: "+game.s.dice);
                    }
                }
                if(name.Contains("-item-")){int item=name.StartsWith("36")?5:int.Parse(name.Substring(0,2))-30;game.Current.items.Clear();game.Current.items.Add(item);if(item==5){game.s.phase="choice";game.s.card="B04";}game.UseItem(0);if(name.StartsWith("36")){game.DismissItemCard();game.Choose(0);}}
                if(name=="23-character-aged"){var p=game.s.players[1];p.position=31;p.furthestBoardStage=5;p.avatar=3;p.route="진학";inspectedPlayer=1;}

            }
            if(name=="83-quick-dice"){
                while(game.s.phase=="rolling")yield return null;
                if(!diceResultPoseReady||game.s.diceA<=0)
                    throw new InvalidOperationException("The compact roll did not settle on a visible die face.");
                diceResultUntil=Time.unscaledTime+1.25f;
            }
            notice="";
            yield return CaptureReviewScreen(root,name);
            if(name=="25-conversation-all"&&args.Contains("-qa-conversation-input"))yield return new WaitForSecondsRealtime(120);
        }
        previewGuestEntry=false;
        if(filter>=0){Application.Quit(0);yield break;}
        SetupLocal();StartGame();qaMode=false;notice="새로운 디자인으로 IF LIFE를 시작합니다.";
    }

    void PrepareNextRoundReview(string screen){
        if(screen=="114-ending-ceo-copy"||screen=="115-ending-cafe-copy"){
            PrepareCareerEndingCopyReview(screen=="115-ending-cafe-copy");
            return;
        }
        if(screen=="113-item-guide"){
            StartGame();
            OpenInventory(guide:true);
            return;
        }
        if(screen=="110-happiness-relationship-choice"||screen=="111-balanced-five-stat-choice"||screen=="112-balanced-five-stat-details"){
            StartGame();
            var choiceState=game.s;
            var player=game.Current;
            bool balanced=screen!="110-happiness-relationship-choice";
            choiceState.phase="choice";
            choiceState.positionPrelude=false;
            choiceState.stage=3;
            choiceState.card="J_JOB06_3";
            player.position=17;
            player.positionRolls=6;
            player.furthestBoardStage=3;
            player.careerId="JOB06";
            player.goal=balanced?2:1;
            player.stats=balanced?new[]{8,9,6,7,8}:new[]{21,19,16,16,16};
            if(screen=="112-balanced-five-stat-details")SetChoiceDetails(true);
            return;
        }
        if(screen=="107-board-item-event"||screen=="108-board-item-replacement"){
            StartGame();
            var eventState=game.s;
            var player=game.Current;
            bool bagFull=screen=="108-board-item-replacement";
            eventState.phase="roll";
            eventState.positionPrelude=false;
            player.position=7;
            player.items=bagFull?new List<int>{0,1,4}:new List<int>{0};
            game.rng=new System.Random(14);
            game.Roll(1);
            eventState.boardMoveSerial=0;
            bool itemReceived=bagFull?game.ShowsChoiceAndRewardTogether&&game.pendingItem==5:player.items.Contains(5);
            if(eventState.card!=LifeGame.BoardItemEventCard||!itemReceived)
                throw new InvalidOperationException("The item event example did not open with the correct bag state.");
            return;
        }
        if(screen=="106-repeat-dice-rolling"||screen=="109-repeat-dice-motion-late"){
            StartGame();
            reduceMotion=false;
            game.s.positionPrelude=false;
            game.s.phase="rolling";
            game.s.diceSeed=32701;
            game.Current.position=14;
            game.Current.positionRolls=3;
            StartDicePresentation();
            return;
        }
        if(screen=="104-choice-details"){
            PrepareJourneyReview("96-career-at-cap");
            SetChoiceDetails(true);
            return;
        }
        if(screen=="102-lan-lobby"){
            network=client=true;
            address="127.0.0.1";
            me=1;
            return;
        }
        if(screen=="101-bag-exchange"){
            StartGame();
            var player=game.Current;
            player.goal=2;
            player.stats=new[]{20,18,7,25,30};
            player.items=new List<int>{1};
            game.s.phase="roll";
            game.s.positionPrelude=false;
            OpenInventory();
            selectedItem=1;
            OpenItemExchange(0,1);
            itemExchangeDonor=1;
            return;
        }
        if(screen=="103-hobby-health-trade"){
            StartGame();
            var player=game.Current;
            player.goal=2;
            player.position=28;
            player.furthestBoardStage=5;
            player.positionRolls=9;
            player.stats=new[]{20,18,7,25,30};
            game.s.stage=5;
            game.s.phase="choice";
            game.s.card="G128";
            game.s.positionPrelude=false;
            return;
        }

        game.Add("하늘",2,2);
        game.Add("나래",3,0);
        game.s.players[2].ready=game.s.players[3].ready=true;
        network=client=true;
        me=0;
        StartGame();
        var state=game.s;
        if(screen=="105-combined-reward"){
            state.sequentialFinale=false;
            state.phase="choice";
            state.positionPrelude=false;
            state.card="J_JOB01_3";
            state.stage=3;
            state.positionChoices=1;
            var player=game.Current;
            player.position=19;
            player.positionRolls=3;
            player.route="취업";
            player.careerId="JOB01";
            player.stats=new[]{20,22,11,19,22};
            player.items=new List<int>{0,1,4};
            if(!game.Choose(0)||!game.ShowsChoiceAndRewardTogether)
                throw new InvalidOperationException("The 4-player career result did not show the full bag replacement.");
            return;
        }
        if(screen=="100-festival-planning-journal"){
            for(int step=0;step<600&&!state.players.Any(player=>player.boardComplete);step++)
                if(!AdvancePreviewStep(game,shareWalk:true))break;
            me=state.players.FindIndex(player=>player.boardComplete);
            if(me<0||!game.ShareFestivalIntent(me,LifeGame.FestivalMarket)||game.SharedEndingMemories(state.players[me]).Length==0)
                throw new InvalidOperationException("The board finish did not expose festival planning and a shared memory.");
            finishJournalSeat=me;
            state.boardMoveSerial=0;
            return;
        }

        state.turn=1;
        state.stage=2;
        state.positionRound=4;
        state.phase="roll";
        state.card="";
        state.positionPrelude=false;
        state.remaining=LifeGame.RollDecisionSeconds;
        for(int seat=0;seat<state.players.Count;seat++){
            state.players[seat].position=10+seat;
            state.players[seat].positionRolls=3;
            state.players[seat].furthestBoardStage=2;
        }
        if(!game.SetRollReservation(me,true))throw new InvalidOperationException("The waiting player could not reserve a roll.");
        if(screen=="99-reserved-countdown"){
            state.turn=me;
            state.remaining=LifeGame.RollDecisionSeconds-1;
        }
    }

    void PrepareJourneyReview(string screen){
        if(screen=="88-walk-coordination"||screen=="89-walk-together"||screen=="90-finish-waiting"||
           screen=="92-walk-four-local"||screen=="93-walk-effect-detail"){
            PrepareWalkAndWaitingReview(screen);
            return;
        }
        if(screen.StartsWith("78-")||screen.StartsWith("79-")||screen.StartsWith("80-")||
           screen.StartsWith("81-")||screen.StartsWith("82-")||screen.StartsWith("85-")||screen.StartsWith("87-")||
           screen=="91-story-finished"||screen=="94-second-shared-memory"||screen=="95-festival-intentions"||screen=="97-neighbor-gathering"){
            PrepareCoordinatedSettlement(screen);
            return;
        }
        if(screen=="96-career-at-cap"){
            StartGame();
            var state=game.s;
            var player=game.Current;
            state.phase="choice";
            state.stage=4;
            state.card="J_JOB01_4";
            state.positionPrelude=false;
            player.careerId="JOB01";
            player.route="취업";
            player.goal=2;
            player.position=25;
            player.furthestBoardStage=4;
            player.positionRolls=8;
            player.stats=new[]{54,16,7,11,12};
            return;
        }
        if(screen=="83-quick-dice"){
            StartGame();
            reduceMotion=false;
            game.s.phase="rolling";
            game.s.positionPrelude=false;
            game.s.diceSeed=32701;
            game.Current.position=6;
            game.Current.positionRolls=1;
            StartDicePresentation();
            return;
        }
        if(screen=="84-project-fork"){
            StartGame();
            for(int steps=0;game.s.card!="PX01"&&steps<300;steps++)
                if(!AdvancePreviewStep(game))break;
            if(game.s.card!="PX01")throw new InvalidOperationException("The middle route choice did not open.");
            game.s.boardMoveSerial=0;
            return;
        }
        if(screen=="73-board-landing-effect"){
            reduceMotion=false;
            StartGame();
            game.s.positionPrelude=false;
            game.s.phase="roll";
            game.Roll(3);
            UpdateBoardMovement();
            boardWalkStarted=Time.unscaledTime-(VisibleMoveDestination-game.s.boardMoveFrom)*BoardStepSeconds+.28f;
            return;
        }
        if(screen=="74-ending-ceremony-winner"||screen=="75-ending-ceremony-tie"||screen=="86-stretch-ceremony"){
            reduceMotion=false;
            if(screen=="74-ending-ceremony-winner"){
                PrepareEndingPreview(2);
                game.s.players[0].goalFinishStats=new[]{12,16,4,14,8};
                game.s.players[1].goalFinishStats=new[]{50,20,10,10,10};
            }
            else if(screen=="86-stretch-ceremony"){
                PrepareEndingPreview(2);
                game.s.players[0].goal=game.s.players[1].goal=0;
                game.s.players[0].goalFinishStats=new[]{41,16,16,14,13};
                game.s.players[1].goalFinishStats=new[]{56,13,11,11,9};
                if(!game.RaceWinner(game.s.players[1])||!game.StretchGoalBreaksTie(game.s.players[1]))
                    throw new InvalidOperationException("A winner was not decided by the stretch goal.");
            }
            else{
                PrepareJourneyReview("68-ending-two-host");
                game.s.players[0].goal=0;
                game.s.players[1].goal=1;
                game.s.players[0].goalFinishStats=new[]{41,10,10,10,10};
                game.s.players[1].goalFinishStats=new[]{10,10,10,28,28};
            }
            InitializeEndingPresentation(game.s.players.Count);
            endingCeremonyStarted=Time.unscaledTime-.23f;
            endingStoryStarted=endingCeremonyStarted+EndingCeremonyDuration;
            return;
        }
        if(screen=="76-turning-reveal"){
            reduceMotion=false;
            PrepareGameplayRevisionPreview("55-first-wheel");
            game.rng=new System.Random(132);
            game.SpinTurning();
            game.s.remaining=LifeGame.TurningReadSeconds-.18f;
            return;
        }
        if(screen=="77-growth-milestone"){
            PrepareJourneyReview("67-journal-retirement");
            if(game.Current.growthFinishStep<=0||game.RaceWinner(game.Current))
                throw new InvalidOperationException("Growth 100 must be a milestone before the final ranks.");
            growthMilestoneNames=game.Current.name;
            growthMilestoneDetected=Time.unscaledTime;
            growthMilestoneStarted=-1;
            return;
        }
        if(screen=="60-guest-entry"){
            previewGuestEntry=true;
            authUsername=authPassword="";
            return;
        }
        if(screen.StartsWith("68-")||screen.StartsWith("69-")||screen.StartsWith("70-")){
            StartGame();
            game.rng=new System.Random(132);
            AdvancePreviewTo(game,"ending",shareWalk:true);
            if(game.s.players.Any(p=>LifeGame.SharedEndingMemory(p)==null))
                throw new InvalidOperationException("Both players must have a real shared activity in the ending.");
            network=true;
            client=screen.StartsWith("69-");
            me=client?1:0;
            InitializeEndingPresentation(game.s.players.Count);
            if(selectedPlayer!=me)throw new InvalidOperationException("The ending did not open on this seat's player.");
            showSharedEndingScene=screen.StartsWith("70-");
            return;
        }
        if(screen.StartsWith("71-")||screen.StartsWith("72-")){
            PrepareEndingPreview(2);
            var person=game.s.players[0];
            person.finalEndingId=screen.StartsWith("71-")?"END_JOB01_1":"END_JOB01_2";
            return;
        }
        StartGame();
        if(screen=="64-leave-match"){
            RequestReturnHome();
            return;
        }
        if(screen=="63-last-tile"||screen=="66-retirement-at-cap"||screen=="67-journal-retirement"){
            game.s.coordinatedFinale=false;
            var p=game.Current;
            p.position=30;
            p.furthestBoardStage=5;
            p.route="취업";
            p.careerId="JOB04";
            p.personalTurningDone=true;
            for(int stage=2;stage<=4;stage++)p.history.Add(new History{card="J_"+p.careerId+"_"+stage});
            game.s.phase="roll";
            game.s.stage=5;
            game.s.positionPrelude=false;
            game.s.positionChoices=0;
            if(screen!="63-last-tile")p.stats=new[]{27,19,19,17,18};
            game.Roll(6);
            if(p.position!=31||game.s.card!="G131")throw new InvalidOperationException("The final board tile did not open its story.");
            game.s.boardMoveSerial=0;
            if(screen=="67-journal-retirement"){
                if(!game.Choose(2))throw new InvalidOperationException("Could not show the retirement choice result.");
            }
            return;
        }
        var opening=game.content.Get(game.s.card);
        if(!game.Choose(game.DefaultChoiceIndex(opening)))throw new InvalidOperationException("The first choice did not open its result.");
        if(screen=="61-first-choice-result")return;
        if(!game.ConfirmChoiceResult()||game.s.phase!="roll")throw new InvalidOperationException("The first choice did not lead to a roll.");
        if(screen=="62-first-dice")return;
        game.Roll(6);
        if(game.s.card!="B02"||!game.Choose(0))throw new InvalidOperationException("The route choice was missing.");
        game.s.boardMoveSerial=0;
    }

    void PrepareWalkAndWaitingReview(string screen){
        game.Add("하늘",2,2);
        game.Add("나래",3,0);
        game.s.players[2].ready=game.s.players[3].ready=true;
        StartGame();
        var state=game.s;
        bool local=screen=="92-walk-four-local";
        state.sequentialFinale=local;
        network=client=!local;
        state.stage=3;
        state.positionRound=8;
        state.positionPrelude=false;
        state.boardMoveSerial=0;
        for(int i=0;i<state.players.Count;i++){
            var player=state.players[i];
            player.position=17+i;
            player.furthestBoardStage=3;
            player.positionRolls=7+i;
            player.stats=new[]{20+i,15,17,20,18+i};
        }
        if(screen=="90-finish-waiting"){
            state.phase="roll";
            state.turn=1;
            state.players[0].position=31;
            state.players[0].furthestBoardStage=5;
            state.players[0].boardComplete=true;
            state.players[1].position=28;
            state.players[2].position=31;
            state.players[2].pendingPositionStories.Add("PX03");
            state.players[3].position=24;
            if(!game.ShareFestivalIntent(0,LifeGame.FestivalMarket)||!game.ShareFestivalIntent(1,LifeGame.FestivalStage))
                throw new InvalidOperationException("The festival preparation choices were unavailable.");
            return;
        }
        me=1;
        state.phase="social";
        state.card="C02";
        state.remaining=game.FinaleInputWindow(LifeGame.WalkChoiceSeconds);
        state.votes=new[]{LifeGame.WalkGuide,-1,LifeGame.WalkGuide,LifeGame.WalkRest};
        if(local)state.players[1].name="푸른도시의기록을쓰는바다";
        observedWalkSerial=state.serial;
        localWalkSeat=1;
        showWalkEffects=screen=="93-walk-effect-detail";
        if(screen=="89-walk-together"){
            if(!game.Vote(1,LifeGame.WalkPhoto))throw new InvalidOperationException("The photo role was unavailable.");
            game.ResolveSocial(showResult:true);
        }
    }

    void PrepareCoordinatedSettlement(string screen){
        if(screen=="78-festival-roles"){
            game.Add("하늘",2,2);game.Add("나래",3,0);
            game.s.players[2].ready=game.s.players[3].ready=true;
        }
        StartGame();
        if(screen=="78-festival-roles"||screen=="80-retirement-shared"||screen=="82-personal-epilogue"||screen=="87-festival-adjustment")
            game.s.sequentialFinale=false;
        game.rng=new System.Random(132);
        for(int steps=0;!game.FestivalActive&&steps<400;steps++)
            if(!AdvancePreviewStep(game,shareWalk:true))break;
        if(!game.FestivalActive||game.s.phase!="social")throw new InvalidOperationException("The culture festival did not open.");
        if(screen=="95-festival-intentions"){
            game.s.festivalIntents=new[]{LifeGame.FestivalMarket,LifeGame.FestivalStage};
            network=client=true;me=1;
            return;
        }
        game.s.players[0].stats=new[]{29,14,12,18,15};
        game.s.players[1].stats=new[]{18,17,13,19,20};
        if(!game.Vote(0,LifeGame.FestivalMarket))throw new InvalidOperationException("The festival market role was unavailable.");
        if(screen=="78-festival-roles"){
            game.Vote(2,LifeGame.FestivalRest);
            network=client=true;me=1;
            return;
        }
        if(screen=="87-festival-adjustment"){
            if(!game.Vote(1,LifeGame.FestivalMarket))throw new InvalidOperationException("The second market role was unavailable.");
            game.Tick(0);
            if(!game.s.festivalRevising)throw new InvalidOperationException("A festival role collision did not open revision.");
            network=client=true;me=1;
            return;
        }
        if(!game.Vote(1,LifeGame.FestivalStage))throw new InvalidOperationException("The festival stage role was unavailable.");
        game.ResolveSocial(showResult:true);
        if(!game.s.festivalSucceeded)throw new InvalidOperationException("Complementary roles did not complete the festival.");
        if(screen=="79-festival-success"){
            reduceMotion=false;
            game.s.remaining=LifeGame.SocialResultDuration-.42f;
            return;
        }
        game.Tick(game.s.remaining);
        if(!game.SubmitRetirement(0,0))throw new InvalidOperationException("The first player could not submit retirement.");
        if(screen=="80-retirement-shared"){
            network=client=true;me=1;
            return;
        }
        if(!game.SubmitRetirement(1,2)||game.s.phase!="ending")
            throw new InvalidOperationException("The joint retirement did not reveal the ending.");
        InitializeEndingPresentation(game.s.players.Count);
        if(screen=="82-personal-epilogue"&&game.CanChooseEpilogue(selectedPlayer))
            ShowPersonalEpilogue(game.s.players[selectedPlayer]);
        if(screen=="91-story-finished"){
            if(!game.SubmitEpilogue(0,0)||!game.SubmitEpilogue(1,-1))
                throw new InvalidOperationException("The personal stories could not be settled.");
        }
        if(screen=="94-second-shared-memory"){
            if(game.SharedEndingMemories(game.s.players[selectedPlayer]).Length!=2)
                throw new InvalidOperationException("Two shared memories were not created.");
            sharedEndingMemoryIndex=1;
            showSharedEndingScene=true;
        }
        if(screen=="97-neighbor-gathering"){
            if(!game.SubmitEpilogue(0,-1)||!game.SubmitEpilogue(1,2)||
               game.ChosenPersonalEndingScene(game.s.players[1]).Theme!="neighbors")
                throw new InvalidOperationException("The funded neighborhood gathering did not carry into the ending.");
            SelectEndingPlayer(1);
        }
        if(screen=="85-opening-memory")endingDecision=OpeningDecision(game.s.players[selectedPlayer]);
    }

    void PrepareGameplayRevisionPreview(string screen){
        if(screen=="58-community-ending"){
            PrepareEndingPreview(4);
            PrepareCommunityPreview();
            game.s.players[0].stats[0]-=2;
            game.Vote(1,0);
            game.Vote(2,1);
            game.Vote(3,1);
            game.ResolveSocial(showResult:true);
            game.s.phase="ending";
            SelectEndingPlayer(0);
            return;
        }
        if(screen=="53-community-vote-chat"||screen=="54-community-result"){
            game.Add("하늘",2,2);
            game.Add("나래",3,0);
            foreach(var player in game.s.players)player.ready=true;
            StartGame();
            game.s.players[0].stats=new[]{30,18,16,16,17};
            game.s.players[1].stats=new[]{22,21,19,19,19};
            game.s.players[2].stats=new[]{4,11,12,10,15};
            PrepareCommunityPreview();
            if(screen=="54-community-result"){
                game.Vote(1,0);
                game.Vote(2,1);
                game.Vote(3,1);
                game.ResolveSocial(showResult:true);
            }else{
                chatOpen=true;
                conversationTab=1;
                game.RecordConversation("chat",game.s.players[1],"이번에는 같이 갈까요?");
                game.RecordConversation("chat",game.s.players[0],"저는 참여할게요!");
            }
            return;
        }
        StartGame();
        var current=game.Current;
        if(screen=="55-first-wheel"||screen=="56-shared-wheel"){
            current.careerId="JOB04";
            current.route="취업";
            game.s.stage=3;
            game.s.phase="roulette";
            if(screen=="56-shared-wheel"){game.s.sharedTurningIndex=0;game.SpinTurning();}
            return;
        }
        if(screen=="57-career-callback"){
            current.careerId="JOB05";
            current.route="창업";
            game.s.stage=3;
            game.s.phase="choice";
            game.s.card="J_JOB05_2";
            if(!game.Choose(1))throw new InvalidOperationException("Could not prepare job story history.");
            game.s.phase="choice";
            game.s.card="J_JOB05_3";
            game.s.remaining=17;
            return;
        }
        current.position=25;
        current.furthestBoardStage=4;
        current.careerId="JOB04";
        current.route="취업";
        current.stats[0]=29;
        current.goal=0;
        game.s.stage=4;
        game.s.phase="choice";
        game.s.positionPrelude=false;
        game.s.positionLanding=true;
        game.s.card="G125";
        game.s.remaining=19;
        chatOpen=true;
        conversationTab=1;
        game.RecordConversation("chat",game.s.players[1],"경제적 안정 목표는 "+LifeGame.GoalCriteria(0)+"이에요.");
    }

    void PrepareCommunityPreview(){
        game.s.phase="social";
        game.s.card="C01";
        game.s.remaining=15;
        game.s.votes=Enumerable.Repeat(-1,game.s.players.Count).ToArray();
        game.Vote(0,0);
    }

    IEnumerator CaptureReviewScreen(string root,string name){
        bool earlyRoll=name=="106-repeat-dice-rolling",laterRoll=name=="109-repeat-dice-motion-late";
        yield return new WaitForSecondsRealtime(earlyRoll ? .15f : laterRoll ? .33f : .6f);
        yield return new WaitForEndOfFrame();
        if(earlyRoll||laterRoll){
            if(!quickDicePresentation||game.s.phase!="rolling"||diceTable?.Texture==null)
                throw new InvalidOperationException("The gameplay capture missed the repeat roll animation.");
            Debug.Log("DICE MOTION FRAME "+name+" · "+diceTable.Elapsed.ToString("F2")+" · "+diceTable.Rotation(0).eulerAngles);
        }
        var screenshot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        screenshot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        screenshot.Apply();
        File.WriteAllBytes(Path.Combine(root,name+".png"),screenshot.EncodeToPNG());
        Destroy(screenshot);
        Debug.Log("UI REVIEW SAVED: "+name);
    }
}
}
