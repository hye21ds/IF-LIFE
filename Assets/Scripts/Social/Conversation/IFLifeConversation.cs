using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    static readonly Rect PlayConversationPanel=new Rect(19,695,1104,186);
    static readonly Rect EndingConversationPanel=new Rect(622,474,946,342);
    static readonly string[] ConversationTabs={"공용 기록","채팅","감정표현"};
    Texture2D conversationReference;
    GUIStyle conversationInput;
    int conversationTab,lastConversationSequence=-1;
    bool conversationPinned=true;
    Rect ActiveConversationPanel=>game.s.phase=="ending"?EndingConversationPanel:PlayConversationPanel;
    int ConversationSender=>!network&&game.s.phase=="ending"?Mathf.Clamp(endingChatSpeaker,0,game.s.players.Count-1):FocusPlayer;
    Rect ChatRect(float x,float y,float w,float h){
        var panel=ActiveConversationPanel;
        return new Rect(panel.x+(x-31)*panel.width/973f,panel.y+(y-407)*panel.height/424f,w*panel.width/973f,h*panel.height/424f);
    }
    void ResetConversationView(){
        conversationTab=0;
        lastConversationSequence=-1;
        conversationPinned=true;
        chatScroll=Vector2.zero;
        chatInput="";
        endingChatSpeaker=0;
    }
    void ChatReference(Rect r,Rect source){if(conversationReference!=null)Crop(r,conversationReference,source);}
    bool ChatInputCapturesEvent(bool visible){
        if(!visible)return false;
        var e=Event.current;
        return ((e.isMouse||e.type==EventType.ScrollWheel)&&ActiveConversationPanel.Contains(e.mousePosition))||
            (e.isKey&&GUI.GetNameOfFocusedControl()=="conversation.message");
    }
    void ChatScreen(){
        bool onEnding=game.s.phase=="ending";
        if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape&&string.IsNullOrEmpty(Input.compositionString)){
            if(onEnding)ToggleEndingConversation();
            else ClosePlayConversation();
            Event.current.Use();
            return;
        }
        bool enterRequested=GUI.enabled&&GUI.GetNameOfFocusedControl()=="conversation.message"&&Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Return&&string.IsNullOrEmpty(Input.compositionString);if(enterRequested)Event.current.Use();
        if(!onEnding){DrawPlayConversation(enterRequested);return;}
        if(conversationReference==null)conversationReference=Resources.Load<Texture2D>("Conversation/conversation-reference");
        var panel=ActiveConversationPanel;
        if(conversationReference!=null)Crop(panel,conversationReference,new Rect(31,407,973,424));else Frame(panel);
        Fill(new Rect(panel.xMax-174,panel.y+5,164,42),navy);
        if(Button(new Rect(panel.xMax-162,panel.y+8,146,34),"대화 닫기")){ToggleEndingConversation();return;}
        if(!network&&Button(new Rect(panel.x+278,panel.y+9,322,33),"보내는 사람 · "+game.s.players[ConversationSender].name+"  ›")){
            endingChatSpeaker=(ConversationSender+1)%game.s.players.Count;
            GUI.FocusControl(null);
        }
        Fill(ChatRect(47,476,657,57),navy);
        for(int i=0;i<ConversationTabs.Length;i++){
            Rect tab=ChatRect(52+i*220,481,207,46);
            if(Button(tab,"     "+ConversationTabs[i],conversationTab==i))SelectConversationTab(i);
            ChatReference(new Rect(tab.x+15,tab.y+11,24,24),new Rect(i==0?108:i==1?345:530,492,26,26));
        }
        Fill(ChatRect(47,535,658,215),new Color(.035f,.049f,.073f));
        DrawConversationHistory(ChatRect(51,538,651,208),52,false);
        Rect compose=ChatRect(51,760,511,46);
        Frame(compose);
        ChatReference(new Rect(compose.x+10,compose.y+10,23,23),new Rect(64,770,25,25));
        DrawConversationComposer(new Rect(compose.x+38,compose.y+2,compose.width-45,compose.height-4),ChatRect(575,760,127,46),enterRequested);
        for(int i=0;i<6;i++){
            Rect r=ChatRect(729+(i%3)*86,547+(i/3)*83,76,72);
            if(Button(r,"",false,ReactionAvailable))SendMatchReaction(i);
            CharacterImage(new Rect(r.x+19,r.y+5,r.width-38,33),CharacterArtwork.Reaction(reactions[i]));OneLine(new Rect(r.x+3,r.y+39,r.width-6,25),reactions[i],15,cream,true,TextAnchor.MiddleCenter);
        }
        Fill(ChatRect(720,719,266,28),navy);OneLine(ChatRect(727,719,260,26),Time.unscaledTime-lastReaction<2?"다음 감정표현까지 잠시 기다려주세요":"감정표현은 2초 간격으로 사용할 수 있어요",11,faint);
    }

    void ClosePlayConversation(){
        chatOpen=false;
        GUI.FocusControl(null);
    }

    void SelectConversationTab(int tab){
        if(conversationTab==tab)return;
        conversationTab=tab;
        conversationPinned=true;
        chatScroll.y=100000;
        GUI.FocusControl(null);
    }

    void DrawPlayConversation(bool enterRequested){
        Frame(PlayConversationPanel);
        OneLine(new Rect(34,703,139,37),"도시의 대화",22,gold,true);
        for(int i=0;i<ConversationTabs.Length;i++)
            if(Button(new Rect(176+i*117,704,108,34),ConversationTabs[i],conversationTab==i))SelectConversationTab(i);
        if(Button(new Rect(988,704,116,34),"접기")){ClosePlayConversation();return;}

        var view=new Rect(33,746,788,82);
        Fill(view,new Color(.035f,.049f,.073f));
        DrawConversationHistory(view,39,true);
        var compose=new Rect(33,834,667,36);
        Frame(compose);
        DrawConversationComposer(new Rect(compose.x+12,compose.y+1,compose.width-23,compose.height-2),
            new Rect(710,834,111,36),enterRequested);

        for(int i=0;i<6;i++)QuickReaction(new Rect(837+i%3*90,748+i/3*43,84,38),i);
    }

    void DrawConversationHistory(Rect view,float rowHeight,bool compact){
        var filtered=ConversationEntries().Where(v=>conversationTab==0||(conversationTab==1?v.kind=="chat":v.kind=="reaction")).ToList();
        if(lastConversationSequence!=game.s.conversationSerial){if(conversationPinned)chatScroll.y=100000;lastConversationSequence=game.s.conversationSerial;}
        if(Event.current.type==EventType.ScrollWheel&&view.Contains(Event.current.mousePosition))conversationPinned=false;
        chatScroll=GUI.BeginScrollView(view,chatScroll,new Rect(0,0,view.width-19,Math.Max(view.height,filtered.Count*rowHeight)));
        if(filtered.Count==0)Txt(new Rect(18,compact?12:55,view.width-52,compact?46:75),conversationTab==1?"아직 대화가 없습니다. 첫 메시지를 남겨보세요.":conversationTab==2?"감정표현으로 친구의 선택에 반응해보세요.":"선택과 대화가 이곳에 순서대로 기록됩니다.",17,faint,false,TextAnchor.MiddleCenter);
        for(int i=0;i<filtered.Count;i++){
            var row=new Rect(0,i*rowHeight,view.width-23,rowHeight-4);
            if(compact){
                var entry=filtered[i];
                Fill(row,new Color(.074f,.103f,.152f));
                if(entry.avatar>=0)DrawCharacterPortrait(new Rect(row.x+5,row.y+3,29,29),entry.avatar,0);
                var message=(entry.playerName??"도시 알림")+" · "+entry.text;
                OneLine(new Rect(row.x+42,row.y+2,row.width-50,row.height-4),message,18,entry.kind=="reaction"?gold:cream);
            }else DrawConversationRow(filtered[i],row);
        }
        GUI.EndScrollView();
    }

    void DrawConversationComposer(Rect fieldRect,Rect send,bool enter){
        if(conversationInput==null){conversationInput=new GUIStyle(uiInput);conversationInput.normal.background=null;conversationInput.focused.background=null;conversationInput.normal.textColor=cream;conversationInput.focused.textColor=cream;foreach(var state in new[]{conversationInput.normal,conversationInput.hover,conversationInput.active,conversationInput.focused,conversationInput.onNormal,conversationInput.onHover,conversationInput.onActive,conversationInput.onFocused}){state.background=null;state.textColor=cream;}conversationInput.border=new RectOffset(0,0,0,0);conversationInput.fontSize=17;conversationInput.padding=new RectOffset(5,5,8,4);}
        GUI.SetNextControlName("conversation.message");chatInput=GUI.TextField(fieldRect,chatInput,60,conversationInput);
        bool focused=GUI.GetNameOfFocusedControl()=="conversation.message";
        if(string.IsNullOrEmpty(chatInput)&&!focused)OneLine(fieldRect,"메시지를 입력하세요 (최대 60자)",17,faint);
        if(focused)Input.compositionCursorPos=GUIUtility.GUIToScreenPoint(new Vector2(fieldRect.x,fieldRect.yMax));
        bool canSend=Time.unscaledTime-lastChat>=2&&!string.IsNullOrWhiteSpace(chatInput);
        bool submit=Button(send,"➤ 보내기",true,canSend);
        if(enter)submit|=canSend;
        if(submit){lastChat=Time.unscaledTime;Send("chat",text:chatInput.Trim(),player:ConversationSender);chatInput="";conversationTab=1;conversationPinned=true;chatScroll.y=100000;GUI.FocusControl("conversation.message");}
    }
    List<ConversationEntry> ConversationEntries(){
        if(game.s.conversation!=null&&game.s.conversation.Count>0)return game.s.conversation;
        var list=new List<ConversationEntry>();foreach(string text in game.s.feed)list.Add(new ConversationEntry{avatar=-1,kind="record",playerName="도시 알림",text=text});
        foreach(string text in game.s.chat)list.Add(new ConversationEntry{avatar=-1,kind="chat",playerName="이전 대화",text=text});return list;
    }
    void DrawConversationRow(ConversationEntry entry,Rect r){
        Frame(r);if(entry.avatar>=0)DrawCharacterPortrait(new Rect(r.x+5,r.y+6,35,35),entry.avatar,game.s.positionProgress?game.s.players.Where(p=>p.name==entry.playerName).Select(CharacterStageFor).DefaultIfEmpty(0).First():CharacterStage);else CharacterImage(new Rect(r.x+8,r.y+10,28,28),CharacterArtwork.Reaction("응원"));
        Color tint=entry.kind=="chat"?new Color(.22f,.40f,.65f):entry.kind=="reaction"?new Color(.44f,.27f,.66f):new Color(.49f,.33f,.10f);
        Fill(new Rect(r.x+48,r.y+11,54,26),tint);OneLine(new Rect(r.x+50,r.y+11,50,26),entry.kind=="chat"?"[채팅]":entry.kind=="reaction"?"[감정]":"[선택]",13,cream,true,TextAnchor.MiddleCenter);
        string text=(entry.playerName??"도시 알림")+" · "+entry.text;int split=text.IndexOf("  /  ",StringComparison.Ordinal);
        if(split>=0){OneLine(new Rect(r.x+111,r.y+3,r.width-121,24),text.Substring(0,split),15,cream,true);OneLine(new Rect(r.x+111,r.y+25,r.width-121,20),text.Substring(split+5),12,gold);}
        else if(entry.kind=="reaction"){OneLine(new Rect(r.x+111,r.y+9,r.width-165,30),text,15,cream,true);CharacterImage(new Rect(r.xMax-40,r.y+7,33,33),CharacterArtwork.Reaction(entry.text));}
        else Txt(new Rect(r.x+111,r.y+6,r.width-121,39),text,14,cream);
    }
}
}

