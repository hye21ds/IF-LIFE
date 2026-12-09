using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class GrowthRaceSetup {
 static void Check(bool ok,string label){if(!ok)throw new Exception("GROWTH RACE: "+label);}
 static LifeGame New(){var g=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));g.Add("A",0,0);g.Add("B",1,1);foreach(var p in g.s.players)p.ready=true;g.Start();return g;}
 public static void Tests(){
  var g=New();g.Current.stats=new[]{55,10,10,10,10};g.Current.items.Clear();g.Current.items.Add(4);Check(g.UseItem(0),"item use");int first=g.Current.growthFinishStep;Check(first>0&&g.RaceWinner(g.Current)&&g.s.phase!="ending","first hundred does not end game");
  g.s.turn=1;g.s.phase="roll";g.s.itemUsed=false;g.Current.stats=new[]{55,10,10,10,10};g.Current.items.Clear();g.Current.items.Add(4);g.UseItem(0);Check(g.RaceRank(g.Current)==2,"later rank");LifeGame.Apply(g.s.players[0],new[]{-10,0,0,0,0});g.RecordGrowthRace("loss");Check(g.s.players[0].growthFinishStep==first&&g.RaceWinner(g.s.players[0]),"first milestone survives later loss");
  var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));var clone=New();clone.s=snapshot;Check(clone.RaceWinner(clone.s.players[0])&&clone.RaceRank(clone.s.players[1])==2,"rank state synchronization");
  var tie=New();foreach(var p in tie.s.players)p.stats=new[]{20,20,20,20,20};tie.RecordGrowthRace("shared activity");Check(tie.s.players.All(tie.RaceWinner)&&tie.s.players.All(p=>tie.RaceRank(p)==1),"same action tie");
  var finish=New();finish.s.stage=5;finish.s.phase="growth";foreach(var p in finish.s.players){p.route="취업";p.careerId="JOB01";}finish.s.players[1].stats=new[]{55,10,10,10,10};
  finish.Grow(0);Check(finish.s.turn==1&&finish.s.phase=="growth","completion alternates players");finish.Grow(0);Check(finish.RaceWinner(finish.s.players[1])&&finish.s.phase=="growth","nearer player reaches first");
  int safety=0;while(finish.s.phase=="growth"&&safety++<30)finish.Grow(0);Check(finish.s.phase=="review"&&finish.s.players.All(p=>LifeGame.Growth(p)==100),"all finish exact hundred before review");while(finish.s.phase=="review")Check(finish.CompleteReview(),"review completes");Check(finish.s.phase=="ending"&&finish.RaceWinner(finish.s.players[1]),"winner after stage six");
  Check(finish.RetryMatch()&&finish.s.phase=="lobby"&&finish.s.players.All(p=>LifeGame.Growth(p)==50&&p.growthFinishStep==0&&p.history.Count==0),"retry resets race and growth");
  var nav=New();var oldStats=(int[])nav.Current.stats.Clone();nav.Current.history.Add(new History{card="TEST",title="keep"});Check(!nav.JumpToStage(-1)&&!nav.JumpToStage(6)&&!nav.JumpToStage(0),"reject invalid/same stage");
  for(int stage=1;stage<6;stage++){
   Check(nav.JumpToStage(stage)&&nav.s.stage==stage&&nav.s.round==0&&nav.s.players.All(p=>p.position==LifeGame.Starts[stage]),"actual stage movement");Check(nav.Current.stats.SequenceEqual(oldStats)&&nav.Current.history.Any(h=>h.card=="TEST"),"stage jump preserves stats/history");
   if(nav.s.phase=="navigation-route"){Check(nav.SelectNavigationRoute(2)&&nav.s.phase=="career","missing route setup");Check(nav.SelectCareer(3)&&nav.Current.careerId=="JOB12","missing career setup");}
  }
  Check(nav.JumpToStage(0)&&nav.s.stage==0&&nav.Current.careerId=="JOB12","backward stage preserves career");
  Debug.Log("IF LIFE GROWTH RACE CHECKS PASSED: first arrival, shared tie, round-robin finish, retry, stage jumps, setup, snapshots");
 }
 public static void Build(){Tests();ChoiceResultDesignSetup.Build();}
}
