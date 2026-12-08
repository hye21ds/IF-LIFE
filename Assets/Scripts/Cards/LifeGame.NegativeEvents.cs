using System;
namespace IFLife {
public partial class LifeGame {
    // Called once by authoritative Open(), never by rendering or client snapshots.
    void ApplyNegativeEvent(){
        if(s.phase!="choice")return;var card=content.Get(s.card);if(card.kind!="negative")return;
        var p=Current;s.negativeBefore=(int[])p.stats.Clone();Apply(p,card.choices[0].delta);
        s.negativeAfter=(int[])p.stats.Clone();s.negativeCard=card.id;
        var actual=new int[5];for(int i=0;i<5;i++)actual[i]=s.negativeAfter[i]-s.negativeBefore[i];
        string effect=Effect(new Choice{delta=actual});
        p.history.Add(new History{card=card.id,title=card.title,choice="주의 이벤트 · "+card.title,effect=effect,index=0,tags=new[]{"crisis"}});
        if(p.negativeCards==null)p.negativeCards=new System.Collections.Generic.List<string>();p.negativeCards.Add(card.id);
        p.recent=card.title;Log(p.name+" · 주의 이벤트 · "+card.title+"  /  "+effect);
        s.result=card.title+"\n"+effect;s.phase="result";s.remaining=12;s.discount=false;
    }
}
}
