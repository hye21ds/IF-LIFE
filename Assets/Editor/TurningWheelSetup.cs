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
  var wheel=IFLifeApp.TurningWheelBounds();
  foreach(float scale in new[]{.5f,.76f,1f,1.25f,2f})foreach(var offset in new[]{Vector3.zero,new Vector3(33,55,0),new Vector3(120,80,0)})for(int degree=0;degree<=1800;degree+=15){
   var canvas=Matrix4x4.TRS(offset,Quaternion.identity,Vector3.one*scale);var rotation=IFLifeApp.TurningRotationMatrix(canvas,wheel,degree);
   var center=new Vector3(wheel.center.x,wheel.center.y,0);var expected=canvas.MultiplyPoint3x4(center);
   if(Vector3.Distance(rotation.MultiplyPoint3x4(center),expected)>.003f)throw new Exception("Wheel center drifts with scale or letterboxing");
   for(int point=0;point<16;point++){float a=point*Mathf.PI/8;var edge=center+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*wheel.width*.5f;
    if(Mathf.Abs(Vector3.Distance(rotation.MultiplyPoint3x4(edge),expected)-wheel.width*.5f*scale)>.003f)throw new Exception("Wheel radius leaves frame");
   }
  }
  var pointer=IFLifeApp.BuildTurningPointer();try{if(pointer.GetPixel(0,0).a>.01f||pointer.GetPixel(63,0).a>.01f||pointer.GetPixel(32,95).a<.9f)throw new Exception("Pointer has opaque rectangular corners");}finally{UnityEngine.Object.DestroyImmediate(pointer);}
  var disk=IFLifeApp.BuildTurningDisk();try{if(disk.width!=1024||disk.GetPixel(0,0).a>.01f||disk.GetPixel(512,512).a<.9f)throw new Exception("Wheel alpha invalid");}finally{UnityEngine.Object.DestroyImmediate(disk);}
  Debug.Log("IF LIFE TURNING WHEEL CHECKS PASSED: live artwork, four results align with fixed pointer, monotonic slowdown, fixed center/radius across 5 scales and 3 viewport offsets, transparent circular disk");
 }
 public static void Build(){Tests();LandingEventSetup.Build();}
}
