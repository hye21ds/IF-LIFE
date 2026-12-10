using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    bool ItemPopupVisible {get{return started&&game.s.itemPopupRemaining>0&&game.s.itemPopupCard>=0&&game.s.itemPopupCard<6;}}
    void ItemCardPopup(){
        var state=game.s;
        int item=state.itemPopupCard;
        Fill(new Rect(0,0,1600,900),new Color(.01f,.02f,.045f,.82f));
        Frame(new Rect(417,132,766,631));
        OneLine(new Rect(460,159,680,34),state.itemPopupPlayer+(state.itemPopupMode=="prepared"?" · 할인권 준비":" · 카드 사용"),21,faint);
        OneLine(new Rect(457,199,688,49),LifeGame.ItemNames[item],36,cream,true);
        DrawInventoryArt(new Rect(459,263,682,283),cardArt,itemIllustrations[item]);
        Txt(new Rect(460,566,680,63),state.itemPopupEffect,26,cream,true);
        OneLine(new Rect(460,672,298,31),Mathf.CeilToInt(state.itemPopupRemaining)+"초 뒤 계속",18,faint);
        string action=MyTurn?"확인":"친구가 확인하는 중";
        if(Button(new Rect(866,660,276,55),action,true,MyTurn))Send("dismiss-item");
    }
}
}
