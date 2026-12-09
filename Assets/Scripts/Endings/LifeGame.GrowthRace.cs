using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    // One stamp per authoritative action. A shared activity finishing two players is a tie.
    public void RecordGrowthRace(string reason){
        s.growthRaceStep++;
        foreach(var p in s.players.Where(p=>p.systemVersion>=2&&p.growthFinishStep==0&&Growth(p)==100)){
            p.growthFinishStep=s.growthRaceStep;p.growthFinishStage=s.stage;p.growthFinishTurn=s.serial;p.growthFinishReason=reason;
            Log(p.name+" · 성장도 100 최초 도달 · "+reason);
        }
    }
    public bool RaceWinner(Player p){int earliest=s.players.Where(q=>q.growthFinishStep>0).Select(q=>q.growthFinishStep).DefaultIfEmpty(0).Min();return earliest>0&&p.growthFinishStep==earliest;}
    public int RaceRank(Player p){return p.growthFinishStep<=0?0:1+s.players.Count(q=>q.growthFinishStep>0&&q.growthFinishStep<p.growthFinishStep);}
    public string RaceOutcome(Player p){return p.growthFinishStep<=0?"도달 순위 기록 없음":RaceWinner(p)?"승리! 가장 먼저 100 달성":RaceRank(p)+"위 · 다음 인생에 다시 도전!";}
    public bool RetryMatch(){
        if(s.phase!="ending")return false;var previous=s.players.ToArray();s=new Session();
        foreach(var p in previous){Add(p.name,p.avatar,p.goal);var fresh=s.players.Last();fresh.connected=p.connected;fresh.ready=true;}
        return true;
    }
    public bool JumpToStage(int stage){
        if(stage<0||stage>5||stage==s.stage||s.phase=="lobby"||s.phase=="ending")return false;
        s.stage=stage;s.turn=0;s.round=0;s.running=true;s.card="";s.result="";s.rewardItem=-1;s.pendingPlayer="";s.rewardPlayers.Clear();s.votes=null;
        s.choiceResultPending=false;s.negativeCard="";s.itemPopupRemaining=0;s.itemPopupCard=-1;s.boardMoveSerial=0;s.diceA=s.diceB=s.dice=0;
        s.turningDone=stage>2;s.turningIndex=-1;
        foreach(var p in s.players){p.position=Starts[stage];p.finalReview=false;p.finalEndingId="";}
        BeginTurn();return true;
    }
    public bool SelectNavigationRoute(int option){
        if(s.phase!="navigation-route"||option<0||option>2)return false;
        Current.route=new[]{"취업","창업","진학"}[option];Current.careerId="";s.phase="career";s.remaining=20;s.serial++;return true;
    }
}
}
