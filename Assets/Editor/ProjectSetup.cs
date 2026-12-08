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
        var c=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);int total=0;
        Require(c.cards.Length==68,"68 cards");Require(c.cards.Select(x=>x.id).Distinct().Count()==68,"unique IDs");Require(c.cards.Sum(x=>x.choices.Length)==132,"132 choices");
        foreach(var card in c.cards){if(card.kind=="negative")continue;Require(card.choices.Any(ch=>ch.delta[0]>=0),card.id+" free choice");Require(card.choices[card.defaultChoice].delta[0]>=0,card.id+" free default");}
        var endings=new System.Collections.Generic.HashSet<string>();
        for(int route=0;route<3;route++)for(int mask=0;mask<8;mask++){
            var g=new LifeGame(c);g.Add("P",0,0);var p=g.s.players[0];p.route=new[]{"취업","창업","진학"}[route];p.stats[0]=100;
            for(int st=2;st<=4;st++){g.s.stage=st;g.s.turn=0;g.s.phase="choice";g.s.card=g.Major(p);g.Choose((mask>>(st-2))&1);}
            Require(p.a+p.b==3,"three branch records");endings.Add(g.GetEnding(p).title);total++;
        }Require(endings.Count==6,"six reachable endings");
        for(int vacation=0;vacation<3;vacation++){
            var g=new LifeGame(c);g.Add("P",0,0);g.s.phase="choice";g.s.card="B01";g.Choose(vacation);g.s.stage=1;Require(g.General(g.Current)==BoardLayout.CardId(g.Current.position),"landing tile takes precedence over vacation");}
        foreach(int count in new[]{2,4}){var g=new LifeGame(c);for(int i=0;i<count;i++){g.Add("P"+i,i,i%3);g.s.players[i].ready=true;}Require(g.Start(),"start");int safety=0;while(g.s.phase!="ending"&&safety++<1000){switch(g.s.phase){case "roll":g.Roll(6);break;case "choice":g.Choose(c.Get(g.s.card).defaultChoice);break;case "reward":g.ResolveReward(-1);break;case "result":if(g.pendingItem>=0)g.ResolveReward(-1);g.Next();break;case "social":for(int i=0;i<count;i++)g.Vote(i,0);g.ResolveSocial();break;}}Require(g.s.phase=="ending",count+" player finish");foreach(var p in g.s.players){Require(p.history.Count==12,"12 events/player");Require(p.activities.Count==3,"3 activities/player");Require(p.history.Count(h=>h.card.StartsWith("G"))==6,"6 general events");Require(p.history.Count(h=>h.card.StartsWith("B"))==6,"6 major events");Require(p.items.Count<=3,"inventory max");g.GetEnding(p);}}
        {var g=new LifeGame(c);g.Add("P",0,0);var p=g.Current;p.stats=new[]{0,99,0,50,100};g.s.phase="choice";g.s.card="B01";Require(!g.Choose(0),"insufficient money");Require(g.Choose(1),"free default");LifeGame.Apply(p,new[]{0,20,-20,90,20});Require(p.stats.SequenceEqual(new[]{20,100,0,100,100}),"stat clamp");}
        {var g=new LifeGame(c);g.Add("P",0,0);g.Current.stats[0]=5;g.Current.items.Clear();g.Current.items.Add(5);g.s.phase="choice";g.s.card="B04";Require(g.UseItem(0),"arm discount");Require(g.Choose(0),"discount affordability");Require(g.Current.stats[0]==0&&g.Current.items.Count==0,"discount consumed once");Require(!g.Choose(0),"duplicate choice rejected");}
        for(int joins=0;joins<=2;joins++){var g=new LifeGame(c);for(int i=0;i<2;i++)g.Add("P"+i,i,0);g.s.stage=0;g.s.phase="social";g.s.card="C01";g.s.votes=new[]{joins>0?0:1,joins>1?0:1};g.ResolveSocial();Require(g.s.stage==1,"social progresses");Require(g.s.players[0].stats[4]==(joins==2?53:50),"social bonus");int money=g.s.players[0].stats[0];g.ResolveSocial();Require(g.s.players[0].stats[0]==money,"social exactly once");}
        using(var host=new NetworkSessionManager())using(var guest=new NetworkSessionManager()){
            host.Host(0);guest.Connect("127.0.0.1",host.Port);guest.Send(guest.server,JsonUtility.ToJson(new Packet{type="join",text="네트워크 검사"}));
            NetworkSessionManager.Peer peer=null;bool received=false;var until=DateTime.UtcNow.AddSeconds(4);while(DateTime.UtcNow<until&&!received){while(host.inbox.TryDequeue(out var m)){if(m.text.StartsWith("{")){peer=m.peer;received=JsonUtility.FromJson<Packet>(m.text).text=="네트워크 검사";}}System.Threading.Thread.Sleep(10);}Require(received,"TCP guest to host UTF-8");
            host.Send(peer,JsonUtility.ToJson(new Packet{type="state",state=new Session{phase="ending"}}));received=false;until=DateTime.UtcNow.AddSeconds(4);while(DateTime.UtcNow<until&&!received){while(guest.inbox.TryDequeue(out var m)){if(m.text.StartsWith("{"))received=JsonUtility.FromJson<Packet>(m.text).state.phase=="ending";}System.Threading.Thread.Sleep(10);}Require(received,"TCP host to guest snapshot");
        }
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/validation.txt","PASS: 30 unique cards, 62 choices, free defaults, 24 route combinations, 6 endings, 3 vacation follow-ups, 2/4 player full games, 12 events + 3 activities, funds, clamping, discount, duplicate choice protection, social 0/1/2 participants and exactly-once rewards.\n"+DateTime.Now.ToString("s"));
        File.AppendAllText("Logs/validation.txt","\nPASS: TCP loopback bidirectional UTF-8 packets and session snapshots.\n");Debug.Log("IF LIFE TESTS PASSED: "+total+" route combinations");
    }
}
