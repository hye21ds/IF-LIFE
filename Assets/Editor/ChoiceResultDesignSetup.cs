using System;
using UnityEngine;
using IFLife;
public static class ChoiceResultDesignSetup {
 public static void Tests(){
  var art=Resources.Load<Texture2D>("Results/life-journal-at-dusk");
  if(art==null||Mathf.Abs((float)art.width/art.height-16f/9)>0.02f)throw new Exception("Missing 16:9 journal artwork");
  ChoiceResultSetup.Tests();Debug.Log("IF LIFE CHOICE RESULT DESIGN CHECKS PASSED: journal artwork and live choice results");
 }
 public static void Build(){Tests();CareerPresentationSetup.Build();}
}
