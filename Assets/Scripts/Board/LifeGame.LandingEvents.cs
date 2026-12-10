using System.Linq;
namespace IFLife {
public partial class LifeGame {
    void QueueLandingFollowup(){
        s.pendingLandingFollowup="";s.pendingLandingFollowupPlayer=-1;
        if((s.positionProgress?s.stage<1:s.stage!=1)||s.round!=0||string.IsNullOrEmpty(Current.vacation)||Current.history.Any(h=>h.card=="G04"||h.card=="G05"||h.card=="G06"))return;
        string id=Current.vacation=="근무"?"G05":Current.vacation=="여행"?"G06":"G04";
        if(s.positionProgress&&Current.pendingPositionStories.Contains(id))return;
        s.pendingLandingFollowup=id;s.pendingLandingFollowupPlayer=s.turn;
    }
    bool OpenLandingFollowup(){
        if(string.IsNullOrEmpty(s.pendingLandingFollowup)||s.pendingLandingFollowupPlayer!=s.turn)return false;
        string id=s.pendingLandingFollowup;s.pendingLandingFollowup="";s.pendingLandingFollowupPlayer=-1;
        if((s.positionProgress?s.stage<1:s.stage!=1)||s.round!=0||Current.history.Any(h=>h.card==id))return false;
        s.serial++;s.boardMoveSerial=0;Open(id);return true;
    }
}
}
