using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 공동 활동과 채팅·감정표현 화면
public partial class IFLifeApp {
    void SocialScreen(float x,float w){
        var s=game.s;var card=game.content.Get(s.card);Txt(new Rect(x,249,w,40),card.title,25,ink,true,TextAnchor.MiddleCenter);Txt(new Rect(x+4,305,w-8,82),card.description,16,muted);
        for(int i=0;i<s.players.Count;i++){var p=s.players[i];float y=401+i*75;Txt(new Rect(x+3,y,w-6,26),p.name+" · "+(s.votes[i]<0?"생각하는 중":s.votes[i]==0?"함께할게요":"이번에는 쉬어요"),16,ink,true);bool editable=!network||i==me;if(Button(new Rect(x,y+31,173,34),"참여하기",s.votes[i]==0,editable&&game.Affordable(p,card.choices[0])))Send("vote",0,player:i);if(Button(new Rect(x+185,y+31,173,34),"쉬어가기",s.votes[i]==1,editable))Send("vote",1,player:i);}
        Txt(new Rect(x,717,w,70),"참여  "+LifeGame.Effect(card.choices[0])+"\n휴식  "+LifeGame.Effect(card.choices[1])+"  ·  "+Mathf.CeilToInt(s.remaining)+"초",13,muted);
    }


}
}
