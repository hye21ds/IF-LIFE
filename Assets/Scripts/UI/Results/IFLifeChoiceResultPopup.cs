using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    bool ChoiceResultVisible {get{return started&&game.s.phase=="result"&&game.s.choiceResultPending&&game.s.choiceBefore.Length==5&&game.s.choiceAfter.Length==5;}}
    void ChoiceResultScreen(){
        var s=game.s;var p=game.Current;var card=game.content.Get(s.card);var history=p.history.Last();
        Frame(new Rect(180,100,1240,700));
        OneLine(new Rect(235,125,1130,58),"선택이 기록되었습니다",35,gold,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(240,197,1120,46),p.name+" · "+card.title,25,cream,true,TextAnchor.MiddleCenter);
        Frame(new Rect(240,269,1120,104),false,true);
        OneLine(new Rect(270,288,1060,64),history.choice,35,cream,true,TextAnchor.MiddleCenter);
        Txt(new Rect(270,396,1060,56),card.description,21,faint,false,TextAnchor.MiddleCenter);
        Rule(245,466,1110);
        for(int i=0;i<5;i++){
            float x=250+i*224;int delta=s.choiceAfter[i]-s.choiceBefore[i];
            OneLine(new Rect(x,486,204,37),LifeGame.StatNames[i],23,cream,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(x,530,204,45),s.choiceBefore[i]+" → "+s.choiceAfter[i],30,cream,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(x,579,204,35),delta==0?"변화 없음":(delta>0?"+":"")+delta,23,delta<0?new Color(1,.36f,.30f):delta>0?new Color(.55f,1,.60f):faint,true,TextAnchor.MiddleCenter);
        }
        OneLine(new Rect(300,626,1000,29),"인생 성장도 "+LifeGame.Growth(p)+" / 100 · 실제 반영된 변화입니다",18,gold,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(520,674,560,60),MyTurn?(game.pendingItem>=0?"확인 · 가방 정리하기":"확인 · 다음 이야기로 →"):"친구가 선택 결과를 확인하는 중",true,MyTurn))Send("confirm-choice");
        OneLine(new Rect(350,750,900,28),Mathf.CeilToInt(s.remaining)+"초 후 자동으로 다음 이야기로 진행합니다",16,faint,false,TextAnchor.MiddleCenter);
    }
}
}
