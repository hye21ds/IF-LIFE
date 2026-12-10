using System;
using System.Linq;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class NegativeEventSetup {
 sealed class ControlledEventDraw: System.Random {
  readonly int[] draws;
  int index;
  public ControlledEventDraw(params int[] results){draws=results;}
  public override int Next(int maxValue){
   if(index>=draws.Length||draws[index]<0||draws[index]>=maxValue)throw new Exception("Unexpected event RNG request");
   return draws[index++];
  }
  public int RollCount=>index;
 }

 public static void Tests(){
  var c=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);var seen=new System.Collections.Generic.HashSet<string>();
  for(int seed=0;seed<150;seed++){
   var g=new LifeGame(c);g.rng=new System.Random(seed);g.Add("A",0,0);g.Add("B",1,1);g.s.stage=1;g.s.phase="roll";g.Current.position=5;g.Current.items.Clear();g.Current.items.Add(5);g.s.discount=true;
   g.Roll(1,2);var card=c.Get(g.s.card);seen.Add(card.id);if(g.Current.position!=8||card.kind!="negative"||g.s.phase!="result"||g.Current.history.Count!=1)throw new Exception("Warning tile 8 must auto apply");
   for(int i=0;i<5;i++)if(g.Current.stats[i]!=Math.Max(0,10+card.choices[0].delta[i]))throw new Exception("Wrong actual loss");
   int[] before=(int[])g.Current.stats.Clone();g.Roll(1,2);g.Choose(0);if(!before.SequenceEqual(g.Current.stats)||g.Current.history.Count!=1||!g.Current.items.Contains(5))throw new Exception("Duplicate or discount consumption");
   if(g.Current.negativeCards.Count!=1||g.Current.negativeCards[0]!=g.s.card)throw new Exception("Negative card not stored once");
   var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(g.s));if(snapshot.players[0].negativeCards.Count!=1||snapshot.players[0].negativeCards[0]!=g.s.card)throw new Exception("Stored card not synchronized");
   if(!snapshot.negativeBefore.SequenceEqual(g.s.negativeBefore)||!snapshot.negativeAfter.SequenceEqual(g.Current.stats))throw new Exception("Client snapshot mismatch");
   var low=new LifeGame(c);low.rng=new System.Random(seed);low.Add("A",0,0);low.Current.stats=new[]{0,2,2,2,2};low.s.phase="roll";low.s.stage=1;low.Current.position=5;low.Roll(1,2);if(low.Current.stats.Any(v=>v<0))throw new Exception("Stats under zero");
  }
  if(seen.Count!=6)throw new Exception("Six cards must be reachable");
  CheckMixedEventTiles(c);
  CheckFullBagItemEvent(c);
  var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Events/negative-cards.png");importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.SaveAndReimport();
  Debug.Log("IF LIFE BOARD EVENT CHECKS PASSED: 25% item outcomes on all 3 tiles, 6 penalties, 6 rewards, no duplicate applications, full bags, snapshots, fallbacks and follow-up choices");
 }

 static LifeGame ArrangeCurrentEvent(Content content,int destination,params int[] draws){
  var game=new LifeGame(content);
  game.Add("A",0,0);
  game.Add("B",1,1);
  foreach(var player in game.s.players)player.ready=true;
  if(!game.StartPositionGame())throw new Exception("Cannot start the event tile test");
  game.Current.position=destination-1;
  game.Current.vacation="학습";
  game.Current.items.Clear();
  game.s.phase="roll";
  game.s.positionPrelude=false;
  game.s.positionChoices=1;
  game.rng=new ControlledEventDraw(draws);
  return game;
 }

 static void CheckMixedEventTiles(Content content){
  int rewardCount=LifeGame.ItemNames.Length,possibleDraws=rewardCount*LifeGame.BoardItemEventFrequency;
  foreach(int tile in Enumerable.Range(0,BoardLayout.Count).Where(BoardLayout.IsWarning)){
   int observedItems=0;
   var penalties=new System.Collections.Generic.HashSet<string>();
   for(int draw=0;draw<possibleDraws;draw++){
    int item=draw%rewardCount;
    var game=ArrangeCurrentEvent(content,tile,draw,item);
    var player=game.Current;
    int[] before=(int[])player.stats.Clone();
    game.Roll(1);
    if(game.s.phase!="result"||game.s.positionChoices!=1||player.position!=tile||player.history.Count!=1)
     throw new Exception("The event must resolve exactly once upon landing without spending a personal choice");
    bool itemFound=game.s.card==LifeGame.BoardItemEventCard;
    if(itemFound){
     observedItems++;
     if(!before.SequenceEqual(player.stats)||!player.items.SequenceEqual(new[]{item})||player.negativeCards.Count!=0||
        !game.s.choiceResultPending||game.pendingItem>=0)
      throw new Exception("A discovered item must enter the bag once and leave stats unchanged");
     if(!string.IsNullOrEmpty(game.s.negativeCard)||game.Choose(0))
      throw new Exception("An existing item event result cannot apply again");
    }else{
     penalties.Add(game.s.card);
     if(player.items.Count!=0||!player.negativeCards.SequenceEqual(new[]{game.s.card}))
      throw new Exception("A penalty must preserve the original penalty card record");
    }
    if(((ControlledEventDraw)game.rng).RollCount!=(itemFound?2:1))
     throw new Exception("Each landing needs one event draw and an item draw only on an item outcome");
   }
   if(observedItems!=rewardCount||penalties.Count!=6)
    throw new Exception("All event tiles must draw 25% items and all six penalties from the rest of the pool");
  }
 }

 static void CheckFullBagItemEvent(Content content){
  var match=ArrangeCurrentEvent(content,8,0,5);
  match.Current.items.AddRange(new[]{0,1,2});
  match.Roll(1);
  if(!match.ShowsChoiceAndRewardTogether||match.pendingItem!=5||!match.Current.items.SequenceEqual(new[]{0,1,2})||
     match.s.pendingLandingFollowup!="G04")
   throw new Exception("A full bag must offer replacement without losing the vacation follow-up");

  var saved=JsonUtility.ToJson(match.s);
  var client=new LifeGame(content){s=JsonUtility.FromJson<Session>(saved)};
  if(!client.ShowsChoiceAndRewardTogether||client.pendingItem!=5||client.Current.history.Count!=1)
   throw new Exception("The existing snapshot transports the pending discovery without a second draw");
  client.ResolveReward(1);
  client.ResolveReward(1);
  if(!client.Current.items.SequenceEqual(new[]{0,2,5})||client.pendingItem>=0||client.s.card!="B02"||
     client.s.phase!="choice"||client.s.pendingLandingFollowup!="G04")
   throw new Exception("Only the chosen card is replaced and the mandatory route still opens");

  match.Tick(match.s.remaining);
  if(!match.Current.items.SequenceEqual(new[]{0,1,2})||match.pendingItem>=0||match.s.card!="B02"||match.s.phase!="choice")
   throw new Exception("A timed-out discovery leaves the original bag and continues the turn");
 }
}
