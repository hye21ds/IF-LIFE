using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    bool ItemPopupVisible {get{return started&&game.s.itemPopupRemaining>0&&game.s.itemPopupCard>=0&&game.s.itemPopupCard<6;}}
    void ItemCardPopup(){
        var s=game.s;int item=s.itemPopupCard;
        Fill(new Rect(0,0,1600,900),new Color(.01f,.02f,.045f,.86f));Frame(new Rect(450,45,700,810));
        OneLine(new Rect(475,66,650,45),s.itemPopupMode=="prepared"?"할인권 사용 준비":"아이템 카드를 사용했습니다!",28,gold,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(480,114,640,31),s.itemPopupPlayer+" · "+LifeGame.ItemNames[item],22,cream,true,TextAnchor.MiddleCenter);
        Rect source=cardCrops[item];float h=535,w=h*source.width/source.height;Rect target=new Rect(800-w/2,156,w,h);Crop(target,cardArt,source);
        Txt(new Rect(490,701,620,48),s.itemPopupEffect,20,cream,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(650,756,300,52),MyTurn?"확인 · 계속하기 →":"친구의 카드 사용을 확인하는 중",true,MyTurn))Send("dismiss-item");
        OneLine(new Rect(500,818,600,25),Mathf.CeilToInt(s.itemPopupRemaining)+"초 후 자동으로 계속합니다 · 이 동안 선택 시간은 멈춥니다",14,faint,false,TextAnchor.MiddleCenter);
    }
}
}
