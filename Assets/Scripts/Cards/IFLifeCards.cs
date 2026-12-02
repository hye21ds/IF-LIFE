using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 사건 카드, 아이템 카드 선택과 사용 화면
public partial class IFLifeApp {
    readonly Rect[] cardCrops={new Rect(197,110,350,380),new Rect(558,110,343,382),new Rect(914,109,354,385),new Rect(165,502,380,438),new Rect(550,501,370,442),new Rect(925,500,386,442)};

    void EventScreen(){
        Frame(new Rect(1168,159,408,649),true);var s=game.s;float x=1193,w=358;
        Frame(new Rect(1182,173,380,53));Txt(new Rect(1191,183,362,34),s.phase=="social"?"함께하는 동네 모임":s.phase=="reward"?"새로운 인생의 선물":"IF LIFE  ·  "+game.Current.name+"의 이야기",19,cream,true,TextAnchor.MiddleCenter);
        if(s.phase=="social"){SocialScreen(x,w);return;}
        if(s.phase=="reward"){RewardScreen(x,w);return;}
        if(s.phase=="roll"){
            Txt(new Rect(x,249,w,52),"어떤 하루가 기다릴까요?",25,ink,true,TextAnchor.MiddleCenter);Txt(new Rect(x+8,315,w-16,72),"주사위를 굴려 도시를 걸어보세요.\n도착한 칸에서 새로운 선택을 만납니다.",17,muted,false,TextAnchor.MiddleCenter);Dice(new Rect(x+130,410,98,98),s.dice==0?5:s.dice);
            if(Button(new Rect(x,546,w,59),MyTurn?"주사위 굴리기  →":"친구의 차례를 기다리는 중",true,MyTurn))Send("roll");
            Stats(game.s.players[FocusPlayer],new Rect(x+2,635,w-4,78));
            Txt(new Rect(x+2,743,w-4,38),LifeGame.Goals[game.s.players[FocusPlayer].goal]+"을 향한 여정",15,muted,false,TextAnchor.MiddleCenter);return;
        }
        if(s.phase=="result"){
            Txt(new Rect(x,252,w,40),"선택이 기록되었습니다",25,ink,true,TextAnchor.MiddleCenter);Rule(x+12,309,w-24);Txt(new Rect(x+12,338,w-24,157),s.result,20,ink,true,TextAnchor.MiddleCenter);
            if(game.pendingItem>=0){RewardScreen(x,w,true);return;}Stats(game.Current,new Rect(x+2,537,w-4,80));if(Button(new Rect(x,682,w,61),"확인 · 다음 이야기  →",true,MyTurn))Send("next");return;
        }
        var card=game.content.Get(s.card);Txt(new Rect(x,245,w,53),card.title,26,ink,true,TextAnchor.MiddleCenter);
        float y=312;if(!string.IsNullOrEmpty(card.cause)){Frame(new Rect(x,y,w,46));Txt(new Rect(x+12,y+10,w-24,30),"첫 방학의 기억 · "+game.Current.vacation,15,gold,true,TextAnchor.MiddleCenter);y+=60;}
        Txt(new Rect(x+6,y,w-12,91),card.description,17,muted);y+=110;
        for(int i=0;i<card.choices.Length;i++){
            var choice=card.choices[i];bool affordable=game.Affordable(game.Current,choice,s.discount);float h=card.choices.Length==3?87:107;
            if(Button(new Rect(x,y,w,49),choice.text,i==0,MyTurn&&affordable))Send("choose",i);
            Txt(new Rect(x+9,y+55,w-18,h-56),LifeGame.Effect(choice,s.discount)+(affordable?"":" · 돈 부족"),13,affordable?muted:itemTints[1]);y+=h;
        }
        Fill(new Rect(x,761,w,5),new Color(.8f,.74f,.61f));Fill(new Rect(x,761,w*Mathf.Clamp01(s.remaining/20f),5),new Color(.64f,.37f,.12f));Txt(new Rect(x,775,w,23),Mathf.CeilToInt(s.remaining)+"초 남음 · 미선택 시 무료 기본 선택",13,muted,false,TextAnchor.MiddleCenter);
    }

