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
    void ResultScreen(){
        if(NegativeEventVisible)return;
        bool confirm=game.s.choiceResultPending;
        if(game.pendingItem>=0&&!confirm){Frame(new Rect(1140,138,448,576),true);Frame(new Rect(1152,149,423,49));OneLine(new Rect(1164,158,399,34),"새로운 보상 · 가방 정리",22,cream,true,TextAnchor.MiddleCenter);EventReward(1161,402);return;}
        string next=confirm?"confirm-choice":"next";
        string actionLabel=game.pendingItem>=0?"확인 · 가방 정리하기":"확인 · 다음 이야기로";
        string buttonText=(MyTurn?actionLabel:"친구가 확인하는 중")+" · "+TurnSeconds+"초";
        if(resultReference==null)resultReference=Resources.Load<Texture2D>("Results/result-reference");
        if(resultReference==null){Frame(new Rect(1140,138,448,576),true);Txt(new Rect(1160,240,406,250),game.s.result,22,ink);if(Button(new Rect(1161,629,402,57),buttonText,true,MyTurn))Send(next);return;}
        Crop(new Rect(1140,138,448,576),resultReference,new Rect(1124,150,524,586));
        ResultBlank(1232,165,389,39,true);ResultText(1238,166,376,36,"IF LIFE · "+game.Current.name+"의 이야기",22,cream,true,TextAnchor.MiddleCenter);
        var p=game.Current;var history=p.history.Count>0?p.history[p.history.Count-1]:null;
        string action=history!=null?history.choice:(game.s.result??"").Split('\n')[0];
        string effect=history!=null?history.effect:game.s.result;
        ResultBlank(1166,323,441,81);int featured=ResultFeaturedStat(effect);
        ResultCrop(featured==2?new Rect(1178,337,79,55):resultStatIcons[featured],1179,336,76,57);
        ResultText(1274,320,329,34,action,24,ink,true);
        Txt(ResultRect(1274,356,326,48),"선택한 행동이 인생 기록에 저장되고\n현재 능력치에 반영되었습니다.",16,ink);
        ResultBlank(1156,452,458,39);DrawResultEffects(effect);
        for(int i=0;i<5;i++){
            float x=1145+i*97.4f;ResultBlank(x+6,597,87,53);
            ResultText(x+7,596,85,34,p.stats[i].ToString(),25,ink,true,TextAnchor.MiddleCenter);
            Rect bar=ResultRect(x+10,633,77,12);Fill(bar,new Color(.75f,.69f,.56f));Fill(new Rect(bar.x,bar.y,bar.width*Mathf.Clamp01(p.stats[i]/100f),bar.height),itemTints[i==0?4:i==1?0:i==2?1:i==3?2:3]);
        }
        if(Button(ResultRect(1150,668,468,55),buttonText,true,MyTurn))Send(next);
    }
    int ResultFeaturedStat(string effect){if(string.IsNullOrEmpty(effect))return 1;for(int i=0;i<5;i++)if(effect.Contains(LifeGame.StatNames[i]))return i;return 1;}
    void DrawResultEffects(string effect){
        var parts=(effect??"능력치 변화 없음").Split(new[]{"  ·  "},StringSplitOptions.RemoveEmptyEntries);
        int columns=parts.Length<=2?parts.Length:3;columns=Math.Max(1,columns);int rows=(parts.Length+columns-1)/columns;
        float cell=450f/columns;for(int i=0;i<parts.Length;i++){
            float x=1159+(i%columns)*cell,y=453+(i/columns)*(38f/rows);int stat=ResultFeaturedStat(parts[i]);float icon=rows==1?27:17;
            ResultCrop(resultStatIcons[stat],x+4,y+2,icon,icon);
            ResultText(x+icon+9,y,cell-icon-12,38f/rows,parts[i],rows==1?19:13,parts[i].Contains("-")?new Color(.65f,.12f,.13f):new Color(.20f,.34f,.13f),true);
        }
    }
}
}
