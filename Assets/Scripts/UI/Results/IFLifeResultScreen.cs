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
        if(game.ShowsChoiceAndRewardTogether){DrawChoiceAndReward();return;}
        var state=game.s;
        var player=game.Current;
        var record=player.history.Count>0?player.history[player.history.Count-1]:null;
        if(game.pendingItem<0&&state.card==LifeGame.BoardItemEventCard&&record?.card==state.card&&record.index>=0&&record.index<LifeGame.ItemNames.Length){
            DrawBoardItemEvent(player,record.index);
            return;
        }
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

    void DrawBoardItemEvent(Player player,int item){
        const float x=1161,w=402;
        Frame(new Rect(1140,138,448,576),true);
        DrawEventHeader(x,w);
        OneLine(new Rect(x,216,w,38),"아이템 발견",27,navy,true,TextAnchor.MiddleCenter);
        Rect source=cardCrops[item];
        float height=250f,width=height*source.width/source.height;
        Crop(new Rect(x+(w-width)*.5f,263,width,height),cardArt,source);
        OneLine(new Rect(x,526,w,35),LifeGame.ItemNames[item]+" · "+LifeGame.ItemEffects[item],21,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,564,w,29),MyTurn?"가방에 넣었어요.":player.name+" 님이 카드를 얻었어요.",18,muted,false,TextAnchor.MiddleCenter);
        if(Button(new Rect(x,619,w,59),MyTurn?"계속하기 · "+TurnSeconds+"초":"친구가 확인하는 중",true,MyTurn))Send("confirm-choice");
    }

    void DrawChoiceAndReward(){
        const float x=1161,w=402;
        var player=game.Current;
        var entry=player.history.Count>0?player.history[player.history.Count-1]:null;
        Frame(new Rect(1140,138,448,576),true);
        DrawEventHeader(x,w);
        if(game.s.card==LifeGame.BoardItemEventCard){
            OneLine(new Rect(x+12,231,w-24,42),"아이템 발견",28,navy,true);
            Txt(new Rect(x+12,282,w-24,51),"가방이 가득 찼어요. 새 카드를 받으려면 하나를 교체하세요.",19,ink);
        }else{
            OneLine(new Rect(x+12,206,w-24,30),"이번 선택 · "+(entry?.title??game.content.Get(game.s.card).title),20,ink,true);
            Txt(new Rect(x+12,237,w-24,54),entry?.choice??"",22,navy,true);
            if(game.UsesGoalRanking){
                string score=GoalChangeLabel(player,game.s.choiceAfter,game.s.choiceBefore);
                OneLine(new Rect(x+12,291,w-24,28),score,19,ink,true);
            }
            OneLine(new Rect(x+12,321,w-24,30),entry?.effect??"",17,ink);
        }
        Rule(x+14,358,w-28);
        OneLine(new Rect(x+12,366,w-24,33),"새 카드 · "+LifeGame.ItemNames[game.pendingItem]+" · "+LifeGame.ItemEffects[game.pendingItem],21,navy,true);
        OneLine(new Rect(x+12,402,w-24,27),MyTurn?"교체할 카드를 고르세요.":player.name+" 님이 가방을 정리하는 중",17,muted);
        for(int i=0;i<player.items.Count;i++){
            int item=player.items[i];
            if(Button(new Rect(x,438+i*42,w,37),LifeGame.ItemNames[item]+" 교체 · "+LifeGame.ItemEffects[item],false,MyTurn)){
                Send("reward",i);
                return;
            }
        }
        if(Button(new Rect(x,569,w,46),"가방 그대로 두기",true,MyTurn)){
            Send("reward",-1);
            return;
        }
        DecisionClock(x,637,w,"시간이 지나면 가방을 그대로 둡니다",LifeGame.ChoiceRewardSeconds);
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
