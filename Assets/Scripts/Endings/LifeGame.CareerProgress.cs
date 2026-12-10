using System;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    public Career[] CareerOptions(){return careers.careers.Where(c=>c.route==Current.route).ToArray();}
    public bool SelectCareer(int index){if(s.phase!="career"||!string.IsNullOrEmpty(Current.careerId))return false;var options=CareerOptions();if(index<0||index>=options.Length)return false;var job=options[index];Current.careerId=job.id;Current.history.Add(new History{card=job.id,title="직업 선택",choice=job.name,effect="직업 확정"});Current.recent=job.name;s.phase="roll";s.remaining=20;s.serial++;s.boardMoveSerial=0;if(s.positionProgress)ContinuePositionLanding();return true;}
    public const float TurningSpinSeconds=3;
    public const float TurningReadSeconds=5;
    public const float RetirementChoiceSeconds=20f;

    void BeginTurning(){
        if(s.sharedTurningIndex>=0){
            // A landing can open the result before movement is shown. Keep
            // its serial here so the board animation can finish first.
            ShowTurningResult(false);
            return;
        }
        s.turningResultSpin=false;
        s.phase="roulette";
        s.remaining=20;
    }

    public void SpinTurning(){
        if(s.phase!="roulette")return;
        bool firstDraw=s.sharedTurningIndex<0;
        if(firstDraw)s.sharedTurningIndex=rng.Next(careers.turnings.Length);
        s.serial++;
        ShowTurningResult(firstDraw);
    }

    void ShowTurningResult(bool animate){
        s.turningIndex=s.sharedTurningIndex;
        s.turningResultSpin=animate;
        s.phase="roulette-result";
        s.remaining=TurningReadSeconds+(animate?TurningSpinSeconds:0);
        var player=Current;
        var turning=careers.turnings[s.turningIndex];
        player.personalTurningDone=true;
        // Practice navigation can revisit this stage within the same match.
        if(player.history.Any(record=>record.card==turning.id))return;
        var before=(int[])player.stats.Clone();
        Apply(player,turning.delta);
        var actual=player.stats.Zip(before,(after,previous)=>after-previous).ToArray();
        player.history.Add(new History{card=turning.id,title=turning.title,choice=turning.description,effect=Effect(new Choice{delta=actual}),tags=turning.tags});
        player.recent=turning.title;
        RecordGrowthRace(turning.title);
    }

    public void NextTurning(){
        if(s.phase!="roulette-result")return;
        s.turningResultSpin=false;
        s.serial++;
        if(s.positionProgress){
            s.turningDone=s.players.All(player=>player.personalTurningDone);
            s.boardMoveSerial=0;
            ContinuePositionLanding();
            return;
        }
        s.turn++;
        if(s.turn<s.players.Count){
            BeginTurning();
            return;
        }
        s.turn=0;
        s.turningDone=true;
        FinishStage();
    }

    void OpenRetirement(){
        s.phase="retirement";
        s.card=LastBoardStory;
        s.serial++;
        s.remaining=FinaleInputWindow(RetirementChoiceSeconds);
        s.boardMoveSerial=0;
        s.choiceResultPending=false;
        s.discount=false;
        s.retirementReadyMask=0;
        s.retirementChoices=Enumerable.Repeat(-1,s.players.Count).ToArray();
    }

    public bool RetirementReady(int seat)=>seat>=0&&seat<s.players.Count&&(s.retirementReadyMask&(1<<seat))!=0;

    public bool SubmitRetirement(int seat,int option){
        if(s.phase!="retirement"||seat<0||seat>=s.players.Count||!s.players[seat].connected||RetirementReady(seat))
            return false;
        var card=content.Get(LastBoardStory);
        if(option<0||option>=card.choices.Length||!Affordable(s.players[seat],card.choices[option]))return false;
        s.retirementChoices[seat]=option;
        s.retirementReadyMask|=1<<seat;
        TickRetirement();
        return true;
    }

    void TickRetirement(){
        if(s.remaining>0&&Enumerable.Range(0,s.players.Count).Any(i=>s.players[i].connected&&!RetirementReady(i)))return;
        var card=content.Get(LastBoardStory);
        for(int i=0;i<s.players.Count;i++){
            var player=s.players[i];
            int index=s.retirementChoices[i];
            if(index<0)index=DefaultChoiceIndex(card,player);
            string choiceText="비용이 부족해 노후 계획을 유지했다";
            string effect="능력치 변화 없음";
            string[] tags=Array.Empty<string>();
            if(index>=0){
                var choice=card.choices[index];
                var actual=ActualDelta(player,choice.delta);
                for(int stat=0;stat<actual.Length;stat++)player.stats[stat]+=actual[stat];
                choiceText=choice.text;
                effect=FormatEffect(actual);
                tags=choice.tags;
            }
            player.history.Add(new History{card=card.id,title=card.title,choice=choiceText,effect=effect,index=index,tags=tags});
            player.recent=choiceText;
            s.retirementReadyMask|=1<<i;
            LockGoalScore(player);
            Log(player.name+" · "+card.title+" 확정 · "+effect);
        }
        RecordGrowthRace(card.title);
        s.retirementChoices=Array.Empty<int>();
        OpenCoordinatedEnding();
    }

    void OpenCompletion(){
        s.serial++;
        s.boardMoveSerial=0;
        foreach(var player in s.players)LockGoalScore(player);
        for(int offset=0;offset<s.players.Count;offset++){
            int index=(s.turn+offset)%s.players.Count;
            if(Growth(s.players[index])>=100)continue;
            s.turn=index;
            s.phase="growth";
            s.remaining=20;
            return;
        }

        foreach(var player in s.players){
            player.finalEndingId=ResolveCareerEnding(player).id;
            // Preserve the completed-ending marker in the saved session format.
            player.finalReview=true;
        }
        s.turn=0;
        s.phase="ending";
        s.remaining=0;
        s.running=false;
    }
    public bool CompleteReview(){
        if(s.phase!="review"||s.stage!=5)return false;
        OpenCompletion();
        return true;
    }
    void TickCareer(){
        if(s.phase=="retirement-arrival"){FinishPositionTurn();return;}
        if(s.phase=="retirement"){TickRetirement();return;}
        if(s.phase=="roulette-result"&&s.turningResultSpin&&s.remaining>TurningReadSeconds)return;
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
