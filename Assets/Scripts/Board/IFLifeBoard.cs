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
    public static readonly Rect BoardCrop=new Rect(20,50,1410,865);
    public static Vector2 BoardScreenPoint(int position,Rect target){
        Vector2 p=BoardLayout.Centres[BoardLayout.Index(position)];
        return new Vector2(target.x+(p.x*1450-BoardCrop.x)/BoardCrop.width*target.width,target.y+(p.y*1088-BoardCrop.y)/BoardCrop.height*target.height);
    }
    Vector2 BoardPoint(int position){return BoardScreenPoint(position,new Rect(19,145,1104,562));}
    void ExpandedBoard(){
        Fill(new Rect(0,0,1600,900),navy);
        var area=new Rect(12,16,1576,868);Crop(area,boardArt,BoardCrop);
        for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];int slot=game.s.players.Take(i).Count(q=>q.position==p.position);
            DrawBoardCharacter(p,i,BoardScreenPoint(p.position,area)+new Vector2(slot*40,0),false);
        }
        Frame(new Rect(26,28,420,44));OneLine(new Rect(38,34,395,32),"확대 보드 · 32칸 · "+game.Current.name+"의 차례",19,cream,true);
        if(Button(new Rect(1330,28,240,48),"게임으로 돌아가기"))boardOnly=false;
    }

    void CityBoard(){
        Frame(new Rect(12,138,1118,576));Crop(new Rect(19,145,1104,562),boardArt,BoardCrop);
        for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];int count=game.s.players.Count(q=>q.position==p.position),slot=game.s.players.Take(i).Count(q=>q.position==p.position);
            Vector2 offset=count>1?new Vector2((slot%2==0?-28:28),slot/2*38-7):Vector2.zero;
            Vector2 target=BoardPoint(p.position)+offset;
            if(displayedPositions[i]==Vector2.zero)displayedPositions[i]=target;
            if(Event.current.type==EventType.Repaint)displayedPositions[i]=Vector2.Lerp(displayedPositions[i],target,Mathf.Clamp01(Time.unscaledDeltaTime*9));
            DrawBoardCharacter(p,i,displayedPositions[i],count>1);
        }
        Frame(new Rect(31,151,296,42));OneLine(new Rect(43,157,272,30),"32칸 도시 보드 · "+(game.s.round+1)+" / 2 라운드",14,cream,true,TextAnchor.MiddleCenter);
        if(EventAction(new Rect(914,657,198,42),"보드 크게 보기",19))boardOnly=true;
    }

    void Dice(Rect r,int value){
        Frame(r,true);var points=new List<Vector2>();if(value==1||value==3||value==5)points.Add(new Vector2(.5f,.5f));if(value>=2){points.Add(new Vector2(.3f,.3f));points.Add(new Vector2(.7f,.7f));}if(value>=4){points.Add(new Vector2(.7f,.3f));points.Add(new Vector2(.3f,.7f));}if(value==6){points.Add(new Vector2(.3f,.5f));points.Add(new Vector2(.7f,.5f));}foreach(var p in points)Circle(r.x+r.width*p.x,r.y+r.height*p.y,r.width*.057f,new Color(.63f,.39f,.1f));
    }
}
}
