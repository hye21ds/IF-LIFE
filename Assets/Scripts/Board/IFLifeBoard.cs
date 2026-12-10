using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 도시 보드, 말 위치, 단계와 주사위 표시
public partial class IFLifeApp {


    // Crop decorative margins, not playable tiles. Rendering and pawns share this transform.
    public static readonly Rect BoardCrop=new Rect(10,70,1415,835);
    public static Vector2 BoardScreenPoint(int position,Rect target){
        Vector2 p=BoardLayout.Centres[BoardLayout.Index(position)];
        return new Vector2(target.x+(p.x*BoardLayout.SourceWidth-BoardCrop.x)/BoardCrop.width*target.width,target.y+(p.y*BoardLayout.SourceHeight-BoardCrop.y)/BoardCrop.height*target.height);
    }
    void BoardArtCrop(Rect target){if(boardArt!=null)GUI.DrawTextureWithTexCoords(target,boardArt,new Rect(BoardCrop.x/BoardLayout.SourceWidth,1-(BoardCrop.y+BoardCrop.height)/BoardLayout.SourceHeight,BoardCrop.width/BoardLayout.SourceWidth,BoardCrop.height/BoardLayout.SourceHeight));}
    public static Rect BoardStackMarker(Vector2 center,Rect area){
        const float width=52,height=34;
        float x=Mathf.Clamp(center.x-width/2,area.xMin+3,area.xMax-width-3);
        float y=Mathf.Clamp(center.y-height-6,area.yMin+3,area.yMax-height-3);
        return new Rect(x,y,width,height);
    }

    int inspectedBoardTile=-1;
    int pinnedMapTile=-1;
    int festivalIntentSeat=-1;
    Rect BoardArea{
        get{
            float height=boardOnly?724:BoardChatDockVisible?PlayConversationPanel.yMin-160:562;
            return new Rect(19,145,1104,height);
        }
    }

    void DrawBoardPawns(Rect area){
        var players=game.s.players;
        int moving=BoardMoving?game.s.boardMovePlayer:-1;
        var stacks=Enumerable.Range(0,players.Count)
            .Where(i=>!players[i].boardComplete&&i!=moving)
            .GroupBy(i=>players[i].position);
        foreach(var stack in stacks){
            int[] members=stack.ToArray();
            if(members.Length==1){
                int index=members[0];
                DrawBoardCharacter(players[index],index,BoardScreenPoint(stack.Key,area),area);
                continue;
            }
            Vector2 center=BoardScreenPoint(stack.Key,area);
            Rect marker=BoardStackMarker(center,area);
            bool active=members.Contains(game.s.turn);
            Circle(center.x,center.y,8,active?gold:cream);
            if(Button(marker,members.Length+"명",active))inspectedBoardTile=stack.Key;
            var reacting=members.Select(i=>players[i]).FirstOrDefault(p=>p.reactionUntil>0);
            if(reacting!=null)CharacterImage(new Rect(marker.x+9,marker.y-27,34,26),CharacterArtwork.Reaction(reacting.reaction));
        }
        if(moving>=0&&moving<players.Count){
            var p=players[moving];
            DrawBoardCharacter(p,moving,BoardPawnPoint(p,moving,area),area);
        }

        var retired=Enumerable.Range(0,players.Count).Where(i=>players[i].boardComplete).ToArray();
        if(retired.Length==0){festivalIntentSeat=-1;return;}
        if(!boardOnly&&game.UsesCoordinatedFinale){
            DrawFinishProgress(area,retired.Length);
            return;
        }
        var finish=new Rect(area.x+14,area.yMax-49,162+retired.Length*47,41);
        Frame(finish,false,true);
        OneLine(new Rect(finish.x+9,finish.y+5,146,31),"완주 준비 · "+retired.Length+"/"+players.Count+"명",17,cream,true);
        for(int index=0;index<retired.Length;index++){
            int player=retired[index];
            var p=players[player];
            Rect portrait=new Rect(finish.x+158+index*47,finish.y+3,34,34);
            DrawCharacterPortrait(portrait,p.avatar,5);
            if(p.reactionUntil>0)CharacterImage(new Rect(portrait.x+24,portrait.y-5,22,22),CharacterArtwork.Reaction(p.reaction));
            if(GUI.Button(portrait,new GUIContent("",p.name+" · 완주 준비"),GUIStyle.none))inspectedPlayer=player;
        }
    }

