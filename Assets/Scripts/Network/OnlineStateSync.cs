using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable]
public sealed class MatchClocks {
    public float remaining,itemPopupRemaining;
    public float[] epilogueTime,reactions;

    public static MatchClocks Capture(Session state)=>new MatchClocks{
        remaining=state.remaining,itemPopupRemaining=state.itemPopupRemaining,
        epilogueTime=state.epilogueTime,reactions=state.players.Select(player=>player.reactionUntil).ToArray()
    };

    public void Apply(Session state){
        state.remaining=remaining;
        state.itemPopupRemaining=itemPopupRemaining;
        state.epilogueTime=epilogueTime??Array.Empty<float>();
        if(reactions?.Length==state.players.Count)
            for(int i=0;i<reactions.Length;i++)state.players[i].reactionUntil=reactions[i];
    }
}

// Most host updates only advance clocks. A revision ties those clocks to the state on screen.
sealed class OnlineStateSync {
    string lastContent;
    int sentRevision,receivedRevision;

    public void RequireSnapshot()=>lastContent=null;

    public void Broadcast(NetworkSessionManager transport,Session state){
        var view=JsonUtility.FromJson<Session>(JsonUtility.ToJson(state));
        var clocks=MatchClocks.Capture(view);
        view.remaining=view.itemPopupRemaining=0;
        view.epilogueTime=Array.Empty<float>();
        foreach(var player in view.players)player.reactionUntil=0;
        string content=JsonUtility.ToJson(view);
        if(content==lastContent){
            string timerUpdate=JsonUtility.ToJson(new Packet{type="clocks",stateRevision=sentRevision,clocks=clocks});
            transport.SendToPlayers(_=>timerUpdate);
            return;
        }
        lastContent=content;
        clocks.Apply(view);
        int revision=++sentRevision;
        transport.SendToPlayers(index=>JsonUtility.ToJson(new Packet{
            type="state",player=index,hasPlayerIndex=true,stateRevision=revision,state=view
        }));
    }

    public void ApplyClocks(Session state,Packet packet){
        if(packet.stateRevision>0&&packet.stateRevision==receivedRevision)packet.clocks?.Apply(state);
    }

    public bool AcceptRevision(int revision){
        if(revision<=receivedRevision)return false;
        receivedRevision=revision;
        return true;
    }
}
}
