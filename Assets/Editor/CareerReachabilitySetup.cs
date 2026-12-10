using System;
using System.Linq;
using System.IO;
using UnityEngine;
using IFLife;
public static class CareerReachabilitySetup {
 public static void Tests(bool positionProgress=false){
  var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);var reference=new LifeGame(content);var proof=new System.Collections.Generic.List<string>();
  foreach(var job in reference.careers.careers){var found=new System.Collections.Generic.HashSet<string>();
   for(int roll=0;roll<36&&found.Count<3;roll++)for(int opening=0;opening<3&&found.Count<3;opening++)for(int seed=0;seed<16&&found.Count<3;seed++)for(int pattern=0;pattern<27&&found.Count<3;pattern++)foreach(var target in reference.AllEndings.Where(e=>e.careerId==job.id)){
    if(found.Contains(target.id))continue;var g=new LifeGame(content);g.rng=new System.Random(seed);g.Add("A",0,0);g.Add("B",1,1);foreach(var p in g.s.players)p.ready=true;if(positionProgress)g.StartPositionGame();else g.Start();int safety=0;
    while(g.s.phase!="ending"&&safety++<1500){switch(g.s.phase){
     case "roll":g.Roll(roll==0?6:roll==1?2:(roll/6+1),roll==0?6:roll==1?3:(roll%6+1));break;
     case "career":g.SelectCareer(Array.FindIndex(g.CareerOptions(),c=>c.id==job.id));break;
     case "choice":var card=g.content.Get(g.s.card);int option=card.id=="B01"?(g.Affordable(g.Current,card.choices[opening])?opening:card.defaultChoice):card.id=="B02"?Array.IndexOf(new[]{"취업","창업","진학"},job.route):card.id.StartsWith("J_")?(pattern/(card.stage==2?1:card.stage==3?3:9))%3:card.defaultChoice;if(!g.Affordable(g.Current,card.choices[option]))option=card.defaultChoice;g.Choose(option);break;
     case "result":g.DismissItemCard();if(g.pendingItem>=0)g.ResolveReward(-1);g.Next();break;
     case "social":for(int i=0;i<2;i++)g.Vote(i,1);g.ResolveSocial();break;
     case "reward":g.ResolveReward(-1);break;
     case "roulette":g.SpinTurning();break;
     case "roulette-result":g.NextTurning();break;
     case "growth":g.Grow(g.BestReflectionFor(g.Current,target));break;
     case "review":g.CompleteReview();break;
     default:throw new Exception("Reachability stuck "+g.s.phase);
    }}
    if(g.s.phase!="ending")throw new Exception("Reachability game stuck "+g.s.phase+" "+g.s.card+" money="+g.Current.stats[0]);var player=g.s.players[0];if(g.GetEnding(player).id==target.id&&g.EndingMatches(player,target)){found.Add(target.id);proof.Add(target.id+" roll="+roll+" opening="+opening+" seed="+seed+" choices="+pattern+" stats="+string.Join(",",player.stats));}
   }
   Debug.Log("CAREER REACHABILITY "+job.id+": "+found.Count+"/3");if(found.Count!=3)throw new Exception("Unreachable career endings "+job.id+" found "+string.Join(",",found));
  }
  Directory.CreateDirectory("Logs");File.WriteAllLines(positionProgress?"Logs/position-ending-replays.txt":"Logs/career-ending-replays.txt",proof);Debug.Log("IF LIFE ALL 36 ENDINGS REACHED THROUGH REAL GAMES");
 }
}
