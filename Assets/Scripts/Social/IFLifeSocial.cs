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

    void ChatScreen(){
        Frame(new Rect(26,377,650,480));Txt(new Rect(52,398,480,38),"도시의 이야기",25,gold,true);if(Button(new Rect(551,395,98,36),"닫기 ×"))chatOpen=false;Rule(52,446,596);
        var messages=game.s.feed.Select(t=>"[선택] "+t).Concat(game.s.chat).ToList();chatScroll=GUI.BeginScrollView(new Rect(52,468,596,278),chatScroll,new Rect(0,0,570,Math.Max(278,messages.Count*56)));for(int i=0;i<messages.Count;i++){Frame(new Rect(0,i*56,567,49));Txt(new Rect(12,i*56+9,542,40),messages[i],14,cream);}GUI.EndScrollView();chatInput=GUI.TextField(new Rect(52,775,456,48),chatInput,60,uiInput);if(Button(new Rect(523,775,126,48),"보내기",true,Time.unscaledTime-lastChat>=2&&!string.IsNullOrWhiteSpace(chatInput))){lastChat=Time.unscaledTime;Send("chat",text:chatInput);chatInput="";chatScroll.y=10000;}
        Frame(new Rect(700,666,462,190));Txt(new Rect(724,685,413,31),"친구의 선택에 마음을 전해보세요",18,gold,true);for(int i=0;i<6;i++)if(Button(new Rect(722+(i%3)*144,731+(i/3)*53,134,43),reactions[i],false,Time.unscaledTime-lastReaction>=2)){lastReaction=Time.unscaledTime;Send("reaction",i,player:FocusPlayer);}
    }
}
}
