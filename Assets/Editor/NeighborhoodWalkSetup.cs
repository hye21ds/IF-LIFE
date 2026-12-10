using System;
using System.Linq;
using IFLife;
using UnityEngine;

public static class NeighborhoodWalkSetup {
    static void Check(bool condition,string detail){
        if(!condition)throw new Exception("NEIGHBORHOOD WALK TEST: "+detail);
    }

    static LifeGame Open(int seats,bool sequential=false){
        var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        var game=new LifeGame(content);
        for(int i=0;i<seats;i++){
            game.Add("P"+i,i,i%3);
            game.s.players[i].ready=true;
        }
        Check(game.StartPositionGame(),"open a normal position match");
        game.s.sequentialFinale=sequential;
        game.s.phase="social";
        game.s.card="C02";
        game.s.stage=3;
        game.s.votes=Enumerable.Repeat(-1,seats).ToArray();
        game.s.remaining=game.FinaleInputWindow(LifeGame.WalkChoiceSeconds);
        for(int i=0;i<seats;i++)game.s.players[i].position=i%2==0?20:24;
        return game;
    }

    public static void Tests(){
        var paired=Open(4,sequential:true);
        var s=paired.s;
        s.players[0].stats=new[]{20,20,20,20,20};
        s.players[1].stats=new[]{20,20,20,20,20};
        s.players[2].stats=new[]{26,20,9,20,24};
        string[] solo={paired.PreviewWalkEffect(s.players[0],LifeGame.WalkGuide,false),
            paired.PreviewWalkEffect(s.players[1],LifeGame.WalkPhoto,false)};
        string[] together={paired.PreviewWalkEffect(s.players[0],LifeGame.WalkGuide,true),
            paired.PreviewWalkEffect(s.players[1],LifeGame.WalkPhoto,true)};
        int[][] projected={paired.PreviewWalkStats(s.players[0],LifeGame.WalkGuide,true),
            paired.PreviewWalkStats(s.players[1],LifeGame.WalkPhoto,true),
            paired.PreviewWalkStats(s.players[2],LifeGame.WalkGuide,true),
            paired.PreviewWalkStats(s.players[3],LifeGame.WalkRest,false)};
        string capped=paired.PreviewWalkEffect(s.players[2],LifeGame.WalkGuide,true);
        Check(solo.SequenceEqual(new[]{"지식 -3 · 건강 +2","건강 -3 · 행복 +2"})&&
            together.SequenceEqual(new[]{"지식 -3 · 건강 +2 · 행복 +1","건강 -3 · 행복 +2 · 인간관계 +1"}),
            "at exactly 100 both roles make room for a genuine extra benefit together");
        Check(paired.WalkActive&&s.remaining==60,"normal matches use the role-based walk and local seats share reading time");
        Check(!paired.Vote(-1,LifeGame.WalkGuide)&&!paired.Vote(0,5),"invalid seat and role do not alter ballots");
        Check(paired.Vote(0,LifeGame.WalkGuide)&&paired.Vote(1,LifeGame.WalkPhoto)&&
              paired.Vote(2,LifeGame.WalkGuide)&&paired.Vote(3,LifeGame.WalkRest),"complementary roles, one repeat and a rest");
        int serial=s.serial;
        paired.Tick(0);
        Check(s.phase=="social-result"&&s.serial==serial+1&&s.communityParticipants.SequenceEqual(new[]{0,1,2}),
            "paired public votes settle immediately and include only participants");
        Check(s.communityOutcomes.Select(result=>result.effect).SequenceEqual(new[]{together[0],together[1],capped,"건강 +3"})&&
            s.players.Take(2).All(player=>LifeGame.Growth(player)==100),
            "a repeated role earns one paired effect per person and previews respect the growth cap");
        Check(s.players.Select((player,seat)=>player.stats.SequenceEqual(projected[seat])).All(matches=>matches),
            "the goal preview uses the same per-stat changes as settlement, including rest");
        Check(s.players[0].history.Last().cause.Contains("P1")&&s.players[1].history.Last().cause.Contains("P0")&&
            s.players[1].history.Last().communityAvatarStage==4&&s.players[0].history.Last().communityAvatarStage==3&&
            s.players[3].history.Last().communityOccurrence==0,"histories preserve participants and their real stages");
        var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(s));
        var memory=LifeGame.SharedEndingMemory(snapshot.players[1]);
        Check(memory?.choice=="사진 기록"&&memory.communityOccurrence==s.communitySerial&&
            snapshot.communityOutcomes[1].role==LifeGame.WalkPhoto,"photo participant and assigned role survive serialization");
        paired.ResolveSocial(showResult:true);
        Check(!paired.Vote(1,LifeGame.WalkRest)&&s.players.All(player=>player.history.Count(record=>record.card=="C02")==1),
            "late packets and duplicate resolution cannot change a completed event");

        var revise=Open(2);
        Check(revise.Vote(0,LifeGame.WalkGuide)&&revise.Vote(1,LifeGame.WalkGuide),"both can start with the same role");
        revise.Tick(0);
        Check(revise.s.phase=="social"&&revise.s.remaining==LifeGame.WalkChoiceSeconds,"a resolvable collision keeps the original clock");
        Check(revise.Vote(1,LifeGame.WalkPhoto),"a seat can fill the missing role within the window");
        revise.Tick(0);
        Check(revise.s.phase=="social-result"&&revise.s.communityParticipants.Length==2,"revised roles settle straight away");

        var timeout=Open(3);
        Check(timeout.Vote(0,LifeGame.WalkGuide)&&timeout.Vote(1,LifeGame.WalkGuide),"submit two duplicate roles");
        timeout.s.players[1].connected=false;
        timeout.Tick(LifeGame.WalkChoiceSeconds);
        Check(timeout.s.phase=="social-result"&&timeout.s.communityParticipants.Length==0&&
            timeout.s.communityOutcomes[0].effect=="지식 -3 · 건강 +2"&&timeout.s.communityOutcomes[1].role==LifeGame.WalkGuide&&
            timeout.s.communityOutcomes[2].automaticRest&&timeout.s.players.All(player=>LifeGame.SharedEndingMemory(player)==null),
            "expired or disconnected inputs keep an acknowledged role, settle missing seats as rest and avoid fake group memories");

        var legacy=Open(2);
        legacy.s.systemVersion=4;
        Check(!legacy.WalkActive&&!legacy.Vote(0,LifeGame.WalkRest)&&legacy.Vote(0,0)&&legacy.Vote(1,0),
            "older C02 sessions still use their original two choices");
        legacy.Tick(0);
        Check(legacy.s.communityParticipants.SequenceEqual(new[]{0,1})&&legacy.s.players.All(player=>LifeGame.SharedEndingMemory(player)?.index==0),
            "older shared walks still settle and remain readable");
        Debug.Log("IF LIFE NEIGHBORHOOD WALK PASSED: 2/3/4 seats, role matching, cap-safe previews, shared memories, disconnect/timeout and legacy votes.");
    }
}
