using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    bool negativeBagTab;
    int selectedNegativeBag;
    readonly Rect[] negativeEventIllustrations={
        new Rect(289,148,198,122),new Rect(528,149,193,122),new Rect(764,149,193,121),
        new Rect(276,461,201,118),new Rect(523,462,199,119),new Rect(761,461,202,120)
    };

    void NegativeInventoryScreen(){
        if(negativeCardsArt==null)negativeCardsArt=Resources.Load<Texture2D>("Events/negative-cards");
        var player=InventoryPlayer;
        var seen=player?.negativeCards;
        OneLine(new Rect(219,111,515,51),"사건 기록",36,cream,true);
        string countSummary=seen==null||seen.Count==0?"아직 기록된 사건이 없어요.":"만난 사건 "+seen.Count+"회";
        OneLine(new Rect(222,201,411,34),countSummary,21,faint);

        for(int i=0;i<negativeEventIllustrations.Length;i++){
            var card=game.content.Get("G"+(200+i));
            int count=seen?.Count(id=>id==card.id)??0;
            var row=new Rect(222,250+i*63,406,53);
            if(InventoryListRow(row,card.title,count+"회",selectedNegativeBag==i,22))selectedNegativeBag=i;
        }

        int selected=Mathf.Clamp(selectedNegativeBag,0,negativeEventIllustrations.Length-1);
        var detail=game.content.Get("G"+(200+selected));
        var last=player?.history?.LastOrDefault(entry=>entry?.card==detail.id);
        DrawInventoryArt(new Rect(678,211,706,346),negativeCardsArt,negativeEventIllustrations[selected]);
        OneLine(new Rect(680,577,690,33),last==null?"사건 효과":"최근 적용 효과",20,faint);
        OneLine(new Rect(680,610,704,46),last==null?LifeGame.Effect(detail.choices[0]):last.effect,27,cream,true);
        Txt(new Rect(680,674,704,75),detail.description,21,faint);
    }
}
}
