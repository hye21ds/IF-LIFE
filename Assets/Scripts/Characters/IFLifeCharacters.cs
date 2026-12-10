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



    void Medallion(float x,float y,float size,int avatar,int stage=-1){DrawCharacterPortrait(new Rect(x-size,y-size,size*2,size*2),avatar,stage<0?CharacterStage:stage);}

    void Stats(Player p,Rect r,bool light=true){
        float step=r.width/5;
        for(int i=0;i<5;i++){float x=r.x+i*step;Color c=itemTints[i==0?4:i==1?0:i==2?1:i==3?2:3];OneLine(new Rect(x+2,r.y,step-4,27),LifeGame.StatNames[i],13,light?muted:faint,true,TextAnchor.MiddleCenter);Txt(new Rect(x+4,r.y+29,step-8,36),p.stats[i].ToString(),25,light?ink:cream,true,TextAnchor.MiddleCenter);Fill(new Rect(x+4,r.y+69,step-10,4),light?new Color(.78f,.73f,.62f):new Color(.18f,.22f,.29f));Fill(new Rect(x+4,r.y+69,(step-10)*Mathf.Clamp01(p.stats[i]/100f),4),c);}
    }


}
}
