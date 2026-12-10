using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    Texture2D lifeJournalArt;

    bool ChoiceResultVisible {get{return started&&game.s.phase=="result"&&game.s.choiceResultPending&&game.s.choiceBefore.Length==5&&game.s.choiceAfter.Length==5;}}

    void ChoiceResultScreen(){
        if(lifeJournalArt==null)lifeJournalArt=Resources.Load<Texture2D>("Results/life-journal-at-dusk");
        if(lifeJournalArt!=null)GUI.DrawTexture(new Rect(0,0,1600,900),lifeJournalArt,ScaleMode.ScaleAndCrop);
        else Backdrop(.72f);
        var state=game.s;
        var player=game.Current;
        var history=player.history.Last();
        Frame(new Rect(68,76,654,745));
        DrawCharacterPortrait(new Rect(106,111,51,51),player.avatar,CharacterStageFor(player));
        OneLine(new Rect(174,116,508,34),player.name+"의 인생 기록",24,gold,true);
        OneLine(new Rect(108,177,570,64),history.title,43,cream,true);
        Txt(new Rect(110,255,563,68),history.choice,26,cream,true);
        Rule(111,330,567);

        int changedStats=DrawJournalChanges(state,player,history);
        if(changedStats<=3)
            OneLine(new Rect(111,491,567,36),"개인 목표  ·  "+LifeGame.GoalProgress(player),21,cream,true);

        int after=state.choiceAfter.Sum(),change=after-state.choiceBefore.Sum();
        string growthChange=change==0?"":(change>0?"  ·  +":"  ·  ")+change;
        OneLine(new Rect(111,563,567,32),"성장도  "+after+" / 100"+growthChange,22,gold,true);
        DrawDiceProgress(new Rect(110,603,570,23),Mathf.Clamp01(after/100f));

        string action=MyTurn?ChoiceResultNextAction()+"  →":player.name+" 님이 결과를 확인하는 중";
        if(Button(new Rect(109,659,572,62),action,true,MyTurn))Send("confirm-choice");
        OneLine(new Rect(110,731,570,29),ChoiceResultTransitionNote(),19,cream,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(110,765,570,25),TurnSeconds+"초 후 자동 진행",17,faint,false,TextAnchor.MiddleCenter);
    }

    int DrawJournalChanges(Session state,Player player,History history){
        int[] changed=Enumerable.Range(0,5).Where(i=>state.choiceBefore[i]!=state.choiceAfter[i]).ToArray();
        if(changed.Length==0){
            string note=history.card=="B02"?"선택한 진로 · "+player.route:
                history.card=="B12"?"회고에 남길 주제 · "+player.review:"이번 선택의 능력치 변화 없음";
            OneLine(new Rect(111,361,569,39),note,23,cream,true);
            return 0;
        }
        for(int row=0;row<changed.Length;row++){
            int index=changed[row],before=state.choiceBefore[index],after=state.choiceAfter[index];
            int amount=after-before;
            float y=350+row*39;
            Fill(new Rect(109,y,573,35),new Color(.16f,.21f,.31f,.67f));
            EventIcon(14+index,new Rect(127,y+4,27,27));
            OneLine(new Rect(166,y+1,215,33),LifeGame.StatNames[index],20,cream,true);
            OneLine(new Rect(388,y+1,157,33),before+" → "+after,20,cream,false,TextAnchor.MiddleCenter);
            Color amountColor=amount>0?new Color(.65f,.89f,.68f):new Color(1f,.68f,.59f);
            OneLine(new Rect(555,y+1,105,33),(amount>0?"+":"")+amount,22,amountColor,true,TextAnchor.MiddleRight);
        }
        return changed.Length;
    }
}
}

