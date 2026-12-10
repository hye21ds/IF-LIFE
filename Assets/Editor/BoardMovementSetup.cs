using System;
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
  Debug.Log("IF LIFE BOARD MOVEMENT CHECKS PASSED: every tile including START wrap, exact dice distance, serialized path");
 }
}
