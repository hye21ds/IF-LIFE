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
   case "roll":int from=g.Current.position;g.Roll(a,b);Check(g.s.stage==BoardLayout.StageAt(g.Current.position),"actual stage matches destination");Check(g.s.boardMoveFrom==from&&g.s.boardMoveTo==from+a&&g.s.players[mover].position==Math.Min(from+a,31),"exact dice distance and bounded finish");break;
   case "choice":var c=g.content.Get(g.s.card);int choice=c.id=="B02"?job/4:c.defaultChoice;Check(g.Choose(choice),"choice "+c.id);break;
   case "career":Check(g.SelectCareer(job%4),"career choice");break;
   case "navigation-route":g.SelectNavigationRoute(job/4);break;
   case "result":g.DismissItemCard();if(g.pendingItem>=0)g.ResolveReward(-1);g.Next();break;
   case "social":
    int rest=g.FestivalActive?LifeGame.FestivalRest:g.WalkActive?LifeGame.WalkRest:1;
    for(int i=0;i<g.s.players.Count;i++)g.Vote(i,rest);
    g.ResolveSocial();break;
   case "retirement-arrival":g.Tick(0);break;
   case "retirement":g.Tick(g.s.remaining);break;
   case "roulette":g.SpinTurning();break;
   case "roulette-result":g.NextTurning();break;
   case "growth":g.Grow(1);break;
   default:throw new Exception("Unknown position phase "+g.s.phase);
  }
  for(int i=0;i<positions.Length;i++)
   if(i!=mover)Check(g.s.players[i].position==positions[i],"pawn "+i+" moved during "+phase+" rather than rolling");
  Check(g.s.positionChoices<=2,"one turn opened more than two personal decisions");
 }
 static void UnevenTurns(int count){
  var g=New(count);
  var fastStarts=new[]{0,6,12,18,24,30};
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
    Check(g.s.players[0].position==BoardLayout.Count-1&&g.StageOf(g.s.players[0])==5,
      "a finished pawn waits at the actual last tile");
   }
   int die=fast?6:player==count-1?1:2;
   Step(g,player*3,die,die);
  }
  Check(g.s.phase=="ending"&&waitedForOthers&&fastRolls==fastStarts.Length&&g.s.positionSocialMask==7,
    "uneven dice remove the retired player from turn rotation and all players still complete");
  Check(g.s.players.All(p=>p.boardComplete&&p.finalReview),"all players finish after uneven board progress");
 }
 static void FirstRoundAndRetirement(){
  var g=New();
  Step(g,0,6,6);
  Step(g,0,6,6);
  Step(g,0,6,6);
  Check(g.s.turn==0&&g.s.card=="B02"&&g.s.positionChoices==2,"opening and route fill the first turn");
  Step(g,0,6,6);
  Step(g,0,6,6);
  Check(g.s.turn==1&&g.s.positionSocialMask==0&&g.s.players[0].pendingPositionStories.Count==2,
    "first landing and vacation story wait, and the other player can move first");
  for(int i=0;i<12&&g.s.phase!="social";i++)Step(g,0,1,6);
  Check(g.s.phase=="social"&&g.s.card=="C01"&&g.s.players.All(p=>p.positionRolls==1),"first vote follows both first rolls");
  var saved=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));
  Check(saved.players[0].pendingPositionStories.SequenceEqual(g.s.players[0].pendingPositionStories),"queued stories survive snapshots");
  Step(g,0,1,6);
  Check(g.s.turn==0&&g.s.phase=="choice"&&g.s.card=="G106","old landing story opens on the next turn");

  var expiry=New();
  expiry.Current.position=9;expiry.Current.route="취업";expiry.s.phase="career";
  expiry.s.remaining=LifeGame.CareerChoiceSeconds;
  expiry.Tick(LifeGame.CareerChoiceSeconds-1);
  Check(expiry.s.phase=="career","career remains available until its deadline");
  expiry.Tick(2);
  Check(expiry.Current.careerId=="JOB01"&&expiry.s.phase!="career","connected player receives a career when the deadline passes");

  var retired=New();
  retired.s.coordinatedFinale=false;
  retired.Current.position=26;retired.Current.route="취업";retired.Current.careerId="JOB01";
  retired.Current.personalTurningDone=true;retired.s.phase="roll";
  var closingPlayer=retired.Current;
  retired.Roll(1);
  Check(retired.s.card=="G127"&&!retired.HasReachedBoardEnd(closingPlayer)&&!closingPlayer.pendingPositionStories.Contains("B12"),
    "entering stage six opens the landing story without retiring before the final tile");
  retired.Current.position=26;
  retired.s.phase="roll";
  retired.s.positionChoices=0;
  retired.Current.pendingPositionStories.Clear();
  retired.Current.pendingPositionStories.Add("B12");
  retired.Roll(6);
  Check(retired.s.dice==6&&retired.s.boardMoveTo==32&&retired.HasReachedBoardEnd(closingPlayer)&&retired.s.stage==5&&retired.s.card=="G131",
    "crossing the end retains the rolled face, stops before START, and opens the last tile story");
  Check(!closingPlayer.pendingPositionStories.Contains("B12"),"an old queued memory theme is skipped at the finish");

  var warning=New();
  warning.Current.position=2;
  warning.s.positionChoices=1;
  warning.s.phase="roll";
  warning.rng=new System.Random(0);
  warning.Roll(6);
  Check(warning.s.phase=="result"&&warning.Current.negativeCards.Count==1&&warning.s.positionChoices==1,
    "a warning applies at the landing even when the next phase is a route choice");
  Step(warning,0,6,6);
  Check(warning.s.phase=="choice"&&warning.s.card=="B02","mandatory route remains available after a warning");
 }

 static void TimeoutOnlyMatch(int playerCount){
  var game=New(playerCount);
  game.rng=new System.Random(234+playerCount);
  foreach(var player in game.s.players){
   player.items.Clear();
   player.items.AddRange(new[]{0,1,2});
  }
  bool disconnected=false;
  bool sawCommunityResult=false;
  bool sawBagDecision=false;
  int guard=0;
  while(game.s.phase!="ending"&&guard++<1600){
   Check(game.s.phase!="review"&&game.s.card!="B12","timed turns never open the old review prompt");
   if(playerCount==4&&!disconnected&&game.s.players[3].positionRolls>0){
    game.s.players[3].connected=false;
    disconnected=true;
   }
   sawCommunityResult|=game.s.phase=="social-result";
   sawBagDecision|=game.s.phase=="result"&&!game.s.choiceResultPending&&game.pendingItem>=0;
   float deadline=game.s.itemPopupRemaining>0?game.s.itemPopupRemaining:game.s.remaining;
   game.Tick(Math.Max(.1f,deadline));
  }
  Check(game.s.phase=="ending"&&game.s.positionSocialMask==7&&sawCommunityResult,
    "authoritative deadlines must settle all activities and finish "+playerCount+" players");
  Check(game.s.players.All(player=>game.HasReachedBoardEnd(player)&&player.boardComplete&&player.finalReview),
    "timed turns finish the last tile and unlock every ending");
  Check(playerCount!=4||disconnected&&sawBagDecision,
    "the four-player deadline path must cover a disconnect and a full bag decision");
 }

 static void LateChoiceTradeoffs(){
  var balanced=new[]{20,20,20,20,20};
  var penniless=new[]{0,25,25,25,25};
  for(int tile=17;tile<BoardLayout.Count;tile++){
   if(BoardLayout.IsWarning(tile))continue;
   var game=New();
   var player=game.Current;
   var card=game.content.Get(BoardLayout.CardId(tile));
   game.s.card=card.id;
   player.position=tile;

   player.stats=(int[])penniless.Clone();
   var defaultChoice=card.choices[card.defaultChoice];
   Check(game.Affordable(player,defaultChoice)&&!game.PreviewChoiceStats(player,defaultChoice).SequenceEqual(penniless),
     card.id+" always has a meaningful default with no money");

   var results=new System.Collections.Generic.HashSet<string>();
   for(int index=0;index<card.choices.Length;index++){
    game.s.phase="choice";
    player.stats=(int[])balanced.Clone();
    var projected=game.PreviewChoiceStats(player,card.choices[index]);
    Check(projected.Sum()==100&&projected.Where((value,stat)=>value>balanced[stat]).Any()&&
      projected.Where((value,stat)=>value<balanced[stat]).Any()&&results.Add(string.Join(",",projected)),
      card.id+" keeps distinct real trade-offs at the growth cap");
    Check(game.Choose(index)&&player.stats.SequenceEqual(projected),card.id+" preview equals the applied late-game choice");
   }
  }
  int[][] profiles={new[]{38,20,14,14,14},new[]{18,15,12,28,27},new[]{20,17,14,28,21}};
  int[] routes={0,2,1};
  for(int goal=0;goal<profiles.Length;goal++){
   var game=New();
   game.s.coordinatedFinale=false;
   game.s.card="G131";
   var player=game.Current;
   player.goal=goal;
   player.position=BoardLayout.Count-1;
   player.stats=profiles[goal];
   player.growthFinishRound=4;
   player.growthFinishStep=1;
   Check(game.Choose(routes[goal])&&game.FinalGoalMet(player)&&player.growthFinishRound==4&&
    player.goalFinishStats!=null&&player.goalFinishStats.SequenceEqual(player.stats),
    "the closing plan can lock goal "+goal+" and retain the first growth milestone");
  }
 }

 public static void Tests(){
  for(int from=0;from<32;from++)for(int a=1;a<=6;a++)for(int b=1;b<=6;b++){
   var g=New();g.Current.position=from;g.Current.route="취업";g.Current.careerId="JOB01";g.s.phase="roll";g.s.positionPrelude=false;g.Roll(a,b);
   Check(g.s.stage==BoardLayout.StageAt(Math.Min(from+a,31)),"all 1152 landing stages");Check(g.StageOf(g.Current)==g.s.stage,"pawn appearance stage agrees, including retirement");
   var copy=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));Check(copy.singleDie&&copy.diceB==0&&copy.positionProgress&&copy.positionLanding&&copy.stage==g.s.stage&&copy.positionLandingCard==g.s.positionLandingCard,"arrival/gates snapshot");
  }
  for(int players=2;players<=4;players++)for(int job=0;job<12;job++)foreach(int face in new[]{1,3,6}){
   var g=New(players);int guard=0;while(g.s.phase!="ending"&&guard++<2000){Step(g,job,face,6);Check(g.s.players.All(p=>p.stats.All(v=>v>=0)&&LifeGame.Growth(p)<=100),"stat bounds");}
   Check(g.s.phase=="ending"&&g.s.positionSocialMask==7,"completion and all three shared activities");
   foreach(var p in g.s.players){
    Check(p.boardComplete&&p.personalTurningDone&&p.finalReview&&LifeGame.EndingUnlocked(p),"retirement, roulette, ending");
    Check(p.careerId=="JOB"+(job+1).ToString("00")&&g.GetEnding(p).careerId==p.careerId,"career saved");
    Check(p.history.Count(h=>h.card=="B01")==1&&p.history.Count(h=>h.card=="B02")==1,"required branching once");
    Check(g.HasReachedBoardEnd(p)&&p.history.Count(h=>h.card=="G131")==1&&p.goalFinishStats?.Length==5&&p.stats.SequenceEqual(p.goalFinishStats),
     "every player makes the last tile choice and locks the goal score");
    Check(p.history.All(h=>h.card!="B12"),"the ending does not require electing a memory theme");
    Check(p.history.Count(h=>h.card=="G04"||h.card=="G05"||h.card=="G06")==1,"vacation consequence survives skipped regions");
    for(int stage=2;stage<=4;stage++)
     Check(p.history.Count(h=>h.card=="J_"+p.careerId+"_"+stage)==1,"career checkpoint once, even if crossed");
   }
   var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));Check(snapshot.players.All(p=>p.boardComplete&&p.personalTurningDone),"personal progress synchronized");
  }
  FirstRoundAndRetirement();
  for(int count=2;count<=4;count++)UnevenTurns(count);
  TimeoutOnlyMatch(2);
  TimeoutOnlyMatch(4);
  LateChoiceTradeoffs();
  var jump=New();for(int stage=1;stage<6;stage++)Check(jump.JumpToStage(stage)&&jump.s.stage==stage&&jump.s.players.All(p=>p.position==LifeGame.Starts[stage]&&!p.boardComplete),"stage shortcuts retained");
  Debug.Log("IF LIFE POSITION PROGRESS PASSED: 1152 arrivals; 108 full and 3 uneven 2/3/4-player games, 2 deadline-only matches, cap-safe late-game trades, and last-tile retirement");
 }
 public static void Build(){Tests();CareerReachabilitySetup.Tests(true);LoginSetup.Build();}
}
