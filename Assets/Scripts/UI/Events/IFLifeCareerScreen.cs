using System;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    bool CareerScreenVisible {get{return started&&!BoardMoving&&new[]{"navigation-route","career","growth","review","roulette","roulette-result"}.Contains(game.s.phase);}}
    void CareerScreen(){
        bool old=GUI.enabled;GUI.enabled=true;var s=game.s;var p=game.Current;
        if(s.phase=="navigation-route"){NavigationRouteScreen();GUI.enabled=old;return;}
        if(s.phase=="career"){CareerCatalogScreen();GUI.enabled=old;return;}
        if(s.phase=="review"){FinalLifeReviewScreen();GUI.enabled=old;return;}
        if(s.phase=="roulette"||s.phase=="roulette-result"){TurningWheelScreen();GUI.enabled=old;return;}
        Fill(new Rect(0,130,1600,770),new Color(.02f,.035f,.07f,.94f));Frame(new Rect(80,145,1440,688));
        string title=s.phase=="career"?"진로 첫걸음 · 직업 카드 선택":s.phase=="growth"?"마지막 인생 성장":s.phase=="review"?"100/100 · 마지막 인생 회고":"인생의 전환점 룰렛";
        OneLine(new Rect(110,165,1380,57),p.name+" · "+title,32,gold,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(110,230,1380,35),"인생 성장도 "+LifeGame.Growth(p)+" / 100 · "+(game.CareerOf(p)?.name??p.route),22,cream,true,TextAnchor.MiddleCenter);
        Rule(120,280,1360);
        if(s.phase=="career"){
            var options=game.CareerOptions();for(int i=0;i<options.Length;i++){var job=options[i];float x=117+i*344;Frame(new Rect(x,309,320,421),true);EventIcon(job.icon,new Rect(x+123,333,74,74));
                OneLine(new Rect(x+15,428,290,52),job.name,24,ink,true,TextAnchor.MiddleCenter);Txt(new Rect(x+25,500,270,85),job.description,20,ink,false,TextAnchor.MiddleCenter);
                OneLine(new Rect(x+15,600,290,34),string.Join(" · ",job.relatedStats.Select(n=>LifeGame.StatNames[n])),19,ink,true,TextAnchor.MiddleCenter);
                if(Button(new Rect(x+30,660,260,48),"이 직업 선택",true,MyTurn))Send("career",i);
            }
        }else if(s.phase=="growth"){
            var scene=game.ReflectionScene(p);
            OneLine(new Rect(160,301,1280,41),"마지막 이야기 "+(p.reflectionCount+1)+" / 최대 3 · "+scene.title,25,gold,true,TextAnchor.MiddleCenter);
            Txt(new Rect(170,355,1260,78),"돌아보는 기억: "+game.ReflectionMemory(p)+"\n"+scene.description,22,cream,false,TextAnchor.MiddleCenter);
            for(int i=0;i<scene.choices.Length;i++){
                float x=146+i*441;Frame(new Rect(x,464,420,228),true);
                Txt(new Rect(x+22,485,376,91),scene.choices[i].text,24,ink,true,TextAnchor.MiddleCenter);
                Txt(new Rect(x+22,583,376,44),LifeGame.Effect(new Choice{delta=game.ReflectionDelta(p,i)}),18,ink,false,TextAnchor.MiddleCenter);
                if(Button(new Rect(x+30,637,360,42),"이 경험으로 다음 삶을 준비하기",true,MyTurn))Send("grow",i);
            }
            OneLine(new Rect(170,714,1260,30),"과거 선택에서 이어지는 마지막 이야기입니다. 새 엔딩 태그를 추가하지 않습니다.",17,faint,false,TextAnchor.MiddleCenter);
        }else if(s.phase=="review"){
            Txt(new Rect(200,314,1200,60),"6단계의 마지막 이야기를 마쳤습니다. 중요한 선택을 돌아보세요.",26,cream,true,TextAnchor.MiddleCenter);
            var important=p.history.Where(h=>h.tags!=null&&h.tags.Length>0).Reverse().Take(3).ToArray();for(int i=0;i<important.Length;i++)Txt(new Rect(200,414+i*67,1200,57),"• "+important[i].title+" · "+important[i].choice,21,cream);
            if(Button(new Rect(520,670,560,64),"회고 완료 · 나의 엔딩 공개",true,MyTurn))Send("review");
        }else {
            bool result=s.phase=="roulette-result";bool spinning=result&&s.remaining>2;int current=result&&!spinning?s.turningIndex:Mathf.FloorToInt(Time.unscaledTime*8)%game.careers.turnings.Length;
            for(int i=0;i<game.careers.turnings.Length;i++){float x=157+i*330;Frame(new Rect(x,335,300,150),false,current==i);EventIcon(i==0?16:i==1?15:i==2?18:17,new Rect(x+125,354,50,45));OneLine(new Rect(x+12,420,276,50),game.careers.turnings[i].title,21,cream,true,TextAnchor.MiddleCenter);}
            if(spinning){OneLine(new Rect(250,555,1100,70),"인생의 전환점을 정하는 중…",29,gold,true,TextAnchor.MiddleCenter);}
            else if(result){var e=game.careers.turnings[s.turningIndex];Txt(new Rect(200,525,1200,70),e.description+"\n"+p.history.Last().effect,24,cream,true,TextAnchor.MiddleCenter);if(Button(new Rect(530,658,540,64),"전환점 확인 · 다음으로",true,MyTurn))Send("turning-next");}
            else if(Button(new Rect(530,612,540,70),"룰렛 돌리기",true,MyTurn))Send("roulette");
        }
        OneLine(new Rect(130,777,1340,29),Mathf.CeilToInt(s.remaining)+"초 · "+(MyTurn?"시간이 지나면 기본 진행합니다":"현재 플레이어의 선택을 기다리는 중"),17,faint,false,TextAnchor.MiddleCenter);GUI.enabled=old;
    }
}
}
