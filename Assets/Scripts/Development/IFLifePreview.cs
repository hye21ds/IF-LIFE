using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 개발용 화면 검수와 캡처
public partial class IFLifeApp {
    System.Collections.IEnumerator SavePreview(){yield return new WaitForSecondsRealtime(2);yield return new WaitForEndOfFrame();var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);t.Apply();string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/runtime-preview.png"));File.WriteAllBytes(path,t.EncodeToPNG());Destroy(t);Debug.Log("IF LIFE preview saved: "+path);}

    public static void CompletePreviewMatch(LifeGame model){
        int remainingSteps=1000;
        while(model.s.phase!="ending"&&remainingSteps-->0){
            switch(model.s.phase){
                case "roll":model.Roll(3,4);break;
                case "choice":model.Choose(model.content.Get(model.s.card).defaultChoice);break;
                case "result":
                    model.DismissItemCard();
                    if(model.pendingItem>=0)model.ResolveReward(-1);
                    model.Next();
                    break;
                case "reward":model.ResolveReward(-1);break;
                case "social":
                    for(int i=0;i<model.s.players.Count;i++)model.Vote(i,1);
                    model.ResolveSocial();
                    break;
                case "navigation-route":model.SelectNavigationRoute(0);break;
                case "career":model.SelectCareer(0);break;
                case "roulette":model.SpinTurning();break;
                case "roulette-result":model.NextTurning();break;
                case "growth":model.Grow(0);break;
                case "review":model.CompleteReview();break;
                default:throw new InvalidOperationException("Unsupported preview phase: "+model.s.phase);
            }
        }
        if(model.s.phase!="ending")throw new InvalidOperationException("Ending preview did not finish: "+model.s.phase);
    }

    IEnumerator ReviewScreens(){
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/ui-review"));Directory.CreateDirectory(root);
        foreach(string name in new[]{"01-main","02-lobby","03-board","04-event","05-followup","06-social","07-inventory","08-ending","09-records","10-settings","11-chat","12-four-player-social","13-help","14-player","15-reward","16-result","17-four-ending","18-four-lobby","19-board-full","20-characters-four","21-characters-growth","22-characters-community","23-character-aged","24-characters-reactions","25-conversation-all","26-conversation-chat","27-conversation-reaction","28-conversation-empty","29-conversation-history","30-item-book","31-item-health","32-item-hobby","33-item-social","34-item-money","35-item-discount-ready","36-item-discount-used","37-dice-popup-rolling","38-dice-popup-result","39-negative-warning","40-board-walk","41-career-choice","42-final-growth","43-final-review","44-career-ending","45-turning-wheel","46-negative-bag","47-four-pawn-stack"}){
            settings=false;showRecords=false;chatOpen=false;inventoryOpen=false;helpOpen=false;inspectedPlayer=-1;boardOnly=false;
            SetupLocal();if(name=="17-four-ending"||name=="18-four-lobby"||name=="20-characters-four"||name=="22-characters-community"||name=="24-characters-reactions"||name=="47-four-pawn-stack"){game.Add("하늘",2,2);game.Add("나래",3,0);game.s.players[2].ready=true;game.s.players[3].ready=true;}if(name=="01-main")started=false;else if(name=="02-lobby"||name=="18-four-lobby"){}else{
                StartGame();if(name=="04-event"){game.s.round=1;game.s.phase="choice";game.s.card="B01";}
                if(name.StartsWith("41-")||name.StartsWith("42-")||name.StartsWith("43-")||name.StartsWith("44-")||name.StartsWith("45-")){
                    game.s.stage=2;foreach(var p in game.s.players){p.route="취업";p.careerId=name.StartsWith("41-")?"":"JOB01";}
                    game.s.phase=name.StartsWith("41-")?"career":name.StartsWith("42-")?"growth":name.StartsWith("43-")?"review":name.StartsWith("45-")?"roulette":"ending";
                    if(name.StartsWith("42-")||name.StartsWith("43-")){game.s.stage=5;if(name.StartsWith("43-"))game.Current.stats=new[]{20,20,20,20,20};}
                    if(name.StartsWith("44-"))foreach(var p in game.s.players){p.stats=new[]{15,15,20,20,30};p.finalReview=true;p.history.Add(new History{title="동료와 협력",choice="함께 성장",tags=new[]{"relations"}});p.finalEndingId=game.ResolveCareerEnding(p).id;}
                }
                if(name=="40-board-walk"){game.s.stage=2;game.Current.position=9;game.s.phase="roll";game.Roll(2,3);UpdateBoardMovement();}
                if(name=="46-negative-bag"||name=="39-negative-warning"){
                    game.s.stage=1;game.Current.position=5;game.Current.route="취업";
                    game.s.positionPrelude=false;game.s.phase="roll";game.Roll(1,2);
                    if(name=="46-negative-bag"){game.Next();inventoryOpen=true;negativeBagTab=true;}
                }
                if(name=="05-followup"){game.s.stage=1;game.Current.vacation="근무";game.s.phase="choice";game.s.card="G05";}
                if(name=="06-social"||name=="12-four-player-social"){if(name.StartsWith("12")){game.s.players.Add(new Player{name="하늘",avatar=2,ready=true});game.s.players.Add(new Player{name="나래",avatar=3,ready=true});}game.s.phase="social";game.s.card="C01";game.s.votes=Enumerable.Repeat(-1,game.s.players.Count).ToArray();game.s.remaining=15;}
                if(name=="07-inventory"){inventoryOpen=true;game.Current.items=new List<int>{0,4,5};selectedItem=0;}
                if(name=="08-ending"||name=="17-four-ending")CompletePreviewMatch(game);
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
                if(name.StartsWith("37-")||name.StartsWith("38-")){ResetPhysicalDice();game.s.positionPrelude=false;game.s.phase="roll";BeginPhysicalRoll();if(name.StartsWith("38-")){while(game.s.phase=="rolling")yield return null;Debug.Log("DICE POPUP LIVE RESULT: "+game.s.diceA+" + "+game.s.diceB+" = "+game.s.dice);}}
                if(name.Contains("-item-")){int item=name.StartsWith("36")?5:int.Parse(name.Substring(0,2))-30;game.Current.items.Clear();game.Current.items.Add(item);if(item==5){game.s.phase="choice";game.s.card="B04";}game.UseItem(0);if(name.StartsWith("36")){game.DismissItemCard();game.Choose(0);}}
                if(name=="23-character-aged"){var p=game.s.players[1];p.position=31;p.furthestBoardStage=5;p.avatar=3;p.route="진학";inspectedPlayer=1;}

            }
            notice="";yield return new WaitForSecondsRealtime(.6f);yield return new WaitForEndOfFrame();var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);t.Apply();File.WriteAllBytes(Path.Combine(root,name+".png"),t.EncodeToPNG());Destroy(t);Debug.Log("UI REVIEW SAVED: "+name);if(name=="25-conversation-all"&&System.Environment.GetCommandLineArgs().Contains("-qa-conversation-input"))yield return new WaitForSecondsRealtime(120);
        }
        SetupLocal();StartGame();qaMode=false;notice="새로운 디자인으로 IF LIFE를 시작합니다.";
    }
}
}
