using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D finalReviewReference;GUIStyle finalReviewGold;
    public static History[] FinalReviewHighlights(Player p){
        var all=(p.history??new List<History>()).Where(h=>h!=null&&(!string.IsNullOrEmpty(h.title)||!string.IsNullOrEmpty(h.choice))).ToArray();
        var memories=all.Where(h=>h.card!="B12").ToArray();
        var core=memories.Where(h=>h.card==null||!h.card.StartsWith("GROW")).ToArray();
        var chosen=new List<History>();
        Action<History> add=h=>{if(h!=null&&!chosen.Contains(h)&&chosen.Count<3)chosen.Add(h);};
        var preference=all.LastOrDefault(h=>h.card=="B12");
        if(p.review=="기회")
            add(core.LastOrDefault(h=>h.tags!=null&&h.tags.Contains("expansion"))??
                core.LastOrDefault(h=>h.card!=null&&h.card.StartsWith("JOB"))??preference);
        else if(p.review=="사람")
            add(core.LastOrDefault(IsSharedCommunityMemory)??
                core.LastOrDefault(h=>h.tags!=null&&h.tags.Contains("relations"))??
                core.LastOrDefault(h=>(h.effect??"").Contains("인간관계 +"))??preference);
        add(core.LastOrDefault(h=>h.card!=null&&h.card.StartsWith("J_")&&h.tags!=null&&h.tags.Contains("expansion"))??core.LastOrDefault(h=>h.card!=null&&h.card.StartsWith("JOB"))??core.FirstOrDefault(h=>h.card!=null&&h.card.StartsWith("J_")));
        add(core.LastOrDefault(h=>!chosen.Contains(h)&&((h.tags!=null&&h.tags.Contains("crisis"))||(!string.IsNullOrEmpty(h.effect)&&h.effect.Contains("건강")))));
        add(core.LastOrDefault(h=>!chosen.Contains(h)&&h.tags!=null&&h.tags.Contains("relations")));
        foreach(var h in core.Reverse())add(h);
        foreach(var h in memories.Reverse())add(h);
        return chosen.ToArray();
    }
    static bool IsSharedCommunityMemory(History h)=>h?.tags!=null&&h.tags.Contains("community");
    void FinalReviewCrop(Rect target,Rect source){if(finalReviewReference!=null)GUI.DrawTextureWithTexCoords(target,finalReviewReference,new Rect(source.x/1672f,1-(source.y+source.height)/941f,source.width/1672f,source.height/941f));}
    void FinalLifeReviewScreen(){
        if(finalReviewReference==null)finalReviewReference=Resources.Load<Texture2D>("Endings/final-review-reference");
        var p=game.Current;var job=game.CareerOf(p);var highlights=FinalReviewHighlights(p);
        Fill(new Rect(0,130,1600,770),new Color(.015f,.025f,.045f,.83f));Frame(new Rect(140,142,1320,707));
        FinalReviewCrop(new Rect(425,172,27,65),new Rect(455,190,27,73));FinalReviewCrop(new Rect(1168,172,27,65),new Rect(1182,190,30,73));
        var players=game.s.players;
        int reviewed=players.Count(player=>player.finalReview);
        bool lastReview=reviewed+1==players.Count;
        OneLine(new Rect(470,164,684,62),p.name+" · 마지막 인생 회고",36,gold,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(340,232,920,37),"성장도 "+LifeGame.Growth(p)+" / 100 · "+(job?.name??p.route),24,cream,false,TextAnchor.MiddleCenter);
        Rule(183,282,1234);
        OneLine(new Rect(200,298,1200,44),"회고 완료 "+reviewed+"/"+players.Count+" · 모두 마치면 각자의 엔딩이 함께 열립니다.",23,cream,false,TextAnchor.MiddleCenter);
        FinalReviewCrop(new Rect(210,350,27,31),new Rect(214,358,31,34));
        string theme=p.review=="기회"?" · 기억에 남는 기회":p.review=="사람"?" · 함께한 사람":"";
        OneLine(new Rect(253,346,550,40),"이번 삶의 핵심 선택"+theme,25,gold,true);
        Fill(new Rect(835,368,565,1),gold*.6f);
        for(int i=0;i<3;i++){
            float y=391+i*78;Frame(new Rect(210,y,1180,70));var h=i<highlights.Length?highlights[i]:null;
            if(h!=null){
                bool career=i==0&&h.card!=null&&(h.card.StartsWith("J_")||h.card.StartsWith("JOB"));bool health=!career&&((h.tags!=null&&h.tags.Contains("crisis"))||(h.effect??"").Contains("건강"));bool relations=!career&&!health&&h.tags!=null&&h.tags.Contains("relations");
                if(career)FinalReviewCrop(new Rect(238,y+19,38,34),new Rect(257,419,38,34));
                else if(health)FinalReviewCrop(new Rect(237,y+17,40,38),new Rect(256,485,40,38));
                else if(relations)FinalReviewCrop(new Rect(234,y+15,47,40),new Rect(251,555,47,40));
                else EventIcon(15,new Rect(238,y+18,39,36));
                Txt(new Rect(302,y+9,270,53),h.title,22,cream,true,TextAnchor.MiddleLeft);
                string story=IsSharedCommunityMemory(h)&&!string.IsNullOrEmpty(h.cause)?h.cause:h.choice;
                Txt(new Rect(625,y+9,740,54),story+"\n"+(string.IsNullOrEmpty(h.effect)?"능력치 변화 없음":h.effect),19,cream,false,TextAnchor.MiddleLeft);
            }else{
                OneLine(new Rect(302,y+13,270,45),"선택 기록 없음",21,faint,true);Txt(new Rect(625,y+13,740,45),"이 자리에 표시할 추가 선택 기록이 없습니다.",19,faint);
            }
            Fill(new Rect(590,y+14,1,42),gold*.7f);
        }
        Frame(new Rect(190,638,1220,65));Frame(new Rect(204,650,184,40),false,true);OneLine(new Rect(214,652,164,36),"이번 삶의 결과",19,cream,true,TextAnchor.MiddleCenter);
        FinalReviewCrop(new Rect(429,656,33,30),new Rect(467,656,34,30));OneLine(new Rect(472,651,362,42),"커리어  "+(job?.name??p.route),19,gold,true);
        Fill(new Rect(839,653,1,36),gold*.7f);FinalReviewCrop(new Rect(866,657,31,28),new Rect(876,658,30,27));
        OneLine(new Rect(908,651,247,42),"관계  인간관계 "+p.stats[4],19,cream,true);
        Fill(new Rect(1159,653,1,36),gold*.7f);FinalReviewCrop(new Rect(1180,657,33,28),new Rect(1199,659,33,26));
        OneLine(new Rect(1222,651,171,42),"건강  "+p.stats[2],19,cream,true);
        Rect action=new Rect(500,729,600,65);if(finalReviewGold==null)finalReviewGold=FrameStyle(new Color(.91f,.65f,.24f),false);
        if(Event.current.type==EventType.Repaint)finalReviewGold.Draw(action,GUIContent.none,false,false,false,false);
        bool enabled=MyTurn&&LifeGame.Growth(p)==100;
        string actionLabel=enabled?(lastReview?"회고 마치고 엔딩 보기  ›":"회고 마치기  ›"):p.name+" 님의 회고를 기다리는 중";
        OneLine(new Rect(518,736,564,50),actionLabel,27,ink,true,TextAnchor.MiddleCenter);
        bool previous=GUI.enabled;GUI.enabled=previous&&enabled;if(GUI.Button(action,new GUIContent("",actionLabel),GUIStyle.none)){PlaySound("card-use",.5f);Send("review");}GUI.enabled=previous;
        OneLine(new Rect(360,805,880,31),Mathf.CeilToInt(game.s.remaining)+"초 · "+(MyTurn?"시간이 지나면 회고를 마칩니다":"회고가 끝나면 다음 순서로 진행됩니다"),17,faint,false,TextAnchor.MiddleCenter);
    }
    void ReleaseFinalReview(){if(finalReviewGold?.normal.background!=null)Destroy(finalReviewGold.normal.background);}
}
}
