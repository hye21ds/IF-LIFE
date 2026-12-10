using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    bool ReactionAvailable {get{return Time.unscaledTime-lastReaction>=2;}}

    void SendMatchReaction(int index){
        lastReaction=Time.unscaledTime;
        Send("reaction",index,player:ConversationSender);
        conversationPinned=true;
        chatScroll.y=100000;
    }

    void QuickReaction(Rect rect,int index){
        bool available=ReactionAvailable;
        if(Button(rect,"    "+reactions[index],false,available))SendMatchReaction(index);
        CharacterImage(new Rect(rect.x+10,rect.y+6,28,25),CharacterArtwork.Reaction(reactions[index]));
    }

    void TransitionReactions(){
        if(!network)return;
        DrawRollReservationToggle(new Rect(989,839,216,37));
        Frame(new Rect(1215,833,365,49));
        OneLine(new Rect(1227,839,87,36),"감정표현",16,cream,true);
        QuickReaction(new Rect(1324,839,115,37),0);
        QuickReaction(new Rect(1449,839,115,37),2);
    }

    void DrawRollReservationToggle(Rect rect){
        if(!network)return;
        bool reserved=game.HasRollReservation(me);
        if(game.CanSetRollReservation(me,!reserved)&&
           Button(rect,reserved?"예약 취소":"다음 주사위 예약",reserved))
            Send("reserve-roll",reserved?0:1);
    }

    void MatchConversationControls(){
        var record=game.s.conversation?.LastOrDefault(entry=>entry.kind=="record");
        string recent=record==null?"공용 기록 · 첫 선택을 기다리는 중":
            (string.IsNullOrEmpty(record.playerName)?"":record.playerName+" · ")+(record.text??"").Split(new[]{"  /  "},StringSplitOptions.None)[0];
        Frame(new Rect(1134,730,455,49));
        bool recentVisible=record!=null&&network&&game.s.players.Count==4;
        OneLine(new Rect(1150,738,recentVisible?299:422,33),recent,17,cream,true);
        if(recentVisible&&Button(new Rect(1454,738,123,33),"공용 기록",false,!BoardMoving)){
            chatOpen=true;
            boardOnly=false;
            SelectConversationTab(0);
            conversationPinned=true;
            chatScroll.y=100000;
        }
        QuickReaction(new Rect(1136,786,104,36),0);
        QuickReaction(new Rect(1251,786,104,36),2);
        DrawRollReservationToggle(new Rect(1366,786,219,36));
        if(EventAction(new Rect(1137,832,207,47),chatOpen&&!boardOnly?"대화 닫기":"도시의 대화",10,false,!BoardMoving)){
            chatOpen=boardOnly||!chatOpen;
            if(chatOpen)boardOnly=false;
            else ClosePlayConversation();
        }
        if(EventAction(new Rect(1356,832,231,47),"나의 가방  "+game.s.players[FocusPlayer].items.Count+" / 3",11,false,!BoardMoving))inventoryOpen=true;
    }
}
}
