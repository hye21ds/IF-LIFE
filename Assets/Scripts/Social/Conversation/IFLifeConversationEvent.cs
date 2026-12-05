using System;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    void ChatEventPanel(){
        var s=game.s;var p=game.Current;float x=1161,w=402;Frame(new Rect(1140,138,448,576));Frame(new Rect(1152,149,423,49));OneLine(new Rect(x,158,w,34),"IF LIFE · "+p.name+"의 이야기",21,cream,true,TextAnchor.MiddleCenter);
        if(s.phase=="roll"||s.phase=="rolling"){
            OneLine(new Rect(x,228,w,48),"어떤 하루가 기다릴까요?",26,cream,true,TextAnchor.MiddleCenter);Txt(new Rect(x+12,302,w-24,72),"주사위를 굴려 도시를 걸어보세요.\n친구와 이야기하며 선택을 기다릴 수 있어요.",18,cream,false,TextAnchor.MiddleCenter);GoldDice(new Rect(x+103,386,196,145));if(Button(new Rect(x,555,w,58),"주사위 두 개 굴리기 →",true,MyTurn&&s.phase=="roll"))Send("roll");return;
        }
        if(game.pendingItem>=0||s.phase=="reward"){
            OneLine(new Rect(x,224,w,48),"가방의 새로운 선물",26,cream,true,TextAnchor.MiddleCenter);Txt(new Rect(x+10,290,w-20,70),"교체할 아이템을 고르거나 새 보상을 포기하세요.",18,cream);
            for(int i=0;i<p.items.Count;i++)if(Button(new Rect(x,389+i*58,w,47),LifeGame.ItemNames[p.items[i]],false,MyTurn))Send("reward",i);if(Button(new Rect(x,622,w,47),"새 보상은 받지 않기",true,MyTurn))Send("reward",-1);return;
        }
        if(s.phase=="result"){
            OneLine(new Rect(x,229,w,43),"선택이 기록되었습니다",26,cream,true,TextAnchor.MiddleCenter);Rule(x+25,291,w-50);Txt(new Rect(x+14,330,w-28,132),s.result,22,cream,true,TextAnchor.MiddleCenter);Stats(p,new Rect(x+5,493,w-10,77),false);if(Button(new Rect(x,623,w,56),"확인 · 다음 이야기로 →",true,MyTurn))Send("next");return;
        }
        var card=game.content.Get(s.card);OneLine(new Rect(x,215,w,47),card.title,28,cream,true,TextAnchor.MiddleCenter);Rule(x+35,280,w-70);Txt(new Rect(x+10,302,w-20,80),(!string.IsNullOrEmpty(card.cause)?"첫 방학의 기억 · "+p.vacation+"\n":"")+card.description,18,cream);
        if(s.phase=="social"){
            for(int i=0;i<s.players.Count;i++){float y=389+i*62;var person=s.players[i];OneLine(new Rect(x,y,w,23),person.name+" · "+(s.votes[i]<0?"생각하는 중":s.votes[i]==0?"함께할게요":"이번에는 쉬어요"),15,cream,true);bool edit=!network||i==me;if(Button(new Rect(x,y+25,w/2-5,33),"참여하기",s.votes[i]==0,edit&&game.Affordable(person,card.choices[0])))Send("vote",0,player:i);if(Button(new Rect(x+w/2+5,y+25,w/2-5,33),"쉬어가기",s.votes[i]==1,edit))Send("vote",1,player:i);}
        }else{
            float h=card.choices.Length>2?78:108;
            for(int i=0;i<card.choices.Length;i++){float y=390+i*h;var choice=card.choices[i];bool affordable=game.Affordable(p,choice,s.discount);Frame(new Rect(x,y,w,h-12));if(EventAction(new Rect(x+2,y+2,w-4,h>80?53:39),choice.text,i==0?12:13,i==0,MyTurn&&affordable))Send("choose",i);OneLine(new Rect(x+9,y+(h>80?59:43),w-18,26),LifeGame.Effect(choice,s.discount)+(affordable?"":" · 돈 부족"),15,cream,true,TextAnchor.MiddleCenter);}
        }
        OneLine(new Rect(x,646,w,30),Mathf.CeilToInt(s.remaining)+"초 남음 · 미선택 시 무료 기본 선택",17,cream,true,TextAnchor.MiddleCenter);Fill(new Rect(x+6,686,w-12,12),new Color(.23f,.27f,.33f));Fill(new Rect(x+6,686,(w-12)*Mathf.Clamp01(s.remaining/(s.phase=="social"?15f:20f)),12),gold);
    }
}
}
