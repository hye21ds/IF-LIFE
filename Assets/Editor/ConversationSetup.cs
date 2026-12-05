using System;
using IFLife;
using UnityEditor;
using UnityEngine;
public static class ConversationSetup {
    [MenuItem("IF LIFE/대화 화면 검사")]
    public static void Tests(){
        var model=new LifeGame(JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text));model.Add("혜나",2,0);var player=model.s.players[0];
        model.RecordConversation("chat",player,"한글 메시지");model.RecordConversation("reaction",player,"축하");model.Log("혜나 · 개인 공부  /  지식 +5");
        if(model.s.conversation.Count!=3||model.s.conversation[0].kind!="chat"||model.s.conversation[1].kind!="reaction"||model.s.conversation[2].kind!="record")throw new Exception("Conversation ordering failed");
        for(int i=0;i<40;i++)model.RecordConversation("chat",player,"메시지 "+i);
        if(model.s.conversation.Count!=30||model.s.conversation[0].text!="메시지 10"||model.s.conversation[29].text!="메시지 39")throw new Exception("Conversation limit failed");
        var copy=JsonUtility.FromJson<Session>(JsonUtility.ToJson(model.s));if(copy.conversation.Count!=30||copy.conversation[0].avatar!=2||copy.conversation[0].playerName!="혜나"||copy.conversationSerial!=43)throw new Exception("Network conversation snapshot failed");
        if(Resources.Load<Texture2D>("Conversation/conversation-reference")==null)throw new Exception("Conversation reference missing");
        Debug.Log("IF LIFE CONVERSATION CHECKS PASSED: Korean messages, type order, 30 entry retention, network identity");
    }
    public static void Build(){Tests();CharacterSetup.Tests();LoginSetup.Build();}
}
