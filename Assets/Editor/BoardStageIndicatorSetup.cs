using System;
using IFLife;
using UnityEngine;
public static class BoardStageIndicatorSetup {
 public static void Build(){
  for(int stage=0;stage<6;stage++)for(int tile=LifeGame.Starts[stage];tile<=LifeGame.Ends[stage];tile++)
   if(BoardLayout.StageAt(tile)!=stage)throw new Exception("Wrong board stage at "+tile);
  for(int from=0;from<32;from++)for(int distance=2;distance<=12;distance++)for(int step=0;step<=distance;step++){
   float elapsed=step*.30f+.001f;
   int expected=BoardLayout.StageAt((from+step)%32);
   if(IFLifeApp.BoardWalkStage(from,from+distance,elapsed)!=expected)throw new Exception("Stage indicator skipped or advanced early");
   if(step>0&&IFLifeApp.BoardWalkStage(from,from+distance,step*.30f-.001f)!=BoardLayout.StageAt(from+step-1))throw new Exception("Stage indicator changed before arrival");
  }
  var session=new Session();session.players.Add(new Player{position=24});var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(session));
  if(BoardLayout.StageAt(snapshot.players[0].position)!=4)throw new Exception("Snapshot stage mismatch");
  BoardMovementSetup.Tests();Debug.Log("IF LIFE POSITION STAGE INDICATOR PASSED: all six regions, every movement boundary and START wrap, snapshot");LoginSetup.Build();
 }
}
