using System;
using System.Linq;
using IFLife;
using UnityEngine;
public static class ChoiceResultSetup {
 public static void Tests(){
  var c=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
  foreach(var card in c.cards.Where(c=>c.kind!="negative"))for(int i=0;i<card.choices.Length;i++){
   var g=new LifeGame(c);g.Add("A",0,0);g.Add("B",1,1);g.Current.stats=new[]{40,15,15,15,15};g.s.card=card.id;g.s.phase="choice";
   if(!g.Choose(i))throw new Exception("Choice failed "+card.id);if(!g.s.choiceResultPending||g.s.choiceBefore.Sum()!=100||!g.s.choiceAfter.SequenceEqual(g.Current.stats))throw new Exception("Wrong popup stats");
   var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));if(!snapshot.choiceResultPending||!snapshot.choiceAfter.SequenceEqual(g.Current.stats))throw new Exception("Popup state not synchronized");
   int histories=g.Current.history.Count;if(g.Choose(i)||g.Current.history.Count!=histories)throw new Exception("Duplicate choice");
   if(!g.ConfirmChoiceResult()||g.s.choiceResultPending)throw new Exception("Popup confirmation failed");if(g.ConfirmChoiceResult())throw new Exception("Duplicate confirmation");
  }
  Debug.Log("IF LIFE CHOICE RESULT CHECKS PASSED: all choices, actual capped stats, confirmation, duplicates, snapshots");
 }
 public static void Build(){Tests();CareerPresentationSetup.Build();}
}
