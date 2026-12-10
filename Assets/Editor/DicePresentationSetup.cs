using System;
using System.Reflection;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class DicePresentationSetup {
    [MenuItem("IF LIFE/주사위 화면 검사")]
    public static void Tests(){
        CheckNetworkResultAfterRolling(firstRoll:true);
        CheckNetworkResultAfterRolling(firstRoll:false);
        Debug.Log("IF LIFE DICE PRESENTATION CHECKS PASSED: missed first and later LAN rolls, no repeated banner, and final phase transition");
    }
    static void CheckNetworkResultAfterRolling(bool firstRoll){
        const BindingFlags members=BindingFlags.Instance|BindingFlags.NonPublic;
        var go=new GameObject("LAN dice presentation test");
        go.SetActive(false);
        try{
            var app=go.AddComponent<IFLifeApp>();
            var model=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));
            model.Add("게스트",0,0);
            var s=model.s;
            s.players[0].positionRolls=firstRoll?1:2;
            s.positionProgress=true;
            s.phase="choice";
            s.serial=s.boardMoveSerial=12;
            s.diceA=s.dice=4;
            var type=typeof(IFLifeApp);
            type.GetField("game",members).SetValue(app,model);
            type.GetField("client",members).SetValue(app,true);
            type.GetField("started",members).SetValue(app,true);
            type.GetMethod("UpdatePhysicalDice",members).Invoke(app,null);

            if(!(bool)type.GetProperty("DiceVisible",members).GetValue(app)||
                (bool)type.GetField("quickDicePresentation",members).GetValue(app)==firstRoll||
                type.GetField("diceTable",members).GetValue(app)!=null||
                (int)type.GetField("diceVisualSerial",members).GetValue(app)!=12)
                throw new Exception("A client that misses rolling must still show the board move once");

            type.GetField("diceResultUntil",members).SetValue(app,-100f);
            type.GetMethod("UpdatePhysicalDice",members).Invoke(app,null);
            if((bool)type.GetProperty("DiceVisible",members).GetValue(app))
                throw new Exception("Repeated host snapshots must not replay the dice banner");

            // A finale transition can replace a rolling snapshot without a retained board move.
            type.GetField("diceAwaitingResult",members).SetValue(app,true);
            s.phase="social";
            s.serial=13;
            s.boardMoveSerial=0;
            type.GetMethod("UpdatePhysicalDice",members).Invoke(app,null);
            if((bool)type.GetProperty("DiceVisible",members).GetValue(app))
                throw new Exception("The rolling overlay must not block a shared activity");
        }finally{
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
    public static void Build(){
        Tests();ItemPresentationSetup.Tests();ConversationSetup.Tests();CharacterSetup.Tests();LoginSetup.Build();
    }
}
