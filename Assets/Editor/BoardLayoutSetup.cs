using System;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class BoardLayoutSetup {
 public static void Build(){
  var c=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
  if(BoardLayout.Centres.Length!=32||BoardLayout.Names.Length!=32)throw new Exception("Tile count mismatch");
  for(int i=0;i<32;i++){
   var area=new Rect(19,145,1104,562);var point=IFLifeApp.BoardScreenPoint(i,area);
   if(!area.Contains(point))throw new Exception("Pawn outside enlarged board "+i);
   var full=IFLifeApp.BoardScreenPoint(i,new Rect(12,16,1576,868));if(full.x<12||full.x>1588||full.y<16||full.y>884)throw new Exception("Pawn outside full board "+i);
   var g=new LifeGame(c);g.Add("검사",0,0);g.Current.position=i;var card=c.Get(g.General(g.Current));if(BoardLayout.IsWarning(i)?card.kind!="negative":card.title!=BoardLayout.Names[i]||card.choices.Length!=2)throw new Exception("Wrong tile story "+i);}
  for(int stage=0;stage<6;stage++)for(int a=1;a<=6;a++)for(int b=1;b<=6;b++){
   var g=new LifeGame(c);g.Add("A",0,0);g.Add("B",1,1);g.s.stage=stage;g.s.phase="roll";
   int from=LifeGame.Starts[stage],expected=BoardLayout.Wrap(from+a+b);
   g.Current.position=from;g.Roll(a,b);
   if(g.Current.position!=expected||g.s.boardMoveFrom!=from||g.s.boardMoveTo!=from+a+b||
      (BoardLayout.IsWarning(expected)?c.Get(g.s.card).kind!="negative":g.s.card!=BoardLayout.CardId(expected)))
    throw new Exception("Landing mismatch");
  }
  var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Board/city-board.png");importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  var art=Resources.Load<Texture2D>("Board/city-board");if(art.width!=BoardLayout.SourceWidth||art.height!=BoardLayout.SourceHeight)throw new Exception("Board source dimensions changed");
  Debug.Log("IF LIFE BOARD CHECKS PASSED: 32 tile stories and 216 stage/dice landings");
  BoardMovementSetup.Tests();NegativeEventSetup.Tests();ProjectSetup.Tests();DicePresentationSetup.Build();
 }
}
