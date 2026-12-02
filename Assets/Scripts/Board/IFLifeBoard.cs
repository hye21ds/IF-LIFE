using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 도시 보드, 말 위치, 단계와 주사위 표시
public partial class IFLifeApp {
    void StageBar(){
        for(int i=0;i<6;i++){float x=18+i*263;bool active=game.s.stage==i;Frame(new Rect(x,100,250,48),false,active);Txt(new Rect(x+9,109,232,32),(i+1)+"단계  "+LifeGame.Stages[i],17,active?cream:faint,active,TextAnchor.MiddleCenter);}
    }

    Vector2 BoardPoint(int position){
        // Forty logical positions follow the perimeter of the illustrated isometric board.
        Vector2[] corners={new Vector2(.499f,.875f),new Vector2(.936f,.437f),new Vector2(.496f,.136f),new Vector2(.125f,.443f),new Vector2(.499f,.875f)};
        int edge=Mathf.Clamp(position/10,0,3);float t=(position%10)/10f;Vector2 p=Vector2.Lerp(corners[edge],corners[edge+1],t);return new Vector2(23+p.x*1120,169+p.y*631);
    }

    void CityBoard(){
        Frame(new Rect(16,159,1140,649));Image(new Rect(23,166,1126,635),boardArt);
        for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];Vector2 target=BoardPoint(p.position)+new Vector2((i%2)*19-9,(i/2)*15-8);
            if(displayedPositions[i]==Vector2.zero)displayedPositions[i]=target;
            if(Event.current.type==EventType.Repaint)displayedPositions[i]=Vector2.Lerp(displayedPositions[i],target,Mathf.Clamp01(Time.unscaledDeltaTime*9));
            var pos=displayedPositions[i];bool active=game.s.turn==i&&game.s.phase!="social";
            if(active){float pulse=28+Mathf.Sin(Time.unscaledTime*3)*3;Circle(pos.x,pos.y,pulse,new Color(1,.8f,.4f,.32f));}
            Circle(pos.x+2,pos.y+5,19,new Color(0,0,0,.5f));Circle(pos.x,pos.y,19,gold);Circle(pos.x,pos.y,16,itemTints[p.avatar]);Txt(new Rect(pos.x-15,pos.y-14,30,29),(i+1).ToString(),19,Color.white,true,TextAnchor.MiddleCenter);
            float nameX=pos.x+(i%2==0?-48:48),nameY=pos.y-48-(i/2)*31;Frame(new Rect(nameX-42,nameY,84,27));OneLine(new Rect(nameX-37,nameY+4,74,20),p.name,12,cream,true,TextAnchor.MiddleCenter);
            if(GUI.Button(new Rect(pos.x-30,pos.y-27,60,54),GUIContent.none,GUIStyle.none))inspectedPlayer=i;
            if(p.reactionUntil>0){Frame(new Rect(pos.x-40,pos.y-81,80,28));Txt(new Rect(pos.x-36,pos.y-77,72,22),p.reaction,14,gold,true,TextAnchor.MiddleCenter);}
        }
        Frame(new Rect(38,179,282,43));OneLine(new Rect(49,185,260,30),"40칸 도시 보드 · "+(game.s.round+1)+" / 2 라운드",14,cream,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(930,744,198,42),"보드 자세히 보기")){boardOnly=true;}
    }

    void Dice(Rect r,int value){
        Frame(r,true);var points=new List<Vector2>();if(value==1||value==3||value==5)points.Add(new Vector2(.5f,.5f));if(value>=2){points.Add(new Vector2(.3f,.3f));points.Add(new Vector2(.7f,.7f));}if(value>=4){points.Add(new Vector2(.7f,.3f));points.Add(new Vector2(.3f,.7f));}if(value==6){points.Add(new Vector2(.3f,.5f));points.Add(new Vector2(.7f,.5f));}foreach(var p in points)Circle(r.x+r.width*p.x,r.y+r.height*p.y,r.width*.057f,new Color(.63f,.39f,.1f));
    }
}
}
