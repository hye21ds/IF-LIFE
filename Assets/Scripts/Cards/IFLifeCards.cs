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



    void RewardScreen(float x,float w,bool inResult=false){
        float y=inResult?491:253;Txt(new Rect(x,y,w,75),"새 보상 · "+LifeGame.ItemNames[Mathf.Clamp(game.pendingItem,0,5)],21,ink,true,TextAnchor.MiddleCenter);y+=80;
        Txt(new Rect(x,y,w,51),"가방이 가득 찼습니다. 교체할 카드를 고르세요.",15,muted);y+=56;
        for(int i=0;i<game.Current.items.Count;i++)if(Button(new Rect(x,y+i*42,w,36),LifeGame.ItemNames[game.Current.items[i]],false,MyTurn))Send("reward",i);
        if(Button(new Rect(x,y+game.Current.items.Count*42+12,w,43),"새 보상은 받지 않기",true,MyTurn))Send("reward",-1);
    }

    void InventoryScreen(){
        if(negativeBagTab){NegativeInventoryScreen();return;}
        Fill(new Rect(0,0,1600,900),new Color(.025f,.035f,.055f,.98f));Image(new Rect(200,0,1200,900),cardArt);
        Frame(new Rect(10,13,180,873));Brand(new Rect(24,29,152,50),true);OneLine(new Rect(24,111,152,58),"아이템 카드",22,cream,true,TextAnchor.MiddleCenter);Rule(32,191,136);
        Player p=started&&game.s.players.Count>0?game.s.players[FocusPlayer]:null;
        Txt(new Rect(32,222,137,74),p==null?"아이템 안내":p.name+"의 가방\n"+p.items.Count+" / 3",18,cream,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(25,306,150,39),"부정 카드 보관함"))negativeBagTab=true;
        if(p!=null)for(int i=0;i<p.items.Count;i++)if(Button(new Rect(25,365+i*74,150,62),LifeGame.ItemNames[p.items[i]],selectedItem==p.items[i]))selectedItem=p.items[i];
        Txt(new Rect(30,679,140,143),"개인 차례마다 1개\n\n공동 활동 중에는\n사용할 수 없습니다.",15,faint,false,TextAnchor.MiddleCenter);
        for(int item=0;item<6;item++){
            Rect src=cardCrops[item];Rect target=new Rect(200+src.x*1200/1448f,src.y*900/1086f,src.width*1200/1448f,src.height*900/1086f);
            if(GUI.Button(target,GUIContent.none,GUIStyle.none))selectedItem=item;
            if(p!=null){int count=p.items.Count(v=>v==item);Frame(new Rect(target.xMax-79,target.yMax-31,66,28),false,count>0);Txt(new Rect(target.xMax-73,target.yMax-27,54,21),"보유 "+count,13,cream,true,TextAnchor.MiddleCenter);}
            if(selectedItem==item){Outline(target,3,gold);}
        }
        Frame(new Rect(1410,13,180,873));if(Button(new Rect(1427,30,146,46),"닫기  ×"))inventoryOpen=false;
        if(selectedItem<0)selectedItem=p!=null&&p.items.Count>0?p.items[0]:0;int selected=Mathf.Clamp(selectedItem,0,5);
        Txt(new Rect(1425,146,150,78),LifeGame.ItemNames[selected],25,cream,true,TextAnchor.MiddleCenter);
        Rule(1430,244,140);
        bool blockedByGrowth=p!=null&&selected!=5&&LifeGame.ItemGrowthGain(p)==0;
        string expected=p==null?LifeGame.ItemEffects[selected]:blockedByGrowth?"현재 예상 효과\n능력치 변화 없음":"현재 예상 효과\n"+game.PreviewItemEffect(p,selected);
        Txt(new Rect(1428,277,145,128),expected,22,gold,true,TextAnchor.MiddleCenter);
        string reason="아이템 안내입니다.";bool usable=false;int inventoryIndex=p==null?-1:p.items.IndexOf(selected);
        if(p!=null){
            if(inventoryIndex<0)reason="보유하지 않은 카드입니다.";
            else if(!MyTurn)reason="나의 차례에 사용할 수 있습니다.";
            else if(game.s.phase!="roll"&&game.s.phase!="choice")reason="주사위를 굴리거나 개인 사건을 선택하기 전에 사용합니다.";
            else if(game.s.itemUsed)reason="이번 차례에는 이미 아이템을 사용했습니다.";
            else if(selected==5&&(game.s.phase!="choice"||!game.content.Get(game.s.card).choices.Any(c=>c.delta[0]<0)))reason="돈을 사용하는 개인 사건에서 선택할 수 있습니다.";
            else if(blockedByGrowth)reason="성장도 100으로 카드가 보관됩니다. 능력치에 여유가 생기면 사용할 수 있습니다.";
            else{usable=true;reason=selected==5?"유료 선택의 비용을 최대 5 줄입니다. 선택 확정 시 소모됩니다.":"사용 즉시 효과가 적용됩니다.";}
        }
        Txt(new Rect(1426,462,148,160),reason,16,faint,false,TextAnchor.MiddleCenter);if(Button(new Rect(1425,702,150,64),selected==5&&game.s.discount?"할인 선택 취소":"카드 사용하기",true,usable)){Send("item",inventoryIndex);inventoryOpen=false;}
    }
}
}
