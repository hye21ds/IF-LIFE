using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    // Record the growth milestone using a shared round for all turns in it.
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
            Log(p.name+" · 성장도 100 첫 도달 · "+reason);
        }
    }

    const int StretchRankingSessionVersion=4;
    public bool UsesGoalRanking=>s.goalRanking;
    public bool UsesStretchGoalRanking=>UsesGoalRanking&&s.systemVersion>=StretchRankingSessionVersion;
    static bool HasGoalScore(Player player)=>player.goalFinishStats?.Length==StatNames.Length;

    void LockGoalScore(Player player){
        if(UsesGoalRanking&&!HasGoalScore(player))player.goalFinishStats=(int[])player.stats.Clone();
    }

    int[] FinalGoalStats(Player player)=>UsesGoalRanking&&HasGoalScore(player)?player.goalFinishStats:player.stats;

    public string FinalGoalPercentText(Player player)=>GoalPercentText(player,FinalGoalStats(player));
    public string FinalStretchGoalPercentText(Player player)=>StretchGoalPercentText(player,FinalGoalStats(player));
    public string FinalGoalProgress(Player player,bool detailed=false)=>GoalProgress(player,FinalGoalStats(player),detailed);
    public bool FinalGoalMet(Player player)=>GoalMet(player,FinalGoalStats(player));

    public string GoalNextStep(Player player){
        if(HasGoalScore(player))return "목표 달성률 확정";
        bool basicMet=GoalMet(player);
        var target=UsesStretchGoalRanking&&basicMet?RequiredStretchStats(player):RequiredStats(player);
        int missing=-1;
        int shortfall=0;
        for(int i=0;i<target.Length;i++){
            int gap=target[i]-player.stats[i];
            if(gap<=shortfall)continue;
            missing=i;
            shortfall=gap;
        }
        if(missing<0)return UsesStretchGoalRanking?"심화 목표 달성":"개인 목표 달성";
        string stat=missing==4?"관계":StatNames[missing];
        string hint=stat+" "+shortfall+" 부족";
        return UsesStretchGoalRanking&&basicMet?"심화 "+StretchGoalPercentText(player)+" · "+hint:hint;
    }

    public bool StretchGoalBreaksTie(Player player){
        if(!UsesStretchGoalRanking||!HasGoalScore(player)||!FinalGoalMet(player))return false;
        decimal stretch=StretchGoalCompletion(player,player.goalFinishStats);
        return s.players.Any(other=>other!=player&&HasGoalScore(other)&&FinalGoalMet(other)&&
            StretchGoalCompletion(other,other.goalFinishStats)!=stretch);
    }

    static int LegacyRaceKey(Player player)=>player.growthFinishRound>0?player.growthFinishRound:player.growthFinishStep;
    public bool RaceWinner(Player player)=>RaceRank(player)==1;

    public int RaceRank(Player player){
        if(s.freeStageNavigation)return 0;
        if(!UsesGoalRanking)return player.growthFinishStep<=0?0:
            1+s.players.Count(other=>other.growthFinishStep>0&&LegacyRaceKey(other)<LegacyRaceKey(player));
        if(!HasGoalScore(player)||s.phase!="ending"&&s.players.Any(other=>!HasGoalScore(other)))return 0;
        decimal rate=GoalCompletion(player,player.goalFinishStats);
        bool compareStretch=UsesStretchGoalRanking&&rate==1m;
        decimal stretch=compareStretch?StretchGoalCompletion(player,player.goalFinishStats):0m;
        return 1+s.players.Count(other=>{
            if(!HasGoalScore(other))return false;
            decimal otherRate=GoalCompletion(other,other.goalFinishStats);
            return otherRate>rate||(compareStretch&&otherRate==rate&&StretchGoalCompletion(other,other.goalFinishStats)>stretch);
        });
    }

    public string RaceOutcome(Player player){
        if(s.freeStageNavigation)return "자유 진행 · 내 인생의 엔딩";
        int rank=RaceRank(player);
        if(rank==0)return "순위 기록 없음";
        if(UsesGoalRanking){
            string place=rank==1?(s.players.Count(RaceWinner)>1?"공동 우승":"우승"):rank+"위";
            string goal=place+" · 목표 달성률 "+FinalGoalPercentText(player);
            return UsesStretchGoalRanking&&FinalGoalMet(player)?goal+" · 심화 "+FinalStretchGoalPercentText(player):goal;
        }
        if(rank==1)return s.players.Count(RaceWinner)>1?"공동 승리 · 같은 라운드 100 달성":"승리 · 가장 이른 라운드 100 달성";
        return rank+"위 · 다음 인생에 다시 도전!";
    }
    // Keep the stage shortcut, while distinguishing it from a normally completed race.
    public bool JumpToStage(int stage){
        if(stage<0||stage>5||stage==s.stage||s.phase=="lobby"||s.phase=="ending")return false;
        s.retirementChoices=Array.Empty<int>();
        s.retirementReadyMask=0;
        s.pendingLandingFollowup="";s.pendingLandingFollowupPlayer=-1;s.freeStageNavigation=true;s.stage=stage;s.turn=0;s.round=0;s.running=true;s.card="";s.result="";s.rewardItem=-1;s.pendingPlayer="";s.rewardPlayers.Clear();s.votes=null;
        s.choiceResultPending=false;s.negativeCard="";s.itemPopupRemaining=0;s.itemPopupCard=-1;s.boardMoveSerial=0;s.diceA=s.diceB=s.dice=0;
        s.turningDone=stage>2;s.turningIndex=-1;
        foreach(var p in s.players){p.position=Starts[stage];p.finalReview=false;p.finalEndingId="";p.reflectionCount=0;p.goalFinishStats=null;}
        if(s.positionProgress){s.positionLanding=false;s.positionLandingCard="";s.positionPrelude=false;foreach(var p in s.players){p.boardComplete=false;p.furthestBoardStage=stage;p.personalTurningDone=stage>2;p.pendingPositionStories.Clear();}}
        BeginTurn();return true;
    }

}
}
