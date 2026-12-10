using System;
using System.Linq;
using UnityEngine;
using IFLife;
public static class TurningWheelSetup {
 sealed class CountedTurningRandom : System.Random {
  public int Calls {get;private set;}
  public override int Next(int maxValue){Calls++;return Math.Min(3,maxValue-1);}
 }

 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}

 static LifeGame NewMatch(int count=2){
  var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
  var game=new LifeGame(content);
  for(int i=0;i<count;i++)game.Add("P"+i,i,0);
  return game;
 }

 static void CheckSharedTurning(){
  var game=NewMatch(4);
  var random=new CountedTurningRandom();
  game.rng=random;
  var state=game.s;
  state.phase="roulette";
  state.stage=2;
  state.players[1].stats=new[]{30,25,20,15,10};
  state.players[2].stats=new[]{26,20,20,20,10};
  game.SpinTurning();
  int drawn=state.turningIndex;
  string card=game.careers.turnings[drawn].id;
  Check(random.Calls==1&&state.turningResultSpin&&state.remaining==LifeGame.TurningSpinSeconds+LifeGame.TurningReadSeconds,"The first result must draw once and animate.");
  Check(state.players[0].stats.SequenceEqual(new[]{10,10,15,15,10}),"The first result must apply the drawn stats.");
  var firstSnapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(state));
  Check(firstSnapshot.turningResultSpin&&firstSnapshot.sharedTurningIndex==drawn,"First animation state must be sent to clients.");
  game.NextTurning();
  Check(state.turn==1&&state.phase=="roulette-result"&&!state.turningResultSpin&&state.remaining==LifeGame.TurningReadSeconds,"Later players must see the ready result.");
  Check(state.players[1].stats.SequenceEqual(new[]{30,25,20,15,10})&&state.players[1].history.Last().effect==LifeGame.Effect(new Choice{delta=new int[5]}),"The reused event must show the actual capped effect for each player.");
  game.SpinTurning();
  Check(random.Calls==1&&state.players[1].history.Count(h=>h.card==card)==1,"A repeated spin request must not draw or reapply.");
  game.NextTurning();
  Check(state.turn==2&&state.turningIndex==drawn&&state.players[2].stats.SequenceEqual(new[]{26,20,22,22,10}),"One shared event must have individual stat effects.");
  game.NextTurning();
  Check(state.turn==3&&!state.turningResultSpin&&state.players.All(player=>player.history.Count(h=>h.card==card)==1),"All four players must receive the effect once.");
  var laterSnapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(state));
  Check(!laterSnapshot.turningResultSpin&&laterSnapshot.sharedTurningIndex==drawn,"A later client must receive a settled wheel state.");
  state.phase="ending";
  Check(game.RetryMatch()&&game.s.sharedTurningIndex<0&&!game.s.turningResultSpin,"A rematch must clear the previous draw and its animation.");
  game.s.phase="roulette";
  int before= random.Calls;
  game.SpinTurning();
  Check(random.Calls==before+1&&game.s.turningResultSpin,"A rematch must draw and animate again.");

  var landing=NewMatch();
  landing.s.positionProgress=true;
  landing.s.singleDie=true;
  landing.s.phase="roll";
  landing.s.serial=45;
  landing.s.sharedTurningIndex=2;
  landing.Current.position=16;
  landing.Current.route="취업";
  landing.Current.careerId="JOB01";
  landing.Roll(1);
  Check(landing.Current.position==17&&landing.s.phase=="roulette-result","Entering stage four after the first draw must show the shared result.");
  Check(landing.s.serial==landing.s.boardMoveSerial,"The shared result must let the landing animation complete with the same serial.");
  string landingCard=landing.careers.turnings[2].id;
  landing.s.phase="roulette";
  landing.Current.personalTurningDone=false;
  landing.SpinTurning();
  Check(landing.Current.history.Count(h=>h.card==landingCard)==1&&landing.Current.stats[4]==15,"Revisiting the stage in practice must not award a second effect.");

  var timed=NewMatch();
  timed.s.running=true;
  timed.s.stage=2;
  timed.s.phase="roulette";
  timed.s.players[0].connected=false;
  timed.Tick(1);
  timed.Tick(1);
  Check(timed.s.turn==0&&timed.s.turningResultSpin,"A disconnected player's first spin must still be visible to the room.");
  timed.Tick(LifeGame.TurningSpinSeconds);
  Check(timed.s.turn==1&&timed.s.phase=="roulette-result"&&!timed.s.turningResultSpin,"The next player must get the common result after the timed first spin.");
 }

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
  CheckSharedTurning();
  Debug.Log("IF LIFE TURNING WHEEL CHECKS PASSED: fixed pointer and scaled disk; one animated draw, four personal effects, rematch reset, landing serial and duplicate protection");
 }
 public static void Build(){Tests();LandingEventSetup.Build();}
}
