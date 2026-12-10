using System;
using System.Linq;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class ItemPresentationSetup {
    static LifeGame NewGame(bool positionProgress=false){
        var game=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));
        game.Add("혜나",0,0);
        game.Add("종서",1,1);
        foreach(var player in game.s.players)player.ready=true;
        if(positionProgress)game.StartPositionGame();else game.Start();
        game.Current.items.Clear();
        return game;
    }
    static void CheckExchange(bool condition,string message){
        if(!condition)throw new Exception("Item exchange: "+message);
    }
    static LifeGame ExchangeGame(int[] stats){
        var game=NewGame(positionProgress:true);
        game.s.phase="roll";
        game.Current.goal=2;
        game.Current.stats=stats;
        game.Current.items.Add(1);
        return game;
    }
    static void TestExchange(){
        var game=ExchangeGame(new[]{20,18,9,23,30});
        var player=game.Current;
        player.items.Add(1);
        var expected=game.PreviewItemExchange(player,1,1);
        CheckExchange(expected.SequenceEqual(new[]{20,15,12,23,30})&&LifeGame.GoalPercentText(player,expected)=="100%"&&
            player.stats[2]==9&&player.items.Count==2,"preview recomputes the capped trade without changing the game");
        CheckExchange(!game.UseItem(0)&&!game.ReceiveItemExchange(0,"1:2")&&!game.ReceiveItemExchange(0,"4:1")&&
            !game.ReceiveItemExchange(0,"1::1")&&!game.ReceiveItemExchange(0,"1:8")&&player.items.Count==2,
            "ordinary cap use, same-stat donor, wrong card and invalid requests cannot consume anything");

        game.s.remaining=0;
        CheckExchange(!game.ReceiveItemExchange(0,"1:1")&&player.stats[2]==9&&player.items.Count==2&&
            game.s.itemPopupSerial==0,"expired confirmation leaves stats, bag and popup alone");
        game.s.remaining=20;
        player.connected=false;
        CheckExchange(!game.ReceiveItemExchange(0,"1:1")&&player.items.Count==2,"disconnect cannot apply a stale confirmation");
        player.connected=true;
        game.s.phase="retirement";
        CheckExchange(!game.ReceiveItemExchange(0,"1:1")&&player.items.Count==2,"retirement is not a personal turn for item trading");
        game.s.phase="roll";
        CheckExchange(game.ReceiveItemExchange(0,"1:1")&&player.stats.SequenceEqual(expected)&&player.items.Count==1&&
            player.itemExchangeUsed&&game.s.itemUsed&&game.s.itemPopupCard==1,"commit matches preview and updates inventory, turn limit and match limit together");
        CheckExchange(game.s.itemPopupEffect.Contains("지식 18 → 15")&&game.s.itemPopupEffect.Contains("건강 9 → 12"),
            "popup reports both sides of the exchange");
        var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
        CheckExchange(snapshot.players[game.s.turn].itemExchangeUsed,"the used exchange is visible to the guest");
        game.DismissItemCard();
        game.s.itemUsed=false;
        player.stats=new[]{20,18,9,23,30};
        CheckExchange(!game.UseItemExchange(0,1,1)&&player.items.Count==1,"later turns cannot consume a second match exchange");

        var near=ExchangeGame(new[]{23,18,11,22,26});
        CheckExchange(near.PreviewItemExchange(near.Current,1,1).SequenceEqual(new[]{23,17,12,22,26}),
            "the recipient gains only the missing point even when the donor has more");
        var donorLimited=ExchangeGame(new[]{25,13,9,23,30});
        CheckExchange(donorLimited.PreviewItemExchange(donorLimited.Current,1,1).SequenceEqual(new[]{25,12,10,23,30}),
            "the donor keeps its basic target even when the recipient needs more");
        var noSurplus=ExchangeGame(new[]{23,11,9,24,33});
        CheckExchange(noSurplus.PreviewItemExchange(noSurplus.Current,1,1)==null&&
            !noSurplus.ReceiveItemExchange(0,"1:1")&&noSurplus.Current.items.Count==1,"a donor below target cannot fund an exchange");
        var fulfilled=ExchangeGame(new[]{20,18,12,20,30});
        CheckExchange(fulfilled.PreviewItemExchange(fulfilled.Current,1,1)==null,"the exchange cannot raise stretch goal progress");
        var belowCap=ExchangeGame(new[]{20,18,9,22,30});
        CheckExchange(belowCap.PreviewItemExchange(belowCap.Current,1,1)==null&&belowCap.UseItem(0)&&
            belowCap.Current.stats[2]==10&&!belowCap.Current.itemExchangeUsed,"at 99 the regular item still adds the available point");

        game.s.phase="ending";
        CheckExchange(game.RetryMatch()&&game.s.players.All(seat=>!seat.itemExchangeUsed),"the rematch resets the exchange limit");
    }
    [MenuItem("IF LIFE/아이템 카드 확대 검사")]
    public static void Tests(){
        TestExchange();
        for(int item=0;item<5;item++){
            var g=NewGame();g.Current.items.Add(item);int stat=item==4?0:item+1;
            if(!g.UseItem(0)||g.s.itemPopupCard!=item||g.s.itemPopupMode!="used"||g.Current.stats[stat]!=20||g.Current.items.Count!=0)throw new Exception("Item popup/use mismatch "+item);
            int serial=g.s.itemPopupSerial;float timer=g.s.remaining;g.Tick(1);if(g.s.remaining!=timer||g.s.itemPopupRemaining>=4.5f)throw new Exception("Selection timer did not pause");
            if(g.UseItem(0)||g.s.itemPopupSerial!=serial)throw new Exception("Duplicate item popup");g.DismissItemCard();g.Tick(.25f);if(g.s.remaining>=timer)throw new Exception("Timer did not resume");
        }
        var discount=NewGame();discount.s.phase="choice";discount.s.card="B04";discount.Current.items.Add(5);if(!discount.UseItem(0)||discount.s.itemPopupCard!=5||discount.s.itemPopupMode!="prepared"||discount.Current.items.Count!=1)throw new Exception("Discount preparation mismatch");discount.DismissItemCard();if(!discount.Choose(0)||discount.Current.items.Count!=0||discount.s.itemPopupMode!="used"||discount.s.itemPopupCard!=5||discount.Current.stats[0]!=5)throw new Exception("Discount consumption mismatch");
        var copy=JsonUtility.FromJson<Session>(JsonUtility.ToJson(discount.s));if(copy.itemPopupCard!=5||copy.itemPopupPlayer!="혜나"||copy.itemPopupRemaining<=0)throw new Exception("Network popup state lost");
        var cancelled=NewGame();cancelled.s.phase="choice";cancelled.s.card="B04";cancelled.Current.items.Add(5);cancelled.UseItem(0);cancelled.DismissItemCard();int prepared=cancelled.s.itemPopupSerial;cancelled.UseItem(0);if(cancelled.s.discount||cancelled.Current.items.Count!=1||cancelled.s.itemPopupSerial!=prepared)throw new Exception("Cancel must not consume or reopen popup");
        var capped=NewGame();capped.Current.stats=new[]{0,98,0,0,0};capped.Current.items.Add(0);capped.UseItem(0);if(capped.Current.stats[1]!=100||!capped.s.itemPopupEffect.Contains("+2"))throw new Exception("Capped effect not reflected");
        var invalid=NewGame();if(invalid.UseItem(0)||invalid.s.itemPopupSerial!=0)throw new Exception("Failed use showed popup");
        if(Resources.Load<Texture2D>("Cards/item-cards")==null)throw new Exception("Card art missing");
        Debug.Log("IF LIFE ITEM POPUP CHECKS PASSED: six items, consumption, discount, exact cap exchange, pause/resume, serialized popup and rematch reset");
    }
    public static void Build(){Tests();ConversationSetup.Tests();CharacterSetup.Tests();LoginSetup.Build();}
}