    void RewardScreen(float x,float w,bool inResult=false){
        float y=inResult?491:253;Txt(new Rect(x,y,w,75),"새 보상 · "+LifeGame.ItemNames[Mathf.Clamp(game.pendingItem,0,5)],21,ink,true,TextAnchor.MiddleCenter);y+=80;
        Txt(new Rect(x,y,w,51),"가방이 가득 찼습니다. 교체할 카드를 고르세요.",15,muted);y+=56;
        for(int i=0;i<game.Current.items.Count;i++)if(Button(new Rect(x,y+i*42,w,36),LifeGame.ItemNames[game.Current.items[i]],false,MyTurn))Send("reward",i);
        if(Button(new Rect(x,y+game.Current.items.Count*42+12,w,43),"새 보상은 받지 않기",true,MyTurn))Send("reward",-1);
    }

    void InventoryScreen(){
        Fill(new Rect(0,0,1600,900),new Color(.025f,.035f,.055f,.98f));Image(new Rect(200,0,1200,900),cardArt);
        Frame(new Rect(10,13,180,873));Brand(new Rect(24,29,152,50),true);OneLine(new Rect(24,111,152,58),"아이템 카드",22,cream,true,TextAnchor.MiddleCenter);Rule(32,191,136);
        Player p=started&&game.s.players.Count>0?game.s.players[FocusPlayer]:null;
        Txt(new Rect(32,222,137,74),p==null?"아이템 안내":p.name+"의 가방\n"+p.items.Count+" / 3",18,cream,true,TextAnchor.MiddleCenter);
        if(p!=null)for(int i=0;i<p.items.Count;i++)if(Button(new Rect(25,326+i*74,150,62),LifeGame.ItemNames[p.items[i]],selectedItem==p.items[i]))selectedItem=p.items[i];
        Txt(new Rect(30,679,140,143),"개인 차례마다 1개\n\n공동 활동 중에는\n사용할 수 없습니다.",15,faint,false,TextAnchor.MiddleCenter);
        for(int item=0;item<6;item++){
            Rect src=cardCrops[item];Rect target=new Rect(200+src.x*1200/1448f,src.y*900/1086f,src.width*1200/1448f,src.height*900/1086f);
            if(GUI.Button(target,GUIContent.none,GUIStyle.none))selectedItem=item;
            if(p!=null){int count=p.items.Count(v=>v==item);Frame(new Rect(target.xMax-79,target.yMax-31,66,28),false,count>0);Txt(new Rect(target.xMax-73,target.yMax-27,54,21),"보유 "+count,13,cream,true,TextAnchor.MiddleCenter);}
            if(selectedItem==item){Outline(target,3,gold);}
        }
        Frame(new Rect(1410,13,180,873));if(Button(new Rect(1427,30,146,46),"닫기  ×"))inventoryOpen=false;
        if(selectedItem<0)selectedItem=p!=null&&p.items.Count>0?p.items[0]:0;int selected=Mathf.Clamp(selectedItem,0,5);
        Txt(new Rect(1425,146,150,78),LifeGame.ItemNames[selected],25,cream,true,TextAnchor.MiddleCenter);Rule(1430,244,140);Txt(new Rect(1428,277,145,128),LifeGame.ItemEffects[selected],22,gold,true,TextAnchor.MiddleCenter);
        string reason="아이템 안내입니다.";bool usable=false;int inventoryIndex=p==null?-1:p.items.IndexOf(selected);
        if(p!=null){if(inventoryIndex<0)reason="보유하지 않은 카드입니다.";else if(game.s.phase!="roll"&&game.s.phase!="choice")reason="개인 사건을 선택하기 전에 사용할 수 있습니다.";else if(!MyTurn)reason="나의 차례에 사용할 수 있습니다.";else if(game.s.itemUsed)reason="이번 차례에는 이미 아이템을 사용했습니다.";else if(selected==5&&(game.s.phase!="choice"||!game.content.Get(game.s.card).choices.Any(c=>c.delta[0]<0)))reason="돈을 사용하는 개인 사건에서 선택할 수 있습니다.";else{usable=true;reason=selected==5?"유료 선택의 비용을 5 줄입니다. 선택 확정 시 소모됩니다.":"사용 즉시 효과가 적용됩니다.";}}
        Txt(new Rect(1426,462,148,160),reason,16,faint,false,TextAnchor.MiddleCenter);if(Button(new Rect(1425,702,150,64),selected==5&&game.s.discount?"할인 선택 취소":"카드 사용하기",true,usable)){Send("item",inventoryIndex);if(selected!=5)inventoryOpen=false;}
    }
}
}
