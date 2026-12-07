using System;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class DicePresentationSetup {
    [MenuItem("IF LIFE/주사위 화면 검사")]
    public static void Tests(){
        var skin=Resources.Load<Texture2D>("Dice/UI/dice-popup-skin");if(skin==null||skin.width!=1672||skin.height!=941)throw new Exception("Dice popup skin missing or resized");
        if(IFLifeApp.DicePresentationProgress(0,false)!=0||IFLifeApp.DicePresentationProgress(14,false)>=1||IFLifeApp.DicePresentationProgress(1,true)!=1)throw new Exception("Progress must complete only on settled result");
        float old=0;for(int i=0;i<140;i++){float current=IFLifeApp.DicePresentationProgress(i/10f,false);if(current<old||current<0||current>.94f)throw new Exception("Invalid rolling progress");old=current;}
        Debug.Log("IF LIFE DICE PRESENTATION CHECKS PASSED: transparent skin, live progress bounds, settled completion");
    }
    public static void Build(){
        const string path="Assets/Resources/Dice/UI/dice-popup-skin.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
        Tests();ItemPresentationSetup.Tests();ConversationSetup.Tests();CharacterSetup.Tests();LoginSetup.Build();
    }
}
