using System;
using System.Linq;

namespace IFLife {
    [Serializable]
    public class CommunityOutcome {
        public bool joined,automaticRest;
        public int role=-1;
        public string effect="";
    }

public partial class LifeGame {
    public const float SocialResultDuration=6f;
    public const string FestivalTitle="동네 문화제 준비";
    public const int FestivalMarket=0,FestivalStage=1,FestivalRest=2;
    public const float FestivalChoiceSeconds=18f;
    static readonly int[][] FestivalEffects={new[]{3,0,-3,0,0},new[]{-3,0,0,2,1},new[]{0,0,3,0,0}};
    static readonly string[] FestivalRoles={"장터 운영","무대·안내","쉬기"};

    public bool FestivalActive=>UsesCoordinatedFinale&&s.card=="C03"&&(s.phase=="social"||s.phase=="social-result");
    public static string FestivalRoleName(int role)=>role>=FestivalMarket&&role<=FestivalRest?FestivalRoles[role]:"";

    static bool CanTakeFestivalRole(Player player,int role){
        if(role==FestivalRest)return true;
        if(role==FestivalMarket)return player.stats[2]>=3;
        return role==FestivalStage&&player.stats[0]>=3;
    }

    public bool CanVoteFestival(int seat,int role){
        return FestivalActive&&s.phase=="social"&&seat>=0&&seat<s.players.Count&&
            s.players[seat].connected&&CanTakeFestivalRole(s.players[seat],role);
    }

    public string PreviewFestivalEffect(Player player,int role){
        if(!CanTakeFestivalRole(player,role))
            return role==FestivalMarket?"건강 3 필요":role==FestivalStage?"돈 3 필요":"";
        return FormatEffect(ActualDelta(player,FestivalEffects[role]));
    }

    public bool Vote(int player,int value) {
        if(FestivalActive){
            if(!CanVoteFestival(player,value))return false;
            s.votes[player]=value;
            return true;
        }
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
        if(FestivalActive){
            ResolveFestival();
            FinishSocial(showResult);
            return;
        }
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
        FinishSocial(showResult);
    }

    void ResolveFestival(){
        int count=s.players.Count;
        int[] roles=Enumerable.Range(0,count)
            .Select(i=>CanTakeFestivalRole(s.players[i],s.votes[i])?s.votes[i]:FestivalRest).ToArray();
        s.festivalSucceeded=roles.Contains(FestivalMarket)&&roles.Contains(FestivalStage);
        s.communityParticipants=Enumerable.Range(0,count).Where(i=>roles[i]!=FestivalRest).ToArray();
        s.communityStage=5;
        s.communitySerial++;
        s.communityOutcomes=new CommunityOutcome[count];
        string title=s.festivalSucceeded?"동네 문화제":"작은 동네 모임";
        bool shared=s.communityParticipants.Length>=2;

        for(int i=0;i<count;i++){
            var player=s.players[i];
            int role=roles[i];
            bool joined=role!=FestivalRest;
            bool autoRest=!joined&&s.votes[i]!=FestivalRest;
            int[] actual=s.festivalSucceeded||!joined?ActualDelta(player,FestivalEffects[role]):new int[StatNames.Length];
            for(int stat=0;stat<actual.Length;stat++)player.stats[stat]+=actual[stat];
            string effect=FormatEffect(actual);
            s.communityOutcomes[i]=new CommunityOutcome{joined=joined,automaticRest=autoRest,role=role,effect=effect};
            if(joined)player.activities.Add(title);
            string companions=string.Join(", ",s.communityParticipants.Where(index=>index!=i).Select(index=>s.players[index].name));
            string cause=joined&&shared?"함께한 사람 · "+companions:
                joined?"혼자 준비했습니다.":autoRest?"자동으로 쉬었습니다.":"쉬어 가기로 했습니다.";
            player.history.Add(new History{
                card="C03",title=title,index=role,choice=FestivalRoleName(role),effect=effect,cause=cause,
                festivalEvent=true,festivalSucceeded=s.festivalSucceeded,festivalRole=role,
                communityOccurrence=joined&&shared?s.communitySerial:0,
                communityAvatarStage=StageOf(player),tags=joined&&shared?new[]{"community"}:Array.Empty<string>()
            });
        }
        Log(FestivalTitle+" · "+(s.festivalSucceeded?"두 역할이 모여 문화제가 열렸습니다.":"문화제 대신 작은 모임으로 마쳤습니다."));
        RecordGrowthRace(FestivalTitle);
    }

    void FinishSocial(bool showResult){
        if(showResult){
            s.phase="social-result";
            s.remaining=SocialResultDuration;
            s.serial++;
        }else AdvanceStage();
    }
}
}
