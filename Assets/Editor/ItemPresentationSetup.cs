using System;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class ItemPresentationSetup {
    static LifeGame NewGame(){var g=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));g.Add("혜나",0,0);g.Add("종서",1,1);foreach(var p in g.s.players)p.ready=true;g.Start();g.Current.items.Clear();return g;}
    [MenuItem("IF LIFE/아이템 카드 확대 검사")]
    public static void Tests(){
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
        Debug.Log("IF LIFE ITEM POPUP CHECKS PASSED: six items, consumption, discount, cap, pause/resume, serialized popup");
    }
    public static void Build(){Tests();ConversationSetup.Tests();CharacterSetup.Tests();LoginSetup.Build();}
}
