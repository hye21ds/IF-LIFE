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
  CheckFestivalIntent(content);
  Debug.Log("IF LIFE BOARD MOVEMENT CHECKS PASSED: every tile including START wrap, exact dice distance, serialized path, four-player pacing, and advisory festival intent");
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
  Require(major.Choose(0)&&major.s.remaining==8,"career results keep the full time");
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

 static void Require(bool condition,string expectation){
  if(!condition)throw new Exception("Finish preparation and pacing: "+expectation);
 }
}