    void DrawFinishProgress(Rect area,int finished){
        var state=game.s;
        var players=state.players;
        var dock=new Rect(area.x+14,area.yMax-93,844,86);
        Frame(dock);
        OneLine(new Rect(dock.x+11,dock.y+4,229,32),"문화제 준비 · "+finished+" / "+players.Count+"명 완주",20,gold,true);
        DrawFestivalIntentControls(dock);
        float width=(dock.width-16)/players.Count;
        for(int seat=0;seat<players.Count;seat++){
            var player=players[seat];
            float x=dock.x+8+seat*width;
            var row=new Rect(x,dock.y+38,width-5,43);
            string status=!player.connected?"연결 종료":player.boardComplete?"완주":
                game.HasReachedBoardEnd(player)?"이야기 중":player.position+"/"+(BoardLayout.Count-1)+"칸";
            int intent=game.FestivalIntentFor(seat);
            if(player.connected&&intent!=LifeGame.FestivalUndecided)
                status+=intent==LifeGame.FestivalMarket?" · 장터 희망":" · 무대 희망";
            if(Button(row,"",state.turn==seat&&!player.boardComplete))inspectedPlayer=seat;
            DrawCharacterPortrait(new Rect(x+5,row.y+5,32,32),player.avatar,CharacterStageFor(player));
            OneLine(new Rect(x+43,row.y+2,row.width-48,20),player.name,20,cream,true);
            OneLine(new Rect(x+43,row.y+21,row.width-48,19),status,17,faint);
            if(player.reactionUntil>0)CharacterImage(new Rect(x+19,row.y-7,20,20),CharacterArtwork.Reaction(player.reaction));
        }
    }

    void DrawFestivalIntentControls(Rect dock){
        var players=game.s.players;
        int seat=network?me:festivalIntentSeat;
        if(!network&&!game.CanShareFestivalIntent(seat)){
            seat=players.FindIndex(player=>player.connected&&player.boardComplete);
            if(seat<0)seat=players.FindIndex(player=>player.connected);
            festivalIntentSeat=seat;
        }
        if(!game.CanShareFestivalIntent(seat))return;

        float y=dock.y+4;
        if(!network&&Button(new Rect(dock.x+246,y,141,32),players[seat].name+"  ›")){
            int next=(seat+1)%players.Count;
            while(!players[next].connected)next=(next+1)%players.Count;
            festivalIntentSeat=next;
            seat=next;
        }
        OneLine(new Rect(dock.x+397,y,116,32),"희망 역할",18,cream,true,TextAnchor.MiddleRight);
        int intent=game.FestivalIntentFor(seat);
        DrawFestivalIntentButton(new Rect(dock.x+522,y,110,32),LifeGame.FestivalMarket,"장터 운영",intent,seat);
        DrawFestivalIntentButton(new Rect(dock.x+637,y,110,32),LifeGame.FestivalStage,"무대·안내",intent,seat);
        DrawFestivalIntentButton(new Rect(dock.x+752,y,80,32),LifeGame.FestivalUndecided,"미정",intent,seat);
    }

    void DrawFestivalIntentButton(Rect rect,int role,string label,int intent,int seat){
        bool selected=intent==role;
        if(Button(rect,"",selected)&&!selected)Send("festival-intent",role,player:seat);
        OneLine(rect,label,18,cream,selected,TextAnchor.MiddleCenter);
    }

