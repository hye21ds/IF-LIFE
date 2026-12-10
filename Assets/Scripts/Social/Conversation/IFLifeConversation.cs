using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    static readonly Rect ConversationPanel=new Rect(30,390,930,405);
    static readonly Rect EndingConversationPanel=new Rect(622,474,946,342);
    Texture2D conversationReference;
    GUIStyle conversationInput;
    int conversationTab,lastConversationSequence=-1;
    bool conversationPinned=true;
    Rect ActiveConversationPanel=>game.s.phase=="ending"?EndingConversationPanel:ConversationPanel;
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
        if(onEnding&&Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape&&string.IsNullOrEmpty(Input.compositionString)){
            ToggleEndingConversation();
            Event.current.Use();
            return;
        }
        bool enterRequested=GUI.enabled&&GUI.GetNameOfFocusedControl()=="conversation.message"&&Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Return&&string.IsNullOrEmpty(Input.compositionString);if(enterRequested)Event.current.Use();
        if(conversationReference==null)conversationReference=Resources.Load<Texture2D>("Conversation/conversation-reference");
        var panel=ActiveConversationPanel;
        if(conversationReference!=null)Crop(panel,conversationReference,new Rect(31,407,973,424));else Frame(panel);
        if(onEnding){
            Fill(new Rect(panel.xMax-174,panel.y+5,164,42),navy);
            if(Button(new Rect(panel.xMax-162,panel.y+8,146,34),"대화 닫기")){ToggleEndingConversation();return;}
            if(!network&&Button(new Rect(panel.x+278,panel.y+9,322,33),"보내는 사람 · "+game.s.players[ConversationSender].name+"  ›")){
                endingChatSpeaker=(ConversationSender+1)%game.s.players.Count;
                GUI.FocusControl(null);
            }
        }
        string[] tabs={"공용 기록", "채팅", "감정표현"};Fill(ChatRect(47,476,657,57),navy);
        for(int i=0;i<3;i++){
            Rect tab=ChatRect(52+i*220,481,207,46);if(Button(tab,"     "+tabs[i],conversationTab==i)){conversationTab=i;chatScroll=Vector2.zero;conversationPinned=false;GUI.FocusControl(null);}
            ChatReference(new Rect(tab.x+15,tab.y+11,24,24),new Rect(i==0?108:i==1?345:530,492,26,26));
        }
        Fill(ChatRect(47,535,658,215),new Color(.035f,.049f,.073f));
        var entries=ConversationEntries();var filtered=entries.Where(v=>conversationTab==0||(conversationTab==1?v.kind=="chat":v.kind=="reaction")).ToList();
        Rect view=ChatRect(51,538,651,208);float rowHeight=52;
        if(lastConversationSequence!=game.s.conversationSerial){if(conversationPinned)chatScroll.y=100000;lastConversationSequence=game.s.conversationSerial;}
        if(Event.current.type==EventType.ScrollWheel&&view.Contains(Event.current.mousePosition))conversationPinned=false;
        chatScroll=GUI.BeginScrollView(view,chatScroll,new Rect(0,0,view.width-19,Math.Max(view.height,filtered.Count*rowHeight)));
        if(filtered.Count==0)Txt(new Rect(18,55,view.width-52,75),conversationTab==1?"아직 대화가 없습니다. 첫 메시지를 남겨보세요.":conversationTab==2?"감정표현으로 친구의 선택에 반응해보세요.":"선택과 대화가 이곳에 순서대로 기록됩니다.",16,faint,false,TextAnchor.MiddleCenter);
        for(int i=0;i<filtered.Count;i++)DrawConversationRow(filtered[i],new Rect(0,i*rowHeight,view.width-23,rowHeight-4));
        GUI.EndScrollView();
        Rect compose=ChatRect(51,760,511,46);Frame(compose);ChatReference(new Rect(compose.x+10,compose.y+10,23,23),new Rect(64,770,25,25));
        if(conversationInput==null){conversationInput=new GUIStyle(uiInput);conversationInput.normal.background=null;conversationInput.focused.background=null;conversationInput.normal.textColor=cream;conversationInput.focused.textColor=cream;foreach(var state in new[]{conversationInput.normal,conversationInput.hover,conversationInput.active,conversationInput.focused,conversationInput.onNormal,conversationInput.onHover,conversationInput.onActive,conversationInput.onFocused}){state.background=null;state.textColor=cream;}conversationInput.border=new RectOffset(0,0,0,0);conversationInput.fontSize=17;conversationInput.padding=new RectOffset(5,5,8,4);}
        Rect fieldRect=new Rect(compose.x+38,compose.y+2,compose.width-45,compose.height-4);GUI.SetNextControlName("conversation.message");chatInput=GUI.TextField(fieldRect,chatInput,60,conversationInput);
        bool focused=GUI.GetNameOfFocusedControl()=="conversation.message";
        if(string.IsNullOrEmpty(chatInput)&&!focused)OneLine(fieldRect,"메시지를 입력하세요 (최대 60자)",16,faint);
        if(focused)Input.compositionCursorPos=GUIUtility.GUIToScreenPoint(new Vector2(fieldRect.x,fieldRect.yMax));
        bool canSend=Time.unscaledTime-lastChat>=2&&!string.IsNullOrWhiteSpace(chatInput);bool enter=enterRequested;
        bool submit=Button(ChatRect(575,760,127,46),"➤ 보내기",true,canSend);
        if(enter)submit|=canSend;
        if(submit){lastChat=Time.unscaledTime;Send("chat",text:chatInput.Trim(),player:ConversationSender);chatInput="";conversationTab=1;conversationPinned=true;chatScroll.y=100000;GUI.FocusControl("conversation.message");}
        for(int i=0;i<6;i++){
            Rect r=ChatRect(729+(i%3)*86,547+(i/3)*83,76,72);
            if(Button(r,"",false,ReactionAvailable))SendMatchReaction(i);
            CharacterImage(new Rect(r.x+19,r.y+5,r.width-38,33),CharacterArtwork.Reaction(reactions[i]));OneLine(new Rect(r.x+3,r.y+39,r.width-6,25),reactions[i],15,cream,true,TextAnchor.MiddleCenter);
        }
        // 예시 그림의 메시지·입력 안내는 가리고 실제 값만 표시합니다.
        Fill(ChatRect(720,719,266,28),navy);OneLine(ChatRect(727,719,260,26),Time.unscaledTime-lastReaction<2?"다음 감정표현까지 잠시 기다려주세요":"감정표현은 2초 간격으로 사용할 수 있어요",11,faint);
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

