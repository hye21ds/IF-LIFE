using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    // New matches use each pawn's region; old sessions retain their original scheduler.
    public bool StartPositionGame(){if(s.phase!="lobby"||s.players.Count<2||s.players.Any(p=>!p.ready))return false;s.singleDie=true;s.positionProgress=true;return Start();}
    public int StageOf(Player p){return s.positionProgress?(p.boardComplete||p.furthestBoardStage>=5?5:BoardLayout.StageAt(p.position)):s.stage;}
    bool HasRecord(string id){return Current.history.Any(h=>h.card==id);}
    void BeginPositionTurn(){
        s.stage=StageOf(Current);s.round=0;s.serial++;s.itemUsed=false;s.discount=false;s.remaining=20;s.result="";s.card="";s.boardMoveSerial=0;
        s.positionLanding=false;s.positionLandingCard="";s.pendingLandingFollowup="";s.pendingLandingFollowupPlayer=-1;s.positionPrelude=false;
        if(s.stage==0&&!HasRecord("B01")){s.positionPrelude=true;Open("B01");return;}
        s.phase=s.stage>=1&&string.IsNullOrEmpty(Current.route)?"navigation-route":s.stage>=2&&string.IsNullOrEmpty(Current.careerId)?"career":"roll";
    }
    void OpenPositionArrival(){
        s.stage=s.boardMoveTo>=BoardLayout.Count?5:BoardLayout.StageAt(Current.position);
        Current.furthestBoardStage=Math.Max(Current.furthestBoardStage,s.stage);
        // Crossing START completes retirement, rather than starting university again.
        s.positionLanding=true;s.positionLandingCard=s.boardMoveTo>=BoardLayout.Count?"":"pending";
        if(s.positionLandingCard!="")s.positionLandingCard=General(Current);
        QueueLandingFollowup();ContinuePositionLanding();
    }
    void ContinuePositionLanding(){
        if(s.stage>=1&&string.IsNullOrEmpty(Current.route)){Open("B02");return;}
        if(s.stage>=2&&string.IsNullOrEmpty(Current.careerId)){s.phase="career";s.remaining=20;return;}
        if(s.stage>=3&&!Current.personalTurningDone){s.phase="roulette";s.remaining=20;return;}
        if(!string.IsNullOrEmpty(s.positionLandingCard)){string id=s.positionLandingCard;s.positionLandingCard="";Open(id);return;}
        if(OpenLandingFollowup())return;
        // Keep career consequences even when a large roll crosses an entire region.
        for(int stage=2;stage<=Math.Min(4,s.stage);stage++){
            string id="J_"+Current.careerId+"_"+stage;
            if(!HasRecord(id)){s.round=1;Open(id);return;}
        }
        if(s.stage==5&&!HasRecord("B12")){s.round=1;Open("B12");return;}
        s.positionLanding=false;
        if(s.stage==5)Current.boardComplete=true;
        EndPositionTurn();
    }
    void NextPositionEvent(){
        if(s.positionPrelude){s.positionPrelude=false;s.serial++;s.boardMoveSerial=0;s.phase="roll";s.card="";s.remaining=20;return;}
        if(s.positionLanding){s.serial++;s.boardMoveSerial=0;ContinuePositionLanding();return;}
        EndPositionTurn();
    }
    void EndPositionTurn(){
        for(int community=0;community<3;community++){
            int flag=1<<community;
            if((s.positionSocialMask&flag)==0&&s.players.All(p=>p.furthestBoardStage>=community*2)){
                s.positionSocialMask|=flag;s.phase="social";s.card="C0"+(community+1);s.votes=Enumerable.Repeat(-1,s.players.Count).ToArray();s.remaining=15;s.serial++;return;
            }
        }
        AdvancePositionTurn();
    }
    void AdvancePositionTurn(){
        if(s.players.All(p=>p.boardComplete)){s.stage=5;s.turn=0;s.turningDone=true;OpenCompletion();return;}
        do{s.turn++;if(s.turn>=s.players.Count){s.turn=0;s.positionRound++;}}while(s.players[s.turn].boardComplete);
        BeginPositionTurn();
    }
}
}
