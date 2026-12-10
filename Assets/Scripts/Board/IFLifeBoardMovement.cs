using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    const float BoardStepSeconds=.30f;
    int observedBoardMove=-1;bool boardWalkActive;float boardWalkStarted=-1;
    bool BoardMoving {get{return started&&game.s.boardMoveSerial>0&&game.s.boardMoveSerial==game.s.serial&&(observedBoardMove!=game.s.boardMoveSerial||boardWalkActive);}}
    int VisibleMoveDestination {get{return game.s.positionProgress?Mathf.Min(game.s.boardMoveTo,BoardLayout.Count-1):game.s.boardMoveTo;}}
    public static int BoardWalkStage(int from,int to,float elapsed){
        int steps=Mathf.FloorToInt(Mathf.Clamp(elapsed/BoardStepSeconds,0,Mathf.Max(0,to-from)));
        return BoardLayout.StageAt(from+steps);
    }
    int BoardPositionStage {
        get {
            if(BoardMoving)return BoardWalkStage(game.s.boardMoveFrom,VisibleMoveDestination,boardWalkStarted<0?0:Time.unscaledTime-boardWalkStarted);
            if(game.s.positionProgress&&game.s.players.Count>0)return game.StageOf(game.Current);
            return game.s.players.Count>0?BoardLayout.StageAt(game.Current.position):game.s.stage;
        }
    }
    void UpdateBoardMovement(){
        var s=game.s;
        if(!started||s.phase=="lobby"||s.boardMoveSerial<=0){observedBoardMove=-1;boardWalkActive=false;boardWalkStarted=-1;return;}
        if(s.boardMoveSerial!=s.serial){boardWalkActive=false;return;}
        if(observedBoardMove!=s.boardMoveSerial){observedBoardMove=s.boardMoveSerial;boardWalkActive=true;boardWalkStarted=-1;}
        if(!boardWalkActive||DiceVisible)return;
        if(boardWalkStarted<0)boardWalkStarted=Time.unscaledTime;
        if(Time.unscaledTime-boardWalkStarted>=Mathf.Max(0,VisibleMoveDestination-s.boardMoveFrom)*BoardStepSeconds+.15f)boardWalkActive=false;
    }
    public static Vector2 BoardWalkPoint(int from,int to,float elapsed,Rect area){
        to=Mathf.Max(from,to);
        float step=Mathf.Clamp(elapsed/BoardStepSeconds,0,to-from);int tile=from+Mathf.FloorToInt(step);
        float fraction=step-Mathf.Floor(step);Vector2 a=BoardScreenPoint(BoardLayout.Wrap(tile),area),b=BoardScreenPoint(BoardLayout.Wrap(Mathf.Min(tile+1,to)),area);
        Vector2 point=Vector2.Lerp(a,b,Mathf.SmoothStep(0,1,fraction));point.y-=Mathf.Sin(fraction*Mathf.PI)*10;return point;
    }
    Vector2 BoardPawnPoint(Player p,int index,Rect area){
        if(BoardMoving&&index==game.s.boardMovePlayer)return BoardWalkPoint(game.s.boardMoveFrom,VisibleMoveDestination,boardWalkStarted<0?0:Time.unscaledTime-boardWalkStarted,area);
        return BoardScreenPoint(p.position,area);
    }
    string BoardMoveLabel(){
        var s=game.s;
        if(s.boardMoveTo<=s.boardMoveFrom||s.boardMovePlayer!=s.turn||s.phase=="roll"||s.phase=="rolling"||s.phase=="social"||s.phase=="social-result")return "";
        string destination=s.positionProgress&&s.boardMoveTo>=BoardLayout.Count?"완주":BoardLayout.Index(VisibleMoveDestination)+"번 칸";
        return game.Current.name+" · "+s.boardMoveFrom+"번 → "+destination+" · 주사위 "+s.dice;
    }
    void BoardMovementPanel(){
        var s=game.s;int distance=VisibleMoveDestination-s.boardMoveFrom;
        int done=boardWalkStarted<0?0:Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime-boardWalkStarted)/BoardStepSeconds),0,distance);
        Frame(new Rect(1140,138,448,576),true);OneLine(new Rect(1160,215,408,57),game.Current.name+" 이동 중",30,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(1160,320,408,70),done+" / "+distance+"칸",38,ink,true,TextAnchor.MiddleCenter);
        Txt(new Rect(1173,425,382,100),BoardMoveLabel()+"\n도착하면 이야기가 열립니다.",21,ink,false,TextAnchor.MiddleCenter);
        Frame(new Rect(1170,574,388,26));Fill(new Rect(1175,579,378*(distance==0?1:Mathf.Clamp01(done/(float)distance)),16),gold);
    }
}
}
