// Copied into an isolated Unity project by UnitySmoke.ps1. Never changes the team project version.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using IFLife;
using UnityEditor;
using UnityEngine;

public static class IFLifeSmoke
{
    public static void Run()
    {
        var objects=new GameObject[4];
        try{
            var content=Resources.Load<TextAsset>("IFLife/Cards");
            var catalog=new Catalog(JsonUtility.FromJson<CatalogData>(content.text));
            if(catalog.Cards.Count()!=30)throw new Exception("Native content load failed.");
            CheckCharacterTextures();
            var reserve=new TcpListener(IPAddress.Loopback,0);reserve.Start();int port=((IPEndPoint)reserve.LocalEndpoint).Port;reserve.Stop();
            var sessions=new LifeSession[4];
            for(int i=0;i<4;i++){objects[i]=new GameObject("Smoke "+i);sessions[i]=objects[i].AddComponent<LifeSession>();}
            sessions[0].Host("호스트",0,port,3);
            bool invalidCodeRejected=false;
            try { sessions[1].Join("IF-not-a-code",port,"참가자 1",1,1); }
            catch(ArgumentException) { invalidCodeRejected=true; }
            if(!invalidCodeRejected||sessions[1].IsConnecting)throw new Exception("Invalid room code started a connection.");
            string roomCode=LanRoomCode.Format(IPAddress.Loopback);
            for(int i=1;i<4;i++)sessions[i].Join(i==1?roomCode:"127.0.0.1",port,"참가자 "+i,i%3,i);
            int[] expectedAvatars={3,1,2,0};
            bool changedAvatar=false,ready=false,started=false;var sent=new[]{-1,-1,-1,-1};var elapsed=Stopwatch.StartNew();
            while(elapsed.Elapsed.TotalSeconds<45){
                foreach(var session in sessions)session.Pump();
                if(sessions.Any(s=>s.ConnectionLost))throw new Exception("Unexpected disconnect: "+string.Join(" / ",sessions.Select(s=>s.Status).ToArray()));
                if(!changedAvatar&&sessions.All(s=>s.View!=null&&s.View.players.Count==4)){
                    AssertAvatars(sessions,new[]{3,1,2,3});
                    sessions[3].Command("avatar",expectedAvatars[3]);changedAvatar=true;
                }
                if(changedAvatar&&!ready&&sessions.All(s=>s.View.players.Any(p=>p.id==sessions[3].LocalId&&p.avatar==0))){
                    AssertAvatars(sessions,expectedAvatars);
                    foreach(var session in sessions)session.Command("ready");ready=true;
                }
                if(ready&&!started&&sessions[0].View.players.All(p=>p.ready)){sessions[0].Command("start");started=true;}
                if(started&&sessions.All(s=>s.View.finished))break;
                for(int i=0;i<4;i++){
                    var session=sessions[i];var state=session.View;
                    if(state==null||!state.started||state.finished||sent[i]==state.revision)continue;
                    if(state.rewardOwner==session.LocalId){int rewardRevision=state.revision;session.Command("replaceItem",-1);sent[i]=rewardRevision;}
                    else if(state.rewardOwner==""&&(state.community||state.players[state.turn].id==session.LocalId)){
                        string kind=state.community?"vote":"choose";
                        int choice=state.community?1:state.card.id=="B01"?i%3:state.card.id=="B02"?i%3:state.card.defaultChoice;
                        int revision=state.revision;session.Command(kind,choice);sent[i]=revision;
                    }
                }
                Thread.Sleep(5);
            }
            if(!sessions.All(s=>s.View!=null&&s.View.finished))throw new Exception("Native runtime did not finish in 45 seconds.");
            AssertAvatars(sessions,expectedAvatars);
            foreach(var session in sessions){
                session.Pump();
                if(session.View.players.Any(p=>p.history.Count!=15))throw new Exception("Decision count differs.");
                if(session.View.revision!=sessions[0].View.revision)throw new Exception("Final revision differs.");
                foreach(var player in session.View.players)
                {
                    var result=player.latestDecision;
                    var expected=sessions[0].View.players.Single(p=>p.id==player.id).latestDecision;
                    if(result==null||result.cardId!="B12"||result.stage!=6||result.playerId!=player.id||
                        JsonUtility.ToJson(result)!=JsonUtility.ToJson(expected))
                        throw new Exception("Latest decision differs across room snapshots.");
                }
                if(string.IsNullOrEmpty(session.SavedPath)||!File.Exists(session.SavedPath))throw new Exception("Native result save failed: "+session.LastError);
                var record=MatchFiles.Load(session.SavedPath,json=>JsonUtility.FromJson<MatchRecord>(json));
                if(record.players.Length!=4)throw new Exception("Native record load failed.");
                for(int i=0;i<sessions.Length;i++)
                {
                    var player=session.View.players.Single(p=>p.id==sessions[i].LocalId);
                    if(record.players.Single(p=>p.name==player.name).avatar!=expectedAvatars[i])
                        throw new Exception("Saved avatar differs.");
                }
            }
            CheckPractice();
            // Exercise the actual scene factory in the scratch project, without touching the team's SampleScene.
            IFLife.Editor.PrototypeScene.Create();
            if(!File.Exists("Assets/Scenes/IFLifePrototype.unity"))throw new Exception("Scene factory failed.");
            UnityEngine.Debug.Log("IFLIFE_NATIVE_SMOKE_PASS: 59 textures, LAN room code, four runtime sessions, avatar and decision sync, TCP match, solo practice, result persistence, scene factory.");
            File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(),"SmokeResult.txt"),"PASS in "+elapsed.Elapsed.TotalSeconds.ToString("F2")+" seconds");
            foreach(var obj in objects)if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);
            EditorApplication.Exit(0);
        }catch(Exception e){
            UnityEngine.Debug.LogException(e);foreach(var obj in objects)if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);EditorApplication.Exit(1);
        }
    }

    static void CheckPractice()
    {
        var root = new GameObject("Practice smoke");
        try
        {
            var session = root.AddComponent<LifeSession>();
            session.StartPractice("연습 호스트", 2, 2);
            if (!session.IsPractice || session.IsConnecting || session.View.players.Count != 2 ||
                session.View.players[0].avatar != 2 || session.View.players[1].avatar == 2)
                throw new Exception("Practice did not start with a local opponent and two avatars.");
            var elapsed = Stopwatch.StartNew();
            while (!session.View.finished && elapsed.Elapsed.TotalSeconds < 30)
            {
                var state = session.View;
                if (state.rewardOwner == session.LocalId)
                    session.Command("replaceItem", -1);
                else if (state.rewardOwner == "" && state.community && state.votes[0] < 0)
                    session.Command("vote", 1);
                else if (state.rewardOwner == "" && !state.community && state.players[state.turn].id == session.LocalId)
                    session.Command("choose", state.card.defaultChoice);
                session.Pump();
                Thread.Sleep(12);
            }
            if (!session.View.finished || session.View.players.Any(p => p.history.Count != 15) ||
                string.IsNullOrEmpty(session.SavedPath))
                throw new Exception("Practice did not reach a saved ending.");
            var record = MatchFiles.Load(session.SavedPath, json => JsonUtility.FromJson<MatchRecord>(json));
            if (!record.practice)
                throw new Exception("Practice record is missing its mode.");
            session.Close();
            if (session.IsPractice || session.View != null)
                throw new Exception("Practice did not reset on exit.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static void AssertAvatars(LifeSession[] sessions,int[] avatars)
    {
        foreach(var session in sessions)
        for(int i=0;i<sessions.Length;i++)
        {
            var player=session.View.players.Single(p=>p.id==sessions[i].LocalId);
            if(player.avatar!=avatars[i])
                throw new Exception("Avatar differs across room snapshots.");
        }
    }

    static void CheckCharacterTextures()
    {
        for(int i=0;i<AvatarCatalog.Count;i++)
        {
            string id=AvatarCatalog.Id(i);
            for(int stage=1;stage<=6;stage++)
            {
                string stem=id.ToLowerInvariant()+"_s0"+stage;
                CheckTexture($"Board/{id}/{stem}_idle",256,384);
                CheckTexture($"Portraits/{id}/{stem}_portrait",512,512);
            }
        }
        foreach(string name in new[]{"clap","celebrate","cheer","surprised","sad","think"})
            CheckTexture("Reactions/reaction_"+name,128,128);
        foreach(string name in new[]{"employee","founder","graduate"})
            CheckTexture("Careers/career_"+name,128,128);
        CheckTexture("Effects/character_shadow",128,64);
        CheckTexture("Effects/stage_up_8frames",2048,256);
    }

    static void CheckTexture(string path,int width,int height)
    {
        var texture=Resources.Load<Texture2D>("Characters/"+path);
        if(texture==null||texture.width!=width||texture.height!=height||
            !UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(texture.graphicsFormat))
            throw new Exception("Invalid character texture: "+path);
    }
}
