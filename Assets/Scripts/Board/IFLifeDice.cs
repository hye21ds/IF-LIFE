using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D goldDiceArt,singleDiePreview;
    const float DiceResultDuration=1.25f;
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
    void EnsurePhysicalDice(){if(diceTable==null){diceTable=new PhysicalDiceTable(true,game.s.singleDie?1:2);diceTable.Impact=DiceImpactSound;}}
    void UpdatePhysicalDice(){
        if(game==null||!started)return;var s=game.s;
        if(!client&&s.phase=="roll"&&!qaMode&&!LocalDecisionPaused&&(s.remaining<=Time.unscaledDeltaTime||!game.Current.connected))BeginPhysicalRoll();
        if(s.phase=="rolling"){
            EnsurePhysicalDice();if(diceVisualSerial!=s.serial){diceVisualSerial=s.serial;diceTable.Throw(s.diceSeed);}diceAwaitingResult=true;
            diceTable.Advance(Time.unscaledDeltaTime);
            if(!client&&diceTable.Settled){
                s.dicePositionA=diceTable.Position(0);s.dicePositionB=diceTable.Count>1?diceTable.Position(1):Vector3.zero;s.diceRotationA=diceTable.Rotation(0);s.diceRotationB=diceTable.Count>1?diceTable.Rotation(1):Quaternion.identity;
                game.Roll(diceTable.First,diceTable.Second);diceAwaitingResult=false;diceResultUntil=Time.unscaledTime+DiceResultDuration;
            }
        }else if(client&&(s.phase=="choice"||s.phase=="result"||s.phase=="career"||s.phase=="navigation-route"||s.phase=="roulette"||s.phase=="roulette-result")&&s.diceA>0&&diceAwaitingResult){
            EnsurePhysicalDice();diceTable.ApplyResult(s.dicePositionA,s.diceRotationA,s.dicePositionB,s.diceRotationB);diceAwaitingResult=false;diceResultUntil=Time.unscaledTime+DiceResultDuration;
        }
        if(DiceVisible&&diceTable!=null)diceTable.Render();
    }
    void ResetPhysicalDice(){diceAwaitingResult=false;diceResultUntil=-100;diceVisualSerial=-1;diceTable?.Dispose();diceTable=null;}
    void GoldDice(Rect rect){if(game.s.singleDie){if(singleDiePreview==null)singleDiePreview=Resources.Load<Texture2D>("Dice/single-die-preview");if(singleDiePreview!=null){GUI.DrawTexture(rect,singleDiePreview,ScaleMode.ScaleToFit,true);return;}EnsurePhysicalDice();if(game.s.phase=="roll"){diceTable.ApplyResult(new Vector3(0,.55f,0),Quaternion.Euler(0,25,0),Vector3.zero,Quaternion.identity);diceTable.Render();}if(diceTable.Texture!=null)GUI.DrawTexture(rect,diceTable.Texture,ScaleMode.ScaleToFit,true);return;}if(goldDiceArt==null)goldDiceArt=Resources.Load<Texture2D>("Dice/dice-gold");if(goldDiceArt!=null)Crop(rect,goldDiceArt,new Rect(160,280,930,700));}

}
}


