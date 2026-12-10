using System;
using System.IO;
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
        var content=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);var model=new LifeGame(content);model.Add("A",0,0);model.Add("B",1,1);model.s.stage=2;model.s.phase="social";model.s.card="C02";model.s.votes=new[]{0,1};model.ResolveSocial();Require(model.s.communityParticipants.Length==1&&model.s.communityParticipants[0]==0&&model.s.communityStage==2&&model.s.communitySerial==1,"final participants and original stage survive stage advance");
        var shared=JsonUtility.FromJson<Session>(JsonUtility.ToJson(model.s));Require(shared.communityParticipants.Length==1&&shared.communityStage==2,"community snapshot survives network serialization");
        Debug.Log("IF LIFE CHARACTER CHECKS PASSED: 59 images, all four avatars and six stages");
    }
    public static void Build(){
        foreach(string path in Directory.GetFiles("Assets/Resources/Characters","*.png",SearchOption.AllDirectories)){
            var importer=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));if(importer==null)throw new Exception("Missing importer "+path);
            importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
        }
        Tests();LoginSetup.Build();
    }
    static void Require(bool ok,string message){if(!ok)throw new Exception("Character check failed: "+message);}
}
