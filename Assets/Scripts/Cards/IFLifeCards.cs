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
    int itemExchangeSerial=-1,itemExchangeSeat=-1,itemExchangeIndex=-1,itemExchangeCard=-1,itemExchangeDonor=-1;

    void RewardScreen(float x,float w,bool inResult=false){
        float y=inResult?491:253;Txt(new Rect(x,y,w,75),"새 보상 · "+LifeGame.ItemNames[Mathf.Clamp(game.pendingItem,0,5)],21,ink,true,TextAnchor.MiddleCenter);y+=80;
        Txt(new Rect(x,y,w,51),"가방이 가득 찼습니다. 교체할 카드를 고르세요.",15,muted);y+=56;
        for(int i=0;i<game.Current.items.Count;i++)if(Button(new Rect(x,y+i*42,w,36),LifeGame.ItemNames[game.Current.items[i]],false,MyTurn))Send("reward",i);
        if(Button(new Rect(x,y+game.Current.items.Count*42+12,w,43),"새 보상은 받지 않기",true,MyTurn))Send("reward",-1);
    }

    void InventoryScreen(){
        if(itemExchangeCard>=0){
            if(CanShowItemExchange())ItemExchangeScreen();
            else{CloseItemExchange();inventoryOpen=false;}
            return;
        }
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
        string expected=p==null?LifeGame.ItemEffects[selected]:blockedByGrowth?"성장도 100\n능력치 교환":"현재 예상 효과\n"+game.PreviewItemEffect(p,selected);
        Txt(new Rect(1428,277,145,128),expected,22,gold,true,TextAnchor.MiddleCenter);
        string reason="아이템 안내입니다.";bool usable=false;int inventoryIndex=p==null?-1:p.items.IndexOf(selected);
        if(p!=null){
            if(inventoryIndex<0)reason="보유하지 않은 카드입니다.";
            else if(!MyTurn)reason="나의 차례에 사용할 수 있습니다.";
            else if(game.s.phase!="roll"&&game.s.phase!="choice")reason="주사위를 굴리거나 개인 사건을 선택하기 전에 사용합니다.";
            else if(game.s.itemUsed)reason="이번 차례에는 이미 아이템을 사용했습니다.";
            else if(selected==5&&(game.s.phase!="choice"||!game.content.Get(game.s.card).choices.Any(c=>c.delta[0]<0)))reason="돈을 사용하는 개인 사건에서 선택할 수 있습니다.";
            else if(blockedByGrowth){
                if(p.itemExchangeUsed)reason="이번 판의 교환 기회를 사용했습니다.";
                else if(!game.HasBasicItemExchangeNeed(p,selected))reason="목표에 필요한 능력치가 부족할 때 교환할 수 있습니다.";
                else if(!CanShowItemExchangeChoice(p,selected))reason="교환할 수 있는 여유 능력치가 없습니다.";
                else{usable=true;reason="다른 능력치의 여유분을 최대 3점 옮깁니다. 한 판에 한 번 사용할 수 있습니다.";}
            }
            else{usable=true;reason=selected==5?"유료 선택의 비용을 최대 5 줄입니다. 선택 확정 시 소모됩니다.":"사용 즉시 효과가 적용됩니다.";}
        }
        string action=blockedByGrowth?"교환 미리보기":selected==5&&game.s.discount?"할인 선택 취소":"카드 사용하기";
        Txt(new Rect(1426,462,148,160),reason,16,faint,false,TextAnchor.MiddleCenter);
        if(Button(new Rect(1425,702,150,64),action,true,usable)){
            if(blockedByGrowth)OpenItemExchange(inventoryIndex,selected);
            else{Send("item",inventoryIndex);inventoryOpen=false;}
        }
    }

    bool CanShowItemExchangeChoice(Player player,int item){
        return game.s.remaining>0&&Enumerable.Range(0,LifeGame.StatNames.Length)
            .Any(donor=>game.PreviewItemExchange(player,item,donor)!=null);
    }

    void OpenItemExchange(int inventoryIndex,int item){
        itemExchangeSerial=game.s.serial;
        itemExchangeSeat=FocusPlayer;
        itemExchangeIndex=inventoryIndex;
        itemExchangeCard=item;
        itemExchangeDonor=-1;
    }

    void CloseItemExchange(){
        itemExchangeSerial=itemExchangeSeat=itemExchangeIndex=itemExchangeCard=itemExchangeDonor=-1;
    }

    bool CanShowItemExchange(){
        var state=game.s;
        if(!MatchInProgress||!MyTurn||state.serial!=itemExchangeSerial||state.turn!=itemExchangeSeat||
            state.itemUsed||state.itemPopupRemaining>0||state.remaining<=0||
            (state.phase!="roll"&&state.phase!="choice"))return false;
        var player=game.Current;
        return player.connected&&itemExchangeIndex>=0&&itemExchangeIndex<player.items.Count&&
            player.items[itemExchangeIndex]==itemExchangeCard&&CanShowItemExchangeChoice(player,itemExchangeCard);
    }

    void ItemExchangeScreen(){
        var player=game.Current;
        int target=LifeGame.ItemStat(itemExchangeCard);
        Fill(new Rect(0,0,1600,900),new Color(.025f,.035f,.055f,.95f));
        Frame(new Rect(221,137,1158,604));
        OneLine(new Rect(255,158,1060,53),"가방 교환",33,cream,true);
        OneLine(new Rect(257,215,1060,35),"여유 있는 능력치에서 목표에 부족한 능력치로 최대 3점을 옮깁니다. 판당 한 번 쓸 수 있습니다.",20,faint);

        Rect source=cardCrops[itemExchangeCard];
        float imageHeight=323f;
        float imageWidth=imageHeight*source.width/source.height;
        Crop(new Rect(405-imageWidth*.5f,274,imageWidth,imageHeight),cardArt,source);
        OneLine(new Rect(271,613,268,40),LifeGame.ItemNames[itemExchangeCard],22,cream,true,TextAnchor.MiddleCenter);

        OneLine(new Rect(586,274,360,39),"내줄 능력치",24,gold,true);
        int row=0;
        for(int donor=0;donor<LifeGame.StatNames.Length;donor++){
            if(donor==target)continue;
            var projected=game.PreviewItemExchange(player,itemExchangeCard,donor);
            string name=LifeGame.StatNames[donor];
            string label=projected==null?name+" · 여유분 없음":name+"  "+player.stats[donor]+" → "+projected[donor];
            if(Button(new Rect(585,327+row*64,338,49),label,itemExchangeDonor==donor,projected!=null))
                itemExchangeDonor=donor;
            row++;
        }

        var preview=game.PreviewItemExchange(player,itemExchangeCard,itemExchangeDonor);
        Frame(new Rect(956,271,382,304));
        OneLine(new Rect(977,285,338,43),"교환 후",24,gold,true,TextAnchor.MiddleCenter);
        if(preview==null){
            Txt(new Rect(983,360,326,105),"내줄 능력치를 고르면 교환 결과를 미리 볼 수 있어요.",22,faint,false,TextAnchor.MiddleCenter);
        }else{
            OneLine(new Rect(983,347,326,39),LifeGame.StatNames[target]+"  "+player.stats[target]+" → "+preview[target],25,cream,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(983,390,326,39),LifeGame.StatNames[itemExchangeDonor]+"  "+player.stats[itemExchangeDonor]+" → "+preview[itemExchangeDonor],21,faint,false,TextAnchor.MiddleCenter);
            Rule(999,446,300);
            OneLine(new Rect(983,463,326,36),GoalName(player),20,faint,false,TextAnchor.MiddleCenter);
            OneLine(new Rect(983,502,326,43),LifeGame.GoalPercentText(player)+" → "+LifeGame.GoalPercentText(player,preview),27,gold,true,TextAnchor.MiddleCenter);
        }

        if(Button(new Rect(956,607,144,49),"가방으로 돌아가기"))CloseItemExchange();
        if(Button(new Rect(1112,607,226,49),"카드 1장으로 교환",true,preview!=null)){
            Send("item-exchange",itemExchangeIndex,itemExchangeCard+":"+itemExchangeDonor);
            CloseItemExchange();
            inventoryOpen=false;
        }
    }
}
}
