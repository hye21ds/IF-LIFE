using System;
using System.Linq;
using System.IO;
using UnityEngine;
using IFLife;
public static class CareerReachabilitySetup {
 public static void Tests(){
  var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);var reference=new LifeGame(content);var proof=new System.Collections.Generic.List<string>();
  foreach(var job in reference.careers.careers){var found=new System.Collections.Generic.HashSet<string>();
   for(int roll=0;roll<2&&found.Count<3;roll++)for(int seed=0;seed<16&&found.Count<3;seed++)for(int pattern=0;pattern<27&&found.Count<3;pattern++)foreach(var target in reference.AllEndings.Where(e=>e.careerId==job.id)){
    if(found.Contains(target.id))continue;var g=new LifeGame(content);g.rng=new System.Random(seed);g.Add("A",0,0);g.Add("B",1,1);foreach(var p in g.s.players)p.ready=true;g.Start();int safety=0;
    while(g.s.phase!="ending"&&safety++<1500){switch(g.s.phase){
     case "roll":g.Roll(roll==0?6:2,roll==0?6:3);break;
     case "career":g.SelectCareer(Array.FindIndex(g.CareerOptions(),c=>c.id==job.id));break;
     case "choice":var card=g.content.Get(g.s.card);int option=card.id=="B02"?Array.IndexOf(new[]{"취업","창업","진학"},job.route):card.id.StartsWith("J_")?(pattern/(g.s.stage==2?1:g.s.stage==3?3:9))%3:card.defaultChoice;g.Choose(option);break;
     case "result":g.DismissItemCard();if(g.pendingItem>=0)g.ResolveReward(-1);g.Next();break;
     case "social":for(int i=0;i<2;i++)g.Vote(i,1);g.ResolveSocial();break;
     case "reward":g.ResolveReward(-1);break;
     case "roulette":g.SpinTurning();break;
     case "roulette-result":g.NextTurning();break;
     case "growth":int stat=Enumerable.Range(0,5).OrderByDescending(i=>target.fixtureStats[i]-g.Current.stats[i]).First();g.Grow(stat);break;
     case "review":g.CompleteReview();break;
     default:throw new Exception("Reachability stuck "+g.s.phase);
    }}
    if(g.s.phase!="ending")throw new Exception("Reachability game stuck");var player=g.s.players[0];if(g.GetEnding(player).id==target.id&&g.EndingMatches(player,target)){found.Add(target.id);proof.Add(target.id+" roll="+roll+" seed="+seed+" choices="+pattern+" stats="+string.Join(",",player.stats));}
   }
   Debug.Log("CAREER REACHABILITY "+job.id+": "+found.Count+"/3");if(found.Count!=3)throw new Exception("Unreachable career endings "+job.id+" found "+string.Join(",",found));
  }
  Directory.CreateDirectory("Logs");File.WriteAllLines("Logs/career-ending-replays.txt",proof);Debug.Log("IF LIFE ALL 36 ENDINGS REACHED THROUGH REAL GAMES");
 }
}
