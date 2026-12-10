using System;
using System.Linq;

namespace IFLife {
public partial class LifeGame {
    public const string WalkTitle="동네 산책";
    public const int WalkGuide=0,WalkPhoto=1,WalkRest=2;
    public const float WalkChoiceSeconds=15f;
    static readonly string[] WalkRoles={"길 안내","사진 기록","쉬기"};
    static readonly int[][] WalkEffects={new[]{0,-3,2,0,0},new[]{0,0,-3,2,0},new[]{0,0,3,0,0}};
    static readonly int[][] WalkBonuses={new[]{0,0,0,1,0},new[]{0,0,0,0,1}};

    public bool WalkActive=>s.systemVersion>=CityLifeSessionVersion&&UsesCoordinatedFinale&&s.card=="C02"&&
        (s.phase=="social"||s.phase=="social-result");

    public static string WalkRoleName(int role)=>IsWalkRole(role)?WalkRoles[role]:"";
    static bool IsWalkRole(int role)=>role>=WalkGuide&&role<=WalkRest;

    bool CanVoteWalk(int seat,int role)=>s.phase=="social"&&s.remaining>0&&
        seat>=0&&seat<s.players.Count&&s.players[seat].connected&&IsWalkRole(role);

    public string PreviewWalkEffect(Player player,int role,bool paired){
        return IsWalkRole(role)?FormatEffect(WalkDelta(player,role,paired)):"";
    }

    public int[] PreviewWalkStats(Player player,int role,bool paired){
        var projected=(int[])player.stats.Clone();
        if(!IsWalkRole(role))return projected;
        var changes=WalkDelta(player,role,paired);
        for(int i=0;i<projected.Length;i++)projected[i]+=changes[i];
        return projected;
    }

    static int[] WalkDelta(Player player,int role,bool paired){
        return ActualDelta(player,WalkEffects[role],paired&&role!=WalkRest?WalkBonuses[role]:null);
    }

    bool CanStillPairWalk(){
        int selected=s.votes.Contains(WalkGuide)?WalkGuide:s.votes.Contains(WalkPhoto)?WalkPhoto:-1;
        if(selected<0||s.votes.Contains(1-selected))return false;
        int confirmed=s.votes.Count(role=>role==selected);
        return s.players.Where((player,seat)=>s.votes[seat]!=selected||confirmed>1).Any(player=>player.connected);
    }

    void ResolveWalk(){
        bool paired=s.votes.Contains(WalkGuide)&&s.votes.Contains(WalkPhoto);
        s.communityStage=s.stage;
        s.communitySerial++;
        s.communityParticipants=paired?Enumerable.Range(0,s.players.Count)
            .Where(seat=>s.votes[seat]==WalkGuide||s.votes[seat]==WalkPhoto).ToArray():Array.Empty<int>();
        s.communityOutcomes=new CommunityOutcome[s.players.Count];

        for(int seat=0;seat<s.players.Count;seat++){
            var player=s.players[seat];
            int role=s.votes[seat];
            bool automatic=!IsWalkRole(role);
            if(automatic)role=WalkRest;
            bool joined=role!=WalkRest;
            bool shared=paired&&joined;
            int[] delta=WalkDelta(player,role,shared);
            for(int stat=0;stat<delta.Length;stat++)player.stats[stat]+=delta[stat];
            string effect=FormatEffect(delta);
            s.communityOutcomes[seat]=new CommunityOutcome{joined=joined,automaticRest=automatic,role=role,effect=effect};

            if(joined)player.activities.Add(WalkTitle);
            string companions=string.Join(", ",s.communityParticipants.Where(index=>index!=seat).Select(index=>s.players[index].name));
            string cause=shared?"함께한 사람 · "+companions:joined?"혼자 산책했습니다.":
                automatic?player.connected?"미선택으로 쉬었습니다.":"연결이 끊겨 쉬었습니다.":"쉬어 가기로 했습니다.";
            player.history.Add(new History{
                card="C02",title=WalkTitle,index=role,choice=automatic?"자동으로 쉬었다":WalkRoleName(role),effect=effect,cause=cause,
                communityOccurrence=shared?s.communitySerial:0,communityAvatarStage=StageOf(player),
                tags=shared?new[]{"community","walk-role"}:Array.Empty<string>()
            });
        }
        Log(WalkTitle+" · "+(paired?"길 안내와 사진 기록이 모였습니다.":"각자의 산책과 휴식을 마쳤습니다."));
        RecordGrowthRace(WalkTitle);
    }
}
}
