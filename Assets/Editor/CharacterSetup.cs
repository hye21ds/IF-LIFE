using System;
using System.IO;
using System.Linq;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class CharacterSetup {
    [MenuItem("IF LIFE/캐릭터 이미지 검사")]
    public static void Tests(){
        Require(!IFLifeApp.IsCharacterStageAdvance(-1,0)&&!IFLifeApp.IsCharacterStageAdvance(2,2)&&!IFLifeApp.IsCharacterStageAdvance(4,3),"no initial/repeated/backward growth popup");
        for(int stage=0;stage<5;stage++)Require(IFLifeApp.IsCharacterStageAdvance(stage,stage+1),"all five forward stage transitions");
        Require(IFLifeApp.CharacterGrowthDuration>=2&&IFLifeApp.CharacterGrowthDuration<=3,"brief before-after comparison time");
        for(int avatar=0;avatar<4;avatar++)for(int stage=0;stage<6;stage++){
            var body=CharacterArtwork.Body(avatar,stage);var portrait=CharacterArtwork.Portrait(avatar,stage);
            Require(body!=null&&body.width==256&&body.height==384,"body "+avatar+":"+stage);
            Require(portrait!=null&&portrait.width==512&&portrait.height==512,"portrait "+avatar+":"+stage);
        }
        foreach(string route in new[]{"취업","창업","진학"})Require(CharacterArtwork.Career(route)!=null,"career "+route);
        Require(CharacterArtwork.Career("")==null,"undecided career hidden");
        foreach(string reaction in new[]{"박수","축하","응원","놀람","슬픔","고민"})Require(CharacterArtwork.Reaction(reaction)!=null,"reaction "+reaction);
        Require(CharacterArtwork.Load("Effects/character_shadow")!=null,"shadow");var fx=CharacterArtwork.Load("Effects/stage_up_8frames");Require(fx!=null&&fx.width==2048&&fx.height==256,"8 frame growth effect");
        var state=new Session{stage=4};state.players.Add(new Player{name="테스트",avatar=3,route="진학"});var copy=JsonUtility.FromJson<Session>(JsonUtility.ToJson(state));Require(CharacterArtwork.Body(copy.players[0].avatar,copy.stage)==CharacterArtwork.Body(3,4),"network state preserves appearance selection");
        CheckCommunityResults();
        Debug.Log("IF LIFE CHARACTER CHECKS PASSED: 59 images, four avatars, six stages and timed community results");
    }
    public static void Build(){
        foreach(string path in Directory.GetFiles("Assets/Resources/Characters","*.png",SearchOption.AllDirectories)){
            var importer=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));if(importer==null)throw new Exception("Missing importer "+path);
            importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
        }
        Tests();LoginSetup.Build();
    }

    static LifeGame CommunityMatch(int count){
        var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        var model=new LifeGame(content);
        for(int i=0;i<count;i++){
            model.Add("P"+i,i,0);
            model.s.players[i].ready=true;
        }
        Require(model.StartPositionGame(),"community match starts");
        model.s.phase="social";
        model.s.card="C01";
        model.s.stage=2;
        model.s.positionSocialMask=1;
        model.s.votes=Enumerable.Repeat(-1,count).ToArray();
        model.s.remaining=15;
        return model;
    }

    static void CheckCommunityResults(){
        var model=CommunityMatch(4);
        var players=model.s.players;
        players[0].stats=new[]{24,19,19,19,19};
        Require(model.Vote(0,0)&&model.Vote(1,0),"joined votes accepted");
        players[1].connected=false;
        players[3].connected=false;
        model.Tick(1);
        Require(model.s.phase=="social"&&model.s.votes[1]==0&&model.s.votes[3]==-1,"disconnect retains previous vote and cannot skip connected seat");
        Require(!model.Vote(3,0)&&model.Vote(2,1),"connected seats can settle their own vote");
        model.Tick(.1f);
        Require(model.s.phase=="social-result"&&model.s.communityParticipants.SequenceEqual(new[]{0,1})&&model.s.communityStage==2,"settlement latches valid attendance and original stage");
        Require(model.s.communityOutcomes[0].effect=="돈 -5 · 행복 +5"&&model.s.communityOutcomes[1].effect.Contains("인간관계 +3"),"settlement reflects complete capped stat change");
        Require(!model.s.communityOutcomes[2].automaticRest&&model.s.communityOutcomes[3].automaticRest,"explicit rest differs from automatic rest");
        Require(players[0].history.Last().cause.Contains("P1")&&players[0].history.Last().tags.SequenceEqual(new[]{"community"}),"shared memory keeps companion and its own tag");
        Require(players[2].history.Last().effect=="건강 +3"&&players.All(p=>p.history.Count(h=>h.card=="C01")==1),"every seat records one exact outcome");
        var snapshot=JsonUtility.FromJson<Session>(JsonUtility.ToJson(model.s));
        Require(snapshot.phase=="social-result"&&snapshot.communityOutcomes.Length==4&&snapshot.players[0].history.Last().cause.Contains("P1"),"result and memories travel in the session snapshot");
        model.ResolveSocial();
        model.Tick(LifeGame.SocialResultDuration-.5f);
        Require(model.s.phase=="social-result"&&players.All(p=>p.history.Count(h=>h.card=="C01")==1),"result stays briefly without settling again");
        model.Tick(1);
        Require(model.s.phase!="social-result"&&model.s.turn==1,"result timer resumes the next turn");

        var timeout=CommunityMatch(2);
        timeout.Tick(14.5f);
        Require(timeout.s.phase=="social","connected voters receive all 15 seconds");
        timeout.Tick(.6f);
        Require(timeout.s.phase=="social-result"&&timeout.s.communityParticipants.Length==0&&timeout.s.communityOutcomes.All(result=>result.automaticRest),"no votes at the deadline settles as rest");
    }

    static void Require(bool ok,string message){if(!ok)throw new Exception("Character check failed: "+message);}
}
