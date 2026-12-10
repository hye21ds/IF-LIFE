using System;
using System.Linq;
using IFLife;
using UnityEngine;

public static class FestivalCoordinationSetup {
    static void Check(bool condition,string label){
        if(!condition)throw new InvalidOperationException("FESTIVAL COORDINATION: "+label);
    }

    static LifeGame OpenFestival(int count,bool sequential=false){
        var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        var game=new LifeGame(content);
        for(int i=0;i<count;i++)game.Add("P"+i,i,0);
        foreach(var player in game.s.players){
            player.ready=true;
            player.stats=new[]{40,20,10,15,15};
        }
        Check(game.StartPositionGame(),"the normal board can open");
        game.s.phase="social";
        game.s.card="C03";
        game.s.sequentialFinale=sequential;
        game.s.remaining=game.FinaleInputWindow(LifeGame.FestivalChoiceSeconds);
        game.s.votes=Enumerable.Repeat(-1,count).ToArray();
        return game;
    }

    static void CheckRoleRepair(){
        var game=OpenFestival(2);
        var market=game.s.players[0];
        var stage=game.s.players[1];
        int serial=game.s.serial;
        var projectedMarket=game.PreviewFestivalStats(market,LifeGame.FestivalMarket);
        var projectedStage=game.PreviewFestivalStats(stage,LifeGame.FestivalStage);
        Check(projectedMarket.SequenceEqual(new[]{43,20,7,15,15})&&projectedStage.SequenceEqual(new[]{41,20,7,16,16}),
            "both working roles can improve the cash goal without overflowing the stat cap");
        Check(LifeGame.GoalPercentText(stage,projectedStage)=="100%"&&LifeGame.GoalPercentText(stage)=="97.56%",
            "the forecast shows the actual improvement without mutating the original stats");

        Check(game.Vote(0,LifeGame.FestivalMarket)&&game.Vote(1,LifeGame.FestivalMarket),"the original choices conflict");
        game.Tick(1);
        Check(game.s.phase=="social"&&game.s.festivalRevising&&game.s.serial==serial&&
            game.s.remaining==LifeGame.FestivalRevisionSeconds,"a shared revision starts without changing the current action serial");
        Check(game.s.players.All(p=>!p.history.Any(h=>h.festivalEvent))&&market.stats[0]==40&&stage.stats[0]==40,
            "stats and histories are untouched during revision");
        var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(game.s));
        Check(snapshot.festivalRevising&&snapshot.votes.SequenceEqual(game.s.votes)&&snapshot.remaining==game.s.remaining,
            "clients receive the phase, countdown and proposed roles");
        game.Tick(2);
        Check(game.s.remaining==LifeGame.FestivalRevisionSeconds-2,"unchanged choices cannot restart the timer");
        Check(game.Vote(1,LifeGame.FestivalStage),"a participant can change roles in the same event");
        game.Tick(0);
        Check(game.s.phase=="social-result"&&game.s.festivalSucceeded&&!game.s.festivalRevising&&
            market.stats.SequenceEqual(projectedMarket)&&stage.stats.SequenceEqual(projectedStage),
            "once the roles complement each other, settlement matches both forecasts");
        Check(!game.Vote(1,LifeGame.FestivalMarket),"the result no longer accepts role changes");
    }

    static void CheckExpiryAndRest(){
        var game=OpenFestival(4,true);
        game.s.players[3].connected=false;
        Check(game.Vote(0,LifeGame.FestivalMarket)&&game.Vote(1,LifeGame.FestivalRest)&&game.Vote(2,LifeGame.FestivalMarket),
            "remaining seats submit while a disconnected seat is ignored for readiness");
        game.Tick(0);
        Check(game.s.festivalRevising&&game.s.remaining==LifeGame.FestivalRevisionSeconds*3,
            "local seats share one revision window with enough time for each active seat");
        game.Tick(game.s.remaining);
        Check(game.s.phase=="social-result"&&!game.s.festivalSucceeded&&!game.s.festivalRevising&&
            game.s.players[0].stats[0]==40&&game.s.players[0].stats[2]==10&&game.s.communityOutcomes[3].automaticRest,
            "the deadline settles a small gathering without charging working-role costs");

        var rest=OpenFestival(2);
        rest.s.players[1].stats=new[]{2,2,2,15,15};
        Check(!rest.CanVoteFestival(1,LifeGame.FestivalStage)&&rest.PreviewFestivalEffect(rest.s.players[1],LifeGame.FestivalStage)=="건강·지식·돈 중 하나가 3 필요",
            "eligibility, the UI and settlement agree about the stage role threshold");
        rest.Vote(0,LifeGame.FestivalMarket);
        rest.Vote(1,LifeGame.FestivalRest);
        rest.Tick(0);
        Check(rest.s.phase=="social-result"&&!rest.s.festivalRevising,"an impossible complement does not add waiting time");

        var allRest=OpenFestival(2);
        allRest.Vote(0,LifeGame.FestivalRest);
        allRest.Vote(1,LifeGame.FestivalRest);
        allRest.Tick(0);
        Check(allRest.s.phase=="social-result"&&!allRest.s.festivalRevising,"unanimous rest is respected immediately");
    }

    static void CheckStageFunding(){
        var game=OpenFestival(2);
        var stage=game.s.players[1];
        stage.stats=new[]{10,18,1,20,20};
        Check(game.PreviewFestivalStats(stage,LifeGame.FestivalStage).SequenceEqual(new[]{11,15,1,21,21}),
            "a player with little health can contribute their knowledge");
        stage.stats=new[]{10,2,1,20,20};
        var funded=game.PreviewFestivalStats(stage,LifeGame.FestivalStage);
        Check(funded.SequenceEqual(new[]{7,2,1,22,21}),"funding the stage stays available for the original cash cost");
        game.Vote(0,LifeGame.FestivalMarket);
        Check(game.Vote(1,LifeGame.FestivalStage),"the host can accept the forecast cash-funded role");
        game.Tick(0);
        Check(game.s.festivalSucceeded&&stage.stats.SequenceEqual(funded),"the cost shown is the cost settled");
    }

    static void CheckMarketSupplies(){
        var game=OpenFestival(2);
        var market=game.s.players[0];
        market.stats=new[]{18,10,1,35,36};
        var forecast=game.PreviewFestivalStats(market,LifeGame.FestivalMarket);
        Check(forecast.SequenceEqual(new[]{15,11,1,35,38})&&
            game.PreviewFestivalEffect(market,LifeGame.FestivalMarket)=="돈 -3 · 지식 +1 · 인간관계 +2",
            "a player short on health can supply the market with a clearly priced budget");
        Check(game.Vote(0,LifeGame.FestivalMarket)&&game.Vote(1,LifeGame.FestivalStage),"budget supplies and stage together");
        game.Tick(0);
        Check(game.s.festivalSucceeded&&market.stats.SequenceEqual(forecast),"market spending matches the forecast");
    }

    public static void Run(){
        CheckRoleRepair();
        CheckExpiryAndRest();
        CheckStageFunding();
        CheckMarketSupplies();
        Debug.Log("IF LIFE FESTIVAL COORDINATION PASSED: actual forecasts, complementary rewards, bounded conflict revision, snapshot and timeout.");
    }
}
