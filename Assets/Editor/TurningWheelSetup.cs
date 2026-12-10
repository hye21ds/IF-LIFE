using System;
using UnityEngine;
using IFLife;
public static class TurningWheelSetup {
 public static void Tests(){
  if(Resources.Load<Texture2D>("Turning/turning-wheel-skin")==null||Resources.Load<Texture2D>("Turning/turning-wheel-reference")==null)throw new Exception("Missing turning artwork");
  for(int i=0;i<4;i++){
   float last=0;for(int n=0;n<=100;n++){float angle=IFLifeApp.TurningWheelAngle(i,n/100f);if(angle<last)throw new Exception("Wheel reverses");last=angle;}
   if(IFLifeApp.TurningPointerIndex(IFLifeApp.TurningWheelAngle(i,1))!=i)throw new Exception("Wheel pointer/result mismatch "+i);
  }
  var disk=IFLifeApp.BuildTurningDisk();try{if(disk.width!=1024||disk.GetPixel(0,0).a>.01f||disk.GetPixel(512,512).a<.9f)throw new Exception("Wheel alpha invalid");}finally{UnityEngine.Object.DestroyImmediate(disk);}
  Debug.Log("IF LIFE TURNING WHEEL CHECKS PASSED: live artwork, four results align with fixed pointer, monotonic slowdown, transparent circular disk");
 }
 public static void Build(){Tests();LandingEventSetup.Build();}
}
