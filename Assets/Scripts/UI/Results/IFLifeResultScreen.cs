using System;
using UnityEngine;

namespace IFLife {
// 선택 결과 화면. 저장된 선택 이력과 현재 플레이어의 실제 값을 표시합니다.
public partial class IFLifeApp {
    Texture2D resultReference;
    readonly Rect[] resultStatIcons={new Rect(1175,541,34,32),new Rect(1273,542,35,30),new Rect(1371,540,35,32),new Rect(1467,539,36,33),new Rect(1563,541,37,31)};
    Rect ResultRect(float x,float y,float w,float h){return new Rect(1140+(x-1124)*448/524f,138+(y-150)*576/586f,w*448/524f,h*576/586f);}
    void ResultCrop(Rect source,float x,float y,float w,float h){Crop(ResultRect(x,y,w,h),resultReference,source);}
    void ResultBlank(float x,float y,float w,float h,bool dark=false){ResultCrop(dark?new Rect(1294,198,3,3):new Rect(1153,402,8,5),x,y,w,h);}
    void ResultText(float x,float y,float w,float h,string text,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft){OneLine(ResultRect(x,y,w,h),text,size,color,bold,align);}
    string ChoiceResultNextAction(){
        var s=game.s;
        if(game.pendingItem>=0)return "가방 정리";
        if(s.positionPrelude&&s.card=="B01")return "주사위로 넘어가기";
        if(game.PositionChoiceLimitReached||s.positionProgress&&s.card=="B12")return "이번 차례 마치기";
        return "계속하기";
    }

    string ChoiceResultTransitionNote(){
        var s=game.s;
        if(game.pendingItem>=0)return "가방에 새 카드와 바꿀 자리를 고릅니다.";
        if(s.positionPrelude&&s.card=="B01")return "이어서 주사위 하나를 굴립니다.";
        if(s.positionProgress&&(s.card=="B12"||s.card=="G131"))return game.UsesGoalRanking
            ?(game.Current.goalFinishStats?.Length==5?"목표 달성률을 기록했어요. 남은 이야기를 이어갑니다.":"노후 설계 선택을 반영해 목표 달성률을 기록합니다.")
            :"남은 이야기를 마치고 모두 완주하면 엔딩으로 이어집니다.";
        if(game.PositionChoiceLimitReached&&(game.Current.pendingPositionStories.Count>0||
            !string.IsNullOrEmpty(s.positionLandingCard)||!string.IsNullOrEmpty(s.pendingLandingFollowup)))
            return "아직 보지 않은 이야기는 내 다음 차례에 이어집니다.";
        return "선택과 실제 효과가 내 인생 기록에 저장됐습니다.";
    }

    void ResultScreen(){
        if(NegativeEventVisible)return;
        var state=game.s;
        bool confirm=state.choiceResultPending;
        if(game.pendingItem>=0&&!confirm){Frame(new Rect(1140,138,448,576),true);Frame(new Rect(1152,149,423,49));OneLine(new Rect(1164,158,399,34),"새로운 보상 · 가방 정리",22,cream,true,TextAnchor.MiddleCenter);EventReward(1161,402);return;}
        string next=confirm?"confirm-choice":"next";
        string buttonText=(MyTurn?ChoiceResultNextAction():game.Current.name+" 님이 결과를 확인하는 중")+" · "+TurnSeconds+"초";
        if(resultReference==null)resultReference=Resources.Load<Texture2D>("Results/result-reference");
        if(resultReference==null){Frame(new Rect(1140,138,448,576),true);Txt(new Rect(1160,240,406,250),game.s.result,22,ink);if(Button(new Rect(1161,629,402,57),buttonText,true,MyTurn))Send(next);return;}
        Crop(new Rect(1140,138,448,576),resultReference,new Rect(1124,150,524,586));
        ResultBlank(1232,165,389,39,true);ResultText(1238,166,376,36,"IF LIFE · "+game.Current.name+"의 이야기",22,cream,true,TextAnchor.MiddleCenter);
        var p=game.Current;var history=p.history.Count>0?p.history[p.history.Count-1]:null;
        string action=history!=null?history.choice:(game.s.result??"").Split('\n')[0];
        string effect=history!=null?history.effect:game.s.result;
        ResultBlank(1166,323,441,81);int featured=ResultFeaturedStat(effect);
        if(featured>=0)ResultCrop(featured==2?new Rect(1178,337,79,55):resultStatIcons[featured],1179,336,76,57);
        else EventIcon(1,ResultRect(1200,340,39,44));
        ResultText(1274,320,329,34,action,24,ink,true);
        Txt(ResultRect(1274,356,326,48),ChoiceResultTransitionNote(),18,ink);
        ResultBlank(1156,452,458,39);DrawResultEffects(effect);
        bool showChanges=ChoiceResultVisible;
        float reveal=showChanges?ChoiceFeedbackProgress(state):1;
        if(game.UsesGoalRanking){
            ResultBlank(1148,495,478,34);
            string target=showChanges?GoalChangeLabel(p,state.choiceAfter,state.choiceBefore):PlayerGoalLabel(p);
            ResultText(1158,496,454,32,target,18,ink,true,TextAnchor.MiddleCenter);
        }
        for(int i=0;i<5;i++){
            float x=1145+i*97.4f;ResultBlank(x+6,597,87,53);
            int before=showChanges?state.choiceBefore[i]:p.stats[i];
            int after=showChanges?state.choiceAfter[i]:p.stats[i];
            DrawChoiceDeltaAccent(ResultRect(x+6,597,87,53),after-before,reveal);
            ResultText(x+7,596,85,34,after.ToString(),25,ink,true,TextAnchor.MiddleCenter);
            Rect bar=ResultRect(x+10,633,77,12);Fill(bar,new Color(.75f,.69f,.56f));Fill(new Rect(bar.x,bar.y,bar.width*Mathf.Clamp01(Mathf.Lerp(before,after,reveal)/100f),bar.height),itemTints[i==0?4:i==1?0:i==2?1:i==3?2:3]);
        }
        if(Button(ResultRect(1150,668,468,55),buttonText,true,MyTurn))Send(next);
    }
    int ResultFeaturedStat(string effect){if(string.IsNullOrEmpty(effect))return -1;for(int i=0;i<5;i++)if(effect.Contains(LifeGame.StatNames[i]))return i;return -1;}
    void DrawResultEffects(string effect){
        var parts=(string.IsNullOrWhiteSpace(effect)?"능력치 변화 없음":effect)
            .Split(new[]{"·"},StringSplitOptions.RemoveEmptyEntries);
        int columns=Mathf.Clamp(parts.Length,1,3),rows=Math.Max(1,(parts.Length+columns-1)/columns);
        float cell=450f/columns;for(int i=0;i<parts.Length;i++){
            float x=1159+(i%columns)*cell,y=453+(i/columns)*(38f/rows);
            string change=parts[i].Trim();
            int stat=ResultFeaturedStat(change);
            float icon=stat<0?0:rows==1?27:17;
            if(stat>=0)ResultCrop(resultStatIcons[stat],x+4,y+2,icon,icon);
            Color color=stat<0?ink:change.Contains(" -")?new Color(.65f,.12f,.13f):new Color(.20f,.34f,.13f);
            ResultText(x+icon+9,y,cell-icon-12,38f/rows,change,rows==1?19:13,color,true);
        }
    }
}
}
