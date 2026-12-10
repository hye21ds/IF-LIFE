using System;
using System.Linq;
using IFLife;
using UnityEngine;

public static class CoordinatedFinaleSetup {
    static void Check(bool condition,string label){
        if(!condition)throw new InvalidOperationException("COORDINATED FINALE: "+label);
    }

    static LifeGame ReadyGame(int count){
        var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        var game=new LifeGame(content);
        for(int i=0;i<count;i++)game.Add("P"+i,i,i%3);
        foreach(var player in game.s.players)player.ready=true;
        Check(game.StartPositionGame()&&game.UsesCoordinatedFinale,"new model enabled");
        game.s.phase="roll";
        game.s.positionPrelude=false;
        game.s.positionSocialMask=3;
        foreach(var player in game.s.players){
            player.position=30;
            player.route="취업";
            player.careerId="JOB01";
            player.personalTurningDone=true;
            player.stats=new[]{30,20,20,15,15};
            foreach(string card in new[]{"B01","B02","J_JOB01_2","J_JOB01_3","J_JOB01_4"})
                player.history.Add(new History{card=card});
        }
        return game;
    }

    static void ReachFestival(LifeGame game){
        for(int i=0;i<game.s.players.Count;i++){
            Check(game.s.turn==i&&game.s.phase=="roll","next unfinished seat remains active");
            game.Roll(1);
            Check(game.s.phase=="retirement-arrival"&&game.s.serial==game.s.boardMoveSerial,
                "last arrival retains the board move serial");
            game.Tick(0);
            Check(game.s.players[i].boardComplete&&game.s.players[i].goalFinishStats==null,
                "an early arrival is ready and has no frozen score");
        }
        Check(game.s.phase=="social"&&game.FestivalActive&&game.s.card=="C03","one room-wide festival opens");
    }

    static void CheckSharedScoreAndEpilogue(){
        var game=ReadyGame(2);
        var first=game.s.players[0];
        var second=game.s.players[1];
        second.stats=new[]{10,20,15,20,20};
        ReachFestival(game);

        Check(game.Vote(0,LifeGame.FestivalMarket)&&game.Vote(1,LifeGame.FestivalStage),
            "complementary roles are accepted");
        game.Tick(0);
        Check(game.s.festivalSucceeded&&game.s.communityParticipants.SequenceEqual(new[]{0,1})&&
            first.stats.SequenceEqual(new[]{33,20,17,15,15})&&second.stats.SequenceEqual(new[]{11,20,12,21,21}),
            "effects are applied before anyone selects a retirement option");
        var memory=LifeGame.SharedEndingMemory(first);
        Check(memory?.festivalSucceeded==true&&game.SharedEndingCompanions(first,memory).SequenceEqual(new[]{second})&&
            game.SharedEndingRole(second,memory)=="무대·안내","real participant and distinct role persist");
        game.ResolveSocial();
        Check(first.history.Count(h=>h.card=="C03")==1,"festival effects do not apply twice");
        game.Tick(LifeGame.SocialResultDuration);
        Check(game.s.phase=="retirement"&&game.s.card=="G131","retirement opens after settlement");

        var before=(int[])first.stats.Clone();
        Check(game.SubmitRetirement(0,0)&&game.RetirementReady(0)&&!game.SubmitRetirement(0,1)&&
            first.stats.SequenceEqual(before)&&first.goalFinishStats==null,"submitted plans are sealed until the table is ready");
        Check(game.SubmitRetirement(1,2)&&game.s.phase=="ending"&&!game.s.running&&
            first.goalFinishStats.SequenceEqual(new[]{36,20,17,13,14})&&second.goalFinishStats.SequenceEqual(new[]{8,20,12,22,24})&&
            game.RaceRank(first)==2&&game.RaceRank(second)==1,"rank includes each player's culture festival and retirement effects");
        int[] locked=(int[])second.goalFinishStats.Clone();
        var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
        Check(snapshot.coordinatedFinale&&snapshot.players[1].goalFinishStats.SequenceEqual(locked)&&
            snapshot.players[0].history.Any(h=>h.festivalEvent&&h.festivalRole==LifeGame.FestivalMarket),
            "the finale and authoritative scores survive serialization");
        Check(LifeGame.Growth(first)==100&&LifeGame.Growth(second)<100&&game.CanChooseEpilogue(0)&&game.CanChooseEpilogue(1)&&
            LifeGame.EndingUnlocked(first)&&LifeGame.EndingUnlocked(second)&&!game.CanRetryCurrentMatch&&!game.RetryMatch(),
            "every finisher is offered a story and the host must wait for other readers");
        var choices=Enumerable.Range(0,LifeGame.PersonalEndingSceneCount).Select(i=>game.PreviewPersonalEndingScene(second,i)).ToArray();
        Check(choices.Select(choice=>choice.Title).Distinct().Count()==3&&choices.Select(choice=>choice.Theme).Distinct().Count()==3,
            "each preview offers its own scene and caption");
        var originalEnding=game.GetEnding(second).id;
        Check(game.SubmitEpilogue(1,0)&&!game.SubmitEpilogue(1,2)&&second.stats.SequenceEqual(locked)&&
            second.goalFinishStats.SequenceEqual(locked)&&game.RaceWinner(second)&&game.GetEnding(second).id==originalEnding&&
            second.history.Count(h=>h.card=="EPI_STORY")==1&&game.ChosenPersonalEndingScene(second).Line==choices[0].Line,
            "the accepted choice matches its preview without modifying career, stats or rank");
        Check(!game.CanRetryCurrentMatch&&game.SubmitEpilogue(0,-1)&&game.CanRetryCurrentMatch&&
            game.EpilogueStatus(0)=="건너뜀"&&string.IsNullOrEmpty(game.ChosenPersonalEndingScene(first).Title),
            "skipping keeps the original ending and unlocks the host's rematch action");
        snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
        Check(game.ChosenPersonalEndingScene(snapshot.players[1]).Theme==choices[0].Theme&&
            snapshot.players[1].stats.SequenceEqual(locked),"the selected visual and frozen stats survive serialization");
        Check(game.RetryMatch()&&game.s.phase=="lobby"&&game.s.retirementChoices.Length==0&&!game.EpiloguePending,
            "a rematch drops prior votes and epilogue state");
    }

