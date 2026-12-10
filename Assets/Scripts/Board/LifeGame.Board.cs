using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// Board 기능의 게임 규칙
public partial class LifeGame {
    public const float RollDecisionSeconds=20f;
    public const float RollReservationLeadSeconds=3f;

    bool RollReservationEligible(int seat)=>s.running&&s.positionProgress&&UsesCoordinatedFinale&&
        !s.sequentialFinale&&s.players.Count==4&&seat>=0&&seat<s.players.Count&&
        s.players[seat].connected&&s.players[seat].positionRolls>0&&!s.players[seat].boardComplete&&
        !HasReachedBoardEnd(s.players[seat]);

    public bool HasRollReservation(int seat)=>RollReservationEligible(seat)&&(s.rollReservationMask&(1<<seat))!=0;

    public bool CanSetRollReservation(int seat,bool reserve){
        if(!RollReservationEligible(seat)||HasRollReservation(seat)==reserve)return false;
        return !reserve||(seat!=s.turn&&s.phase!="social"&&s.phase!="social-result");
    }

    public bool SetRollReservation(int seat,bool reserve){
        if(!CanSetRollReservation(seat,reserve))return false;
        if(reserve)s.rollReservationMask|=1<<seat;
        else ClearRollReservation(seat);
        return true;
    }

    public void ClearRollReservation(int seat){
        if(seat>=0&&seat<s.players.Count)s.rollReservationMask&=~(1<<seat);
    }

    public float RollReservationSecondsLeft=>Math.Max(0,s.remaining-(RollDecisionSeconds-RollReservationLeadSeconds));

    public bool RollReservationReady(float elapsed)=>s.phase=="roll"&&HasRollReservation(s.turn)&&
        s.itemPopupRemaining<=0&&RollReservationSecondsLeft<=elapsed;

    void BeginTurn() { if(s.positionProgress){BeginPositionTurn();return;} s.pendingLandingFollowup="";s.pendingLandingFollowupPlayer=-1;s.serial++;s.itemUsed=false;s.discount=false;s.remaining=20;s.result="";if(s.round==0){s.phase=s.stage>=2&&string.IsNullOrEmpty(Current.route)?"navigation-route":s.stage>=2&&string.IsNullOrEmpty(Current.careerId)?"career":"roll";s.card="";} else {Current.position=Ends[s.stage];Open(Major(Current));} }

    public void Roll(int first=0,int second=0) {
        if(s.phase!="roll"&&s.phase!="rolling")return;
        ClearRollReservation(s.turn);
        s.diceA=first==0?rng.Next(1,7):Math.Max(1,Math.Min(6,first));
        s.diceB=s.singleDie?0:second==0?rng.Next(1,7):Math.Max(1,Math.Min(6,second));
        s.dice=s.diceA+s.diceB;s.boardMoveFrom=Current.position;s.boardMoveTo=Current.position+s.dice;s.boardMovePlayer=s.turn;s.boardMoveSerial=s.serial;
        if(s.positionProgress){
            Current.position=Math.Min(s.boardMoveTo,BoardLayout.Count-1);
            Current.positionRolls++;
            OpenPositionArrival();
            return;
        }
        Current.position=BoardLayout.Wrap(s.boardMoveTo);QueueLandingFollowup();Open(General(Current));
    }

    public void Next() {
        if(s.phase!="result"||pendingItem>=0)return;
        s.choiceResultPending=false;
        if(s.positionProgress){NextPositionEvent();return;}
        if(OpenLandingFollowup())return;
        s.turn++;if(s.turn<s.players.Count){BeginTurn();return;}s.turn=0;
        if(s.round==0){s.round=1;BeginTurn();return;}
        if(s.stage==0||s.stage==2||s.stage==4){s.phase="social";s.card="C0"+(s.stage/2+1);s.votes=Enumerable.Repeat(-1,s.players.Count).ToArray();s.remaining=15;s.serial++;return;}
        AdvanceStage();
    }

    void AdvanceStage(){
        if(s.positionProgress){EndPositionTurn();return;}
        if(s.stage==2&&!s.turningDone){s.turn=0;s.serial++;BeginTurning();return;}
        if(s.stage==1||s.stage==3){s.rewardPlayers=Enumerable.Range(0,s.players.Count).ToList();NextStageReward();return;}FinishStage();
    }

    void NextStageReward(){
        while(s.rewardPlayers.Count>0){int index=s.rewardPlayers[0];s.rewardPlayers.RemoveAt(0);var p=s.players[index];int item=rng.Next(4);if(p.items.Count<3)p.items.Add(item);else{s.phase="reward";s.turn=index;s.pendingPlayer=p.name;pendingItem=item;s.remaining=20;s.serial++;return;}}
        FinishStage();
    }

    void FinishStage(){
        s.stage++;if(s.stage==6){s.stage=5;s.turn=0;OpenCompletion();return;}s.round=0;s.turn=0;foreach(var p in s.players)p.position=Starts[s.stage];BeginTurn();
    }
}
}
