using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class GrowthRaceSetup {
 static void Check(bool ok,string label){if(!ok)throw new Exception("FAIR STORY: "+label);}
 static LifeGame New(int count=2){var g=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));for(int i=0;i<count;i++)g.Add("P"+i,i,0);foreach(var p in g.s.players)p.ready=true;g.Start();return g;}
 public static void Tests(){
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
   var g=New();foreach(int i in reversed==0?new[]{0,1}:new[]{1,0}){g.s.turn=i;g.Current.stats=new[]{20,20,20,20,20};g.RecordGrowthRace("same round");}
   Check(g.s.players.All(g.RaceWinner)&&g.s.players.All(p=>g.RaceRank(p)==1),"arrival input order does not decide winner");
   var saved=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));var clone=New();clone.s=saved;Check(clone.s.players.All(clone.RaceWinner),"round-based rank snapshot");
  }
  var later=New();later.Current.stats=new[]{20,20,20,20,20};later.RecordGrowthRace("early");later.s.round=1;later.s.turn=1;later.Current.stats=new[]{20,20,20,20,20};later.RecordGrowthRace("later");Check(later.RaceRank(later.Current)==2,"later round loses");
  int original=later.s.players[0].growthFinishRound;LifeGame.Apply(later.s.players[0],new[]{-5,0,0,0,0});later.RecordGrowthRace("loss");Check(later.s.players[0].growthFinishRound==original&&later.RaceWinner(later.s.players[0]),"immutable first milestone");
  var roll=New();roll.s.stage=2;roll.s.phase="roulette";roll.SpinTurning();int common=roll.s.turningIndex;roll.NextTurning();roll.SpinTurning();Check(roll.s.turningIndex==common,"common turning event for all players");
  foreach(int count in new[]{2,4})foreach(int initial in new[]{0,50,97,99})foreach(int option in new[]{0,1,2}){
   var g=New(count);g.s.stage=5;g.s.phase="growth";foreach(var p in g.s.players){p.route="취업";p.careerId="JOB01";p.stats=new[]{initial,0,0,0,0};p.vacation="여행";p.history.Add(new History{card="B01",title="첫 여름방학",choice="여행"});}
   Check(g.ReflectionMemory(g.Current).Contains("여행")&&g.ReflectionScene(g.Current).id=="travel","actual vacation memory controls first scene");
   int steps=0;while(g.s.phase=="growth"&&steps++<count*3+1)Check(g.Grow(option),"valid narrative choice");
   Check(g.s.phase=="review"&&g.s.players.All(p=>LifeGame.Growth(p)==100&&p.reflectionCount<=3),"at most three scenes, exact 100 even from zero");
   Check(g.s.players.All(p=>p.history.Where(h=>h.card.StartsWith("GROW")).All(h=>!string.IsNullOrEmpty(h.cause)&&h.tags.SequenceEqual(new[]{"reflection"}))),"memory saved without farming ending tags");
   var closingState=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));Check(closingState.players.All(p=>p.reflectionCount>0&&p.growthFinishRound>0&&p.history.Any(h=>!string.IsNullOrEmpty(h.cause))),"closing memory and rank synchronize");Check(!g.Grow(0)&&!g.Grow(4),"reject repeated/invalid reflection outside growth");
   while(g.s.phase=="review")Check(g.CompleteReview(),"final review");Check(g.s.phase=="ending"&&g.s.players.All(g.RaceWinner),"same reflection round ties");
   Check(g.RetryMatch()&&g.s.players.All(p=>p.reflectionCount==0&&p.growthFinishRound==0&&p.history.Count==0),"retry clears closing/race state");
  }
  var nav=New();var before=(int[])nav.Current.stats.Clone();nav.Current.history.Add(new History{card="KEEP",title="기록 보존"});
  Check(!nav.JumpToStage(-1)&&!nav.JumpToStage(6)&&!nav.JumpToStage(0),"invalid/same stage rejected");
  for(int stage=1;stage<6;stage++){Check(nav.JumpToStage(stage)&&nav.s.stage==stage&&nav.s.players.All(p=>p.position==LifeGame.Starts[stage]),"real stage navigation restored");Check(nav.Current.stats.SequenceEqual(before)&&nav.Current.history.Any(h=>h.card=="KEEP"),"stats and history preserved");if(nav.s.phase=="navigation-route"){nav.SelectNavigationRoute(2);nav.SelectCareer(0);}}
  nav.Current.stats=new[]{20,20,20,20,20};nav.RecordGrowthRace("free mode");Check(nav.s.freeStageNavigation&&!nav.RaceWinner(nav.Current)&&nav.RaceRank(nav.Current)==0,"free navigation distinct from competitive win");Check(nav.JumpToStage(0)&&nav.s.stage==0,"backward navigation restored");
  var snapshotNav=JsonUtility.FromJson<Session>(JsonUtility.ToJson(nav.s));Check(snapshotNav.freeStageNavigation,"free mode synchronized");nav.s.phase="ending";Check(nav.RetryMatch()&&!nav.s.freeStageNavigation,"new match clears free mode");
  Debug.Log("IF LIFE GROWTH RACE CHECKS PASSED: 3 follow-ups, history-based final scenes, 2/4 player completion, round ties independent of input order, shared roulette, stage shortcuts with free mode, snapshots");
 }
 public static void Build(){Tests();ChoiceResultDesignSetup.Build();}
}
