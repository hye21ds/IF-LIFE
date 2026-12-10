using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class PositionProgressSetup {
 static void Check(bool value,string message){if(!value)throw new Exception("POSITION PROGRESS: "+message);}
 static LifeGame New(int count=2){var g=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));for(int i=0;i<count;i++)g.Add("P"+i,i,0);foreach(var p in g.s.players)p.ready=true;Check(g.StartPositionGame(),"start");return g;}
 static void Step(LifeGame g,int job,int a,int b){
  string phase=g.s.phase;
  int mover=phase=="roll"?g.s.turn:-1;
  var positions=g.s.players.Select(p=>p.position).ToArray();
  switch(phase){
   case "roll":int from=g.Current.position;g.Roll(a,b);Check(g.s.stage==(from+a>=32?5:BoardLayout.StageAt(g.Current.position)),"actual stage immediately matches destination");Check(g.s.boardMoveFrom==from&&g.s.boardMoveTo==from+a&&g.s.players[mover].position==BoardLayout.Wrap(from+a),"full dice distance from previous position");break;
   case "choice":var c=g.content.Get(g.s.card);int choice=c.id=="B02"?job/4:c.defaultChoice;Check(g.Choose(choice),"choice "+c.id);break;
   case "career":Check(g.SelectCareer(job%4),"career choice");Check(g.s.phase!="roll","career resumes the pending landing without another roll");break;
   case "navigation-route":g.SelectNavigationRoute(job/4);break;
   case "result":g.DismissItemCard();if(g.pendingItem>=0)g.ResolveReward(-1);g.Next();break;
   case "social":for(int i=0;i<g.s.players.Count;i++)g.Vote(i,1);g.ResolveSocial();break;
   case "roulette":g.SpinTurning();break;
   case "roulette-result":int current=g.s.turn;g.NextTurning();Check(g.s.turn==current,"roulette resumes same pawn's landing");break;
   case "growth":g.Grow(1);break;
   case "review":Check(g.CompleteReview(),"review");break;
   default:throw new Exception("Unknown position phase "+g.s.phase);
  }
  for(int i=0;i<positions.Length;i++)
   if(i!=mover)Check(g.s.players[i].position==positions[i],"pawn "+i+" moved during "+phase+" rather than rolling");
 }
 static void UnevenTurns(int count){
  var g=New(count);
  var fastStarts=new[]{0,6,12,18,24};
  int fastRolls=0,guard=0;
  bool waitedForOthers=false;
  while(g.s.phase!="ending"&&guard++<1000){
   int player=g.s.turn;
   bool fast=player==0;
   if(fast&&g.s.phase=="roll"){
    Check(fastRolls<fastStarts.Length&&g.Current.position==fastStarts[fastRolls],
      "next 6 starts at the previous landing across route, job, rewards and other player's turns");
    fastRolls++;
   }
   if(!fast&&g.s.players[0].boardComplete&&!g.Current.boardComplete){
    waitedForOthers=true;
    Check(g.s.players[0].position==30&&g.StageOf(g.s.players[0])==5,
      "retired pawn stays at tile 30 in stage 6");
   }
   int die=fast?6:player==count-1?1:2;
   Step(g,player*3,die,die);
  }
  Check(g.s.phase=="ending"&&waitedForOthers&&fastRolls==5&&g.s.positionSocialMask==7,
    "uneven dice remove the retired player from turn rotation and all players still complete");
  Check(g.s.players.All(p=>p.boardComplete&&p.finalReview),"all players finish after uneven board progress");
 }
 public static void Tests(){
  for(int from=0;from<32;from++)for(int a=1;a<=6;a++)for(int b=1;b<=6;b++){
   var g=New();g.Current.position=from;g.Current.route="취업";g.Current.careerId="JOB01";g.s.phase="roll";g.s.positionPrelude=false;g.Roll(a,b);
   Check(g.s.stage==(from+a>=32?5:BoardLayout.StageAt((from+a)%32)),"all 1152 landing stages");Check(g.StageOf(g.Current)==g.s.stage,"pawn appearance stage agrees, including wrap retirement");
   var copy=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));Check(copy.singleDie&&copy.diceB==0&&copy.positionProgress&&copy.positionLanding&&copy.stage==g.s.stage&&copy.positionLandingCard==g.s.positionLandingCard,"arrival/gates snapshot");
  }
  for(int players=2;players<=4;players+=2)for(int job=0;job<12;job++)foreach(int sum in new[]{2,5,12}){
   var g=New(players);int guard=0;while(g.s.phase!="ending"&&guard++<2000){Step(g,job,sum==2?1:sum==5?2:6,sum==2?1:sum==5?3:6);Check(g.s.players.All(p=>p.stats.All(v=>v>=0)&&LifeGame.Growth(p)<=100),"stat bounds");}
   Check(g.s.phase=="ending"&&g.s.positionSocialMask==7,"completion and all three shared activities");
   foreach(var p in g.s.players){Check(p.boardComplete&&p.personalTurningDone&&p.finalReview&&LifeGame.Growth(p)==100,"retirement, roulette, review");Check(p.careerId=="JOB"+(job+1).ToString("00")&&g.GetEnding(p).careerId==p.careerId,"career saved");Check(p.history.Count(h=>h.card=="B01")==1&&p.history.Count(h=>h.card=="B02")==1&&p.history.Count(h=>h.card=="B12")==1,"required branching once");Check(p.history.Count(h=>h.card=="G04"||h.card=="G05"||h.card=="G06")==1,"vacation consequence survives skipped regions");for(int stage=2;stage<=4;stage++)Check(p.history.Count(h=>h.card=="J_"+p.careerId+"_"+stage)==1,"career checkpoint once, even if crossed");}
   var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));Check(snapshot.players.All(p=>p.boardComplete&&p.personalTurningDone),"personal progress synchronized");
  }
  for(int count=2;count<=4;count++)UnevenTurns(count);
  var jump=New();for(int stage=1;stage<6;stage++)Check(jump.JumpToStage(stage)&&jump.s.stage==stage&&jump.s.players.All(p=>p.position==LifeGame.Starts[stage]&&!p.boardComplete),"stage shortcuts retained");
  Debug.Log("IF LIFE POSITION PROGRESS PASSED: 1152 arrivals; 72 full 2/4-player games, 3 uneven 2/3/4-player games, single-die continuity, no teleports during events, per-pawn retirement and snapshots");
 }
 public static void Build(){Tests();CareerReachabilitySetup.Tests(true);LoginSetup.Build();}
}
