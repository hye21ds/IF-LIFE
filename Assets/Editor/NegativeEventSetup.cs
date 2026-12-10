using System;
using System.Linq;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class NegativeEventSetup {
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
  var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Events/negative-cards.png");importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.SaveAndReimport();
  Debug.Log("IF LIFE NEGATIVE EVENTS CHECKS PASSED: six cards, automatic loss, zero clamp, duplicate protection, snapshots");
 }
}
