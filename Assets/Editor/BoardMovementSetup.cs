using System;
using System.Linq;
using System.Reflection;
using IFLife;
using UnityEngine;
public static class BoardMovementSetup {
 public static void Tests(){
  var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);var area=new Rect(19,145,1104,562);
  for(int from=0;from<32;from++)for(int to=from;to<=from+12;to++)for(int step=0;step<=to-from;step++){
   var point=IFLifeApp.BoardWalkPoint(from,to,step*.30f,area);if(Vector2.Distance(point,IFLifeApp.BoardScreenPoint(BoardLayout.Wrap(from+step),area))>.02f)throw new Exception("Path skipped tile");
  }
  for(int stage=0;stage<6;stage++)for(int first=1;first<=6;first++)for(int second=1;second<=6;second++){
   var g=new LifeGame(content);g.Add("A",0,0);g.s.serial=5;g.s.stage=stage;g.s.phase="roll";g.Current.position=LifeGame.Starts[stage];g.Roll(first,second);
   var copy=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));
   if(copy.boardMoveSerial!=5||copy.boardMoveFrom!=LifeGame.Starts[stage]||copy.boardMoveTo-copy.boardMoveFrom!=first+second||BoardLayout.Wrap(copy.boardMoveTo)!=g.Current.position||copy.boardMovePlayer!=0)throw new Exception("Movement snapshot mismatch");
   var last=IFLifeApp.BoardWalkPoint(copy.boardMoveFrom,copy.boardMoveTo,30,area);if(Vector2.Distance(last,IFLifeApp.BoardScreenPoint(g.Current.position,area))>.01f)throw new Exception("Destination mismatch");
  }
  CheckQuickBoardPacing(content,area);
  CheckConcurrentChoiceReward(content);
  CheckLanFeedbackBudget(content);
  CheckFestivalIntent(content);
  CheckRollReservation(content);
  Debug.Log("IF LIFE BOARD MOVEMENT CHECKS PASSED: every tile including START wrap, exact dice distance, serialized path, four-player pacing, festival intent and a single reserved physical roll");
 }

 static LifeGame OpenMatch(Content content,int count){
  var game=new LifeGame(content){rng=new System.Random(417)};
  for(int i=0;i<count;i++)game.Add("P"+i,i,i%3);
  foreach(var player in game.s.players)player.ready=true;
  Require(game.StartPositionGame(),"pacing fixture starts a coordinated match");
  return game;
 }

 static void CheckQuickBoardPacing(Content content,Rect area){
  var first=OpenMatch(content,4);
  Require(first.Choose(0)&&first.s.remaining==12,"four-player opening still has twelve seconds for the result");

  var regular=BeginLanding(content,4,0);
  var quick=BeginLanding(content,4,1);
  var pair=BeginLanding(content,2,1);
  float standardStep=IFLifeApp.BoardWalkStepDuration(regular.s);
  float quickStep=IFLifeApp.BoardWalkStepDuration(quick.s);
  Require(standardStep==.30f&&quickStep==.17f&&IFLifeApp.BoardWalkStepDuration(pair.s)==standardStep,"only repeat rolls in 4P move faster");
  var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(quick.s));
  Require(IFLifeApp.BoardWalkStepDuration(snapshot)==quickStep,"observers and host receive the same walk timing");
  for(int tile=0;tile<BoardLayout.Count-1;tile++){
   Vector2 point=IFLifeApp.BoardWalkPoint(tile,tile+1,quickStep,area,quickStep);
   Require(Vector2.Distance(point,IFLifeApp.BoardScreenPoint(tile+1,area))<=.02f&&
    IFLifeApp.BoardWalkStage(tile,tile+1,quickStep-.001f,quickStep)==BoardLayout.StageAt(tile)&&
    IFLifeApp.BoardWalkStage(tile,tile+1,quickStep+.001f,quickStep)==BoardLayout.StageAt(tile+1),
    "a faster move and stage marker still use the exact tile boundary");
  }
  Require(regular.Choose(1)&&quick.Choose(1)&&pair.Choose(1)&&regular.s.remaining==8&&quick.s.remaining==3&&pair.s.remaining==8,
   "only a repeat ordinary result in 4P advances on the short clock");
  Require(regular.Current.position==quick.Current.position&&regular.Current.stats.SequenceEqual(quick.Current.stats)&&
   regular.Current.history.Last().effect==quick.Current.history.Last().effect,"pacing does not change the same roll or choice outcome");
  quick.Tick(2.9f);
  Require(quick.s.phase=="result","the fast result can still be read or confirmed early");
  quick.Tick(.2f);
  Require(quick.s.phase!="result","the short ordinary result auto-advances");

  var major=BeginLanding(content,4,1);
  major.s.card="J_JOB01_3";
  Require(major.Choose(0)&&major.s.remaining==4,"repeat LAN career results use a short read window");
  var sharedPc=BeginLanding(content,4,1);
  sharedPc.s.sequentialFinale=true;
  sharedPc.s.card="J_JOB01_3";
  Require(sharedPc.Choose(0)&&sharedPc.s.remaining==8,"local career results still use the full window");
 }

 static void CheckConcurrentChoiceReward(Content content){
  LifeGame Begin(){
   var match=BeginLanding(content,4,1);
   match.s.card="J_JOB01_3";
   match.Current.items.Clear();
   match.Current.items.AddRange(new[]{0,1,2});
   Require(match.Choose(0)&&match.ShowsChoiceAndRewardTogether&&match.s.remaining==LifeGame.ChoiceRewardSeconds,
    "4P LAN choice feedback and a full bag can share one deadline");
   return match;
  }

  var game=Begin();
  var roundTrip=new LifeGame(content){s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s))};
  var player=roundTrip.Current;
  int item=roundTrip.pendingItem;
  int serial=roundTrip.s.serial;
  roundTrip.ResolveReward(3);
  Require(roundTrip.ShowsChoiceAndRewardTogether&&roundTrip.s.serial==serial,
   "the network snapshot contains both parts and an invalid replacement keeps them open");
  roundTrip.ResolveReward(1);
  Require(!roundTrip.ShowsChoiceAndRewardTogether&&roundTrip.pendingItem<0&&roundTrip.s.serial>serial&&
   player.items.SequenceEqual(new[]{0,2,item})&&player.history.Count(entry=>entry.card=="J_JOB01_3")==1,
   "one replacement applies both outcomes exactly once and advances without a second confirmation");
  roundTrip.ResolveReward(1);
  Require(player.items.SequenceEqual(new[]{0,2,item}),"a repeated reward request cannot replace another card");

  var timeout=Begin();
  var expired=timeout.Current;
  timeout.Tick(LifeGame.ChoiceRewardSeconds-.1f);
  Require(timeout.ShowsChoiceAndRewardTogether,"readers keep the full bag decision window");
  timeout.Tick(.2f);
  Require(timeout.pendingItem<0&&expired.items.SequenceEqual(new[]{0,1,2})&&
   expired.history.Count(entry=>entry.card=="J_JOB01_3")==1,"timeout preserves the choice and keeps the existing bag");

  var skipped=Begin();
  skipped.Tick(3);
  Require(skipped.ConfirmChoiceResult()&&skipped.pendingItem>=0&&skipped.s.remaining==LifeGame.ChoiceRewardSeconds-3,
   "a confirmation cannot restart the unified deadline");

  var disconnected=Begin();
  var disconnectedPlayer=disconnected.Current;
  disconnectedPlayer.connected=false;
  disconnected.Tick(0);
  Require(disconnected.pendingItem<0&&disconnectedPlayer.items.SequenceEqual(new[]{0,1,2}),
   "disconnect during the shared deadline keeps the bag and resumes the game");
 }

 static void CheckLanFeedbackBudget(Content content){
  const int matches=36;
  float before=0,after=0,tailBefore=0,tailAfter=0;
  int mergedRewards=0,shorterResults=0;
  for(int match=0;match<matches;match++){
   var game=OpenMatch(content,4);
   game.rng=new System.Random(5300+match);
   // Cover both a normal starting bag and a player who reaches the story with all slots occupied.
   if(match%2!=0){
    foreach(var player in game.s.players){
     player.items.Clear();
     player.items.AddRange(new[]{0,1,2});
    }
   }
   for(int step=0;game.s.phase!="ending"&&step<900;step++){
    var s=game.s;
    if(s.itemPopupRemaining>0){game.Tick(s.itemPopupRemaining);continue;}
    if(s.phase=="result"&&s.choiceResultPending&&s.card!=LifeGame.BoardItemEventCard){
     var card=content.Get(s.card);
     bool previousQuick=LifeGame.UsesQuickBoardPacing(s,s.turn)&&card.kind=="general"&&
      card.id.StartsWith("G1",StringComparison.Ordinal)&&card.id!=BoardLayout.CardId(BoardLayout.Count-1);
     float previousResult=card.id=="B01"?12f:previousQuick?3f:8f;
     float previous=previousResult+(game.pendingItem>=0?LifeGame.ChoiceRewardSeconds:0);
     float current=s.remaining+(game.pendingItem>=0&&!game.ShowsChoiceAndRewardTogether?LifeGame.ChoiceRewardSeconds:0);
     before+=previous;
     after+=current;
     if(s.players.Any(player=>player.boardComplete)){tailBefore+=previous;tailAfter+=current;}
     if(game.ShowsChoiceAndRewardTogether)mergedRewards++;
     else if(current<previous)shorterResults++;
    }
    game.Tick(Math.Max(.01f,s.remaining));
   }
   Require(game.s.phase=="ending"&&game.s.players.All(player=>player.boardComplete),"clock budget replay completes with every player");
  }
  Debug.Log($"IF LIFE 4P LAN FEEDBACK BUDGET: {matches} seeded games (half with full bags); choice feedback and pending bag deadlines only, mean {before/matches:F1}s -> {after/matches:F1}s; first-to-last finish mean {tailBefore/matches:F1}s -> {tailAfter/matches:F1}s; {mergedRewards} shared deadlines and {shorterResults} shorter feedback panels. Not elapsed human play time.");
  Require(mergedRewards>0&&shorterResults>0&&after<before&&tailAfter<=tailBefore,"new feedback rules cut measured serial pause time without increasing the finish wait");
 }

 static LifeGame BeginLanding(Content content,int players,int pastRolls){
  var game=OpenMatch(content,players);
  game.Current.position=9;
  game.Current.positionRolls=pastRolls;
  game.Current.route="취업";
  game.Current.careerId="JOB01";
  game.Current.history.Add(new History{card="J_JOB01_2"});
  game.s.phase="roll";
  game.s.positionPrelude=false;
  game.Roll(1);
  Require(game.s.card=="G110"&&game.s.phase=="choice"&&game.s.remaining==20,"landing and decision clock are unchanged");
  return game;
 }

 static void CheckFestivalIntent(Content content){
  var game=OpenMatch(content,4);
  var state=game.s;
  Require(!game.ShareFestivalIntent(0,LifeGame.FestivalMarket),"intent stays closed until a player finishes");
  state.players[0].boardComplete=true;
  state.players[0].position=BoardLayout.Count-1;
  state.turn=1;
  var stats=state.players.SelectMany(player=>player.stats).ToArray();
  Require(game.ShareFestivalIntent(0,LifeGame.FestivalMarket)&&game.ShareFestivalIntent(1,LifeGame.FestivalStage)&&
   !game.ShareFestivalIntent(1,LifeGame.FestivalStage)&&!game.ShareFestivalIntent(1,LifeGame.FestivalRest),
   "any connected player can share a valid preference once per value");
  Require(game.ShareFestivalIntent(0,LifeGame.FestivalUndecided)&&game.FestivalIntentFor(0)==LifeGame.FestivalUndecided,
   "a preference can be changed or cleared");
  state.players[3].connected=false;
  Require(!game.ShareFestivalIntent(3,LifeGame.FestivalMarket),"a disconnected player cannot send a preference");

  var root=new GameObject("Festival intent transport check");
  root.SetActive(false);
  try{
   var app=root.AddComponent<IFLifeApp>();
   var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   typeof(IFLifeApp).GetField("game",flags).SetValue(app,game);
   var execute=typeof(IFLifeApp).GetMethod("Execute",flags);
   execute.Invoke(app,new object[]{new Packet{type="festival-intent",player=0,value=LifeGame.FestivalMarket,serial=state.serial-1}});
   Require(game.FestivalIntentFor(0)==LifeGame.FestivalUndecided,"an old turn packet is ignored");
   execute.Invoke(app,new object[]{new Packet{type="festival-intent",player=0,value=LifeGame.FestivalMarket,serial=state.serial}});
  }finally{UnityEngine.Object.DestroyImmediate(root);}

  var copy=new LifeGame(content){s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(state))};
  Require(copy.FestivalIntentFor(0)==LifeGame.FestivalMarket&&copy.FestivalIntentFor(1)==LifeGame.FestivalStage&&
   state.players.SelectMany(player=>player.stats).SequenceEqual(stats)&&state.turn==1&&state.votes==null,
   "intent is shared independently of the current turn, ballots, and points");
  state.positionSocialMask=7;
  state.phase="social";
  state.card="C03";
  state.votes=Enumerable.Repeat(-1,state.players.Count).ToArray();
  Require(!game.ShareFestivalIntent(0,LifeGame.FestivalStage)&&game.FestivalIntentFor(0)==LifeGame.FestivalMarket&&
   state.votes.All(vote=>vote==-1),"the festival closes planning but does not turn preferences into votes");
  state.phase="ending";
  Require(game.RetryMatch()&&game.FestivalIntentFor(0)==LifeGame.FestivalUndecided,"a rematch starts with no preferences");
 }

 static void CheckRollReservation(Content content){
  var game=OpenMatch(content,4);
  var state=game.s;
  Require(!game.SetRollReservation(1,true),"the first roll always stays manual or uses its ordinary timeout");
  state.players[1].positionRolls=1;
  state.players[1].position=8;
  state.phase="choice";
  state.sequentialFinale=true;
  Require(!game.SetRollReservation(1,true),"local sequential play has no reservation");
  state.sequentialFinale=false;

  var root=new GameObject("Roll reservation transport check");
  root.SetActive(false);
  var app=root.AddComponent<IFLifeApp>();
  var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  var type=typeof(IFLifeApp);
  type.GetField("game",flags).SetValue(app,game);
  type.GetField("started",flags).SetValue(app,true);
  var execute=type.GetMethod("Execute",flags);
  var start=type.GetMethod("TryStartReservedRoll",flags);
  try{
   void SendReservation(int seat,int value,int serial){
    execute.Invoke(app,new object[]{new Packet{type="reserve-roll",player=seat,value=value,serial=serial}});
   }
   bool TryRoll()=> (bool)start.Invoke(app,new object[]{0f});

   SendReservation(1,1,state.serial);
   Require(!game.HasRollReservation(1),"non-LAN requests are ignored at transport");
   type.GetField("network",flags).SetValue(app,true);
   SendReservation(1,1,state.serial-1);
   Require(!game.HasRollReservation(1),"an old turn cannot schedule a new roll");
   SendReservation(1,1,state.serial);
   SendReservation(1,1,state.serial);
   var replicated=new LifeGame(content){s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(state))};
   Require(replicated.HasRollReservation(1)&&state.diceSeed==0&&!TryRoll(),
    "reservation survives the snapshot without drawing a die in another player's phase");

   state.turn=1;
   state.phase="career";
   state.remaining=10;
   ++state.serial;
   Require(!TryRoll()&&game.HasRollReservation(1),"reserved player still makes mandatory choices first");
   state.phase="roll";
   state.remaining=LifeGame.RollDecisionSeconds;
   Require(!TryRoll()&&game.RollReservationSecondsLeft==LifeGame.RollReservationLeadSeconds,
    "the true roll phase begins with a chance to cancel or use an item");
   SendReservation(1,0,state.serial);
   Require(!game.HasRollReservation(1)&&!game.SetRollReservation(1,true),
    "a cancellation wins while the grace period runs and the active seat cannot queue itself again");

   state.turn=0;
   state.phase="choice";
   ++state.serial;
   SendReservation(1,1,state.serial);
   state.turn=1;
   state.phase="roll";
   state.remaining=LifeGame.RollDecisionSeconds-LifeGame.RollReservationLeadSeconds;
   state.itemPopupRemaining=1;
   Require(!TryRoll()&&game.HasRollReservation(1),"the rule waits for any active item presentation");
   state.itemPopupRemaining=0;
   type.GetField("diceTable",flags).SetValue(app,new PhysicalDiceTable(false,1));
   Require(TryRoll()&&state.phase=="rolling"&&state.diceSeed!=0&&!game.HasRollReservation(1),
    "the available reservation starts the host's physical throw exactly at the roll phase");
   int seed=state.diceSeed;
   Require(!TryRoll()&&state.diceSeed==seed,"subsequent updates cannot redraw that roll");
   game.Roll(3);
   Require(state.players[1].position==11&&state.players[1].positionRolls==2&&!game.HasRollReservation(1),
    "resolving the reserved roll still uses normal movement and turn accounting");
   SendReservation(1,1,state.serial);
   Require(!game.HasRollReservation(1),"the reservation cannot be renewed from that seat's action phase");
   state.turn=0;
   state.players[1].boardComplete=true;
   Require(!game.SetRollReservation(1,true),"a finished player cannot reserve more moves");
   state.players[2].positionRolls=1;
   state.players[3].positionRolls=1;
   Require(game.SetRollReservation(2,true)&&game.SetRollReservation(3,true),"other seats may reserve independently");
   state.players[2].connected=false;
   Require(!game.HasRollReservation(2)&&game.HasRollReservation(3),"a disconnected seat has no active reservation");
   state.phase="ending";
   Require(game.RetryMatch()&&game.s.rollReservationMask==0,"a rematch starts with no reservation bits");
  }finally{
   type.GetMethod("ResetPhysicalDice",flags).Invoke(app,null);
   UnityEngine.Object.DestroyImmediate(root);
  }
 }

 static void Require(bool condition,string expectation){
  if(!condition)throw new Exception("Finish preparation and pacing: "+expectation);
 }
}
