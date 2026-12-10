using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    const float EndingCeremonyDuration=LifeGame.EpilogueRevealSeconds;
    Texture2D endingFinishPlaza;
    float endingCeremonyStarted=-1,endingStoryStarted=-1;

    bool EndingCeremonyVisible=>endingCeremonyStarted>=0&&
        (game.UsesCoordinatedFinale&&!game.UsesStoryEpilogue||Time.unscaledTime-endingCeremonyStarted<EndingCeremonyDuration);

    void BeginEndingPresentationEffects(){
        endingCeremonyStarted=qaMode?-1:Time.unscaledTime;
        endingStoryStarted=endingCeremonyStarted<0?-1:endingCeremonyStarted+EndingCeremonyDuration;
    }

    void FinishEndingCeremony(){
        endingCeremonyStarted=-1;
        endingStoryStarted=Time.unscaledTime;
    }

    float EndingStoryEntrance(){
        if(reduceMotion||endingStoryStarted<0)return 1;
        return Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-endingStoryStarted)/.66f));
    }

    public static int[] EndingCeremonyOrder(LifeGame model){
        return Enumerable.Range(0,model.s.players.Count)
            .OrderBy(index=>{
                int rank=model.RaceRank(model.s.players[index]);
                return rank>0?rank:int.MaxValue;
            }).ToArray();
    }

    void DrawEndingCeremony(){
        float elapsed=Mathf.Max(0,Time.unscaledTime-endingCeremonyStarted);
        var scene=new Rect(32,84,1536,788);
        Fill(scene,EndingInk);
        if(endingFinishPlaza==null)endingFinishPlaza=Resources.Load<Texture2D>("Endings/finish-plaza");
        if(endingFinishPlaza!=null)GUI.DrawTexture(scene,endingFinishPlaza,ScaleMode.ScaleAndCrop,false);
        Fill(scene,new Color(.035f,.05f,.10f,.30f));
        Outline(scene,1,new Color(.66f,.52f,.29f));
        if(!reduceMotion)DrawFinishMotes(elapsed);

        var ordered=EndingCeremonyOrder(game).Select(index=>game.s.players[index]).ToArray();
        var winners=ordered.Where(game.RaceWinner).ToArray();
        string headline=winners.Length>1?"이번 판 공동 우승":winners.Length==1?"이번 판 우승":"모두 완주했어요";
        string names=winners.Length>0?string.Join(" · ",winners.Select(player=>player.name)):"";
        string criterion="각자의 인생 이야기가 열립니다";
        if(winners.Length>0){
            var winner=winners[0];
            if(winners.Length>1&&ShowFinalStretch(winner))
                criterion="기본 100% · 심화 "+game.FinalStretchGoalPercentText(winner)+" 동률";
            else if(game.StretchGoalBreaksTie(winner))
                criterion="기본 100% 동률 · 심화 "+game.FinalStretchGoalPercentText(winner)+"로 우승";
            else if(game.UsesGoalRanking)
                criterion="목표 달성률 "+game.FinalGoalPercentText(winner)+(winners.Length>1?" 동률":"");
            else if(winner.growthFinishRound>0)
                criterion="성장도 100 · "+winner.growthFinishRound+"라운드에 처음 도달";
        }

        Fill(new Rect(411,126,778,182),new Color(.043f,.063f,.12f,.88f));
        Rule(432,143,736);
        OneLine(new Rect(431,151,738,59),headline,42,EndingGold,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(425,210,750,47),names,34,cream,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(430,260,740,33),criterion,21,cream,false,TextAnchor.MiddleCenter);

        float spacing=Mathf.Min(298,1130f/ordered.Length);
        for(int i=0;i<ordered.Length;i++){
            var person=ordered[i];
            bool winner=winners.Contains(person);
            float ease=reduceMotion?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-.08f*i)/.54f));
            float center=800+(i-(ordered.Length-1)/2f)*spacing;
            float foot=568+(1-ease)*23f;
            DrawEndingActor(person,5,center,foot,winner?230:199);

            float w=spacing-18;
            bool showStretch=ShowFinalStretch(person);
            var card=new Rect(center-w/2,601,w,127);
            Frame(card,false,winner);
            OneLine(new Rect(card.x+12,card.y+12,w-24,44),person.name,30,cream,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(card.x+12,card.y+(showStretch?56:66),w-24,33),EndingRankAndProgress(person),23,winner?EndingGold:faint,true,TextAnchor.MiddleCenter);
            if(showStretch)
                OneLine(new Rect(card.x+12,card.y+91,w-24,25),"심화 "+game.FinalStretchGoalPercentText(person),18,cream,true,TextAnchor.MiddleCenter);
        }

        if(Button(new Rect(590,766,420,62),"나의 엔딩 보기  ›",true))FinishEndingCeremony();
        if(GUI.enabled&&Event.current.type==EventType.KeyDown&&
           (Event.current.keyCode==KeyCode.Return||Event.current.keyCode==KeyCode.Space||Event.current.keyCode==KeyCode.Escape)){
            FinishEndingCeremony();
            Event.current.Use();
        }
    }

    void DrawFinishMotes(float elapsed){
        if(Event.current.type!=EventType.Repaint||elapsed>1.85f)return;
        float life=Mathf.Clamp01(elapsed/1.85f);
        float alpha=Mathf.Sin(life*Mathf.PI)*.48f;
        var tint=new Color(.99f,.82f,.46f,alpha);
        for(int i=0;i<18;i++){
            float side=i%2==0?-1:1;
            float x=800+side*(281+Mathf.Repeat(i*.213f,1)*247+life*125);
            float y=498+Mathf.Repeat(i*.371f,1)*207-life*(103+i%4*26);
            float radius=2.2f+(i%3)*.78f;
            Circle(x,y,radius,tint);
            if(i%4==0)Fill(new Rect(x-.7f,y-radius*2.4f,1.4f,radius*4.8f),tint);
        }
    }
}
}
