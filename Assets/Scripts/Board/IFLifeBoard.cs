using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 도시 보드, 말 위치, 단계와 주사위 표시
public partial class IFLifeApp {
    static readonly Color BoardPreviewInk=new Color(.58f,.83f,.80f);
    static readonly Color BoardMutedEdge=new Color(.37f,.47f,.51f);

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
    int finishJournalSeat=-1;
    Rect BoardArea{
        get{
            float height=boardOnly?724:BoardChatDockVisible?PlayConversationPanel.yMin-160:562;
            return new Rect(19,145,1104,height);
        }
    }

    bool IsBoardTurnPlayer(int seat){
        var state=game.s;
        return state.turn==seat&&!state.players[seat].boardComplete&&
            state.phase!="social"&&state.phase!="social-result"&&state.phase!="retirement";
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
            bool active=members.Any(IsBoardTurnPlayer);
            Circle(center.x,center.y,8,active?gold:BoardMutedEdge);
            if(Button(marker,members.Length+"명",active))inspectedBoardTile=stack.Key;
            var reacting=members.Select(i=>players[i]).FirstOrDefault(p=>p.reactionUntil>0);
            if(reacting!=null)CharacterImage(new Rect(marker.x+9,marker.y-27,34,26),CharacterArtwork.Reaction(reacting.reaction));
        }
        if(moving>=0&&moving<players.Count){
            var p=players[moving];
            DrawBoardCharacter(p,moving,BoardPawnPoint(p,moving,area),area);
        }

