using System;
using UnityEditor;
using UnityEngine;
using IFLife;
public static class ChoiceResultDesignSetup {
 public static void Tests(){
  const string path="Assets/Resources/Results/choice-record-reference.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  var art=Resources.Load<Texture2D>("Results/choice-record-reference");if(art==null||art.width!=1536||art.height!=1024)throw new Exception("Choice result reference dimensions");
  var uv=IFLifeApp.ChoiceRecordUV(new Rect(0,0,1536,1024));if(uv!=new Rect(0,0,1,1))throw new Exception("Choice result UV scaling");
  ChoiceResultSetup.Tests();Debug.Log("IF LIFE CHOICE RESULT DESIGN CHECKS PASSED: original canvas UV, live values, all choice regressions");
 }
 public static void Build(){Tests();CareerPresentationSetup.Build();}
}
