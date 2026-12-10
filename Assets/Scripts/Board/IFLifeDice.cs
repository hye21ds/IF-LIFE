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
        game.s.diceSeed=Random.Range(1,int.MaxValue);game.s.diceFlipA=game.rng.Next(2);game.s.diceFlipB=game.rng.Next(2);game.s.phase="rolling";game.s.remaining=20;
        diceAwaitingResult=true;EnsurePhysicalDice();diceVisualSerial=game.s.serial;diceTable.Throw(game.s.diceSeed,game.s.diceFlipA,game.s.diceFlipB);
    }
    void EnsurePhysicalDice(){if(diceTable==null){diceTable=new PhysicalDiceTable();diceTable.Impact=DiceImpactSound;}}
    void UpdatePhysicalDice(){
        if(game==null||!started)return;var s=game.s;
        if(!client&&s.phase=="roll"&&!qaMode&&(s.remaining<=Time.unscaledDeltaTime||!game.Current.connected))BeginPhysicalRoll();
        if(s.phase=="rolling"){
            EnsurePhysicalDice();if(diceVisualSerial!=s.serial){diceVisualSerial=s.serial;diceTable.Throw(s.diceSeed,s.diceFlipA,s.diceFlipB);}diceAwaitingResult=true;
            diceTable.Advance(Time.unscaledDeltaTime);
            if(!client&&diceTable.Settled){
                s.dicePositionA=diceTable.Position(0);s.dicePositionB=diceTable.Position(1);s.diceRotationA=diceTable.Rotation(0);s.diceRotationB=diceTable.Rotation(1);
                game.Roll(diceTable.First,diceTable.Second);diceAwaitingResult=false;diceResultUntil=Time.unscaledTime+2.4f;
            }
        }else if(client&&(s.phase=="choice"||s.phase=="result")&&s.diceA>0&&diceAwaitingResult){
            EnsurePhysicalDice();diceTable.ApplyResult(s.dicePositionA,s.diceRotationA,s.dicePositionB,s.diceRotationB);diceAwaitingResult=false;diceResultUntil=Time.unscaledTime+2.4f;
        }
        if(DiceVisible&&diceTable!=null)diceTable.Render();
    }
    void ResetPhysicalDice(){diceAwaitingResult=false;diceResultUntil=-100;diceVisualSerial=-1;diceTable?.Dispose();diceTable=null;}
    void GoldDice(Rect rect){if(goldDiceArt==null)goldDiceArt=Resources.Load<Texture2D>("Dice/dice-gold");if(goldDiceArt!=null)Crop(rect,goldDiceArt,new Rect(160,280,930,700));}

}
}


