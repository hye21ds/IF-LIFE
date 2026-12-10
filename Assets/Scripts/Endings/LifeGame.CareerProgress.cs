using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    public Career[] CareerOptions(){return careers.careers.Where(c=>c.route==Current.route).ToArray();}
    public bool SelectCareer(int index){if(s.phase!="career"||!string.IsNullOrEmpty(Current.careerId))return false;var options=CareerOptions();if(index<0||index>=options.Length)return false;var job=options[index];Current.careerId=job.id;Current.history.Add(new History{card=job.id,title="직업 선택",choice=job.name,effect="직업 확정"});Current.recent=job.name;s.phase="roll";s.remaining=20;s.serial++;s.boardMoveSerial=0;if(s.positionProgress)ContinuePositionLanding();return true;}
    public void SpinTurning(){if(s.phase!="roulette")return;if(s.sharedTurningIndex<0)s.sharedTurningIndex=rng.Next(careers.turnings.Length);s.turningIndex=s.sharedTurningIndex;var e=careers.turnings[s.turningIndex];var before=(int[])Current.stats.Clone();Apply(Current,e.delta);var actual=Current.stats.Zip(before,(a,b)=>a-b).ToArray();Current.history.Add(new History{card=e.id,title=e.title,choice=e.description,effect=Effect(new Choice{delta=actual}),tags=e.tags});Current.recent=e.title;s.phase="roulette-result";s.remaining=8;s.serial++;RecordGrowthRace(e.title);}
    public void NextTurning(){if(s.phase!="roulette-result")return;if(s.positionProgress){Current.personalTurningDone=true;s.turningDone=s.players.All(p=>p.personalTurningDone);s.serial++;s.boardMoveSerial=0;ContinuePositionLanding();return;}s.turn++;s.serial++;if(s.turn<s.players.Count){s.phase="roulette";s.remaining=20;return;}s.turn=0;s.turningDone=true;FinishStage();}
    void OpenCompletion(){
        s.serial++;s.boardMoveSerial=0;
        for(int offset=0;offset<s.players.Count;offset++){int index=(s.turn+offset)%s.players.Count;if(Growth(s.players[index])<100){s.turn=index;s.phase="growth";s.remaining=20;return;}}
        for(int offset=0;offset<s.players.Count;offset++){int index=(s.turn+offset)%s.players.Count;if(!s.players[index].finalReview){s.turn=index;s.phase="review";s.remaining=20;return;}}
        s.turn=0;s.phase="ending";s.running=false;
    }
    public bool CompleteReview(){if(s.phase!="review"||s.stage!=5||Growth(Current)!=100||string.IsNullOrEmpty(Current.careerId))return false;Current.finalReview=true;Current.finalEndingId=ResolveCareerEnding(Current).id;s.turn=(s.turn+1)%s.players.Count;OpenCompletion();return true;}
    void TickCareer(){
        if(s.remaining>0&&Current.connected)return;
        if(s.phase=="navigation-route")SelectNavigationRoute(0);
        else if(s.phase=="career"){
            var player=Current;
            var fallback=CareerOptions().FirstOrDefault();
            if(fallback!=null&&SelectCareer(0))Log(player.name+" · 직업 자동 확정 · "+fallback.name);
        }
        else if(s.phase=="growth")Grow(1);
        else if(s.phase=="review")CompleteReview();
        else if(s.phase=="roulette")SpinTurning();
        else if(s.phase=="roulette-result")NextTurning();
    }
}
}
