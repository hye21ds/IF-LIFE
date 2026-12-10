using System;
using IFLife;
using UnityEngine;
public static class SingleDieSetup {
 static void Check(bool ok,string message){if(!ok)throw new Exception("SINGLE DIE: "+message);}
 public static void Build(){
  var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
  for(int seed=1;seed<=32;seed++)using(var tray=new PhysicalDiceTable(false,1)){
   Check(tray.Count==1&&tray.Second==0,"only one physical die exists");tray.Throw(seed);Vector3 start=tray.Position(0);Quaternion initial=tray.Rotation(0);bool moved=false;
   for(int step=0;step<900&&!tray.Settled;step++){tray.Step();moved|=Vector3.Distance(start,tray.Position(0))>.2f&&Quaternion.Angle(initial,tray.Rotation(0))>10;}
   Check(tray.Settled&&moved&&tray.First>=1&&tray.First<=6,"single rigidbody rolls and settles");
   Check(PhysicalDiceTable.FaceAlignment(tray.Rotation(0))>.96f,"die rests on a face");
   var rotation=tray.Rotation(0);int face=tray.First;tray.ApplyResult(tray.Position(0),rotation,Vector3.zero,Quaternion.identity);Check(tray.First==face,"network result preserves visible face");
  }
  for(int tile=0;tile<32;tile++)for(int face=1;face<=6;face++)for(int ignored=1;ignored<=6;ignored++){
   var g=new LifeGame(content);g.Add("A",0,0);g.s.singleDie=true;g.s.phase="roll";g.Current.position=tile;g.Roll(face,ignored);
   Check(g.s.diceA==face&&g.s.diceB==0&&g.s.dice==face&&g.s.boardMoveTo-g.s.boardMoveFrom==face&&g.Current.position==(tile+face)%32,"visible face equals exact movement; no hidden second die");
  }
  foreach(string clip in new[]{"dice-shake","dice-impact","dice-result","pawn-step"})Check(Resources.Load<AudioClip>("Audio/"+clip)!=null,"existing effect retained: "+clip);
  Debug.Log("IF LIFE SINGLE DIE PASSED: 32 physical rolls, face/settling/network result, 1152 exact movement cases and original audio assets");
  PositionProgressSetup.Build();
 }
}
