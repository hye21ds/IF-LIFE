using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D goldDiceArt;
    PhysicalDiceTable diceTable;
    int diceVisualSerial=-1;
    float diceResultUntil=-100;
    bool diceAwaitingResult;
    bool DiceVisible {get{return started&&(game.s.phase=="rolling"||diceAwaitingResult||Time.unscaledTime<diceResultUntil);}}
    void BeginPhysicalRoll(){
        if(game.s.phase!="roll"||DiceVisible||ItemPopupVisible)return;
        game.s.diceSeed=Random.Range(1,int.MaxValue);game.s.phase="rolling";game.s.remaining=20;
        diceAwaitingResult=true;EnsurePhysicalDice();diceVisualSerial=game.s.serial;diceTable.Throw(game.s.diceSeed);
    }
    void EnsurePhysicalDice(){if(diceTable==null)diceTable=new PhysicalDiceTable();}
    void UpdatePhysicalDice(){
        if(game==null||!started)return;var s=game.s;
        if(!client&&s.phase=="roll"&&!qaMode&&(s.remaining<=Time.unscaledDeltaTime||!game.Current.connected))BeginPhysicalRoll();
        if(s.phase=="rolling"){
            EnsurePhysicalDice();if(diceVisualSerial!=s.serial){diceVisualSerial=s.serial;diceTable.Throw(s.diceSeed);}diceAwaitingResult=true;
            diceTable.Advance(Time.unscaledDeltaTime);
            if(!client&&diceTable.Settled){
                s.dicePositionA=diceTable.Position(0);s.dicePositionB=diceTable.Position(1);s.diceRotationA=diceTable.Rotation(0);s.diceRotationB=diceTable.Rotation(1);
                game.Roll(diceTable.First,diceTable.Second);diceAwaitingResult=false;diceResultUntil=Time.unscaledTime+1.7f;
            }
        }else if(client&&s.phase=="choice"&&s.diceA>0&&diceAwaitingResult){
            EnsurePhysicalDice();diceTable.ApplyResult(s.dicePositionA,s.diceRotationA,s.dicePositionB,s.diceRotationB);diceAwaitingResult=false;diceResultUntil=Time.unscaledTime+1.7f;
        }
        if(DiceVisible&&diceTable!=null)diceTable.Render();
    }
    void ResetPhysicalDice(){diceAwaitingResult=false;diceResultUntil=-100;diceVisualSerial=-1;diceTable?.Dispose();diceTable=null;}
    void GoldDice(Rect rect){if(goldDiceArt==null)goldDiceArt=Resources.Load<Texture2D>("Dice/dice-gold");if(goldDiceArt!=null)Crop(rect,goldDiceArt,new Rect(160,280,930,700));}
    void DiceAnimationScreen(){
        bool rolling=game.s.phase=="rolling"||diceAwaitingResult;
        Fill(new Rect(0,0,1600,900),new Color(.015f,.025f,.055f,.83f));Frame(new Rect(350,120,900,660));
        Txt(new Rect(395,151,810,55),rolling?"두 개의 주사위를 굴리는 중…":"두 주사위의 결과",31,gold,true,TextAnchor.MiddleCenter);
        if(diceTable!=null&&diceTable.Texture!=null)GUI.DrawTexture(new Rect(440,220,720,480),diceTable.Texture,ScaleMode.StretchToFill,false);
        if(!rolling)Txt(new Rect(410,676,780,44),game.s.diceA+" + "+game.s.diceB+" = "+game.s.dice+"  ·  이동 주사위 합계",28,cream,true,TextAnchor.MiddleCenter);
        else Txt(new Rect(410,716,780,33),"바닥에 닿아 완전히 멈추면 결과가 결정됩니다",20,cream,false,TextAnchor.MiddleCenter);
    }
}
}

