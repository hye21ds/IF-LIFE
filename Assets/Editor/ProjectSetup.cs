using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IFLife;

public static class ProjectSetup {
    public static void Prepare(){
        foreach(string image in new[]{"Assets/Resources/Board/city-board.png","Assets/Resources/Cards/item-cards.png"}){var importer=(TextureImporter)AssetImporter.GetAtPath(image);if(importer!=null){importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();}}
        Directory.CreateDirectory("Assets/Scenes");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.orthographic=true;camera.backgroundColor=new Color(.96f,.96f,.92f);camera.clearFlags=CameraClearFlags.SolidColor;camera.tag="MainCamera";
        new GameObject("IF LIFE · Game Systems").AddComponent<IFLifeApp>();
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/IFLife.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/IFLife.unity",true)};
        PlayerSettings.companyName="IF LIFE Team";PlayerSettings.productName="IF LIFE";PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        AssetDatabase.SaveAssets();Tests();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/IFLife.unity"},locationPathName="Builds/Windows/IF LIFE.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Windows build failed: "+report.summary.result);
        Debug.Log("IF LIFE: VALIDATED AND BUILT SUCCESSFULLY");
    }
    public static void OpenAndPlay(){EditorSceneManager.OpenScene("Assets/Scenes/IFLife.unity");IFLifeApp.BootToDemo=true;EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;}
    static void Require(bool ok,string text){if(!ok)throw new Exception("TEST FAILED: "+text);}
    public static void Tests(){
        CareerSystemSetup.Tests();
        using(var host=new NetworkSessionManager())using(var guest=new NetworkSessionManager()){
            host.Host(0);guest.Connect("127.0.0.1",host.Port);guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="join",text="네트워크 검사"}));
            NetworkSessionManager.Peer peer=null;bool received=false;var until=DateTime.UtcNow.AddSeconds(4);while(DateTime.UtcNow<until&&!received){while(host.inbox.TryDequeue(out var m)){if(m.text.StartsWith("{")){peer=m.peer;received=JsonUtility.FromJson<Packet>(m.text).text=="네트워크 검사";}}System.Threading.Thread.Sleep(10);}Require(received,"TCP guest to host UTF-8");
            var enriched=new Session{phase="ending"};enriched.players.Add(new Player{systemVersion=2,name="동기화",careerId="JOB01",finalReview=true,finalEndingId="END_JOB01_1",stats=new[]{40,30,10,10,10},history=new System.Collections.Generic.List<History>{new History{title="확장",tags=new[]{"expansion"}}}});
            host.Send(peer,JsonUtility.ToJson(new Packet{type="state",state=enriched}));received=false;until=DateTime.UtcNow.AddSeconds(4);while(DateTime.UtcNow<until&&!received){while(guest.inbox.TryDequeue(out var m)){if(m.text.StartsWith("{")){var copy=JsonUtility.FromJson<Packet>(m.text).state;received=copy.phase=="ending"&&copy.players.Count==1&&copy.players[0].careerId=="JOB01"&&copy.players[0].finalEndingId=="END_JOB01_1"&&copy.players[0].stats.Sum()==100&&copy.players[0].history[0].tags[0]=="expansion";}}System.Threading.Thread.Sleep(10);}Require(received,"TCP host to guest snapshot");
        }
        Debug.Log("IF LIFE TESTS PASSED: career/growth system and TCP session transport");
    }
}
