using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    Texture2D lifeJournalArt;
    int choiceRevealSerial=-1;
    float choiceRevealStarted;

    bool ChoiceResultVisible {get{return started&&game.s.phase=="result"&&game.s.choiceResultPending&&game.s.choiceBefore.Length==5&&game.s.choiceAfter.Length==5;}}

    void ChoiceResultScreen(){
        if(lifeJournalArt==null)lifeJournalArt=Resources.Load<Texture2D>("Results/life-journal-at-dusk");
        if(lifeJournalArt!=null)GUI.DrawTexture(new Rect(0,0,1600,900),lifeJournalArt,ScaleMode.ScaleAndCrop);
        else Backdrop(.72f);
        var state=game.s;
        var player=game.Current;
        var history=player.history.Last();
        float reveal=ChoiceFeedbackProgress(state);
        Frame(new Rect(68,76,654,745));
        DrawCharacterPortrait(new Rect(106,111,51,51),player.avatar,CharacterStageFor(player));
        OneLine(new Rect(174,116,508,34),player.name+"의 인생 기록",24,gold,true);
        OneLine(new Rect(108,177,570,64),history.title,43,cream,true);
        Txt(new Rect(110,255,563,68),history.choice,26,cream,true);
        Rule(111,330,567);

        int changedStats=DrawJournalChanges(state,player,history,reveal);
        if(changedStats<=3)
            OneLine(new Rect(111,491,567,36),game.UsesGoalRanking
                ?GoalChangeLabel(player,state.choiceAfter,state.choiceBefore)
                :PlayerGoalLabel(player),21,cream,true);
        if(history.card=="B01"&&history.index>=0)
            OneLine(new Rect(111,531,567,29),ChoicePathHint(game.content.Get("B01"),history.index),19,gold,true);

        int before=state.choiceBefore.Sum(),after=state.choiceAfter.Sum(),change=after-before;
        string growthChange=change==0?"":(change>0?"  ·  +":"  ·  ")+change;
        OneLine(new Rect(111,563,567,32),"성장도  "+after+" / 100"+growthChange,22,gold,true);
        DrawDiceProgress(new Rect(110,603,570,23),Mathf.Clamp01(Mathf.Lerp(before,after,reveal)/100f));

        string action=MyTurn?ChoiceResultNextAction()+"  →":player.name+" 님이 결과를 확인하는 중";
        if(Button(new Rect(109,659,572,62),action,true,MyTurn))Send("confirm-choice");
        OneLine(new Rect(110,731,570,29),ChoiceResultTransitionNote(),19,cream,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(110,765,570,25),TurnSeconds+"초 후 자동 진행",17,faint,false,TextAnchor.MiddleCenter);
    }

    float ChoiceFeedbackProgress(Session state){
        if(Event.current.type==EventType.Repaint&&choiceRevealSerial!=state.serial){
            choiceRevealSerial=state.serial;
            choiceRevealStarted=Time.unscaledTime;
        }
        if(reduceMotion)return 1;
        return Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-choiceRevealStarted)/.74f));
    }

    void DrawChoiceDeltaAccent(Rect area,int amount,float reveal){
        if(amount==0||Event.current.type!=EventType.Repaint)return;
        Color tint=ChoiceDeltaTint(amount);
        tint.a=Mathf.Lerp(.09f,.24f,1-reveal);
        Fill(area,tint);
        tint.a=.78f;
        Fill(new Rect(area.x,area.y+3,2,area.height-6),tint);
    }

    static Color ChoiceDeltaTint(int amount)=>amount>0?new Color(.65f,.89f,.68f):new Color(1f,.68f,.59f);

    int DrawJournalChanges(Session state,Player player,History history,float reveal){
        int row=0;
        for(int index=0;index<5;index++){
            int before=state.choiceBefore[index],after=state.choiceAfter[index];
            int amount=after-before;
            if(amount==0)continue;
            float y=350+row*39;
            Fill(new Rect(109,y,573,35),new Color(.16f,.21f,.31f,.67f));
            DrawChoiceDeltaAccent(new Rect(109,y,573,35),amount,reveal);
            EventIcon(14+index,new Rect(127,y+4,27,27));
            OneLine(new Rect(166,y+1,215,33),LifeGame.StatNames[index],20,cream,true);
            OneLine(new Rect(388,y+1,157,33),before+" → "+after,20,cream,false,TextAnchor.MiddleCenter);
            OneLine(new Rect(555,y+1,105,33),(amount>0?"+":"")+amount,22,ChoiceDeltaTint(amount),true,TextAnchor.MiddleRight);
            row++;
        }
        if(row==0){
            string note=history.card=="B02"?"선택한 진로 · "+player.route:
                history.card=="B12"?"회고에 남길 주제 · "+player.review:"이번 선택의 능력치 변화 없음";
            OneLine(new Rect(111,361,569,39),note,23,cream,true);
        }
        return row;
    }
}
}

