using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using IFLife;

// Local development commands only; excluded from the Windows player.
[InitializeOnLoad] public static class DevelopmentPreview {
    static DevelopmentPreview(){EditorApplication.update+=Update;}
    static void Update(){
        const string path="Logs/preview-command.txt";if(!File.Exists(path)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        string cmd=File.ReadAllText(path).Trim();File.Delete(path);
        if(cmd=="play"){IFLifeApp.BootToDemo=true;EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
        if(cmd=="pause")EditorApplication.isPaused=true;
        if(cmd=="capture"){var app=UnityEngine.Object.FindFirstObjectByType<IFLifeApp>();if(app!=null)app.StartCoroutine(Capture());}
        if(cmd=="build"){EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>{ProjectSetup.Prepare();EditorApplication.delayCall+=ProjectSetup.OpenAndPlay;};}
    }
    static System.Collections.IEnumerator Capture(){yield return new WaitForEndOfFrame();var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);t.Apply();File.WriteAllBytes("Logs/preview.png",t.EncodeToPNG());UnityEngine.Object.Destroy(t);Debug.Log("IF LIFE preview saved");}
}
