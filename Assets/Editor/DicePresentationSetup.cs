using System;
using System.Reflection;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class DicePresentationSetup {
    [MenuItem("IF LIFE/주사위 화면 검사")]
    public static void Tests(){
        var skin=Resources.Load<Texture2D>("Dice/UI/dice-plaza-skin");if(skin==null||skin.width!=1526||skin.height!=1030)throw new Exception("Dice popup skin missing or resized");
        if(IFLifeApp.DicePresentationProgress(0,false)!=0||IFLifeApp.DicePresentationProgress(14,false)>=1||IFLifeApp.DicePresentationProgress(1,true)!=1)throw new Exception("Progress must complete only on settled result");
        float old=0;for(int i=0;i<140;i++){float current=IFLifeApp.DicePresentationProgress(i/10f,false);if(current<old||current<0||current>.94f)throw new Exception("Invalid rolling progress");old=current;}
        CheckNetworkResultAfterRolling(withSeed:false);
        CheckNetworkResultAfterRolling(withSeed:true);
        Debug.Log("IF LIFE DICE PRESENTATION CHECKS PASSED: first-roll plaza, seeded LAN replay, host's settled pose and final phase transition");
    }
    static void CheckNetworkResultAfterRolling(bool withSeed){
        const BindingFlags members=BindingFlags.Instance|BindingFlags.NonPublic;
        var go=new GameObject("LAN dice presentation test");
        go.SetActive(false);
        var app=go.AddComponent<IFLifeApp>();
        var type=typeof(IFLifeApp);
        try{
            var model=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));
            model.Add("게스트",0,0);
            var s=model.s;
            s.players[0].positionRolls=2;
            s.positionProgress=true;
            s.phase="choice";
            s.serial=s.boardMoveSerial=12;
            s.diceA=s.dice=4;
            s.singleDie=true;
            s.diceSeed=withSeed?182549:0;
            if(withSeed){
                s.dicePositionA=new Vector3(0,.5f,0);
                s.diceRotationA=Quaternion.Euler(0,0,-90);
            }
            type.GetField("game",members).SetValue(app,model);
            type.GetField("client",members).SetValue(app,true);
            type.GetField("started",members).SetValue(app,true);
            var receiveResult=type.GetMethod("UpdateRemoteDiceResult",members);
            receiveResult.Invoke(app,new object[]{s});

            if(!(bool)type.GetProperty("DiceVisible",members).GetValue(app)||
                !(bool)type.GetField("quickDicePresentation",members).GetValue(app)||
                (int)type.GetField("diceVisualSerial",members).GetValue(app)!=12)
                throw new Exception("A client that misses rolling must still show the board move once");

            if((bool)type.GetField("diceAwaitingResult",members).GetValue(app)!=withSeed||
                (type.GetField("diceTable",members).GetValue(app)!=null)!=withSeed)
                throw new Exception("Only a seeded snapshot can replay the physical roll");
            if(withSeed){
                type.GetField("diceReplayUntil",members).SetValue(app,-100f);
                receiveResult.Invoke(app,new object[]{s});
                if((bool)type.GetField("diceAwaitingResult",members).GetValue(app)||s.diceA!=4||s.dice!=4||s.phase!="choice")
                    throw new Exception("A guest replay cannot change the host's confirmed result or turn");
                var table=(PhysicalDiceTable)type.GetField("diceTable",members).GetValue(app);
                if(!(bool)type.GetField("diceResultPoseReady",members).GetValue(app)||!table.Settled||table.First!=s.diceA)
                    throw new Exception("The compact result must display the host's confirmed die face on the tray");
            }else if((bool)type.GetField("diceResultPoseReady",members).GetValue(app)){
                throw new Exception("A snapshot without a settled pose must use the confirmed face fallback");
            }

            type.GetField("diceResultUntil",members).SetValue(app,-100f);
            receiveResult.Invoke(app,new object[]{s});
            if((bool)type.GetProperty("DiceVisible",members).GetValue(app))
                throw new Exception("Repeated host snapshots must not replay the dice banner");

            // A finale transition can replace a rolling snapshot without a retained board move.
            type.GetField("diceAwaitingResult",members).SetValue(app,true);
            s.phase="social";
            s.serial=13;
            s.boardMoveSerial=0;
            receiveResult.Invoke(app,new object[]{s});
            if((bool)type.GetProperty("DiceVisible",members).GetValue(app))
                throw new Exception("The rolling overlay must not block a shared activity");
        }finally{
            type.GetMethod("ResetPhysicalDice",members).Invoke(app,null);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
    public static void Build(){
        const string path="Assets/Resources/Dice/UI/dice-plaza-skin.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
        Tests();ItemPresentationSetup.Tests();ConversationSetup.Tests();CharacterSetup.Tests();LoginSetup.Build();
    }
}