        var retired=Enumerable.Range(0,players.Count).Where(i=>players[i].boardComplete).ToArray();
        if(retired.Length==0){festivalIntentSeat=finishJournalSeat=-1;return;}
        if(!boardOnly&&game.UsesCoordinatedFinale){
            DrawFinishProgress(area,retired.Length);
            return;
        }
        var finish=new Rect(area.x+14,area.yMax-49,162+retired.Length*47,41);
        Frame(finish);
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
        var dock=new Rect(area.x+14,area.yMax-126,844,119);
        Frame(dock);
        OneLine(new Rect(dock.x+11,dock.y+4,225,32),"문화제 준비 · 완주 "+finished+"/"+players.Count,20,cream,true);
        int market=game.FestivalIntentCount(LifeGame.FestivalMarket);
        int stage=game.FestivalIntentCount(LifeGame.FestivalStage);
        OneLine(new Rect(dock.x+250,dock.y+4,235,32),"희망 역할 · 장터 "+market+"명 · 무대 "+stage+"명",18,cream,true);
        int planningSeat=FestivalPlanningSeat();
        if(game.CanShareFestivalIntent(planningSeat))DrawFestivalIntentControls(dock,planningSeat);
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
        if(finishJournalSeat>=0&&finishJournalSeat<players.Count&&players[finishJournalSeat].boardComplete)
            DrawFinishJournal(area,dock,players[finishJournalSeat]);
    }

    int FestivalPlanningSeat(){
        if(network)return me;
        var players=game.s.players;
        if(!game.CanShareFestivalIntent(festivalIntentSeat)){
            festivalIntentSeat=players.FindIndex(player=>player.connected&&player.boardComplete);
            if(festivalIntentSeat<0)festivalIntentSeat=players.FindIndex(player=>player.connected);
        }
        return festivalIntentSeat;
    }

    void DrawFestivalIntentControls(Rect dock,int seat){
        var players=game.s.players;
        if(!network&&Button(new Rect(dock.x+495,dock.y+4,165,32),players[seat].name+"  ›")){
            int next=(seat+1)%players.Count;
            while(!players[next].connected)next=(next+1)%players.Count;
            festivalIntentSeat=next;
            seat=next;
        }
        if(players[seat].boardComplete&&Button(new Rect(dock.x+680,dock.y+4,151,32),
            finishJournalSeat==seat?"기록 닫기":"내 기록 보기",finishJournalSeat==seat))
            finishJournalSeat=finishJournalSeat==seat?-1:seat;
        float y=dock.y+84;
        var player=players[seat];
        string costs="현재 비용 · 장터 "+game.PreviewFestivalCost(player,LifeGame.FestivalMarket)+
            " · 무대 "+game.PreviewFestivalCost(player,LifeGame.FestivalStage);
        OneLine(new Rect(dock.x+12,y,488,30),costs,18,cream);
        int intent=game.FestivalIntentFor(seat);
        DrawFestivalIntentButton(new Rect(dock.x+509,y,118,30),LifeGame.FestivalMarket,"장터 희망",intent,seat);
        DrawFestivalIntentButton(new Rect(dock.x+633,y,118,30),LifeGame.FestivalStage,"무대 희망",intent,seat);
        DrawFestivalIntentButton(new Rect(dock.x+757,y,74,30),LifeGame.FestivalUndecided,"미정",intent,seat);
    }

    void DrawFestivalIntentButton(Rect rect,int role,string label,int intent,int seat){
        bool selected=intent==role;
        if(Button(rect,"",selected)&&!selected)Send("festival-intent",role,player:seat);
        OneLine(rect,label,18,cream,selected,TextAnchor.MiddleCenter);
    }

    void DrawFinishJournal(Rect area,Rect dock,Player player){
        var box=new Rect(dock.x,Mathf.Max(area.y+48,dock.y-187),627,179);
        Frame(box);
        OneLine(new Rect(box.x+17,box.y+9,450,36),player.name+" · 지금까지의 기록",25,gold,true);
        if(Button(new Rect(box.xMax-112,box.y+11,94,32),"닫기")){finishJournalSeat=-1;return;}
        var career=player.history.LastOrDefault(entry=>entry?.card?.StartsWith("J_",StringComparison.Ordinal)==true&&
            !string.IsNullOrWhiteSpace(entry.choice));
        var shared=game.SharedEndingMemories(player).FirstOrDefault();
        if(career==null&&shared==null){
            OneLine(new Rect(box.x+18,box.y+62,box.width-36,37),"지금까지 함께한 장면과 직업 선택이 여기에 나타납니다.",19,cream);
            return;
        }
        float y=box.y+52;
        if(shared!=null){
            string names=string.Join(" · ",game.SharedEndingCompanions(player,shared).Select(person=>person.name));
            var row=new Rect(box.x+15,y,box.width-30,55);
            DrawEndingMemoryScene(new Rect(row.x,row.y,117,row.height),player,shared,Array.Empty<Player>(),false);
            OneLine(new Rect(row.x+130,row.y+1,row.width-143,27),shared.title,21,cream,true);
            OneLine(new Rect(row.x+130,row.y+28,row.width-143,24),"함께 · "+names,17,faint);
            y+=62;
        }
        if(career!=null){
            OneLine(new Rect(box.x+18,y+1,box.width-36,24),career.title,18,gold,true);
            OneLine(new Rect(box.x+18,y+26,box.width-36,27),career.choice,19,cream);
        }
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
        string round=s.positionProgress?(s.positionRound+1)+"라운드":(s.round+1)+" / 2 라운드";
        Frame(new Rect(31,151,179,35));
        OneLine(new Rect(40,154,161,29),boardOnly?"32칸 도시 보드":round,17,cream,true,TextAnchor.MiddleCenter);
        if(mapTile>=0)DrawBoardMapDetails(mapTile);
        if(boardOnly){
            if(Button(new Rect(829,151,137,42),"칸 번호",!boardMapShowsNames))boardMapShowsNames=false;
            if(Button(new Rect(974,151,137,42),"칸 이름",boardMapShowsNames))boardMapShowsNames=true;
            Frame(new Rect(399,area.yMax-48,476,42));
            OneLine(new Rect(410,area.yMax-43,454,32),"칸을 눌러 확인 · ? 이벤트",18,cream,true,TextAnchor.MiddleCenter);
        }else if(ShowsUpcomingBoardRoute){
            Frame(new Rect(829,151,282,42));
            Circle(853,172,5,BoardPreviewInk);
            OneLine(new Rect(871,156,228,32),"주사위 눈별 도착 칸",17,cream,true);
        }
        if(EventAction(new Rect(889,area.yMax-48,224,42),boardOnly?"기본 보기":"보드 지도",19)){
            boardOnly=!boardOnly;
            pinnedMapTile=-1;
        }
    }

    void DrawBoardTileFocus(Rect area,int tile,bool destination){
        if(Event.current.type!=EventType.Repaint)return;
        Vector2 center=BoardScreenPoint(tile,area);
        Color accent=destination?BoardLandingAccent(BoardLayout.Wrap(tile)):gold;
        DrawBoardFocusRing(area,center,29,accent,1);
    }

    void DrawBoardFocusRing(Rect area,Vector2 center,float radius,Color accent,float opacity){
        const int points=22;
        accent.a*=opacity;
        var edge=new Color(.02f,.04f,.07f,.80f*opacity);
        for(int i=0;i<points;i++){
            float angle=i*2*Mathf.PI/points;
            Vector2 point=center+new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.5f);
            if(!area.Contains(point))continue;
            Circle(point.x,point.y,2.8f,edge);
            Circle(point.x,point.y,1.65f,accent);
        }
    }

    void Dice(Rect r,int value){
        Frame(r,true);var points=new List<Vector2>();if(value==1||value==3||value==5)points.Add(new Vector2(.5f,.5f));if(value>=2){points.Add(new Vector2(.3f,.3f));points.Add(new Vector2(.7f,.7f));}if(value>=4){points.Add(new Vector2(.7f,.3f));points.Add(new Vector2(.3f,.7f));}if(value==6){points.Add(new Vector2(.3f,.5f));points.Add(new Vector2(.7f,.5f));}foreach(var p in points)Circle(r.x+r.width*p.x,r.y+r.height*p.y,r.width*.057f,new Color(.63f,.39f,.1f));
    }
}
}
