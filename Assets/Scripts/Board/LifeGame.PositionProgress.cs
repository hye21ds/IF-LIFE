using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    const int PositionChoicesPerTurn=2;
    const int FestivalPositionFlag=1<<2;
    public const float CareerChoiceSeconds=35;
    public const int FestivalUndecided=-1;

    public bool StartPositionGame(){
        if(s.phase!="lobby"||s.players.Count<2||s.players.Any(p=>!p.ready||!p.connected))return false;
        s.singleDie=true;s.positionProgress=true;s.coordinatedFinale=true;
        return Start();
    }

    public int StageOf(Player p){return s.positionProgress?(p.boardComplete||p.furthestBoardStage>=5?5:BoardLayout.StageAt(p.position)):s.stage;}
    public bool HasReachedBoardEnd(Player player)=>s.positionProgress&&player.position>=BoardLayout.Count-1;
    public bool UsesCoordinatedFinale=>s.coordinatedFinale;
    public float FinaleInputWindow(float seconds)=>s.sequentialFinale
        ?seconds*Math.Max(1,s.players.Count(player=>player.connected)):seconds;
    public bool PositionChoiceLimitReached=>s.positionProgress&&s.positionChoices>=PositionChoicesPerTurn;
    public static bool UsesQuickBoardPacing(Session state,int seat)=>state.positionProgress&&state.coordinatedFinale&&
        state.players.Count==4&&seat>=0&&seat<state.players.Count&&state.players[seat].positionRolls>1;

    public bool CanShareFestivalIntent(int seat)=>seat>=0&&seat<s.players.Count&&s.players[seat].connected&&s.running&&
        s.positionProgress&&UsesCoordinatedFinale&&(s.positionSocialMask&FestivalPositionFlag)==0&&
        s.players.Any(player=>player.boardComplete)&&s.players.Any(player=>!player.boardComplete);

    public int FestivalIntentFor(int seat){
        var intents=s.festivalIntents;
        if(intents==null||seat<0||seat>=intents.Length)return FestivalUndecided;
        int intent=intents[seat];
        return intent==FestivalMarket||intent==FestivalStage?intent:FestivalUndecided;
    }

    public int FestivalIntentCount(int role)=>role!=FestivalMarket&&role!=FestivalStage?0:
        s.players.Where((player,seat)=>player.connected&&FestivalIntentFor(seat)==role).Count();

    public bool ShareFestivalIntent(int seat,int role){
        if(!CanShareFestivalIntent(seat)||(role!=FestivalUndecided&&role!=FestivalMarket&&role!=FestivalStage)||
            FestivalIntentFor(seat)==role)return false;
        if(s.festivalIntents?.Length!=s.players.Count)
            s.festivalIntents=Enumerable.Repeat(FestivalUndecided,s.players.Count).ToArray();
        s.festivalIntents[seat]=role;
        return true;
    }

    static string LastBoardStory=>BoardLayout.CardId(BoardLayout.Count-1);
    bool HasRecord(string id){return Current.history.Any(h=>h.card==id);}

    void RecordPositionGoal(string card){
        if(!UsesCoordinatedFinale&&HasReachedBoardEnd(Current)&&card==LastBoardStory)LockGoalScore(Current);
    }

    void BeginPositionTurn(){
        s.stage=StageOf(Current);s.round=0;s.serial++;s.itemUsed=false;s.discount=false;s.remaining=20;s.result="";s.card="";s.boardMoveSerial=0;s.positionChoices=0;
        s.positionLanding=false;s.positionLandingCard="";s.pendingLandingFollowup="";s.pendingLandingFollowupPlayer=-1;s.positionPrelude=false;
        if(s.stage==0&&!HasRecord("B01")){
            s.positionPrelude=true;
            OpenPositionChoice("B01");
            return;
        }
        ContinuePositionLanding();
    }

    void OpenPositionArrival(){
        s.stage=BoardLayout.StageAt(Current.position);
        Current.furthestBoardStage=Math.Max(Current.furthestBoardStage,s.stage);
        s.positionLanding=true;
        s.positionLandingCard=ProjectLandingStory(Current,General(Current));
        QueueLandingFollowup();
        ContinuePositionLanding();
    }

    void ContinuePositionLanding(){
        // A draw resolves on arrival without spending a personal choice.
        if(s.positionLanding&&!string.IsNullOrEmpty(s.positionLandingCard)&&
            (s.positionLandingCard==BoardItemEventCard||content.Get(s.positionLandingCard).kind=="negative")){
            string eventCard=s.positionLandingCard;
            s.positionLandingCard="";
            s.round=0;
            Open(eventCard);
            return;
        }
        if(PositionChoiceLimitReached){
            FinishPositionTurn();
            return;
        }
        if(s.stage>=1&&string.IsNullOrEmpty(Current.route)){
            OpenPositionChoice("B02");
            return;
        }
        if(s.stage>=2&&string.IsNullOrEmpty(Current.careerId)){
            s.positionChoices++;
            s.phase="career";s.remaining=CareerChoiceSeconds;
            return;
        }
        if(s.stage>=3&&!Current.personalTurningDone){
            s.positionChoices++;
            BeginTurning();
            return;
        }

        QueuePositionStories();
        // One carried story can open before a roll. At the last tile, later
        // turns are used to finish any remaining stories without rolling.
        bool reachedEnd=HasReachedBoardEnd(Current);
        if(Current.pendingPositionStories.Count>0&&(s.positionLanding||reachedEnd||s.positionChoices==0)){
            string id=Current.pendingPositionStories[0];
            Current.pendingPositionStories.RemoveAt(0);
            OpenPositionChoice(id);
            return;
        }
        if(s.positionLanding||reachedEnd){
            FinishPositionTurn();
            return;
        }
        s.phase="roll";s.card="";s.round=0;s.remaining=RollDecisionSeconds;
    }

    void OpenPositionChoice(string id){
        s.positionChoices++;
        s.round=id.StartsWith("J_",StringComparison.Ordinal)?1:0;
        Open(id);
    }

    void QueuePositionStories(){
        var stories=Current.pendingPositionStories;
        // An older session can have the former memory-theme card queued.
        stories.Remove("B12");
        if(UsesCoordinatedFinale)stories.Remove(LastBoardStory);
        if(!string.IsNullOrEmpty(s.positionLandingCard)){
            if(!UsesCoordinatedFinale||s.positionLandingCard!=LastBoardStory)stories.Add(s.positionLandingCard);
            s.positionLandingCard="";
        }
        if(s.pendingLandingFollowupPlayer==s.turn&&!string.IsNullOrEmpty(s.pendingLandingFollowup)){
            stories.Add(s.pendingLandingFollowup);
            s.pendingLandingFollowup="";s.pendingLandingFollowupPlayer=-1;
        }
        if(string.IsNullOrEmpty(Current.careerId))return;
        for(int stage=2;stage<=Math.Min(4,s.stage);stage++){
            string id="J_"+Current.careerId+"_"+stage;
            if(!HasRecord(id)&&!stories.Contains(id))stories.Add(id);
        }
        QueueFinalProjectStory(Current);
        if(!UsesCoordinatedFinale&&HasReachedBoardEnd(Current)&&!HasRecord(LastBoardStory)&&!stories.Contains(LastBoardStory))stories.Add(LastBoardStory);
    }

    void FinishPositionTurn(){
        QueuePositionStories();
        s.positionLanding=false;
        if(HasReachedBoardEnd(Current)&&Current.pendingPositionStories.Count==0&&(UsesCoordinatedFinale||HasRecord(LastBoardStory))){
            if(UsesCoordinatedFinale&&s.boardMoveSerial==s.serial&&s.phase!="retirement-arrival"){
                s.phase="retirement-arrival";
                s.card=LastBoardStory;
                s.remaining=0;
                return;
            }
            if(!UsesCoordinatedFinale)LockGoalScore(Current);
            Current.boardComplete=true;
        }
        EndPositionTurn();
    }

    void NextPositionEvent(){
        s.positionPrelude=false;s.serial++;s.boardMoveSerial=0;
        ContinuePositionLanding();
    }

    void EndPositionTurn(){
        // Resolving a vote re-enters here before passing the turn. Each flag is
        // set once, so several reached milestones can be resolved in order.
        for(int community=0;community<3;community++){
            int flag=1<<community;
            bool reached=community==0?s.players.All(p=>p.positionRolls>0):
                community==2&&UsesCoordinatedFinale?s.players.All(p=>p.boardComplete):
                s.players.All(p=>p.furthestBoardStage>=community*2+1);
            if((s.positionSocialMask&flag)==0&&reached){
                s.positionSocialMask|=flag;
                s.phase="social";
                s.card="C0"+(community+1);
                s.votes=Enumerable.Repeat(-1,s.players.Count).ToArray();
                s.festivalRevising=false;
                s.remaining=FestivalActive?FinaleInputWindow(FestivalChoiceSeconds):
                    WalkActive?FinaleInputWindow(WalkChoiceSeconds):15;
                s.serial++;
                return;
            }
        }
        AdvancePositionTurn();
    }
    void AdvancePositionTurn(){
        if(s.players.All(p=>p.boardComplete)){
            s.stage=5;s.turn=0;s.turningDone=true;
            if(UsesCoordinatedFinale)OpenRetirement();
            else OpenCompletion();
            return;
        }
        do{s.turn++;if(s.turn>=s.players.Count){s.turn=0;s.positionRound++;}}while(s.players[s.turn].boardComplete);
        BeginPositionTurn();
    }
}
}
