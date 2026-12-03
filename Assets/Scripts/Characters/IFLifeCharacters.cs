using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 캐릭터 외형, 참가자 목록, 능력치와 상세 정보
public partial class IFLifeApp {
    readonly string[] avatarNames={"새싹","햇살","구름","꽃잎"};



    void Medallion(float x,float y,float size,int avatar){
        Circle(x+2,y+4,size+2,new Color(0,0,0,.35f));Circle(x,y,size,gold);Circle(x,y,size-3,navy);Circle(x,y,size-7,itemTints[avatar]);
        Circle(x,y-size*.17f,size*.24f,new Color(1,.87f,.65f));Circle(x,y+size*.34f,size*.36f,new Color(.95f,.92f,.82f));
        Circle(x-size*.07f,y-size*.2f,size*.025f,ink);Circle(x+size*.07f,y-size*.2f,size*.025f,ink);
        if(avatar==0){Fill(new Rect(x-size*.27f,y-size*.4f,size*.54f,size*.09f),navy);Fill(new Rect(x-size*.2f,y-size*.55f,size*.4f,size*.2f),navy);}else if(avatar==1){Circle(x,y-size*.38f,size*.25f,new Color(.47f,.28f,.10f));}else if(avatar==2){Fill(new Rect(x-size*.28f,y-size*.39f,size*.56f,size*.12f),new Color(.75f,.78f,.88f));}else{Circle(x+size*.25f,y-size*.28f,size*.12f,new Color(.95f,.51f,.65f));}
    }

    void Stats(Player p,Rect r,bool light=true){
        float step=r.width/5;
        for(int i=0;i<5;i++){float x=r.x+i*step;Color c=itemTints[i==0?4:i==1?0:i==2?1:i==3?2:3];OneLine(new Rect(x+2,r.y,step-4,27),LifeGame.StatNames[i],13,light?muted:faint,true,TextAnchor.MiddleCenter);Txt(new Rect(x+4,r.y+29,step-8,36),p.stats[i].ToString(),25,light?ink:cream,true,TextAnchor.MiddleCenter);Fill(new Rect(x+4,r.y+69,step-10,4),light?new Color(.78f,.73f,.62f):new Color(.18f,.22f,.29f));Fill(new Rect(x+4,r.y+69,(step-10)*Mathf.Clamp01(p.stats[i]/100f),4),c);}
    }

    void PlayerDetails(){
        if(inspectedPlayer>=game.s.players.Count){inspectedPlayer=-1;return;}var p=game.s.players[inspectedPlayer];Fill(new Rect(0,0,1600,900),new Color(0,0,0,.62f));Frame(new Rect(410,185,780,530),true);Medallion(503,282,53,p.avatar);Txt(new Rect(585,235,520,50),p.name+"의 인생 카드",30,ink,true);Txt(new Rect(585,299,520,40),(p.route==""?"아직 정하지 않은 길":p.route)+"  ·  "+LifeGame.Goals[p.goal],18,muted);Rule(450,370,700);Stats(p,new Rect(460,400,680,85));Txt(new Rect(465,526,670,80),"최근의 선택\n"+(string.IsNullOrEmpty(p.recent)?"아직 새로운 이야기를 기다리는 중입니다.":p.recent),19,ink);if(Button(new Rect(926,637,214,47),"도시로 돌아가기",true))inspectedPlayer=-1;
    }
}
}
