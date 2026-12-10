using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class LandingEventSetup {
 static void Check(bool ok,string msg){if(!ok)throw new Exception("LANDING EVENT: "+msg);}
 static LifeGame New(){var g=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));g.Add("A",0,0);g.Add("B",1,1);foreach(var p in g.s.players)p.ready=true;g.Start();return g;}
 public static void Tests(){
  foreach(string memory in new[]{"학습","근무","여행"})for(int a=1;a<=6;a++)for(int b=1;b<=6;b++){
   var g=New();g.s.stage=1;g.s.round=0;g.s.phase="roll";g.Current.position=5;g.Current.vacation=memory;g.Roll(a,b);
   int landed=g.Current.position;string landing=g.s.card,expected=memory=="학습"?"G04":memory=="근무"?"G05":"G06";
   Check(BoardLayout.IsWarning(landed)?g.content.Get(landing).kind=="negative":landing==BoardLayout.CardId(landed),"actual landing card wins over vacation");
   if(g.s.phase=="choice")g.Choose(g.content.Get(landing).defaultChoice);
   int[] once=(int[])g.Current.stats.Clone();int count=g.Current.history.Count(h=>h.card==landing);
   Check(count==1&&g.s.pendingLandingFollowup==expected,"landing handled exactly once");
   var state=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));var clone=New();clone.s=state;clone.Next();
   Check(clone.s.card==expected&&clone.s.phase=="choice"&&clone.s.turn==0&&clone.Current.position==landed,"queued follow-up snapshot and same pawn position");
   Check(clone.Current.stats.SequenceEqual(once)&&clone.s.negativeCard=="","opening follow-up does not repeat warning damage");
   clone.Next();Check(clone.s.card==expected&&clone.s.phase=="choice","duplicate next cannot skip choice");
   clone.Choose(clone.content.Get(expected).defaultChoice);clone.Next();Check(clone.s.turn==1&&clone.s.pendingLandingFollowup=="","follow-up once then normal next player");
  }
  var jump=New();jump.s.stage=1;jump.Current.vacation="여행";jump.Current.position=5;jump.s.phase="roll";jump.Roll(6,6);jump.JumpToStage(2);Check(jump.s.pendingLandingFollowup=="","stage jump clears stale queue");
  Debug.Log("IF LIFE LANDING EVENT CHECKS PASSED: all 108 vacation/dice combinations, landed tile first, warning damage once, queued follow-up snapshot, next-turn and stage-jump cleanup");
 }
 public static void Build(){Tests();AudioSetup.Build();}
}
