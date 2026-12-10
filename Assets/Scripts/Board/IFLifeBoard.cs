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
    Vector2 BoardPoint(int position){return BoardScreenPoint(position,new Rect(19,145,1104,562));}
    public static Vector2 BoardPawnSlot(Vector2 center,Rect area,int count,int slot){
        if(count<=1)return center;
        const float xStep=86,yStep=48;
        int row=slot/2,columns=Math.Min(2,count-row*2);
        const float margin=52;
        float halfHeight=count>2?yStep*.5f:0;
        center.x=Mathf.Clamp(center.x,area.x+margin+xStep*.5f,area.xMax-margin-xStep*.5f);
        center.y=Mathf.Clamp(center.y,area.y+32+halfHeight,area.yMax-38-halfHeight);
        return center+new Vector2((slot%2-(columns-1)*.5f)*xStep,row*yStep-halfHeight);
    }
    void ExpandedBoard(){
        Fill(new Rect(0,0,1600,900),navy);
        var area=new Rect(12,16,1576,868);BoardArtCrop(area);DrawCrispBoardLabels(area);
        for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];int count=game.s.players.Count(q=>q.position==p.position),slot=game.s.players.Take(i).Count(q=>q.position==p.position);
            DrawBoardCharacter(p,i,BoardPawnSlot(BoardPawnPoint(p,i,area),area,count,slot),count>1);
        }
        Frame(new Rect(26,28,420,44));OneLine(new Rect(38,34,395,32),"확대 보드 · 32칸 · "+game.Current.name+"의 차례",19,cream,true);
        if(Button(new Rect(468,28,250,44),crispBoardLabels?"선명한 칸 안내 켜짐":"원본 칸 보기"))crispBoardLabels=!crispBoardLabels;
        if(Button(new Rect(1330,28,240,48),"게임으로 돌아가기"))boardOnly=false;
    }

    void CityBoard(){
        var area=new Rect(19,145,1104,562);
        Frame(new Rect(12,138,1118,576));BoardArtCrop(area);
        for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];int count=game.s.players.Count(q=>q.position==p.position),slot=game.s.players.Take(i).Count(q=>q.position==p.position);
            Vector2 target=BoardPawnSlot(BoardPawnPoint(p,i,area),area,count,slot);
            displayedPositions[i]=target;
            DrawBoardCharacter(p,i,displayedPositions[i],count>1);
        }
        var s=game.s;
        string round=s.positionProgress?"전체 "+(s.positionRound+1)+"라운드":(s.round+1)+" / 2 라운드";
        Frame(new Rect(31,151,296,42));OneLine(new Rect(43,157,272,30),"32칸 도시 보드 · "+round,14,cream,true,TextAnchor.MiddleCenter);
        if(EventAction(new Rect(914,657,198,42),"보드 크게 보기",19))boardOnly=true;
    }

    void Dice(Rect r,int value){
        Frame(r,true);var points=new List<Vector2>();if(value==1||value==3||value==5)points.Add(new Vector2(.5f,.5f));if(value>=2){points.Add(new Vector2(.3f,.3f));points.Add(new Vector2(.7f,.7f));}if(value>=4){points.Add(new Vector2(.7f,.3f));points.Add(new Vector2(.3f,.7f));}if(value==6){points.Add(new Vector2(.3f,.5f));points.Add(new Vector2(.7f,.5f));}foreach(var p in points)Circle(r.x+r.width*p.x,r.y+r.height*p.y,r.width*.057f,new Color(.63f,.39f,.1f));
    }
}
}
