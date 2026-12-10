using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class ChoiceResultSetup {
 public static void Tests(){
  var c=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
  foreach(var card in c.cards.Where(c=>c.kind!="negative"))for(int i=0;i<card.choices.Length;i++){
   var g=new LifeGame(c);g.Add("A",0,0);g.Add("B",1,1);g.Current.stats=new[]{40,15,15,15,15};g.s.card=card.id;g.s.phase="choice";
   var original=(int[])g.Current.stats.Clone();
   string preview=g.PreviewChoiceEffect(g.Current,card.choices[i]);
   var projected=g.PreviewChoiceStats(g.Current,card.choices[i]);
   if(!g.Current.stats.SequenceEqual(original))throw new Exception("Preview changed live stats");
   if(!g.Choose(i))throw new Exception("Choice failed "+card.id);if(!g.s.choiceResultPending||g.s.choiceBefore.Sum()!=100||!g.s.choiceAfter.SequenceEqual(g.Current.stats))throw new Exception("Wrong popup stats");
   if(g.Current.history.Last().effect!=preview||!projected.SequenceEqual(g.Current.stats))throw new Exception("Preview differed from outcome "+card.id);
   var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));if(!snapshot.choiceResultPending||!snapshot.choiceAfter.SequenceEqual(g.Current.stats))throw new Exception("Popup state not synchronized");
   int histories=g.Current.history.Count;if(g.Choose(i)||g.Current.history.Count!=histories)throw new Exception("Duplicate choice");
   if(!g.ConfirmChoiceResult()||g.s.choiceResultPending)throw new Exception("Popup confirmation failed");if(g.ConfirmChoiceResult())throw new Exception("Duplicate confirmation");
  }
  var model=new LifeGame(c);
  model.Add("A",0,0);
  model.Add("B",1,1);
  model.Current.stats=new[]{5,20,25,25,25};
  model.s.card="B01";
  model.s.phase="choice";
  model.s.discount=true;
  model.Current.items.Add(5);
  var paidChoice=c.Get("B01").choices.First(option=>option.delta[0]<0);
  string discountPreview=model.PreviewChoiceEffect(model.Current,paidChoice,true);
  if(model.PreviewItemEffect(model.Current,0)!="지식 +0")throw new Exception("Full-cap item gains");
  if(!model.Choose(Array.IndexOf(c.Get("B01").choices,paidChoice))||model.Current.history.Last().effect!=discountPreview)
      throw new Exception("Discount preview differed from outcome");
  var closeToCap=new Player{stats=new[]{25,25,25,20,3}};
  var free=new Choice{delta=new int[5]};
  if(model.PreviewCommunityEffect(closeToCap,free,true)!="인간관계 +2"||closeToCap.stats[4]!=3)
      throw new Exception("Community preview ignored the final cap or changed live stats");
  var economic=new Player{systemVersion=2,goal=0,stats=new[]{29,10,10,10,10}};
  if(LifeGame.GoalChoiceProgress(economic,new[]{34,10,10,10,10})!="목표까지 · 돈 1 더 필요"||
     LifeGame.GoalChoiceProgress(economic,new[]{35,10,10,10,10})!="이후 목표 기준 충족"||
     LifeGame.GoalChoiceProgress(economic,economic.stats)!="")
      throw new Exception("Goal projection did not show the exact threshold or changed an unchanged goal");
  Debug.Log("IF LIFE CHOICE RESULT CHECKS PASSED: all choices, capped previews, discount, item and community preview, confirmation, duplicates, snapshots");
 }
 public static void Build(){Tests();CareerPresentationSetup.Build();}
}