    void BoardStackScreen(){
        var players=game.s.players;
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.68f));
        Frame(new Rect(425,196,750,500),true);
        OneLine(new Rect(475,220,650,55),BoardLayout.Names[BoardLayout.Index(inspectedBoardTile)]+"에 있는 플레이어",28,ink,true,TextAnchor.MiddleCenter);
        int row=0;
        for(int i=0;i<players.Count;i++){
            var p=players[i];
            if(p.boardComplete||p.position!=inspectedBoardTile)continue;
            Rect choice=new Rect(504,297+row++*69,592,55);
            DrawCharacterPortrait(new Rect(choice.x+2,choice.y+5,44,44),p.avatar,CharacterStageFor(p));
            if(Button(new Rect(choice.x+57,choice.y,choice.width-57,choice.height),p.name+" · 인생 카드 보기",i==game.s.turn)){
                inspectedPlayer=i;
                inspectedBoardTile=-1;
            }
        }
        if(row==0)OneLine(new Rect(500,311,600,52),"이 칸에 남아 있는 말이 없습니다.",20,ink,false,TextAnchor.MiddleCenter);
        if(Button(new Rect(920,622,172,45),"닫기"))inspectedBoardTile=-1;
    }

    void CityBoard(){
        var area=BoardArea;
        Frame(new Rect(12,138,1118,area.height+14));
        BoardArtCrop(area);
        if(ChoosingFirstVacation&&!boardOnly)Fill(area,new Color(.035f,.06f,.11f,.22f));
        int currentTile=VisibleTurnTile();
        if(!boardOnly)DrawBoardRouteGuide(area,currentTile);
        if(!boardOnly&&currentTile>=0)DrawBoardTileFocus(area,BoardMoving?VisibleMoveDestination:currentTile,BoardMoving);
        bool hasLandingEffect=TryBoardLandingEffect(out int landedTile,out float landingProgress);
        if(hasLandingEffect)DrawBoardLandingEffect(area,landedTile,landingProgress);
        int mapTile=boardOnly?DrawBoardMapTiles(area,currentTile):-1;
        DrawBoardPawns(area);
        var s=game.s;
        string round=s.positionProgress?"전체 "+(s.positionRound+1)+"라운드":(s.round+1)+" / 2 라운드";
        Frame(new Rect(31,151,179,35));
        OneLine(new Rect(40,154,161,29),boardOnly?"32칸 도시 보드":round,17,cream,true,TextAnchor.MiddleCenter);
        if(mapTile>=0)DrawBoardMapDetails(mapTile);
        if(boardOnly){
            if(Button(new Rect(829,151,137,42),"칸 번호",!boardMapShowsNames))boardMapShowsNames=false;
            if(Button(new Rect(974,151,137,42),"칸 이름",boardMapShowsNames))boardMapShowsNames=true;
            Frame(new Rect(399,area.yMax-48,476,42));
            OneLine(new Rect(410,area.yMax-43,454,32),"칸을 누르면 정보 고정 · ! 주의 칸",18,cream,true,TextAnchor.MiddleCenter);
        }else if(ShowsUpcomingBoardRoute){
            Frame(new Rect(829,151,282,42));
            Circle(853,172,7,new Color(.59f,.94f,.91f));
            OneLine(new Rect(871,156,228,32),"경로 숫자 · 주사위 눈",17,cream,true);
        }
        if(EventAction(new Rect(889,area.yMax-48,224,42),boardOnly?"기본 보기":"보드 지도",19)){
            boardOnly=!boardOnly;
            pinnedMapTile=-1;
        }
    }

    void DrawBoardTileFocus(Rect area,int tile,bool destination){
        if(Event.current.type!=EventType.Repaint)return;
        Vector2 center=BoardScreenPoint(tile,area);
        Color accent=destination?BoardLandingAccent(BoardLayout.Wrap(tile)):cream;
        for(int i=0;i<28;i++){
            float angle=i*2*Mathf.PI/28;
            Vector2 point=center+new Vector2(Mathf.Cos(angle)*30,Mathf.Sin(angle)*15);
            if(!area.Contains(point))continue;
            Circle(point.x,point.y,3.3f,new Color(.02f,.04f,.07f,.8f));
            Circle(point.x,point.y,1.8f,accent);
        }
    }

    void Dice(Rect r,int value){
        Frame(r,true);var points=new List<Vector2>();if(value==1||value==3||value==5)points.Add(new Vector2(.5f,.5f));if(value>=2){points.Add(new Vector2(.3f,.3f));points.Add(new Vector2(.7f,.7f));}if(value>=4){points.Add(new Vector2(.7f,.3f));points.Add(new Vector2(.3f,.7f));}if(value==6){points.Add(new Vector2(.3f,.5f));points.Add(new Vector2(.7f,.5f));}foreach(var p in points)Circle(r.x+r.width*p.x,r.y+r.height*p.y,r.width*.057f,new Color(.63f,.39f,.1f));
    }
}
}
