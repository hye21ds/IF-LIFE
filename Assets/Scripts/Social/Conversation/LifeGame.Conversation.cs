using System.Collections.Generic;
using UnityEngine;
namespace IFLife {
public partial class LifeGame {
    public void RecordConversation(string kind,Player player,string text){
        if(string.IsNullOrWhiteSpace(text))return;
        if(s.conversation==null)s.conversation=new List<ConversationEntry>();
        s.conversation.Add(new ConversationEntry{sequence=++s.conversationSerial,kind=kind,playerName=player==null?"도시 알림":player.name,avatar=player==null?-1:Mathf.Clamp(player.avatar,0,3),text=text});
        while(s.conversation.Count>30)s.conversation.RemoveAt(0);
    }
}
}
