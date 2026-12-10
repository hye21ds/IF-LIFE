using System;
using System.Linq;
using System.IO;
using UnityEngine;
using IFLife;
public static class CareerReachabilitySetup {
 static int Distance(int[] stats,Ending target){
  return Enumerable.Range(0,stats.Length).Sum(i=>Math.Max(0,target.minStats[i]-stats[i])+Math.Max(0,stats[i]-target.maxStats[i]));
 }

 static int ClosingDistance(LifeGame game,Player player,int[] retirementStats,int option,Ending target){
  if(game.UsesStoryEpilogue)return Distance(retirementStats,target);
  var preview=new Player{goalFinishStats=retirementStats,careerId=player.careerId,route=player.route,vacation=player.vacation,
    reflectionCount=player.reflectionCount,history=player.history,activities=player.activities};
  var delta=game.EpilogueDelta(preview,option);
  return Distance(retirementStats.Zip(delta,(value,change)=>value+change).ToArray(),target);
 }

 static int RetirementOption(LifeGame game,Player player,Ending target){
  var card=game.content.Get(game.s.card);
  return Enumerable.Range(0,card.choices.Length)
    .Where(i=>game.Affordable(player,card.choices[i]))
    .OrderBy(i=>{
      var stats=game.PreviewChoiceStats(player,card.choices[i]);
      return Enumerable.Range(0,game.ReflectionScene(player).choices.Length).Min(option=>ClosingDistance(game,player,stats,option,target));
    }).DefaultIfEmpty(-1).First();
 }

 public static void RunCurrent()=>Tests(true);

 public static void Tests(bool positionProgress=false){
  var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);var reference=new LifeGame(content);var proof=new System.Collections.Generic.List<string>();
  foreach(var job in reference.careers.careers){var found=new System.Collections.Generic.HashSet<string>();
   for(int roll=0;roll<36&&found.Count<3;roll++)for(int opening=0;opening<3&&found.Count<3;opening++)for(int seed=0;seed<16&&found.Count<3;seed++)for(int pattern=0;pattern<27&&found.Count<3;pattern++)foreach(var target in reference.AllEndings.Where(e=>e.careerId==job.id)){
    if(found.Contains(target.id))continue;var g=new LifeGame(content);g.rng=new System.Random(seed);g.Add("A",0,0);g.Add("B",1,1);foreach(var p in g.s.players)p.ready=true;if(positionProgress)g.StartPositionGame();else g.Start();int safety=0;
    while(g.s.phase!="ending"&&safety++<1500){switch(g.s.phase){
     case "roll":g.Roll(roll==0?6:roll==1?2:(roll/6+1),roll==0?6:roll==1?3:(roll%6+1));break;
     case "career":g.SelectCareer(Array.FindIndex(g.CareerOptions(),c=>c.id==job.id));break;
     case "choice":var card=g.content.Get(g.s.card);int option=card.id=="B01"?(g.Affordable(g.Current,card.choices[opening])?opening:card.defaultChoice):card.id=="B02"?Array.IndexOf(new[]{"취업","창업","진학"},job.route):card.id.StartsWith("J_")?(pattern/(card.stage==2?1:card.stage==3?3:9))%3:card.id==LifeGame.ProjectRouteCard?pattern%2:card.defaultChoice;if(!g.Affordable(g.Current,card.choices[option]))option=card.defaultChoice;g.Choose(option);break;
     case "result":g.DismissItemCard();if(g.pendingItem>=0)g.ResolveReward(-1);g.Next();break;
     case "social":
      for(int i=0;i<2;i++){
       int role=seed%3==0?LifeGame.FestivalRest:(seed+i)%2;
       g.Vote(i,g.FestivalActive?(g.CanVoteFestival(i,role)?role:LifeGame.FestivalRest):g.WalkActive?role:1);
      }
      g.ResolveSocial();break;
     case "reward":g.ResolveReward(-1);break;
     case "roulette":g.SpinTurning();break;
     case "roulette-result":g.NextTurning();break;
     case "growth":g.Grow(g.BestReflectionFor(g.Current,target));break;
     case "retirement-arrival":g.Tick(0);break;
     case "retirement":
      for(int i=0;i<2;i++)g.SubmitRetirement(i,RetirementOption(g,g.s.players[i],target));
      if(g.s.phase=="retirement")g.Tick(g.s.remaining);
      break;
     case "review":g.CompleteReview();break;
     default:throw new Exception("Reachability stuck "+g.s.phase);
    }}
    if(g.s.phase!="ending")throw new Exception("Reachability game stuck "+g.s.phase+" "+g.s.card+" money="+g.Current.stats[0]);
    var player=g.s.players[0];
    if(g.CanChooseEpilogue(0)&&!g.UsesStoryEpilogue){
     int best=Enumerable.Range(0,g.ReflectionScene(player).choices.Length)
       .OrderBy(option=>ClosingDistance(g,player,player.goalFinishStats,option,target)).First();
     g.SubmitEpilogue(0,best);
    }
    if(g.GetEnding(player).id==target.id&&g.EndingMatches(player,target)){
     found.Add(target.id);
     var retirement=player.history.LastOrDefault(entry=>entry.card=="G131");
     var epilogue=player.history.LastOrDefault(entry=>entry.card.StartsWith("GROW_",StringComparison.Ordinal));
     proof.Add(target.id+" roll="+roll+" opening="+opening+" seed="+seed+" choices="+pattern+
      (retirement!=null?" retirement="+retirement.index:"")+(epilogue!=null?" epilogue=\""+epilogue.choice+"\"":"")+
      " stats="+string.Join(",",player.stats));
    }
   }
   Debug.Log("CAREER REACHABILITY "+job.id+": "+found.Count+"/3");if(found.Count!=3)throw new Exception("Unreachable career endings "+job.id+" found "+string.Join(",",found));
  }
  Directory.CreateDirectory("Logs");File.WriteAllLines(positionProgress?"Logs/position-ending-replays.txt":"Logs/career-ending-replays.txt",proof);Debug.Log("IF LIFE ALL 36 ENDINGS REACHED THROUGH REAL GAMES");
 }
}
