using System;
using UnityEngine;
using IFLife;
public static class BoardToneSetup {
 public static void Tests(){
  var source=Resources.Load<Texture2D>("Board/city-board");var natural=IFLifeApp.BuildBoardDisplay(source);var neutral=IFLifeApp.BuildBoardDisplay(source,false);
  if(natural==source||neutral==source)throw new Exception("Tone shader unsupported or missing");
  try {
   if(natural.width!=source.width*IFLifeApp.BoardDisplayScale||natural.height!=source.height*IFLifeApp.BoardDisplayScale)throw new Exception("Board dimensions changed");
   var a=neutral.GetPixels32();var b=natural.GetPixels32();double before=0,after=0,brightBefore=0,brightAfter=0,darkBefore=0,darkAfter=0;int bright=0,dark=0;
   for(int i=0;i<a.Length;i+=37){double x=(a[i].r*.2126+a[i].g*.7152+a[i].b*.0722)/255,y=(b[i].r*.2126+b[i].g*.7152+b[i].b*.0722)/255;before+=x;after+=y;if(x>.75){brightBefore+=x;brightAfter+=y;bright++;}if(x>.03&&x<.15){darkBefore+=x;darkAfter+=y;dark++;}}
   if(after>=before||bright==0||brightAfter>=brightBefore||dark==0||darkAfter<darkBefore*.8)throw new Exception("Tone must soften highlights while preserving shadow detail");
   System.IO.Directory.CreateDirectory("Logs");System.IO.File.WriteAllBytes("Logs/board-natural-preview.png",natural.EncodeToPNG());
   Debug.Log("IF LIFE BOARD TONE CHECKS PASSED: reduced luminance/highlights, retained shadow detail, original size");
  }finally{UnityEngine.Object.DestroyImmediate(natural);UnityEngine.Object.DestroyImmediate(neutral);}
 }
 public static void Build(){Tests();GrowthRaceSetup.Build();}
}