    static void CheckFailureAndTimeout(){
        var game=ReadyGame(4);
        ReachFestival(game);
        int[] before=(int[])game.s.players[0].stats.Clone();
        game.s.players[2].stats=new[]{2,2,1,9,12};
        game.s.players[3].connected=false;
        Check(game.Vote(0,LifeGame.FestivalMarket)&&game.Vote(1,LifeGame.FestivalMarket)&&
            !game.Vote(2,LifeGame.FestivalStage)&&!game.Vote(3,LifeGame.FestivalRest),"eligibility is authoritative");
        game.Tick(LifeGame.FestivalChoiceSeconds);
        Check(!game.s.festivalSucceeded&&game.s.players[0].stats.SequenceEqual(before)&&
            game.s.communityOutcomes[2].automaticRest&&game.s.communityOutcomes[3].automaticRest&&
            game.s.communityParticipants.SequenceEqual(new[]{0,1}),"a failed group pays no role cost and omitted roles rest");
        game.Tick(LifeGame.SocialResultDuration);
        Check(!game.SubmitRetirement(2,2)&&!game.SubmitRetirement(3,0),"unaffordable and disconnected choices are rejected");
        game.Tick(LifeGame.RetirementChoiceSeconds);
        Check(game.s.phase=="ending"&&game.s.players.All(p=>p.goalFinishStats?.Length==5&&LifeGame.EndingUnlocked(p)&&
            p.history.Count(h=>h.card=="G131")==1),"timeouts finalize every seat with their affordable default");
        Check(game.CanChooseEpilogue(2)&&game.EpilogueStatus(3)=="연결 끊김"&&
            game.EpilogueTimeLeft(2)==LifeGame.EpilogueSeconds,"the rank reveal has time and a disconnected seat is settled");
        game.Tick(LifeGame.EpilogueRevealSeconds+3);
        float remaining=game.EpilogueTimeLeft(2);
        Check(!game.BeginEpilogue(2)&&Math.Abs(remaining-(LifeGame.EpilogueSeconds-3))<.01f,
            "all connected players share a clock starting after the rank reveal; reopening cannot extend it");
        var restored=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
        Check(restored.epilogueTime[2]==remaining,"the seat timer is synchronized");
        game.Tick(remaining);
        Check(!game.CanChooseEpilogue(2)&&game.EpilogueStatus(2)=="시간 종료"&&
            game.s.players[2].history.Count(h=>h.card=="EPI_STORY")==1&&game.CanRetryCurrentMatch,
            "unopened choices expire and leave the original scenes without blocking a rematch");
    }

    static void CheckLegacyEnding(){
        var game=ReadyGame(2);
        game.s.systemVersion=4;
        game.s.players[1].stats=new[]{10,20,15,20,20};
        ReachFestival(game);
        game.ResolveSocial();
        game.Tick(game.s.remaining);
        Check(game.s.phase=="ending"&&!game.UsesStoryEpilogue,"a restored v4 session uses the original ending flow");
        Check(game.CanChooseEpilogue(1)&&game.BeginEpilogue(1)&&game.SubmitEpilogue(1,0)&&
            LifeGame.Growth(game.s.players[1])==100&&game.s.players[1].history.Any(h=>h.card.StartsWith("GROW_",StringComparison.Ordinal)),
            "legacy personal endings still distribute the remaining growth when chosen");
    }

    public static void Run(){
        CheckSharedScoreAndEpilogue();
        CheckFailureAndTimeout();
        CheckLegacyEnding();
        Debug.Log("IF LIFE COORDINATED FINALE PASSED: 2/4 seats, late arrival, roles, sealed retirement, stable ranking, epilogue, timeout, snapshot, rematch.");
    }
}
