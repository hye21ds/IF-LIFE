using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 도시 보드, 말 위치, 단계와 주사위 표시
public partial class IFLifeApp {


    Vector2 BoardPoint(int position){
        // Forty logical positions follow the perimeter of the illustrated isometric board.
        Vector2[] corners={new Vector2(.499f,.875f),new Vector2(.936f,.437f),new Vector2(.496f,.136f),new Vector2(.125f,.443f),new Vector2(.499f,.875f)};
        int edge=Mathf.Clamp(position/10,0,3);float t=(position%10)/10f;Vector2 p=Vector2.Lerp(corners[edge],corners[edge+1],t);return new Vector2(20+p.x*1102,143+p.y*566);
    }

    void CityBoard(){
        Frame(new Rect(12,138,1118,576));Image(new Rect(19,145,1104,562),boardArt);
        for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];int count=game.s.players.Count(q=>q.position==p.position),slot=game.s.players.Take(i).Count(q=>q.position==p.position);
            Vector2 offset=count>1?new Vector2((slot%2==0?-28:28),slot/2*38-7):Vector2.zero;
            Vector2 target=BoardPoint(p.position)+offset;
            if(displayedPositions[i]==Vector2.zero)displayedPositions[i]=target;
            if(Event.current.type==EventType.Repaint)displayedPositions[i]=Vector2.Lerp(displayedPositions[i],target,Mathf.Clamp01(Time.unscaledDeltaTime*9));
            DrawBoardCharacter(p,i,displayedPositions[i],count>1);
        }
        Frame(new Rect(31,151,296,42));OneLine(new Rect(43,157,272,30),"40칸 도시 보드 · "+(game.s.round+1)+" / 2 라운드",14,cream,true,TextAnchor.MiddleCenter);
        if(EventAction(new Rect(914,657,198,42),"보드 자세히 보기",19))boardOnly=true;
    }

    void Dice(Rect r,int value){
        Frame(r,true);var points=new List<Vector2>();if(value==1||value==3||value==5)points.Add(new Vector2(.5f,.5f));if(value>=2){points.Add(new Vector2(.3f,.3f));points.Add(new Vector2(.7f,.7f));}if(value>=4){points.Add(new Vector2(.7f,.3f));points.Add(new Vector2(.3f,.7f));}if(value==6){points.Add(new Vector2(.3f,.5f));points.Add(new Vector2(.7f,.5f));}foreach(var p in points)Circle(r.x+r.width*p.x,r.y+r.height*p.y,r.width*.057f,new Color(.63f,.39f,.1f));
    }
}
}
