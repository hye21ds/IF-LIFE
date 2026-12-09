using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    public Career[] CareerOptions(){return careers.careers.Where(c=>c.route==Current.route).ToArray();}
    public bool SelectCareer(int index){if(s.phase!="career"||!string.IsNullOrEmpty(Current.careerId))return false;var options=CareerOptions();if(index<0||index>=options.Length)return false;var job=options[index];Current.careerId=job.id;Current.history.Add(new History{card=job.id,title="직업 선택",choice=job.name,effect="직업 확정"});Current.recent=job.name;s.phase="roll";s.remaining=20;s.serial++;return true;}
    public void SpinTurning(){if(s.phase!="roulette")return;s.turningIndex=rng.Next(careers.turnings.Length);var e=careers.turnings[s.turningIndex];var before=(int[])Current.stats.Clone();Apply(Current,e.delta);var actual=Current.stats.Zip(before,(a,b)=>a-b).ToArray();Current.history.Add(new History{card=e.id,title=e.title,choice=e.description,effect=Effect(new Choice{delta=actual}),tags=e.tags});Current.recent=e.title;s.phase="roulette-result";s.remaining=5;s.serial++;RecordGrowthRace(e.title);}
    public void NextTurning(){if(s.phase!="roulette-result")return;s.turn++;s.serial++;if(s.turn<s.players.Count){s.phase="roulette";s.remaining=20;return;}s.turn=0;s.turningDone=true;FinishStage();}
    void OpenCompletion(){
        s.serial++;s.boardMoveSerial=0;
        for(int offset=0;offset<s.players.Count;offset++){int index=(s.turn+offset)%s.players.Count;if(Growth(s.players[index])<100){s.turn=index;s.phase="growth";s.remaining=20;return;}}
        for(int offset=0;offset<s.players.Count;offset++){int index=(s.turn+offset)%s.players.Count;if(!s.players[index].finalReview){s.turn=index;s.phase="review";s.remaining=20;return;}}
        s.turn=0;s.phase="ending";s.running=false;
    }
    public bool Grow(int stat){if(s.phase!="growth"||stat<0||stat>=5)return false;int amount=Math.Min(5,100-Growth(Current));if(amount<=0){OpenCompletion();return false;}var delta=new int[5];delta[stat]=amount;Apply(Current,delta);string context=Current.history.LastOrDefault(h=>h.tags!=null&&h.tags.Length>0)?.title??"지금까지의 선택";Current.history.Add(new History{card="GROW",title="마지막 인생 성장",choice=context+"을 돌아보며 "+StatNames[stat]+" 성장",effect=StatNames[stat]+" +"+amount});Current.recent=StatNames[stat]+" 성장";RecordGrowthRace("마지막 인생 성장");s.turn=(s.turn+1)%s.players.Count;OpenCompletion();return true;}
    public bool CompleteReview(){if(s.phase!="review"||s.stage!=5||Growth(Current)!=100||string.IsNullOrEmpty(Current.careerId))return false;Current.finalReview=true;Current.finalEndingId=ResolveCareerEnding(Current).id;s.turn=(s.turn+1)%s.players.Count;OpenCompletion();return true;}
    void TickCareer(){if(s.phase=="career"&&Current.connected)return;if(s.remaining>0&&Current.connected)return;if(s.phase=="navigation-route")SelectNavigationRoute(0);else if(s.phase=="career")SelectCareer(0);else if(s.phase=="growth")Grow(CareerOf(Current)?.relatedStats[0]??1);else if(s.phase=="review")CompleteReview();else if(s.phase=="roulette")SpinTurning();else if(s.phase=="roulette-result")NextTurning();}
}
}
