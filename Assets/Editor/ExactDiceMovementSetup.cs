using System;
using IFLife;
using UnityEngine;
public static class ExactDiceMovementSetup {
 public static void Build(){
  BoardMovementSetup.Tests();LandingEventSetup.Tests();GrowthRaceSetup.Tests();
  var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
  for(int from=0;from<32;from++)for(int a=1;a<=6;a++)for(int b=1;b<=6;b++){
   var g=new LifeGame(content);g.Add("A",0,0);g.s.phase="roll";g.Current.position=from;g.Roll(a,b);
   if(g.s.boardMoveTo-g.s.boardMoveFrom!=a+b||g.Current.position!=(from+a+b)%32)throw new Exception("Exact distance failed");
   if(BoardLayout.IsWarning(g.Current.position)?g.content.Get(g.s.card).kind!="negative":g.s.card!=BoardLayout.CardId(g.Current.position))throw new Exception("Landing card mismatch");
  }
  Debug.Log("EXACT DICE MOVEMENT PASSED: 1152 position/dice combinations, wrap, landing cards and snapshots");
  CareerReachabilitySetup.Tests();LoginSetup.Build();
 }
}
