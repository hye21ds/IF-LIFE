using System;
using System.Linq;
using UnityEngine;
using IFLife;
public static class CareerSystemSetup {
 static void Check(bool ok,string label){if(!ok)throw new Exception("CAREER TEST: "+label);}
 static LifeGame New(Content content=null){var g=new LifeGame(content??JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));g.Add("A",0,0);g.Add("B",1,1);return g;}
 static void VerifyCareerThreads(LifeGame catalog){
  var episodes=catalog.content.cards.Where(card=>card.id.StartsWith("J_",StringComparison.Ordinal)).ToArray();
  Check(episodes.Length==36&&episodes.SelectMany(card=>card.choices).Select(choice=>choice.text).Distinct().Count()==108,"36 episodes with distinct decisions");
  foreach(var job in catalog.careers.careers){
   var game=New();var player=game.Current;
   player.route=job.route;player.careerId=job.id;player.stats=new[]{8,8,8,8,8};
   var opening=game.content.Get("J_"+job.id+"_2");
   game.s.card=opening.id;game.s.phase="choice";
   Check(game.Choose(1),"first episode choice "+job.id);
   var followup=game.content.Get("J_"+job.id+"_3");
   game.s.card=followup.id;game.s.phase="choice";
   var context=game.ChoiceStoryContext(player,followup);
   Check(context.Contains(opening.choices[1].text)&&context.Contains(followup.careerLeadIns[1]),"callback reflects actual past choice "+job.id);
   var related=followup.choices[1];int stat=related.careerFollowStat;
   var matching=(int[])player.stats.Clone();
   for(int i=0;i<matching.Length;i++)matching[i]+=related.delta[i];
   matching[stat]+=2;
   Check(game.PreviewChoiceStats(player,related).SequenceEqual(matching),"matching decision gets projected bonus "+job.id);
   var different=followup.choices[0];
   var baseStats=player.stats.Zip(different.delta,(value,delta)=>value+delta).ToArray();
   Check(game.PreviewChoiceStats(player,different).SequenceEqual(baseStats),"different decision retains base effect "+job.id);
   Check(game.Choose(1)&&player.stats.SequenceEqual(matching)&&player.history.Last().cause==context,"actual bonus and recorded callback "+job.id);
   var next=game.content.Get("J_"+job.id+"_4");
   Check(game.ChoiceStoryContext(player,next).Contains(related.text),"third episode refers to the second choice "+job.id);
  }
 }
 static void VerifyLateCareerTrades(LifeGame catalog){
  int[][] profiles={
   new[]{14,14,14,14,14},new[]{18,18,18,18,18},new[]{20,20,20,20,20},
   new[]{54,16,7,11,12},new[]{0,24,29,21,26},new[]{40,20,0,20,20}
  };
  foreach(var job in catalog.careers.careers){
   var game=New(catalog.content);
   var player=game.Current;
   player.route=job.route;player.careerId=job.id;
   for(int stage=3;stage<=4;stage++){
    string id="J_"+job.id+"_"+stage;
    var card=game.content.Get(id);
    var previous=game.content.Get("J_"+job.id+"_"+(stage-1));
    Check(card.choices.All(choice=>choice.delta.Any(value=>value>0)&&choice.delta.Any(value=>value<0)),
     "all late career choices trade between attributes "+id);
    foreach(var profile in profiles){
     player.stats=(int[])profile.Clone();
     Check(game.DefaultChoiceIndex(card,player)==card.defaultChoice,"an affordable default even at zero money "+id);
     var meaningful=new System.Collections.Generic.HashSet<string>();
     for(int index=0;index<card.choices.Length;index++){
      game.s.card=id;game.s.phase="choice";
      player.stats=(int[])profile.Clone();player.history.Clear();
      player.history.Add(new History{card=previous.id,index=index,choice=previous.choices[index].text});
      var choice=card.choices[index];
      var preview=game.PreviewChoiceStats(player,choice);
      Check(player.stats.SequenceEqual(profile),"career preview leaves the source attributes unchanged "+id);
      if(!game.Affordable(player,choice)){
       Check(!game.Choose(index)&&preview.SequenceEqual(profile),"unaffordable career trade cannot change attributes "+id);
       continue;
      }
      if(!preview.SequenceEqual(profile)) meaningful.Add(string.Join(",",preview));
      Check(game.Choose(index)&&player.stats.SequenceEqual(preview)&&player.stats.All(value=>value>=0)&&LifeGame.Growth(player)<=100,
       "cap-safe career preview matches the real choice "+id);
      var recorded=player.history.Last();
      Check(recorded.index==index&&recorded.tags.SequenceEqual(choice.tags)&&recorded.cause.Contains(previous.choices[index].text),
       "late career trade preserves its choice tag and story link "+id);
     }
     if(profile.Sum()==100)
      Check(meaningful.Count>=2,"representative cap state offers two distinct useful trades "+id+" ["+string.Join(",",profile)+"]");
    }
   }
  }
 }
 static void VerifyGoalShortfalls(LifeGame catalog){
  var game=New(catalog.content);
  var player=game.Current;
  player.systemVersion=LifeGame.CurrentPlayerVersion;
  player.goal=2;
  player.careerId="JOB01";
  game.s.phase="choice";
  game.s.card="J_JOB01_4";
  var choices=game.content.Get(game.s.card).choices;
  player.stats=new[]{54,16,7,11,12};
  var mentoring=game.PreviewChoiceStats(player,choices[1]);
  var maintain=game.PreviewChoiceStats(player,choices[2]);
  Check(LifeGame.GoalPercentText(player,mentoring)=="91.67%"&&LifeGame.GoalPercentText(player,maintain)=="95%"&&
   LifeGame.GoalShortfallLabel(player,mentoring)=="건강 3·지식 1 부족 외 1개",
   "the career forecast identifies remaining shortages under capped growth");
  player.stats=new[]{50,20,9,12,9};
  mentoring=game.PreviewChoiceStats(player,choices[1]);
  maintain=game.PreviewChoiceStats(player,choices[2]);
  Check(LifeGame.GoalPercentText(player,mentoring)=="98.33%"&&LifeGame.GoalPercentText(player,maintain)=="95%"&&
   LifeGame.GoalShortfallLabel(player,mentoring)=="건강 1 부족"&&game.Choose(1)&&player.stats.SequenceEqual(mentoring),
   "the same goal can prefer mentoring when relationships are short, and settlement matches the forecast");
  Check(LifeGame.GoalShortfallLabel(player,new[]{20,20,20,20,20}).Length==0&&
   LifeGame.GoalShortfallLabel(player,new[]{50,15,15,10,10},stretch:true)=="행복 6·관계 6 부족 외 2개",
   "goal shortages use the selected basic or stretch thresholds");
 }
 public static void Tests(){
  var model=New();Check(model.careers.careers.Length==12&&model.AllEndings.Length==36,"12 careers / 36 endings");Check(model.AllEndings.Select(e=>e.id).Distinct().Count()==36,"unique IDs");Check(LifeGame.Growth(model.Current)==50&&model.Current.stats.All(v=>v==10),"initial 50/100");
  VerifyCareerThreads(model);
  VerifyLateCareerTrades(model);
  VerifyGoalShortfalls(model);
  var random=new System.Random(42);for(int n=0;n<1000;n++){LifeGame.Apply(model.Current,Enumerable.Range(0,5).Select(i=>random.Next(-20,21)).ToArray());Check(model.Current.stats.All(v=>v>=0)&&LifeGame.Growth(model.Current)<=100,"total cap and lower bound");}
  foreach(var job in model.careers.careers){foreach(int stage in new[]{2,3,4}){model.s.stage=stage;model.Current.careerId=job.id;model.Current.route=job.route;Check(model.content.Get(model.Major(model.Current)).title.Contains(job.name),"career event");}}
  foreach(var ending in model.AllEndings){var g=New();var p=g.Current;p.careerId=ending.careerId;p.route=g.CareerOf(p).route;p.stats=(int[])ending.fixtureStats.Clone();p.history.Clear();
   if(ending.requiresRecovery)p.history.Add(new History{title="위기",tags=new[]{"crisis"}});
   for(int i=0;i<ending.minTagCount;i++)p.history.Add(new History{title="주요 선택",tags=new[]{ending.requiredTag}});
   Check(g.EndingMatches(p,ending),"reachable conditions "+ending.id);p.finalReview=true;Check(g.GetEnding(p).id==ending.id,"deterministic ending "+ending.id);Check(g.GetEnding(p).careerId==p.careerId,"career isolation");
   var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));Check(snapshot.players[0].careerId==p.careerId&&LifeGame.Growth(snapshot.players[0])==100&&snapshot.players[0].history.Count==p.history.Count,"snapshot career/stats/records");
  }
  var locked=New();locked.Current.stats=new[]{20,20,20,20,20};locked.Current.careerId="JOB01";Check(!LifeGame.EndingUnlocked(locked.Current)&&locked.GetEnding(locked.Current).id==null,"100 alone does not unlock");
  var story=New();
  var recovery=story.AllEndings.First(ending=>ending.requiresRecovery);
  var traveler=story.Current;
  traveler.careerId=recovery.careerId;
  traveler.stats=(int[])recovery.fixtureStats.Clone();
  var retry=new History{title="새 시작",tags=new[]{"retry"}};
  var crisis=new History{title="위기",tags=new[]{"crisis"}};
  traveler.history.Add(retry);
  Check(!LifeGame.Recovered(traveler)&&story.ResolveCareerEnding(traveler).id.EndsWith("_GENERAL"),"retry without a crisis uses generic ending");
  traveler.history.Add(crisis);
  Check(!LifeGame.Recovered(traveler)&&story.ResolveCareerEnding(traveler).id.EndsWith("_GENERAL"),"wrong recovery order");
  traveler.history.Clear();
  traveler.history.Add(new History{tags=new[]{"crisis","retry"}});
  Check(!LifeGame.Recovered(traveler),"one selection cannot establish a prior crisis");
  traveler.history.Clear();
  traveler.history.Add(crisis);
  traveler.history.Add(retry);
  Check(story.ResolveCareerEnding(traveler).id==recovery.id&&story.EndingEvidence(traveler,recovery).SequenceEqual(new[]{crisis,retry}),"actual crisis and later retry are the recovery evidence");
  traveler.history.Clear();
  traveler.finalReview=true;
  traveler.finalEndingId=story.ResolveCareerEnding(traveler).id;
  var generalRecord=JsonUtility.FromJson<Player>(JsonUtility.ToJson(traveler));
  Check(story.GetEnding(generalRecord).id==traveler.finalEndingId&&!story.AllEndings.Any(e=>e.id==traveler.finalEndingId),"generic ending survives save without modifying catalog");
  var goalPlayer=new Player{systemVersion=2,goal=1,stats=new[]{10,15,20,25,30}};
  Check(LifeGame.GoalMet(goalPlayer)&&LifeGame.GoalProgress(goalPlayer).Contains("행복 25/25"),"goal status uses the displayed thresholds");
  foreach(var balance in model.AllEndings.Where(ending=>ending.requiredTag=="relations")){
   var everyday=New();
   var p=everyday.Current;
   p.careerId=balance.careerId;
   p.stats=new[]{30,25,10,13,22};
   Check(!everyday.EndingMatches(p,balance),"ordinary stats alone cannot claim a relationship ending");
   var choice=everyday.content.Get("J_"+p.careerId+"_3").choices.First(option=>option.tags.Contains("relations"));
   p.history.Add(new History{choice=choice.text,tags=choice.tags});
   Check(everyday.ResolveCareerEnding(p).id==balance.id,"ordinary relationship choices can earn "+balance.id);
   p.stats[2]+=p.stats[4];p.stats[4]=0;
   Check(!everyday.EndingMatches(p,balance),"a relationship ending still requires its relationship floor");
  }
  for(int players=2;players<=4;players+=2)for(int jobIndex=0;jobIndex<12;jobIndex++){
   var g=New();while(g.s.players.Count<players)g.Add("P"+g.s.players.Count,g.s.players.Count,2);foreach(var p in g.s.players)p.ready=true;g.Start();int limit=0;
   while(g.s.phase!="ending"&&limit++<2000){Check(g.s.players.All(p=>LifeGame.Growth(p)<=100&&p.stats.All(v=>v>=0)),"full game bounds");
    switch(g.s.phase){case "roll":g.Roll(2,3);break;case "career":Check(g.SelectCareer(jobIndex%4),"job selection");break;case "choice":var c=g.content.Get(g.s.card);g.Choose(c.id=="B02"?jobIndex/4:c.defaultChoice);break;case "result":g.DismissItemCard();if(g.pendingItem>=0)g.ResolveReward(-1);g.Next();break;case "social":for(int i=0;i<players;i++)g.Vote(i,1);g.ResolveSocial();break;case "reward":g.ResolveReward(-1);break;case "roulette":g.SpinTurning();break;case "roulette-result":g.NextTurning();break;case "growth":g.Grow(1);break;case "review":Check(g.CompleteReview(),"final review");break;default:throw new Exception("Stuck phase "+g.s.phase);}
   }
   Check(g.s.phase=="ending"&&g.s.stage==5&&g.s.turningDone,"six stages / roulette / no stuck game");foreach(var p in g.s.players){Check(LifeGame.Growth(p)==100&&p.finalReview&&!string.IsNullOrEmpty(p.finalEndingId),"completed 100 + final ID");Check(g.GetEnding(p).careerId==p.careerId,"own career ending");Check(p.history.Count(h=>h.card!=null&&(h.card=="G04"||h.card=="G05"||h.card=="G06"||h.card.StartsWith("G1")||h.card.StartsWith("G2")||h.card.StartsWith("B")||h.card.StartsWith("J_")))==13,"12 core events plus one vacation follow-up");Check(p.activities.Count==0,"social decline preserved");}
  }
  var legacy=New();var old=JsonUtility.FromJson<Player>("{\"name\":\"old\",\"route\":\"취업\",\"a\":2,\"b\":1,\"stats\":[50,50,50,50,50]}");Check(old.systemVersion==0&&legacy.GetEnding(old).title=="전문성을 쌓은 삶"&&old.stats.Sum()==250,"legacy record unchanged");
  Debug.Log("IF LIFE CAREER SYSTEM CHECKS PASSED: 12 jobs, 24 late career cards with useful cap-safe trades, 36 reachable ending conditions, 24 full 2/4-player games, snapshots and legacy saves");
 }
}
