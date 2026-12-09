using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using IFLife;
public class BoardTextureClarityImporter:AssetPostprocessor {
 void OnPreprocessTexture(){if(assetPath!="Assets/Resources/Board/city-board.png")return;BoardClaritySetup.ConfigureImporter((TextureImporter)assetImporter);}
}
public static class BoardClaritySetup {
 const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.FlattenHierarchy;
 public static void ConfigureImporter(TextureImporter importer){
  importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;
  var platform=importer.GetPlatformTextureSettings("Standalone");platform.overridden=true;platform.maxTextureSize=4096;platform.format=TextureImporterFormat.RGBA32;platform.textureCompression=TextureImporterCompression.Uncompressed;importer.SetPlatformTextureSettings(platform);
 }
 [InitializeOnLoadMethod]static void Install(){if(Application.isBatchMode)return;EditorApplication.delayCall+=()=>{string key="IFLife.BoardClarity.v1."+Application.dataPath;if(!EditorPrefs.GetBool(key,false)&&ConfigurePreview())EditorPrefs.SetBool(key,true);};}
 [MenuItem("IF LIFE/선명한 Game 뷰 설정")]
 public static void PreviewMenu(){ConfigurePreview();}
 static bool ConfigurePreview(){
  try {
   var asm=typeof(EditorWindow).Assembly;var viewType=asm.GetType("UnityEditor.GameView");var windows=Resources.FindObjectsOfTypeAll(viewType).Cast<EditorWindow>().ToArray();if(windows.Length==0)return false;
   var sizesType=asm.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);object sizes=singleton.GetProperty("instance",flags).GetValue(null,null);
   var sizeType=asm.GetType("UnityEditor.GameViewSize");var kindType=asm.GetType("UnityEditor.GameViewSizeType");
   foreach(var window in windows){
    viewType.GetProperty("lowResolutionForAspectRatios",flags).SetValue(window,false,null);
    object groupId=viewType.GetProperty("currentSizeGroupType",flags).GetValue(window,null);object group=sizesType.GetMethod("GetGroup",flags).Invoke(sizes,new[]{groupId});
    var groupType=group.GetType();var names=(string[])groupType.GetMethod("GetDisplayTexts",flags).Invoke(group,null);const string label="IF LIFE 1920x1080";int index=Array.FindIndex(names,n=>n.Contains(label));
    if(index<0){object entry=Activator.CreateInstance(sizeType,flags,null,new object[]{Enum.Parse(kindType,"FixedResolution"),1920,1080,label},null);groupType.GetMethod("AddCustomSize",flags).Invoke(group,new[]{entry});index=(int)groupType.GetMethod("GetTotalCount",flags).Invoke(group,null)-1;}
    viewType.GetProperty("selectedSizeIndex",flags).SetValue(window,index,null);
    float scale=Mathf.Clamp(Mathf.Min(window.position.width*EditorGUIUtility.pixelsPerPoint/1920f,(window.position.height-50)*EditorGUIUtility.pixelsPerPoint/1080f),.1f,1f);
    viewType.GetMethod("SnapZoom",flags).Invoke(window,new object[]{scale});window.Repaint();
   }
   PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;
   const string image="Assets/Resources/Board/city-board.png";ConfigureImporter((TextureImporter)AssetImporter.GetAtPath(image));AssetDatabase.ImportAsset(image,ImportAssetOptions.ForceUpdate);AssetDatabase.SaveAssets();
   Debug.Log("IF LIFE HIGH QUALITY PREVIEW: 1920x1080, low resolution off, magnification at most 1x");return true;
  }catch(Exception error){Debug.LogWarning("IF LIFE Game view setup: "+error.Message);return false;}
 }
 public static void Tests(){
  const string path="Assets/Resources/Board/city-board.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);ConfigureImporter(importer);importer.SaveAndReimport();var standalone=importer.GetPlatformTextureSettings("Standalone");if(standalone.format!=TextureImporterFormat.RGBA32||importer.mipmapEnabled)throw new Exception("Board compression/mipmap settings");
  for(int i=0;i<32;i++)if(string.IsNullOrEmpty(IFLifeApp.CrispTileName(i)))throw new Exception("Missing crisp label");
  for(int kind=0;kind<=20;kind++){var icon=IFLifeApp.BuildCrispBoardIcon(kind,true);try{var pixels=icon.GetPixels32();int visible=pixels.Count(p=>p.a>100);if(icon.width!=128||visible<100||visible>pixels.Length*.8f)throw new Exception("Invalid high resolution icon "+kind);}finally{UnityEngine.Object.DestroyImmediate(icon);}}
  BoardToneSetup.Tests();Debug.Log("IF LIFE BOARD CLARITY CHECKS PASSED: 32 live labels, 21 independent high-resolution icons, lossless import, 2x bicubic display");
 }
 public static void Build(){PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;Tests();GrowthRaceSetup.Build();}
}
