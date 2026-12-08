using System;
using UnityEditor;
using UnityEngine;
using IFLife;
public static class CareerPresentationSetup {
 public static void Tests(){
  const string path="Assets/Resources/Careers/career-cards-reference.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  var art=Resources.Load<Texture2D>("Careers/career-cards-reference");if(art==null||art.width!=1672||art.height!=941)throw new Exception("Career artwork dimensions changed");
  for(int i=0;i<12;i++){Rect source=IFLifeApp.CareerCardSource(i);var center=new Vector2(source.center.x*1600/1672,source.center.y*900/941);if(IFLifeApp.CareerCardAtPoint(center)!=i)throw new Exception("Wrong career click target "+i);Rect photo=IFLifeApp.CareerPhotoSource(i);if(photo.y<=source.y+35||photo.yMax>source.y+145)throw new Exception("Photo includes title/feature "+i);if(source.x<0||source.y<0||source.xMax>art.width||source.yMax>art.height)throw new Exception("Invalid career card crop");}
  foreach(string route in new[]{"취업","창업","진학"})for(int i=0;i<4;i++){var g=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));g.Add("선택",0,0);g.Current.route=route;g.s.phase="career";g.s.running=true;g.Tick(60);if(g.s.phase!="career"||!string.IsNullOrEmpty(g.Current.careerId))throw new Exception("Connected player auto-selected first job");string expected=g.CareerOptions()[i].id;if(!g.SelectCareer(i)||g.Current.careerId!=expected||LifeGame.Growth(g.Current)!=50)throw new Exception("Career selection mapping or unintended bonus");}
  Debug.Log("IF LIFE CAREER PRESENTATION CHECKS PASSED: 12 crops, route-safe selection, no unintended bonus");
 }
 public static void Build(){Tests();BoardLayoutSetup.Build();}
}
