using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class GrowthRaceSetup {
 static void Check(bool ok,string label){if(!ok)throw new Exception("FAIR STORY: "+label);}
 static LifeGame New(int count=2,bool positionBoard=false){
  var game=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));
  for(int i=0;i<count;i++)game.Add("P"+i,i,0);
  foreach(var player in game.s.players)player.ready=true;
  Check(positionBoard?game.StartPositionGame():game.Start(),"start match");
  return game;
 }

 static void CheckGoalCalculations(){
  var game=New(4,true);
  Check(game.UsesGoalRanking&&game.s.players.All(player=>player.systemVersion==LifeGame.CurrentPlayerVersion),
    "new board uses current goal ranking and thresholds");
  Check(LifeGame.GoalCriteria(0)=="돈 41 이상"&&LifeGame.GoalCriteria(1)=="행복 28 이상 · 인간관계 28 이상"&&
    LifeGame.GoalCriteria(2)=="건강 10 이상 · 나머지 12 이상"&&LifeGame.StretchGoalCriteria(2)=="모든 능력치 16 이상",
    "new thresholds match the lobby labels");

  var cash=game.s.players[0];
  var happiness=game.s.players[1];
  var balance=game.s.players[2];
  cash.goal=0;happiness.goal=1;balance.goal=2;
  Check(LifeGame.GoalPercentText(cash,new[]{70,0,0,0,0})=="100%","cash progress is capped at its target");
  Check(LifeGame.GoalPercentText(happiness,new[]{0,0,0,14,40})=="75%",
    "surplus relationships do not erase a happiness deficit");
  Check(LifeGame.GoalPercentText(balance,new[]{70,12,0,0,0})=="40%",
    "balance weights all five capped stats equally");
  Check(LifeGame.GoalMet(balance,new[]{12,12,10,12,12})&&!LifeGame.GoalMet(balance,new[]{12,12,9,12,12}),
    "the health exception changes only the health target");
  balance.stats=new[]{16,16,16,16,11};
  Check(game.GoalNextStep(balance)=="관계 1 부족","the balanced goal hint uses the current basic threshold");
  balance.stats[4]=15;
  Check(game.GoalNextStep(balance)=="심화 95% · 관계 1 부족","the balanced goal hint uses the matching stretch threshold");

  cash.goalFinishStats=new[]{41,0,0,0,0};
  happiness.goalFinishStats=new[]{0,0,0,28,28};
  balance.goalFinishStats=new[]{12,12,10,12,12};
  var last=game.s.players[3];
  Check(game.s.players.All(player=>game.RaceRank(player)==0),"no provisional leaderboard after partial completion");
  last.goalFinishStats=new int[5];
  Check(game.s.players.Select(game.RaceRank).SequenceEqual(new[]{1,1,1,4})&&
    game.s.players.Select(game.FinalGoalPercentText).SequenceEqual(new[]{"100%","100%","100%","0%"}),
    "three completed but different goals can tie exactly; a real zero earns a place");
  game.s.players.Reverse();
  Check(game.s.players.Select(game.RaceRank).SequenceEqual(new[]{4,1,1,1}),
    "ranking stays the same when the player order changes");
 }

 static void CheckStretchRanking(){
  var game=New(4,true);
  var players=game.s.players;
  players[1].goal=1;
  players[2].goal=2;
  players[0].goalFinishStats=new[]{50,12,12,14,12};
  players[1].goalFinishStats=new[]{6,7,9,39,39};
  players[2].goalFinishStats=new[]{16,14,13,14,14};
  players[3].goalFinishStats=new[]{40,15,12,12,12};
  game.s.phase="ending";
  Check(game.UsesStretchGoalRanking&&LifeGame.GoalCriteria(players[0])=="돈 41 이상"&&
    LifeGame.StretchGoalCriteria(players[0])=="돈 56 이상","new games advertise the current base and stretch targets");
  Check(LifeGame.StretchGoalPercentText(players[0],new[]{41,10,10,10,10})=="0%"&&
    LifeGame.StretchGoalPercentText(players[0],new[]{100,0,0,0,0})=="100%",
    "only gains past the base count and gains past the stretch target are capped");
  Check(players.Select(game.RaceRank).SequenceEqual(new[]{2,1,2,4})&&
    players.Take(3).All(game.StretchGoalBreaksTie)&&
    players.Take(3).Select(game.FinalStretchGoalPercentText).SequenceEqual(new[]{"60%","73.33%","60%"}),
    "stretch separates base-100 ranks and equal stretch from different goals shares a rank");
  players[0].stats=new[]{0,20,20,30,30};
  Check(game.RaceRank(players[0])==2&&game.FinalStretchGoalPercentText(players[0])=="60%",
    "post-retirement growth cannot change the frozen stretch ranking");

  var restored=New(2,true);
  restored.s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
  Check(restored.UsesStretchGoalRanking&&restored.s.players.Select(restored.RaceRank).SequenceEqual(new[]{2,1,2,4}),
    "the new rules and stretch ranks survive a session round trip");
  foreach(var archivedPlayer in restored.s.players)archivedPlayer.systemVersion=4;
  restored.s.players[0].goalFinishStats=new[]{56,10,10,14,10};
  restored.s.players[1].goalFinishStats=new[]{6,7,7,38,38};
  restored.s.players[2].goalFinishStats=new[]{15,15,14,14,14};
  restored.s.players[3].goalFinishStats=new[]{49,15,12,12,12};
  restored.s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(restored.s));
  Check(restored.s.players.Take(3).Select(LifeGame.GoalCriteria).SequenceEqual(new[]{"돈 50 이상","행복 24 이상 · 인간관계 24 이상","모든 능력치 12 이상"})&&
    restored.s.players.Take(3).Select(restored.FinalStretchGoalPercentText).SequenceEqual(new[]{"60%","73.68%","60%"})&&
    restored.s.players.Select(restored.RaceRank).SequenceEqual(new[]{2,1,2,4}),
    "v0.4.0 records retain the original base and stretch requirements and ranks");
  restored.s.systemVersion=4;
  foreach(var archivedPlayer in restored.s.players)archivedPlayer.systemVersion=3;
  var archivedBalance=restored.s.players[2];
  archivedBalance.goalFinishStats=new[]{16,16,16,16,15};
  restored.s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(restored.s));
  archivedBalance=restored.s.players[2];
  Check(LifeGame.GoalCriteria(archivedBalance)=="모든 능력치 14 이상"&&
    LifeGame.StretchGoalCriteria(archivedBalance)=="모든 능력치 17 이상"&&
    LifeGame.GoalPercentText(archivedBalance,new[]{12,12,12,12,12})=="85.71%"&&
    restored.FinalStretchGoalPercentText(archivedBalance)=="60%"&&
    restored.s.players.Select(restored.RaceRank).SequenceEqual(new[]{2,1,2,4}),
    "older balanced scores and their displayed criteria keep the original stretch ranks");
  restored.s.systemVersion=3;
  restored.s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(restored.s));
  Check(!restored.UsesStretchGoalRanking&&restored.s.players.Select(restored.RaceRank).SequenceEqual(new[]{1,1,1,4}),
    "the same archived v0.3.0 scores retain all original shared ranks");
  players[0].goalFinishStats=new[]{9,25,25,15,10};
  players[1].goalFinishStats=new[]{20,20,10,50,0};
  players[2].goalFinishStats=new[]{6,6,5,6,6};
  players[3].goalFinishStats=new[]{20,20,20,20,20};
  Check(game.FinalStretchGoalPercentText(players[1])=="50%"&&
    players.Select(game.RaceRank).SequenceEqual(new[]{4,1,1,3})&&players.All(p=>!game.StretchGoalBreaksTie(p)),
    "stretch is irrelevant below a completed base even if one required stat is above its stretch threshold");
 }

 static void PrepareRetiree(Player player,int position,int[] stats){
  player.position=position;
  player.furthestBoardStage=4;
  player.positionRolls=1;
  player.route="취업";
  player.careerId="JOB01";
  player.personalTurningDone=true;
  player.stats=stats;
  foreach(string card in new[]{"B01","B02","J_JOB01_2","J_JOB01_3","J_JOB01_4"})
   player.history.Add(new History{card=card});
 }

 static void CheckRetirementRanking(){
  var game=New(2,true);
  game.s.coordinatedFinale=false;
  var early=game.s.players[0];
  var late=game.s.players[1];
  PrepareRetiree(early,30,new[]{20,30,20,14,16});
  PrepareRetiree(late,26,new[]{30,15,10,14,12});
  game.s.phase="roll";
  game.s.positionSocialMask=3;
  game.RecordGrowthRace("earlier milestone");
  int firstMilestone=early.growthFinishRound;

  game.Roll(1);
  Check(game.s.card=="G131"&&game.Choose(1),"first player makes the last tile choice");
  var rankStats=(int[])early.goalFinishStats.Clone();
  Check(rankStats.SequenceEqual(early.stats)&&game.FinalGoalPercentText(early)=="48.78%"&&
    game.RaceRank(early)==0,"last choice settles one score without announcing a winner");
  Check(game.ConfirmChoiceResult()&&early.boardComplete&&game.Current==late,"early finisher waits for the other player");

  game.Roll(1);
  Check(game.s.card=="G127"&&game.Choose(game.content.Get(game.s.card).defaultChoice)&&game.ConfirmChoiceResult(),
    "second player enters retirement stage and triggers the remaining community event");
  Check(game.s.phase=="social"&&game.s.card=="C03"&&game.Vote(0,0)&&game.Vote(1,1),
    "a retired player can still take part in the shared event");
  game.ResolveSocial();
  Check(early.stats[0]==15&&early.goalFinishStats.SequenceEqual(rankStats)&&
    LifeGame.GoalPercentText(early)=="36.59%"&&game.FinalGoalPercentText(early)=="48.78%",
    "late community activity changes live stats but leaves the retirement score fixed");

  late.position=30;
  late.stats=new[]{47,15,10,14,12};
  game.Roll(1);
  Check(game.s.card=="G131"&&game.Choose(0)&&game.ConfirmChoiceResult()&&game.s.phase=="growth"&&
    game.Current==late,"late player gets the usual final growth after the retirement score is locked");
  var lateScore=(int[])late.goalFinishStats.Clone();
  int reflections=0;
  while(game.s.phase=="growth"&&reflections++<3)Check(game.Grow(1),"regular reflection");
  Check(game.s.phase=="ending"&&early.growthFinishRound==firstMilestone&&firstMilestone<late.growthFinishRound&&
    !late.stats.SequenceEqual(lateScore)&&late.goalFinishStats.SequenceEqual(lateScore)&&
    game.s.players.Select(game.RaceRank).SequenceEqual(new[]{2,1})&&game.RaceWinner(late)&&game.FinalGoalMet(late),
    "later growth milestone wins on goal progress, with no scoring changes from reflections");

  var copy=New();
  copy.s=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
  Check(copy.UsesGoalRanking&&copy.s.players.Select(copy.RaceRank).SequenceEqual(new[]{2,1})&&
    copy.s.players[0].goalFinishStats.SequenceEqual(rankStats)&&copy.s.players[1].goalFinishStats.SequenceEqual(lateScore),
    "retirement scores and rank survive the network snapshot");
  Check(copy.RetryMatch()&&copy.s.players.All(player=>player.goalFinishStats==null||player.goalFinishStats.Length==0),
    "a rematch discards retired scores");
  foreach(var player in copy.s.players)player.ready=true;
  Check(copy.StartPositionGame()&&copy.UsesGoalRanking&&copy.s.players.All(player=>copy.RaceRank(player)==0),
    "the rematch starts with fresh goal ranks");
 }

 static void CheckLegacyRank(){
  var game=New();
  const string archived="{\"phase\":\"ending\",\"players\":[{\"systemVersion\":2,\"goal\":0,\"stats\":[10,20,20,25,25],\"growthFinishStep\":1,\"growthFinishRound\":4},{\"systemVersion\":2,\"goal\":0,\"stats\":[35,20,20,10,15],\"growthFinishStep\":2,\"growthFinishRound\":5}]}";
  game.s=JsonUtility.FromJson<Session>(archived);
  Check(!game.UsesGoalRanking&&game.s.players.Select(game.RaceRank).SequenceEqual(new[]{1,2})&&
    !game.FinalGoalMet(game.s.players[0])&&game.FinalGoalMet(game.s.players[1])&&
    game.FinalGoalProgress(game.s.players[1])=="돈 35/35",
    "legacy snapshots without a ranking rule preserve their stored growth rank and goal thresholds");
 }

 public static void Tests(){
  CheckGoalCalculations();
  CheckStretchRanking();
  CheckRetirementRanking();
  CheckLegacyRank();
  for(int a=1;a<=6;a++)for(int b=1;b<=6;b++)for(int first=0;first<2;first++)for(int vacation=0;vacation<3;vacation++){
   var start=New();start.Roll(a,b);if(start.s.phase=="choice")Check(start.Choose(start.Affordable(start.Current,start.content.Get(start.s.card).choices[first])?first:start.content.Get(start.s.card).defaultChoice),"initial board choice");start.s.phase="choice";start.s.card="B01";bool affordable=start.Affordable(start.Current,start.content.Get("B01").choices[vacation]);Check(start.Choose(vacation)==affordable,"vacation choice respects actual landing costs");
  }
  foreach(string memory in new[]{"학습","근무","여행"}){
   var g=New();g.s.stage=1;g.s.round=0;g.s.phase="roll";g.Current.position=5;g.Current.vacation=memory;
   string expected=memory=="학습"?"G04":memory=="근무"?"G05":"G06";g.Roll(1,2);Check(g.content.Get(g.s.card).kind=="negative"&&g.s.pendingLandingFollowup==expected,"warning landing first, follow-up queued");g.Next();Check(g.s.card==expected&&g.s.phase=="choice","follow-up opens after landing confirmation");g.Choose(g.content.Get(g.s.card).defaultChoice);
   Check(g.Current.history.Count(h=>h.card==expected)==1,"one recorded follow-up");Check(g.General(g.Current)!=expected,"follow-up not repeated");
   var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));Check(snapshot.players[0].vacation==memory&&snapshot.players[0].history.Any(h=>h.card==expected),"follow-up snapshot");
  }
  for(int reversed=0;reversed<2;reversed++){
   var g=New();g.s.goalRanking=false;foreach(int i in reversed==0?new[]{0,1}:new[]{1,0}){g.s.turn=i;g.Current.stats=new[]{20,20,20,20,20};g.RecordGrowthRace("same round");}
   Check(g.s.players.All(g.RaceWinner)&&g.s.players.All(p=>g.RaceRank(p)==1),"arrival input order does not decide winner");
   var saved=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));var clone=New();clone.s=saved;Check(clone.s.players.All(clone.RaceWinner),"round-based rank snapshot");
  }
  var later=New();later.s.goalRanking=false;later.Current.stats=new[]{20,20,20,20,20};later.RecordGrowthRace("early");later.s.round=1;later.s.turn=1;later.Current.stats=new[]{20,20,20,20,20};later.RecordGrowthRace("later");Check(later.RaceRank(later.Current)==2,"later round loses in the legacy rules");
  int original=later.s.players[0].growthFinishRound;LifeGame.Apply(later.s.players[0],new[]{-5,0,0,0,0});later.RecordGrowthRace("loss");Check(later.s.players[0].growthFinishRound==original&&later.RaceWinner(later.s.players[0]),"immutable first milestone");
  var roll=New();roll.s.stage=2;roll.s.phase="roulette";roll.SpinTurning();int common=roll.s.turningIndex;roll.NextTurning();roll.SpinTurning();Check(roll.s.turningIndex==common,"common turning event for all players");
  foreach(int count in new[]{2,4})foreach(int initial in new[]{0,50,97,99})foreach(int option in new[]{0,1,2}){
   var g=New(count);g.s.stage=5;g.s.phase="review";foreach(var p in g.s.players){p.route="취업";p.careerId="JOB01";p.stats=new[]{initial,0,0,0,0};p.vacation="여행";p.history.Add(new History{card="B01",title="첫 여름방학",choice="여행"});}
   Check(g.CompleteReview()&&g.s.phase=="growth","shared review locks pre-reflection goal scores");
   Check(g.ReflectionMemory(g.Current).Contains("여행")&&g.ReflectionScene(g.Current).id=="travel","actual vacation memory controls first scene");
   int steps=0;while(g.s.phase=="growth"&&steps++<count*3+1)Check(g.Grow(option),"valid narrative choice");
   Check(g.s.phase=="ending"&&g.s.players.All(p=>p.finalReview&&LifeGame.Growth(p)==100&&p.reflectionCount<=3),"at most three scenes, exact 100 even from zero and immediate ending");
   Check(g.s.players.All(p=>p.history.Where(h=>h.card.StartsWith("GROW")).All(h=>!string.IsNullOrEmpty(h.cause)&&h.tags.SequenceEqual(new[]{"reflection"}))),"memory saved without farming ending tags");
   var closingState=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));Check(closingState.players.All(p=>p.reflectionCount>0&&p.growthFinishRound>0&&p.history.Any(h=>!string.IsNullOrEmpty(h.cause))),"closing memory and rank synchronize");Check(!g.Grow(0)&&!g.Grow(4),"reject repeated/invalid reflection outside growth");
   Check(g.s.players.All(g.RaceWinner),"equal pre-reflection goal scores tie");
   Check(g.RetryMatch()&&g.s.players.All(p=>p.reflectionCount==0&&p.growthFinishRound==0&&p.history.Count==0),"retry clears closing/race state");
  }
  var nav=New();var before=(int[])nav.Current.stats.Clone();nav.Current.history.Add(new History{card="KEEP",title="기록 보존"});
  Check(!nav.JumpToStage(-1)&&!nav.JumpToStage(6)&&!nav.JumpToStage(0),"invalid/same stage rejected");
  for(int stage=1;stage<6;stage++){Check(nav.JumpToStage(stage)&&nav.s.stage==stage&&nav.s.players.All(p=>p.position==LifeGame.Starts[stage]),"real stage navigation restored");Check(nav.Current.stats.SequenceEqual(before)&&nav.Current.history.Any(h=>h.card=="KEEP"),"stats and history preserved");if(nav.s.phase=="navigation-route"){nav.SelectNavigationRoute(2);nav.SelectCareer(0);}}
  nav.Current.stats=new[]{20,20,20,20,20};nav.RecordGrowthRace("free mode");Check(nav.s.freeStageNavigation&&!nav.RaceWinner(nav.Current)&&nav.RaceRank(nav.Current)==0,"free navigation distinct from competitive win");Check(nav.JumpToStage(0)&&nav.s.stage==0,"backward navigation restored");
  var snapshotNav=JsonUtility.FromJson<Session>(JsonUtility.ToJson(nav.s));Check(snapshotNav.freeStageNavigation,"free mode synchronized");nav.s.phase="ending";Check(nav.RetryMatch()&&!nav.s.freeStageNavigation,"new match clears free mode");
  Debug.Log("IF LIFE GROWTH RACE CHECKS PASSED: capped base and stretch progress, exact cross-goal ties, 2/4 player rankings, immutable retirement scores, legacy snapshots, history-based final scenes and free mode");
 }
 public static void Build(){Tests();ChoiceResultDesignSetup.Build();}
}
