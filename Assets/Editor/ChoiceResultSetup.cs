using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class ChoiceResultSetup {
 public static void Tests(){
  var c=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
  foreach(var card in c.cards.Where(card=>card.kind!="negative"&&card.id!=LifeGame.BoardItemEventCard))for(int i=0;i<card.choices.Length;i++){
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
  CheckGoalForecast(c,economic);
  CheckAutomaticChoiceAndItems(c);
  CheckFirstReadingTime(c);
  Debug.Log("IF LIFE CHOICE RESULT CHECKS PASSED: choice forecasts, affordability fallback, item cap, automatic result, confirmation, duplicates, snapshots");
 }

 static void CheckGoalForecast(Content catalog,Player economic){
  if(LifeGame.ChoiceGoalForecast(economic,new[]{34,10,10,10,10},out int direction)!="목표까지 돈 1 필요"||direction!=1||
     LifeGame.ChoiceGoalForecast(economic,new[]{35,10,10,10,10},out direction)!="선택하면 목표 달성"||direction!=1||
     LifeGame.ChoiceGoalForecast(economic,new[]{24,10,10,10,10},out direction)!="목표까지 돈 11 필요"||direction!=-1||
     LifeGame.ChoiceGoalForecast(economic,new[]{29,15,10,10,10},out direction)!="목표까지 돈 6 필요"||direction!=0)
   throw new Exception("A goal forecast must report the actual remaining amount, even when only an unrelated stat changes.");
  economic.stats=new[]{35,10,10,10,10};
  if(LifeGame.ChoiceGoalForecast(economic,new[]{34,10,10,10,10},out direction)!="목표까지 돈 1 필요"||direction!=-1||
     LifeGame.ChoiceGoalForecast(economic,new[]{40,10,10,10,10},out direction)!="목표 달성 유지"||direction!=0)
   throw new Exception("A goal forecast must distinguish falling short from keeping a completed target.");

  var happy=new Player{systemVersion=LifeGame.CurrentPlayerVersion,goal=1,stats=new[]{20,20,10,14,14}};
  if(LifeGame.ChoiceGoalForecast(happy,new[]{20,20,10,21,21},out direction)!="목표까지 행복 7 · 인간관계 7 필요"||direction!=1||
     LifeGame.ChoiceGoalForecast(happy,new[]{20,20,10,21,14},out direction)!="목표까지 행복 7 · 인간관계 14 필요"||direction!=1)
   throw new Exception("A multi-stat goal must explain both named remaining requirements.");

  var balanced=new Player{systemVersion=LifeGame.CurrentPlayerVersion,goal=2,stats=new[]{8,9,6,7,10}};
  if(LifeGame.ChoiceGoalForecast(balanced,new[]{9,8,7,6,11},out direction)!=
     "목표까지 돈 3 · 지식 4 · 건강 3 · 행복 6 · 인간관계 1 필요"||direction!=1)
   throw new Exception("A balanced goal must show each of the five remaining requirements.");

  var testChoice=new Choice{text="다섯 능력치 변화",delta=new[]{5,2,-3,4,6}};
  var game=new LifeGame(catalog);
  game.Add("A",0,2);
  game.Current.stats=new[]{10,10,10,10,10};
  var result=game.PreviewChoiceStats(game.Current,testChoice);
  if(game.PreviewChoiceEffect(game.Current,testChoice)!="돈 +5 · 지식 +2 · 건강 -3 · 행복 +4 · 인간관계 +6"||
     LifeGame.ChoiceGoalForecast(game.Current,result,out direction)!="목표까지 건강 3 필요")
   throw new Exception("The effect row must retain all exact stat changes independently of the remaining goal.");
 }

 static void CheckFirstReadingTime(Content catalog){
  var game=new LifeGame(catalog);
  game.Add("A",0,0);
  game.Add("B",1,1);
  foreach(var player in game.s.players)player.ready=true;
  if(!game.StartPositionGame()||!game.Choose(game.DefaultChoiceIndex(catalog.Get("B01"))))
      throw new Exception("Could not open the first result");
  game.Tick(8f);
  if(!game.s.choiceResultPending||game.s.remaining!=4f)throw new Exception("The first result needs time to read");
  game.Tick(4f);
  if(game.s.phase!="roll"||game.s.turn!=0)throw new Exception("The first result did not continue to the same player's roll");
 }

 static void CheckAutomaticChoiceAndItems(Content catalog){
  var testCard=new Card{id="G199",title="비용 선택",kind="general",defaultChoice=0,choices=new[]{
   new Choice{text="비싼 행동",delta=new[]{-20,0,0,0,0}},
   new Choice{text="무료 행동",delta=new[]{0,0,1,0,0}}}};
  var game=new LifeGame(new Content{cards=catalog.cards.Concat(new[]{testCard}).ToArray(),endings=catalog.endings});
  game.Add("A",0,0);
  game.Add("B",1,1);
  game.s.phase="choice";
  game.s.card=testCard.id;
  game.s.running=true;
  game.s.remaining=0;
  if(game.DefaultChoiceIndex(testCard)!=1)throw new Exception("The effective default must be affordable");
  game.Tick(0);
  if(game.s.phase!="result"||game.Current.history.Last().index!=1||game.Current.stats[0]!=10)
      throw new Exception("Timeout did not apply the affordable fallback");

  testCard.choices[1].delta[0]=-20;
  game.s.phase="choice";
  game.s.remaining=20;
  game.Current.connected=false;
  var lowBudget=(int[])game.Current.stats.Clone();
  if(game.DefaultChoiceIndex(testCard)!=-1)throw new Exception("All unaffordable options should lead to a skip");
  game.Tick(0);
  if(game.s.phase!="result"||!game.s.choiceResultPending||game.Current.history.Last().index!=-1||
     !lowBudget.SequenceEqual(game.Current.stats))throw new Exception("Disconnect left an unaffordable event stuck");

  game.s.phase="choice";
  game.s.card="B01";
  game.Current.stats=new[]{20,20,20,20,20};
  game.Current.items.Clear();
  game.Current.items.AddRange(new[]{0,5});
  if(game.UseItem(0)||game.s.itemUsed||game.s.itemPopupRemaining>0||game.Current.items.Count!=2)
      throw new Exception("A zero-effect item was consumed at the growth cap");
  if(!game.UseItem(1)||!game.s.discount||game.Current.items.Count!=2)
      throw new Exception("A discount must still be usable at the growth cap");
  game.DismissItemCard();
  if(!game.UseItem(1)||game.s.discount)throw new Exception("Canceling a prepared discount must remain available");
  game.Current.stats[1]=17;
  if(!game.UseItem(0)||game.Current.stats[1]!=20||game.Current.items.Count!=1)
      throw new Exception("An item near the growth cap must apply exactly its preview");
 }
 public static void Build(){Tests();CareerPresentationSetup.Build();}
}
