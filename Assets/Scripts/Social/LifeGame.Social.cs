using System;
using System.Linq;

namespace IFLife {
    [Serializable]
    public class CommunityOutcome {
        public bool joined,automaticRest;
        public string effect="";
    }

public partial class LifeGame {
    public const float SocialResultDuration=6f;

    public bool Vote(int player,int value) {
        if(s.phase!="social"||player<0||player>=s.players.Count||value<0||value>1||!s.players[player].connected)return false;
        if(value==0&&!Affordable(s.players[player],content.Get(s.card).choices[0]))return false;
        s.votes[player]=value;
        return true;
    }

    void TickSocial() {
        if(s.phase=="social") {
            bool ready=s.players.Select((player,index)=>!player.connected||s.votes[index]>=0).All(value=>value);
            if(ready||s.remaining<=0)ResolveSocial(showResult:true);
        }else if(s.remaining<=0)AdvanceStage();
    }

    public void ResolveSocial(bool showResult=false) {
        if(s.phase!="social")return;
        var card=content.Get(s.card);
        s.communityStage=s.stage;
        s.communityParticipants=Enumerable.Range(0,s.players.Count)
            .Where(i=>s.votes[i]==0&&Affordable(s.players[i],card.choices[0])).ToArray();
        s.communitySerial++;
        s.communityOutcomes=new CommunityOutcome[s.players.Count];
        bool together=s.communityParticipants.Length>=2;
        string participants=string.Join(", ",s.communityParticipants.Select(i=>s.players[i].name));

        for(int i=0;i<s.players.Count;i++) {
            var player=s.players[i];
            bool joined=s.communityParticipants.Contains(i);
            bool autoRest=!joined&&s.votes[i]!=1;
            var choice=card.choices[joined?0:1];
            var actual=ActualDelta(player,choice.delta,joined&&together?CommunityRelationBonus:null);
            for(int stat=0;stat<actual.Length;stat++)player.stats[stat]+=actual[stat];
            string effect=FormatEffect(actual);
            s.communityOutcomes[i]=new CommunityOutcome{joined=joined,automaticRest=autoRest,effect=effect};

            string cause;
            if(joined) {
                player.activities.Add(card.title);
                var companions=s.communityParticipants.Where(index=>index!=i).Select(index=>s.players[index].name);
                cause=together?"함께한 사람 · "+string.Join(", ",companions):"이번 모임에 혼자 참여했습니다.";
            }else{
                string group=participants.Length==0?"모두 쉬었습니다.":"참여한 사람 · "+participants;
                cause=autoRest?(player.connected?"미선택으로 쉬었습니다. ":"연결이 끊겨 쉬었습니다. ")+group:group;
            }
            player.history.Add(new History{
                card=card.id,title=card.title,index=joined?0:1,
                communityOccurrence=joined&&together?s.communitySerial:0,
                communityAvatarStage=s.positionProgress?StageOf(player):s.communityStage,
                choice=joined?(together?"함께 참여했다":"혼자 참여했다"):(autoRest?"자동으로 쉬었다":"쉬어 가기로 했다"),
                effect=effect,cause=cause,tags=joined&&together?new[]{"community"}:Array.Empty<string>()
            });
        }
        Log(card.title+" · "+(participants.Length==0?"모두 쉬었습니다":participants));
        RecordGrowthRace(card.title);
        if(showResult){
            s.phase="social-result";
            s.remaining=SocialResultDuration;
            s.serial++;
        }else AdvanceStage();
    }
}
}
