using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    bool negativeBagTab;int selectedNegativeBag;
    void NegativeInventoryScreen(){
        if(negativeCardsArt==null)negativeCardsArt=Resources.Load<Texture2D>("Events/negative-cards");
        Player p=started&&game.s.players.Count>0?game.s.players[FocusPlayer]:null;
        var bag=p?.negativeCards??new System.Collections.Generic.List<string>();
        Fill(new Rect(0,0,1600,900),new Color(.025f,.035f,.055f,.99f));
        Frame(new Rect(10,13,180,873));Brand(new Rect(24,29,152,50),true);OneLine(new Rect(24,111,152,58),"부정 카드 보관함",20,cream,true,TextAnchor.MiddleCenter);Rule(32,191,136);
        Txt(new Rect(32,222,137,74),(p==null?"카드 안내":p.name+"의 가방")+"\n보관 "+bag.Count+"장",18,cream,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(25,306,150,39),"아이템 카드로"))negativeBagTab=false;
        for(int i=0;i<6;i++){var c=game.content.Get("G"+(200+i));int count=bag.Count(id=>id==c.id);if(Button(new Rect(25,367+i*45,150,39),c.title+" · "+count,selectedNegativeBag==i))selectedNegativeBag=i;}
        Txt(new Rect(30,700,140,141),"뽑을 때 효과 적용\n\n보관 기록을 다시 봅니다. 아이템 3칸과 별도 보관됩니다.",15,faint,false,TextAnchor.MiddleCenter);
        OneLine(new Rect(220,23,1160,58),"IF LIFE · 내가 만난 부정 이벤트 카드",32,gold,true,TextAnchor.MiddleCenter);
        for(int i=0;i<6;i++){
            var c=game.content.Get("G"+(200+i));int count=bag.Count(id=>id==c.id);var target=new Rect(277+(i%3)*377,115+(i/3)*373,237,315);
            if(negativeCardsArt!=null)Crop(target,negativeCardsArt,negativeCardCrops[i]);if(selectedNegativeBag==i)Outline(target,3,gold);
            if(GUI.Button(target,new GUIContent("",c.title),GUIStyle.none))selectedNegativeBag=i;
            Frame(new Rect(target.x+135,target.yMax-27,98,25),false,count>0);OneLine(new Rect(target.x+139,target.yMax-25,90,20),"보관 "+count+"장",13,cream,true,TextAnchor.MiddleCenter);
        }
        Frame(new Rect(1410,13,180,873));if(Button(new Rect(1427,30,146,46),"닫기 ×"))inventoryOpen=false;
        var selected=game.content.Get("G"+(200+Mathf.Clamp(selectedNegativeBag,0,5)));
        Txt(new Rect(1425,139,150,75),selected.title,25,cream,true,TextAnchor.MiddleCenter);Rule(1430,230,140);
        Txt(new Rect(1427,255,148,142),"카드 기본 효과\n"+LifeGame.Effect(selected.choices[0]),19,gold,true,TextAnchor.MiddleCenter);
        var last=p?.history.LastOrDefault(h=>h.card==selected.id);
        Txt(new Rect(1427,430,148,182),last==null?"아직 만나지 않은 카드입니다.":"최근 적용 기록\n"+last.effect,18,cream,false,TextAnchor.MiddleCenter);
        Txt(new Rect(1427,673,148,155),"이미 적용된 부정 이벤트의 보관 기록입니다. 다시 피해를 적용하지 않습니다.",16,faint,false,TextAnchor.MiddleCenter);
    }
}
}
