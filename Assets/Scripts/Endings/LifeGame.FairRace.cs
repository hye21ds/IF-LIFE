using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    // All players share a rank bucket for one decision round; never use input order.
    public int CompetitiveRound(Player p){
        if(s.positionProgress)return s.positionRound+1+(s.phase=="growth"?Math.Max(1,p.reflectionCount):0);
        if(s.phase=="growth")return 25+Math.Max(1,p.reflectionCount);
        int slot=s.phase=="social"?2:s.phase=="roulette"||s.phase=="roulette-result"?3:s.round;
        return s.stage*4+slot+1;
    }
    public void RecordGrowthRace(string reason){
        s.growthRaceStep++;
        foreach(var p in s.players.Where(p=>p.systemVersion>=2&&p.growthFinishStep==0&&Growth(p)==100)){
            p.growthFinishStep=s.growthRaceStep;p.growthFinishRound=CompetitiveRound(p);p.growthFinishStage=s.stage;p.growthFinishTurn=s.serial;p.growthFinishReason=reason;
            Log(p.name+" · 성장도 100 도달 · 같은 라운드는 공동 순위 · "+reason);
        }
    }
    int RaceKey(Player p){return p.growthFinishRound>0?p.growthFinishRound:p.growthFinishStep;}
    public bool RaceWinner(Player p){if(s.freeStageNavigation)return false;int earliest=s.players.Where(q=>q.growthFinishStep>0).Select(RaceKey).DefaultIfEmpty(0).Min();return earliest>0&&p.growthFinishStep>0&&RaceKey(p)==earliest;}
    public int RaceRank(Player p){return s.freeStageNavigation||p.growthFinishStep<=0?0:1+s.players.Count(q=>q.growthFinishStep>0&&RaceKey(q)<RaceKey(p));}
    public string RaceOutcome(Player p){if(s.freeStageNavigation)return "자유 진행 · 내 인생의 엔딩";if(p.growthFinishStep<=0)return "도달 순위 기록 없음";if(RaceWinner(p))return s.players.Count(RaceWinner)>1?"공동 승리 · 같은 라운드 100 달성":"승리 · 가장 이른 라운드 100 달성";return RaceRank(p)+"위 · 다음 인생에 다시 도전!";}
    // Keep the stage shortcut, while distinguishing it from a normally completed race.
    public bool JumpToStage(int stage){
        if(stage<0||stage>5||stage==s.stage||s.phase=="lobby"||s.phase=="ending")return false;
        s.pendingLandingFollowup="";s.pendingLandingFollowupPlayer=-1;s.freeStageNavigation=true;s.stage=stage;s.turn=0;s.round=0;s.running=true;s.card="";s.result="";s.rewardItem=-1;s.pendingPlayer="";s.rewardPlayers.Clear();s.votes=null;
        s.choiceResultPending=false;s.negativeCard="";s.itemPopupRemaining=0;s.itemPopupCard=-1;s.boardMoveSerial=0;s.diceA=s.diceB=s.dice=0;
        s.turningDone=stage>2;s.turningIndex=-1;
        foreach(var p in s.players){p.position=Starts[stage];p.finalReview=false;p.finalEndingId="";p.reflectionCount=0;}
        if(s.positionProgress){s.positionLanding=false;s.positionLandingCard="";s.positionPrelude=false;foreach(var p in s.players){p.boardComplete=false;p.furthestBoardStage=stage;p.personalTurningDone=stage>2;p.pendingPositionStories.Clear();}}
        BeginTurn();return true;
    }

}
}
