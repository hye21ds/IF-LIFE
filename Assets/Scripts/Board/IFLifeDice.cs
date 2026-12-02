using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D goldDiceArt;
    int observedDiceSerial=-1,observedDiceTurn=-1,animatedDiceValue;
    float diceStartedAt=-100;
    const float DiceSpinSeconds=1.3f,DiceResultSeconds=1.15f;
    bool DiceVisible {get{return started&&Time.unscaledTime-diceStartedAt<DiceSpinSeconds+DiceResultSeconds;}}
    void ObserveDiceRoll(){
        if(game==null||!started){observedDiceSerial=-1;return;}
        var s=game.s;
        if(s.phase=="roll"){observedDiceSerial=s.serial;observedDiceTurn=s.turn;return;}
        if(s.phase=="choice"&&s.serial==observedDiceSerial&&s.turn==observedDiceTurn){
            animatedDiceValue=Mathf.Clamp(s.dice,1,6);diceStartedAt=Time.unscaledTime;observedDiceSerial=-1;
        }
    }
    void GoldDice(Rect rect){
        if(goldDiceArt==null)goldDiceArt=Resources.Load<Texture2D>("Dice/dice-gold");
        if(goldDiceArt!=null)Crop(rect,goldDiceArt,new Rect(160,280,930,700));else Dice(rect,5);
    }
    public static float DiceSpinAngle(float progress){progress=Mathf.Clamp01(progress);return 1080*(1-Mathf.Pow(1-progress,3));}
    public static float DiceBounce(float progress){progress=Mathf.Clamp01(progress);return Mathf.Abs(Mathf.Sin(progress*Mathf.PI*5))*(1-progress)*35;}
    void DiceAnimationScreen(){
        float elapsed=Time.unscaledTime-diceStartedAt;bool spinning=elapsed<DiceSpinSeconds;float t=Mathf.Clamp01(elapsed/DiceSpinSeconds);
        Fill(new Rect(0,0,1600,900),new Color(.015f,.025f,.055f,.80f));Frame(new Rect(410,150,780,600));
        Txt(new Rect(445,181,710,55),spinning?"행운의 주사위를 굴리는 중…":"이동 결과",32,gold,true,TextAnchor.MiddleCenter);
        float scale=spinning?1+Mathf.Sin(t*Mathf.PI)*.1f:1;
        Rect art=new Rect(800-200*scale,270-DiceBounce(t),400*scale,301*scale);
        var previous=GUI.matrix;var pivot=new Vector3(art.center.x,art.center.y,0);
        GUI.matrix=previous*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,spinning?DiceSpinAngle(t):0))*Matrix4x4.Translate(-pivot);
        GoldDice(art);GUI.matrix=previous;
        int face=spinning?1+Mathf.FloorToInt(elapsed*19)%6:animatedDiceValue;
        if(!spinning)Dice(new Rect(760,594,80,80),face);
        Txt(new Rect(465,680,670,40),spinning?"잠시만 기다려주세요":animatedDiceValue+"칸 이동 · 도착한 칸의 사건을 확인하세요",24,cream,true,TextAnchor.MiddleCenter);
    }
}
}
