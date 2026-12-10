using System;
using IFLife;
using UnityEngine;
public static class BinaryDiceSetup {
 static void Check(bool ok,string msg){if(!ok)throw new Exception("BINARY DICE: "+msg);}
 public static void Tests(){
  // Independent label flips give the exact 1:2:1 distribution for ANY physical result pair.
  for(int a=1;a<=6;a++)for(int b=1;b<=6;b++){
   int[] counts=new int[5];for(int flipA=0;flipA<2;flipA++)for(int flipB=0;flipB<2;flipB++)counts[PhysicalDiceTable.BinaryFace(a,flipA)+PhysicalDiceTable.BinaryFace(b,flipB)]++;
   Check(counts[2]==1&&counts[3]==2&&counts[4]==1,"exact probability for every physical orientation");
  }
  var g=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));g.Add("A",0,0);g.Add("B",1,1);g.rng=new System.Random(9281);int[] totals=new int[5];
  for(int n=0;n<100000;n++){g.s.phase="roll";g.s.stage=0;g.Current.position=0;g.Roll();Check(g.s.diceA>=1&&g.s.diceA<=2&&g.s.diceB>=1&&g.s.diceB<=2,"faces limited to 1/2");totals[g.s.dice]++;}
  Check(Math.Abs(totals[2]/100000f-.25f)<.01f&&Math.Abs(totals[3]/100000f-.5f)<.01f&&Math.Abs(totals[4]/100000f-.25f)<.01f,"100k distribution");
  for(int flipA=0;flipA<2;flipA++)for(int flipB=0;flipB<2;flipB++)using(var table=new PhysicalDiceTable(false)){
   table.Throw(43,flipA,flipB);for(int i=0;i<900&&!table.Settled;i++)table.Step();Check(table.Settled,"real physical settling");
   Check(table.First==PhysicalDiceTable.BinaryFace(PhysicalDiceTable.UpperFace(table.Rotation(0)),flipA)&&table.Second==PhysicalDiceTable.BinaryFace(PhysicalDiceTable.UpperFace(table.Rotation(1)),flipB),"visible top faces equal results");
   using(var client=new PhysicalDiceTable(false)){client.Throw(43,flipA,flipB);client.ApplyResult(table.Position(0),table.Rotation(0),table.Position(1),table.Rotation(1));Check(client.First==table.First&&client.Second==table.Second,"client physical result matches");}
  }
  Debug.Log("IF LIFE BINARY DICE CHECKS PASSED: exact 25/50/25 for all orientations, 100k totals "+totals[2]+"/"+totals[3]+"/"+totals[4]+", live top-face agreement, client results");
 }
 public static void Build(){Tests();LandingEventSetup.Build();}
}
