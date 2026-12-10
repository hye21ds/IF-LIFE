using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 사건 카드, 아이템 카드 선택과 사용 화면
public partial class IFLifeApp {
    readonly Rect[] itemIllustrations={
        new Rect(238,176,286,164),new Rect(586,176,293,164),new Rect(937,174,289,164),
        new Rect(207,578,310,170),new Rect(574,580,313,171),new Rect(947,581,314,165)
    };
    bool inventoryGuideTab;
    int itemExchangeSerial=-1,itemExchangeSeat=-1,itemExchangeIndex=-1,itemExchangeCard=-1,itemExchangeDonor=-1;

    void RewardScreen(float x,float w,bool inResult=false){
        float y=inResult?491:253;Txt(new Rect(x,y,w,75),"새 보상 · "+LifeGame.ItemNames[Mathf.Clamp(game.pendingItem,0,5)],21,ink,true,TextAnchor.MiddleCenter);y+=80;
        Txt(new Rect(x,y,w,51),"가방이 가득 찼습니다. 교체할 카드를 고르세요.",15,muted);y+=56;
        for(int i=0;i<game.Current.items.Count;i++)if(Button(new Rect(x,y+i*42,w,36),LifeGame.ItemNames[game.Current.items[i]],false,MyTurn))Send("reward",i);
        if(Button(new Rect(x,y+game.Current.items.Count*42+12,w,43),"새 보상은 받지 않기",true,MyTurn))Send("reward",-1);
    }

    Player InventoryPlayer=>started&&game.s.players.Count>0?game.s.players[FocusPlayer]:null;

    void OpenInventory(bool guide=false){
        inventoryGuideTab=guide;
        negativeBagTab=false;
        inventoryOpen=true;
        CloseItemExchange();
    }

    void InventoryScreen(){
        if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape){
            if(itemExchangeCard>=0)CloseItemExchange();
            else inventoryOpen=false;
            Event.current.Use();
            return;
        }
        if(itemExchangeCard>=0){
            if(CanShowItemExchange())ItemExchangeScreen();
            else CloseItemExchange();
            return;
        }

        var player=InventoryPlayer;
        Fill(new Rect(0,0,1600,900),new Color(.024f,.036f,.05f,.84f));
        Frame(new Rect(177,82,1246,728));
        if(Button(new Rect(1305,113,79,40),"닫기")){
            inventoryOpen=false;
            return;
        }
        if(player!=null&&Button(new Rect(866,113,124,40),"나의 가방",!inventoryGuideTab&&!negativeBagTab)){
            inventoryGuideTab=negativeBagTab=false;
        }
        if(Button(new Rect(1000,113,132,40),"카드 안내",inventoryGuideTab&&!negativeBagTab)){
            inventoryGuideTab=true;
            negativeBagTab=false;
        }
        if(Button(new Rect(1143,113,130,40),"사건 기록",negativeBagTab))negativeBagTab=true;
        Fill(new Rect(219,181,1165,1),new Color(.38f,.43f,.48f,.65f));

