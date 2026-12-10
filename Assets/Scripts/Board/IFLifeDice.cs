using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D goldDiceArt,singleDiePreview;
    const float DiceResultDuration=1.25f;
    const float QuickDiceResultDuration=.56f;
    const float QuickDiceSimulationRate=2.15f;
    const float MissedDiceReplayDuration=.28f;
    PhysicalDiceTable diceTable;
    int diceVisualSerial=-1;
    float diceResultUntil=-100,diceReplayUntil=-100;
    bool diceAwaitingResult,quickDicePresentation,diceResultPoseReady;
    bool DiceVisible {get{return started&&(game.s.phase=="rolling"||diceAwaitingResult||Time.unscaledTime<diceResultUntil);}}
    void BeginPhysicalRoll(){
        if(game.s.phase!="roll"||DiceVisible||ItemPopupVisible)return;
        game.ClearRollReservation(game.s.turn);
        game.s.diceSeed=Random.Range(1,int.MaxValue);game.s.phase="rolling";game.s.remaining=20;
        StartDicePresentation();
        if(network&&!client)BroadcastNetworkState();
    }
    bool TryStartReservedRoll(float elapsed){
        if(!network||client||!started||qaMode||DiceVisible||BoardMoving||CharacterGrowthVisible||
           !game.RollReservationReady(elapsed))return false;
        BeginPhysicalRoll();
        return true;
    }
    void EnsurePhysicalDice(){if(diceTable==null){diceTable=new PhysicalDiceTable(true,game.s.singleDie?1:2);diceTable.Impact=DiceImpactSound;}}
    void StartDicePresentation(){
        var s=game.s;
        EnsurePhysicalDice();
        diceVisualSerial=s.serial;
        quickDicePresentation=s.positionProgress&&game.Current.positionRolls>0;
        diceReplayUntil=-100;
        diceAwaitingResult=true;
        diceResultPoseReady=false;
        diceTable.Throw(s.diceSeed);
    }
    void ShowDiceResult(bool hasPose){
        diceAwaitingResult=false;
        diceResultPoseReady=hasPose;
        diceReplayUntil=-100;
        diceResultUntil=Time.unscaledTime+(quickDicePresentation?QuickDiceResultDuration:DiceResultDuration);
    }
    void UpdatePhysicalDice(){
        if(game==null||!started)return;var s=game.s;
        if(!client&&s.phase=="roll"&&!qaMode&&!LocalDecisionPaused&&(s.remaining<=Time.unscaledDeltaTime||!game.Current.connected))BeginPhysicalRoll();
        if(s.phase=="rolling"){
            if(!diceAwaitingResult||diceVisualSerial!=s.serial)StartDicePresentation();
            // Preserve the deployed fixed physics step and seeded throw, and fit more steps into each later frame.
            diceTable.Advance(Time.unscaledDeltaTime*(quickDicePresentation?QuickDiceSimulationRate:1f));
            if(!client&&diceTable.Settled){
                s.dicePositionA=diceTable.Position(0);s.dicePositionB=diceTable.Count>1?diceTable.Position(1):Vector3.zero;s.diceRotationA=diceTable.Rotation(0);s.diceRotationB=diceTable.Count>1?diceTable.Rotation(1):Quaternion.identity;
                game.Roll(diceTable.First,diceTable.Second);
                ShowDiceResult(hasPose:true);
            }
        }else if(client)UpdateRemoteDiceResult(s);
        if(DiceVisible&&diceTable!=null&&(diceAwaitingResult||diceResultPoseReady))
            diceTable.Render(closeUp:quickDicePresentation);
    }

    void UpdateRemoteDiceResult(Session s){
        bool currentMove=s.boardMoveSerial>0&&s.boardMoveSerial==s.serial;
        bool missedRolling=currentMove&&s.boardMoveSerial!=diceVisualSerial;
        if(!currentMove||s.diceA<=0||(!missedRolling&&!diceAwaitingResult)){
            diceAwaitingResult=false;
            diceReplayUntil=-100;
            return;
        }
        if(missedRolling){
            int player=s.boardMovePlayer;
            quickDicePresentation=s.positionProgress&&player>=0&&player<s.players.Count&&s.players[player].positionRolls>1;
            diceVisualSerial=s.boardMoveSerial;
            if(s.diceSeed>0){
                // A guest that missed the start can still see a short throw before the host's result.
                EnsurePhysicalDice();
                diceTable.Throw(s.diceSeed);
                diceAwaitingResult=true;
                diceReplayUntil=Time.unscaledTime+MissedDiceReplayDuration;
                boardWalkStarted=-1;
            }
        }
        if(Time.unscaledTime<diceReplayUntil){
            diceTable.Advance(Time.unscaledDeltaTime*QuickDiceSimulationRate);
            return;
        }
        bool hasPose=Quaternion.Dot(s.diceRotationA,s.diceRotationA)>.5f&&
            (s.diceB==0||Quaternion.Dot(s.diceRotationB,s.diceRotationB)>.5f);
        if(hasPose){
            EnsurePhysicalDice();
            diceTable.ApplyResult(s.dicePositionA,s.diceRotationA,s.dicePositionB,s.diceRotationB);
        }
        ShowDiceResult(hasPose);
    }
    void ResetPhysicalDice(){quickDicePresentation=diceAwaitingResult=diceResultPoseReady=false;diceResultUntil=diceReplayUntil=-100;diceVisualSerial=-1;diceTable?.Dispose();diceTable=null;}
    void GoldDice(Rect rect){if(game.s.singleDie){if(singleDiePreview==null)singleDiePreview=Resources.Load<Texture2D>("Dice/single-die-preview");if(singleDiePreview!=null){GUI.DrawTexture(rect,singleDiePreview,ScaleMode.ScaleToFit,true);return;}EnsurePhysicalDice();if(game.s.phase=="roll"){diceTable.ApplyResult(new Vector3(0,.55f,0),Quaternion.Euler(0,25,0),Vector3.zero,Quaternion.identity);diceTable.Render();}if(diceTable.Texture!=null)GUI.DrawTexture(rect,diceTable.Texture,ScaleMode.ScaleToFit,true);return;}if(goldDiceArt==null)goldDiceArt=Resources.Load<Texture2D>("Dice/dice-gold");if(goldDiceArt!=null)Crop(rect,goldDiceArt,new Rect(160,280,930,700));}

}
}


