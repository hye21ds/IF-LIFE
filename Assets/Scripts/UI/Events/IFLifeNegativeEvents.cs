using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D negativeCardsArt;int negativeVisualSerial=-1;float negativeShownAt;
    bool NegativeEventVisible {get{return started&&game.s.phase=="result"&&!string.IsNullOrEmpty(game.s.negativeCard)&&game.s.card==game.s.negativeCard;}}
    readonly Rect[] negativeCardCrops={new Rect(276,94,231,307),new Rect(512,94,224,307),new Rect(747,94,232,307),new Rect(266,409,233,305),new Rect(507,409,233,305),new Rect(746,409,233,305)};
    void NegativeEventScreen(){
        if(negativeCardsArt==null)negativeCardsArt=Resources.Load<Texture2D>("Events/negative-cards");
        if(negativeVisualSerial!=game.s.serial){negativeVisualSerial=game.s.serial;negativeShownAt=Time.unscaledTime;}
        var s=game.s;var card=game.content.Get(s.card);int index=Mathf.Clamp(int.Parse(card.id.Substring(1))-200,0,5);
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.76f));Frame(new Rect(258,122,1084,662));
        OneLine(new Rect(310,145,980,51),"주의 이벤트 발생 · "+card.title,32,new Color(1,.64f,.45f),true,TextAnchor.MiddleCenter);
        Rule(300,208,1000);OneLine(new Rect(642,209,650,23),string.IsNullOrEmpty(s.pendingLandingFollowup)?"도착 칸 · 이벤트 / 부정 카드 자동 적용":"도착 칸 · 이벤트 / 확인 후 방학 후속 이야기로 이어집니다",13,faint);if(negativeCardsArt!=null)Crop(new Rect(292,235,310,414),negativeCardsArt,negativeCardCrops[index]);
        Txt(new Rect(642,234,650,70),card.description,22,cream);
        OneLine(new Rect(648,304,635,31),"능력치에 즉시 반영되었습니다",19,gold,true);
        float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-negativeShownAt)/.85f);
        for(int i=0;i<5;i++){
            int before=s.negativeBefore[i],after=s.negativeAfter[i],delta=after-before;
            float y=347+i*57;Frame(new Rect(642,y,652,51));EventIcon(14+i,new Rect(655,y+10,29,27));
            OneLine(new Rect(695,y+5,125,37),LifeGame.StatNames[i],22,cream,true);
            int animated=Mathf.RoundToInt(Mathf.Lerp(before,after,t));
            OneLine(new Rect(830,y+5,245,37),before+" → "+animated,25,cream,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(1090,y+5,185,37),delta<0?"▼ "+delta:"변화 없음",22,delta<0?new Color(1,.30f,.28f):faint,true,TextAnchor.MiddleCenter);
        }
        OneLine(new Rect(300,657,302,64),"자동 적용 · 가방의 부정 카드함에 보관",15,faint,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(650,664,636,57),MyTurn?"확인 · 다음 이야기로 →":"친구가 확인하는 중",true,MyTurn))Send("next");
        OneLine(new Rect(648,731,640,30),Mathf.CeilToInt(s.remaining)+"초 후 다음 이야기로 · 능력치는 0 아래로 내려가지 않습니다",15,faint,false,TextAnchor.MiddleCenter);
    }
}
}