        if(negativeBagTab)NegativeInventoryScreen();
        else if(inventoryGuideTab||player==null)DrawItemGuide();
        else DrawOwnedItems(player);
    }

    void DrawOwnedItems(Player player){
        OneLine(new Rect(219,111,515,51),player.name+"의 가방",36,cream,true);
        OneLine(new Rect(222,201,411,34),"보유 카드  "+player.items.Count+" / 3",21,faint);
        if(player.items.Count==0){
            OneLine(new Rect(222,276,595,40),"가방이 비었어요.",28,cream,true);
            Txt(new Rect(224,328,604,76),"이벤트 칸이나 이야기 보상에서 아이템을 얻을 수 있어요.",21,faint);
            return;
        }

        if(!player.items.Contains(selectedItem))selectedItem=player.items[0];
        int row=0;
        foreach(int item in player.items.Distinct()){
            var rect=new Rect(222,250+row*83,406,68);
            string quantity=player.items.Count(value=>value==item)+"장";
            if(InventoryListRow(rect,LifeGame.ItemNames[item],quantity,selectedItem==item,26))selectedItem=item;
            row++;
        }

        int selected=selectedItem;
        bool exchange=selected!=5&&LifeGame.ItemGrowthGain(player)==0;
        string restriction=ItemRestriction(player,selected,exchange);
        string effect=exchange?"능력치 교환":game.PreviewItemEffect(player,selected);
        DrawInventoryArt(new Rect(678,211,706,346),cardArt,itemIllustrations[selected]);
        OneLine(new Rect(678,579,700,52),effect,36,cream,true);
        string note=restriction??(exchange?"여유 능력치에서 목표까지 최대 3점을 옮겨요. 한 판에 한 번 쓸 수 있어요.":
            selected==5?(game.s.discount?"이 선택에 할인이 걸려 있어요.":"유료 선택을 확정할 때 카드가 소모돼요."):"");
        Txt(new Rect(681,644,423,82),note,21,faint);
        string action=exchange?"교환 미리보기":selected==5&&game.s.discount?"할인 취소":"카드 사용";
        if(Button(new Rect(1116,658,268,62),action,true,restriction==null)){
            int inventoryIndex=player.items.IndexOf(selected);
            if(exchange)OpenItemExchange(inventoryIndex,selected);
            else{
                Send("item",inventoryIndex);
                inventoryOpen=false;
            }
        }
    }

    string ItemRestriction(Player player,int item,bool exchange){
        if(!MyTurn)return "내 차례에 사용할 수 있어요.";
        if(game.s.phase!="roll"&&game.s.phase!="choice")return "주사위를 굴리거나 이야기를 고르기 전에 쓸 수 있어요.";
        if(game.s.itemUsed)return "이번 차례에는 이미 카드를 썼어요.";
        if(item==5&&(game.s.phase!="choice"||!game.content.Get(game.s.card).choices.Any(choice=>choice.delta[0]<0)))
            return "돈이 드는 선택이 있을 때 쓸 수 있어요.";
        if(exchange){
            if(player.itemExchangeUsed)return "이번 판에는 이미 교환했어요.";
            if(!game.HasBasicItemExchangeNeed(player,item))return "목표에 부족한 능력치가 있을 때 교환할 수 있어요.";
            if(!CanShowItemExchangeChoice(player,item))return "교환할 여유 능력치가 없어요.";
        }
        return null;
    }

    void DrawItemGuide(){
        OneLine(new Rect(219,111,515,51),"아이템 카드",36,cream,true);
        OneLine(new Rect(222,200,1163,35),"내 차례에 카드 한 장을 쓸 수 있어요. 할인권은 돈이 드는 선택에서만 쓸 수 있어요.",21,faint);
        for(int item=0;item<LifeGame.ItemNames.Length;item++){
            float x=222+(item%3)*394;
            float y=252+(item/3)*242;
            var art=new Rect(x,y,372,158);
            DrawInventoryArt(art,cardArt,itemIllustrations[item]);
            OneLine(new Rect(x,y+167,372,33),LifeGame.ItemNames[item],24,cream,true);
            OneLine(new Rect(x,y+202,372,27),LifeGame.ItemEffects[item],20,faint);
        }
    }

    bool InventoryListRow(Rect rect,string title,string quantity,bool selected,int titleSize){
        const float countWidth=54;
        bool hover=GUI.enabled&&rect.Contains(Event.current.mousePosition);
        string control="inventory.row."+title;
        bool focused=GUI.GetNameOfFocusedControl()==control;
        if(selected||hover||focused)Fill(rect,new Color(.15f,.20f,.26f));
        if(selected)Fill(new Rect(rect.x,rect.y,3,rect.height),gold);
        Fill(new Rect(rect.x,rect.yMax-1,rect.width,1),new Color(.32f,.38f,.44f,.65f));
        OneLine(new Rect(rect.x+15,rect.y,rect.width-countWidth-26,rect.height),title,titleSize,cream,selected);
        OneLine(new Rect(rect.xMax-countWidth-13,rect.y,countWidth,rect.height),quantity,19,faint,false,TextAnchor.MiddleRight);
        GUI.SetNextControlName(control);
        bool selectedRow=GUI.Button(rect,new GUIContent("",title),GUIStyle.none);
        if(selectedRow)PlaySound("ui-click",.4f);
        return selectedRow;
    }

    void DrawInventoryArt(Rect target,Texture2D art,Rect source){
        Fill(target,new Color(.085f,.12f,.17f));
        float ratio=target.width/target.height;
        if(source.width/source.height>ratio){
            float width=source.height*ratio;
            source.x+=(source.width-width)*.5f;
            source.width=width;
        }else{
            float height=source.width/ratio;
            source.y+=(source.height-height)*.5f;
            source.height=height;
        }
        Crop(target,art,source);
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

        DrawInventoryArt(new Rect(255,274,293,259),cardArt,itemIllustrations[itemExchangeCard]);
        OneLine(new Rect(255,552,293,40),LifeGame.ItemNames[itemExchangeCard],24,cream,true,TextAnchor.MiddleCenter);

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
