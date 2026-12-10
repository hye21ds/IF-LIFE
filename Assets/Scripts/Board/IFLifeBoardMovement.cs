using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    const float BoardStepSeconds=.30f;
    const float QuickBoardStepSeconds=.17f;
    const float BoardLandingEffectSeconds=1.15f;
    int observedBoardMove=-1;bool boardWalkActive;float boardWalkStarted=-1;
    bool BoardMoving {get{return started&&game.s.boardMoveSerial>0&&game.s.boardMoveSerial==game.s.serial&&(observedBoardMove!=game.s.boardMoveSerial||boardWalkActive);}}
    int VisibleMoveDestination {get{return game.s.positionProgress?Mathf.Min(game.s.boardMoveTo,BoardLayout.Count-1):game.s.boardMoveTo;}}
    float BoardWalkElapsed=>boardWalkStarted<0?0:Time.unscaledTime-boardWalkStarted;
    float BoardWalkStepSeconds=>BoardWalkStepDuration(game.s);
    bool ShowsUpcomingBoardRoute=>game.s.phase=="roll"&&game.s.positionProgress&&(!network||me==game.s.turn);
    public static float BoardWalkStepDuration(Session state)=>LifeGame.UsesQuickBoardPacing(state,state.boardMovePlayer)
        ?QuickBoardStepSeconds:BoardStepSeconds;
    public static int BoardWalkStage(int from,int to,float elapsed,float stepSeconds=BoardStepSeconds){
        int steps=Mathf.FloorToInt(Mathf.Clamp(elapsed/stepSeconds,0,Mathf.Max(0,to-from)));
        return BoardLayout.StageAt(from+steps);
    }
    int BoardPositionStage {
        get {
            if(BoardMoving)return BoardWalkStage(game.s.boardMoveFrom,VisibleMoveDestination,BoardWalkElapsed,BoardWalkStepSeconds);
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
        if(BoardWalkElapsed>=Mathf.Max(0,VisibleMoveDestination-s.boardMoveFrom)*BoardWalkStepSeconds+.15f)boardWalkActive=false;
    }
    public static Vector2 BoardWalkPoint(int from,int to,float elapsed,Rect area,float stepSeconds=BoardStepSeconds){
        to=Mathf.Max(from,to);
        float step=Mathf.Clamp(elapsed/stepSeconds,0,to-from);int tile=from+Mathf.FloorToInt(step);
        float fraction=step-Mathf.Floor(step);Vector2 a=BoardScreenPoint(BoardLayout.Wrap(tile),area),b=BoardScreenPoint(BoardLayout.Wrap(Mathf.Min(tile+1,to)),area);
        Vector2 point=Vector2.Lerp(a,b,Mathf.SmoothStep(0,1,fraction));point.y-=Mathf.Sin(fraction*Mathf.PI)*10;return point;
    }
    Vector2 BoardPawnPoint(Player p,int index,Rect area){
        if(BoardMoving&&index==game.s.boardMovePlayer)return BoardWalkPoint(game.s.boardMoveFrom,VisibleMoveDestination,BoardWalkElapsed,area,BoardWalkStepSeconds);
        return BoardScreenPoint(p.position,area);
    }

    int VisibleTurnTile(){
        var s=game.s;
        if(s.phase=="social"||s.phase=="social-result"||s.phase=="retirement"||game.Current.boardComplete)return -1;
        if(!BoardMoving)return BoardLayout.Index(game.Current.position);
        int steps=Mathf.FloorToInt(Mathf.Clamp(BoardWalkElapsed/BoardWalkStepSeconds,0,Mathf.Max(0,VisibleMoveDestination-s.boardMoveFrom)));
        return BoardLayout.Wrap(s.boardMoveFrom+steps);
    }

    void DrawBoardRouteGuide(Rect area,int currentTile){
        if(Event.current.type!=EventType.Repaint||currentTile<0)return;
        var s=game.s;
        bool moving=BoardMoving;
        if(!moving&&!ShowsUpcomingBoardRoute)return;
        int start=moving?s.boardMoveFrom:currentTile;
        int end=moving?VisibleMoveDestination:Mathf.Min(BoardLayout.Count-1,start+6);
        if(end<=start)return;

        var guideColor=moving?gold:new Color(.59f,.94f,.91f);
        float travelled=moving?BoardWalkElapsed/BoardWalkStepSeconds:0;
        Vector2 previous=BoardGuidePoint(area,start);
        for(int tile=start+1;tile<=end;tile++){
            Vector2 point=BoardGuidePoint(area,tile);
            DrawBoardGuideSegment(previous,point,guideColor,moving?Mathf.Clamp01(travelled-(tile-start-1)):1);
            previous=point;
        }
        for(int tile=start+1;tile<=end;tile++){
            Vector2 point=BoardGuidePoint(area,tile);
            bool reached=moving&&tile-start<=travelled;
            if(reached&&!reduceMotion)Circle(point.x,point.y,17,new Color(guideColor.r,guideColor.g,guideColor.b,.28f));
            Circle(point.x,point.y,13,reached?cream:guideColor);
            Circle(point.x,point.y,11,navy);
            OneLine(new Rect(point.x-11,point.y-11,22,22),(tile-start).ToString(),17,reached?guideColor:cream,true,TextAnchor.MiddleCenter);
        }
    }

    Vector2 BoardGuidePoint(Rect area,int tile){
        Vector2 point=BoardScreenPoint(BoardLayout.Wrap(tile),area);
        return point+(area.center-point).normalized*27;
    }

    void DrawBoardGuideSegment(Vector2 from,Vector2 to,Color color,float travelled){
        int gaps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)/7));
        for(int i=1;i<gaps;i++){
            float segment=(float)i/gaps;
            Vector2 point=Vector2.Lerp(from,to,segment);
            bool reached=segment<=travelled;
            Circle(point.x,point.y,3,navy);
            Circle(point.x,point.y,reached?2.1f:1.5f,new Color(color.r,color.g,color.b,reached?1:.57f));
        }
    }

    bool TryBoardLandingEffect(out int tile,out float progress){
        var s=game.s;
        int destination=VisibleMoveDestination;
        tile=BoardLayout.Wrap(destination);
        int distance=destination-s.boardMoveFrom;
        if(distance<=0||s.boardMoveSerial<=0||s.boardMoveSerial!=s.serial||observedBoardMove!=s.boardMoveSerial||
            boardWalkStarted<0||DiceVisible){
            progress=0;
            return false;
        }
        float elapsed=BoardWalkElapsed-distance*BoardWalkStepSeconds;
        progress=elapsed/BoardLandingEffectSeconds;
        return progress>=0&&progress<1;
    }

    Color BoardLandingAccent(int tile)=>BoardLayout.IsWarning(tile)?new Color(1f,.60f,.30f):new Color(1f,.83f,.44f);

    void DrawBoardLandingEffect(Rect area,int tile,float progress){
        if(reduceMotion||Event.current.type!=EventType.Repaint)return;
        Vector2 center=BoardScreenPoint(tile,area);
        Color color=BoardLandingAccent(tile);
        float expansion=1-(1-progress)*(1-progress);
        float opacity=Mathf.SmoothStep(0,1,progress*9)*(1-progress);
        float radius=Mathf.Lerp(26,64,expansion);
        for(int i=0;i<30;i++){
            float angle=i*2*Mathf.PI/30;
            var point=center+new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.49f);
            if(area.Contains(point))Circle(point.x,point.y,2.6f-progress,new Color(color.r,color.g,color.b,opacity*.8f));
        }
        for(int i=0;i<8;i++){
            float angle=(i+.38f)*2*Mathf.PI/8;
            var point=center+new Vector2(Mathf.Cos(angle)*radius*1.23f,Mathf.Sin(angle)*radius*.68f-9*expansion);
            if(area.Contains(point))DrawMotionGlint(point,Mathf.Lerp(5,2,progress),color,opacity*.87f);
        }
    }

    void DrawMotionGlint(Vector2 point,float length,Color color,float opacity){
        color.a=opacity;
        Fill(new Rect(point.x-.7f,point.y-length*.72f,1.4f,length*1.44f),color);
        Fill(new Rect(point.x-length*.59f,point.y-.7f,length*1.18f,1.4f),color);
        Circle(point.x,point.y,1.4f,new Color(1f,.95f,.78f,opacity));
    }

    string BoardMoveLabel(){
        var s=game.s;
        if(s.boardMoveTo<=s.boardMoveFrom||s.boardMovePlayer!=s.turn||s.phase=="roll"||s.phase=="rolling"||s.phase=="social"||s.phase=="social-result")return "";
        int tile=BoardLayout.Index(VisibleMoveDestination);
        string destination=tile+"번 "+BoardLayout.Names[tile];
        return s.boardMoveFrom+"번 → "+destination;
    }
    void BoardMovementPanel(){
        var s=game.s;int distance=VisibleMoveDestination-s.boardMoveFrom;
        int done=Mathf.Clamp(Mathf.FloorToInt(BoardWalkElapsed/BoardWalkStepSeconds),0,distance);
        Frame(new Rect(1140,138,448,576),true);
        OneLine(new Rect(1160,215,408,57),"목적지 · "+BoardLayout.Names[BoardLayout.Index(VisibleMoveDestination)],29,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(1160,320,408,70),done+" / "+distance+"칸",38,ink,true,TextAnchor.MiddleCenter);
        string arrival=s.negativeCard.Length>0||s.card==LifeGame.BoardItemEventCard?"도착한 칸의 이벤트 결과를 확인합니다.":
            s.phase=="career"?"새 단계에서 직업을 고릅니다.":
            s.phase=="roulette"||s.phase=="roulette-result"?"이 판의 공통 전환점을 확인합니다.":
            s.card=="B02"?"새 단계에서 진로를 고릅니다.":
            s.card=="G131"?(game.UsesCoordinatedFinale?"전원이 완주하면 문화제와 노후 설계가 열립니다.":"마지막 칸에서 노후 설계를 합니다."):
            s.card=="B12"?"마지막 칸에서 회고 주제를 고릅니다.":
            s.phase=="choice"?"다음 이야기가 열립니다.":
            VisibleMoveDestination>=BoardLayout.Count-1?"모두 준비되면 마지막 공동 활동이 열립니다.":"이동을 마치고 다음 차례를 확인합니다.";
        Txt(new Rect(1173,425,382,100),BoardMoveLabel()+"\n"+arrival,21,ink,false,TextAnchor.MiddleCenter);
        if(s.positionProgress&&s.boardMoveTo>=BoardLayout.Count)
            OneLine(new Rect(1173,525,382,29),"주사위 눈이 남아도 마지막 칸에 멈춥니다.",18,ink,true,TextAnchor.MiddleCenter);
        Frame(new Rect(1170,574,388,26));Fill(new Rect(1175,579,378*(distance==0?1:Mathf.Clamp01(done/(float)distance)),16),gold);
    }
}
}
