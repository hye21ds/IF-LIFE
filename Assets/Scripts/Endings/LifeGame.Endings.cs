using System;
using System.Globalization;
using System.Linq;
namespace IFLife {
public partial class LifeGame {
    readonly GeneralCareerEpilogue[] generalEpilogues;
    const int BalancedGoalIndex=2;
    static readonly int[][] GoalThresholds={
        new[]{41,0,0,0,0},
        new[]{0,0,0,28,28},
        new[]{12,12,10,12,12}
    };
    static readonly int[][] StretchGoalThresholds={
        new[]{56,0,0,0,0},
        new[]{0,0,0,43,43},
        new[]{16,16,16,16,16}
    };
    static readonly int[][] V4GoalThresholds={
        new[]{50,0,0,0,0},
        new[]{0,0,0,24,24},
        new[]{12,12,12,12,12}
    };
    static readonly int[][] V4StretchGoalThresholds={
        new[]{60,0,0,0,0},
        new[]{0,0,0,43,43},
        new[]{16,16,16,16,16}
    };
    static readonly int[] PreviousBalancedGoalThresholds={14,14,14,14,14};
    static readonly int[] PreviousBalancedStretchThresholds={17,17,17,17,17};
    static readonly int[][] PreviousGoalThresholds={
        new[]{35,0,0,0,0},
        new[]{0,0,0,25,25},
        new[]{15,15,15,15,15}
    };
    static readonly int[][] LegacyGoalThresholds={
        new[]{90,0,0,0,0},
        new[]{0,0,0,70,60},
        new[]{40,50,60,50,50}
    };

    public Career CareerOf(Player p){return careers.careers.FirstOrDefault(c=>c.id==p.careerId);}

    static bool HasTag(History record,string tag){return record?.tags!=null&&record.tags.Contains(tag);}
    public static int TagCount(Player player,string tag){return player.history.Count(record=>HasTag(record,tag));}

    static bool IsSharedEndingRecord(History record){
        return record!=null&&(record.festivalEvent?record.festivalRole>=FestivalMarket&&record.festivalRole<FestivalRest:
            record.index==0||record.card=="C02"&&record.index==WalkPhoto&&record.communityOccurrence>0&&HasTag(record,"walk-role"))&&
            (record.card=="C01"||record.card=="C02"||record.card=="C03")&&
            HasTag(record,"community");
    }

    public static History SharedEndingMemory(Player person){
        return person?.history?.LastOrDefault(IsSharedEndingRecord);
    }

    public History[] SharedEndingMemories(Player person){
        if(person?.history==null)return Array.Empty<History>();
        return person.history.AsEnumerable().Reverse()
            .Where(memory=>IsSharedEndingRecord(memory)&&SharedEndingCompanions(person,memory).Length>0)
            .OrderByDescending(memory=>!memory.festivalEvent?1:memory.festivalSucceeded?2:0)
            .GroupBy(memory=>memory.card)
            .Select(activity=>activity.First())
            .Take(2).ToArray();
    }

    public Player[] SharedEndingCompanions(Player person,History memory){
        if(s?.players==null||person?.history==null||!IsSharedEndingRecord(memory)||!person.history.Contains(memory))
            return Array.Empty<Player>();
        return s.players.Where(player=>player!=null&&player!=person&&SharedAttendeeRecord(player,memory)!=null).ToArray();
    }

    public int SharedEndingStage(Player player,History memory){
        var appearance=SharedAttendeeRecord(player,memory);
        return appearance!=null&&appearance.communityOccurrence>0?appearance.communityAvatarStage:content.Get(memory.card).stage;
    }

    public string SharedEndingRole(Player player,History memory){
        var appearance=SharedAttendeeRecord(player,memory);
        if(appearance?.festivalEvent==true)return FestivalRoleName(appearance.festivalRole);
        return HasTag(appearance,"walk-role")?appearance.choice:"";
    }

    static History SharedAttendeeRecord(Player player,History memory){
        return player.history?.LastOrDefault(record=>IsSharedEndingRecord(record)&&record.card==memory.card&&
            record.communityOccurrence==memory.communityOccurrence);
    }

    static bool TryGetRecovery(Player player,out History crisis,out History retry) {
        crisis=null;
        retry=null;
        foreach(var record in player.history) {
            if(crisis!=null&&HasTag(record,"retry")) {
                retry=record;
                return true;
            }
            if(HasTag(record,"crisis"))crisis=record;
        }
        return false;
    }

    public static bool Recovered(Player player){return TryGetRecovery(player,out _,out _);}

    public bool EndingMatches(Player p,Ending e) {
        return e.minStats!=null&&e.maxStats!=null&&
            Enumerable.Range(0,5).All(i=>p.stats[i]>=e.minStats[i]&&p.stats[i]<=e.maxStats[i])&&
            TagCount(p,e.requiredTag)>=e.minTagCount&&(!e.requiresRecovery||Recovered(p));
    }

    Ending CareerFallback(Player player) {
        var career=CareerOf(player);
        return new Ending {
            id="END_"+player.careerId+"_GENERAL",
            careerId=player.careerId,
            title=career==null?"나만의 길을 걸은 인생":career.name+"의 인생 기록",
            description=career==null?"지금까지 고른 선택과 기억을 돌아보며 나만의 이야기를 마쳤습니다.":
                "직업을 고르고, 그 뒤의 순간마다 선택을 쌓아 왔습니다. 이번 삶을 대표할 장면을 기록에서 돌아볼 수 있습니다."
        };
    }

    public Ending ResolveCareerEnding(Player player) {
        return AllEndings.Where(ending=>ending.careerId==player.careerId&&EndingMatches(player,ending))
            .OrderByDescending(ending=>ending.requiresRecovery?100+TagCount(player,"retry"):TagCount(player,ending.requiredTag))
            .ThenByDescending(ending=>ending.priority).ThenBy(ending=>ending.id,StringComparer.Ordinal)
            .FirstOrDefault()??CareerFallback(player);
    }

    public History[] EndingEvidence(Player player,Ending ending) {
        if(!EndingMatches(player,ending))return Array.Empty<History>();
        if(ending.requiresRecovery&&TryGetRecovery(player,out var crisis,out var retry))return new[]{crisis,retry};
        return player.history.Where(record=>HasTag(record,ending.requiredTag)).Reverse().Take(2).ToArray();
    }

    public EndingStory DescribeEnding(Player player,Ending ending) {
        if(ending.id?.EndsWith("_GENERAL",StringComparison.Ordinal)==true)return DescribeGeneralEnding(player,ending);

        var evidence=EndingEvidence(player,ending);
        var featured=ending.requiresRecovery?evidence.LastOrDefault():evidence.FirstOrDefault();
        string theme=ending.requiredTag=="expansion"?"career":ending.requiredTag=="relations"?"relationships":"restart";
        if(featured!=null){
            string careerPrefix="J_"+player.careerId+"_";
            int firstRelevant=ending.requiresRecovery?player.history.IndexOf(evidence[0])+1:0;
            for(int i=player.history.Count-1;i>=firstRelevant;i--){
                var decision=player.history[i];
                if(decision?.card?.StartsWith(careerPrefix,StringComparison.Ordinal)!=true||!HasTag(decision,ending.requiredTag))continue;
                var authored=AuthoredCareerEpilogue(decision);
                if(!string.IsNullOrWhiteSpace(authored?.line))return new EndingStory(ending.title,authored.line,theme,decision);
            }
        }
        return new EndingStory(ending.title,ending.description??"",theme,featured);
    }

    static History LatestCareerDecision(Player player){
        string careerPrefix="J_"+player.careerId+"_";
        return player.history?.LastOrDefault(record=>record?.card!=null&&
            record.card.StartsWith(careerPrefix,StringComparison.Ordinal)&&record.index>=0&&!string.IsNullOrEmpty(record.choice));
    }

    CareerEpilogueLine AuthoredCareerEpilogue(History decision){
        if(decision==null||decision.index<0)return null;
        var entry=generalEpilogues.FirstOrDefault(epilogue=>epilogue.card==decision.card);
        var source=content.cards.FirstOrDefault(card=>card.id==decision.card);
        // An archived record can outlive a change to the option order or wording.
        if(entry?.choices==null||decision.index>=entry.choices.Length||source?.choices==null||
            decision.index>=source.choices.Length||source.choices[decision.index].text!=decision.choice)return null;
        return entry.choices[decision.index];
    }

    EndingStory DescribeGeneralEnding(Player player,Ending ending) {
        var decision=LatestCareerDecision(player);
        if(decision==null)
            return new EndingStory(ending.title,"","restart",null);

        string theme=HasTag(decision,"relations")?"relationships":HasTag(decision,"expansion")?"career":"restart";
        var authored=AuthoredCareerEpilogue(decision);
        if(authored!=null)return new EndingStory(authored.title,authored.line,theme,decision);
        return new EndingStory(ending.title,"",theme,decision);
    }

    public static bool EndingUnlocked(Player p)=>p.systemVersion<2||p.finalReview&&(HasGoalScore(p)||Growth(p)==100);

    public Ending GetEnding(Player p) {
        if(p.systemVersion<2)return content.endings.FirstOrDefault(e=>e.route==p.route&&e.a==(p.a>=2))??new Ending{title="이전 인생 기록",description="이전 버전의 기록입니다."};
        if(!EndingUnlocked(p))return new Ending{title="완주와 마지막 성장 후 공개",description="모두가 보드와 마지막 성장을 마치면 엔딩이 열립니다."};
        if(p.finalEndingId=="END_"+p.careerId+"_GENERAL")return CareerFallback(p);
        return AllEndings.FirstOrDefault(e=>e.id==p.finalEndingId&&e.careerId==p.careerId)??ResolveCareerEnding(p);
    }

    static int GoalIndex(int goal){return Math.Max(0,Math.Min(Goals.Length-1,goal));}
    static int[] StandardGoalThresholds(Player player)=>GoalThresholdsForVersion(player,false);

    static int[] RequiredStretchStats(Player player)=>GoalThresholdsForVersion(player,true);

    static int[] GoalThresholdsForVersion(Player player,bool stretch){
        int index=GoalIndex(player.goal);
        if(player.systemVersion>=CompetitiveGoalsPlayerVersion)return stretch?StretchGoalThresholds[index]:GoalThresholds[index];
        if(player.systemVersion<RebalancedGoalsPlayerVersion&&index==BalancedGoalIndex)
            return stretch?PreviousBalancedStretchThresholds:PreviousBalancedGoalThresholds;
        return stretch?V4StretchGoalThresholds[index]:V4GoalThresholds[index];
    }

    static int[] RequiredStats(Player player){
        int index=GoalIndex(player.goal);
        if(player.systemVersion<2)return LegacyGoalThresholds[index];
        return player.systemVersion==2?PreviousGoalThresholds[index]:StandardGoalThresholds(player);
    }

    static decimal GoalCompletion(Player player,int[] stats)=>CompletionBetween(stats,RequiredStats(player));

    static decimal StretchGoalCompletion(Player player,int[] stats)=>
        CompletionBetween(stats,RequiredStretchStats(player),StandardGoalThresholds(player));

    static decimal CompletionBetween(int[] stats,int[] target,int[] floor=null) {
        int count=0;
        decimal commonDenominator=1;
        for(int i=0;i<target.Length;i++){
            int step=target[i]-(floor?[i]??0);
            if(step<=0)continue;
            commonDenominator*=step;
            count++;
        }

        // Add the capped ratios with a common denominator so equal fractions tie.
        decimal achieved=0;
        for(int i=0;i<target.Length;i++){
            int minimum=floor?[i]??0;
            int step=target[i]-minimum;
            if(step>0)achieved+=Math.Max(0,Math.Min(stats[i],target[i])-minimum)*(commonDenominator/step);
        }
        return achieved/(commonDenominator*count);
    }

    static string FormatGoalPercent(decimal completion)=>(completion*100).ToString("0.##",CultureInfo.InvariantCulture)+"%";
    public static string GoalPercentText(Player player,int[] projected=null)=>FormatGoalPercent(GoalCompletion(player,projected??player.stats));
    public static string StretchGoalPercentText(Player player,int[] projected=null)=>FormatGoalPercent(StretchGoalCompletion(player,projected??player.stats));

    public static string GoalCriteria(int goal)=>GoalCriteria(GoalThresholds[GoalIndex(goal)]);
    public static string GoalCriteria(Player player)=>GoalCriteria(RequiredStats(player));
    public static string StretchGoalCriteria(int goal)=>GoalCriteria(StretchGoalThresholds[GoalIndex(goal)]);
    public static string StretchGoalCriteria(Player player)=>GoalCriteria(RequiredStretchStats(player));

    static string GoalCriteria(int[] required) {
        if(required.All(value=>value==required[0]))return "모든 능력치 "+required[0]+" 이상";
        if(required.All(value=>value>0)&&required.Where((value,index)=>index!=2).All(value=>value==required[0]))
            return "건강 "+required[2]+" 이상 · 나머지 "+required[0]+" 이상";
        return string.Join(" · ",Enumerable.Range(0,required.Length).Where(i=>required[i]>0)
            .Select(i=>StatNames[i]+" "+required[i]+" 이상"));
    }

    public static string GoalProgress(Player player,bool detailed=false) {
        return GoalProgress(player,player.stats,detailed);
    }

    static string GoalProgress(Player player,int[] stats,bool detailed) {
        var required=RequiredStats(player);
        if(!detailed&&required.All(value=>value>0))
            return "기준 달성 "+Enumerable.Range(0,required.Length).Count(i=>stats[i]>=required[i])+"/"+required.Length;
        return string.Join(" · ",Enumerable.Range(0,required.Length).Where(i=>required[i]>0)
            .Select(i=>StatNames[i]+" "+stats[i]+"/"+required[i]));
    }

    public static string GoalChoiceProgress(Player player,int[] projected) {
        var required=RequiredStats(player);
        var relevant=Enumerable.Range(0,required.Length).Where(i=>required[i]>0).ToArray();
        if(!relevant.Any(i=>projected[i]!=player.stats[i]))return "";
        if(relevant.All(i=>projected[i]>=required[i]))return "이후 목표 기준 충족";
        if(relevant.Length==5){
            int before=relevant.Count(i=>player.stats[i]>=required[i]);
            int after=relevant.Count(i=>projected[i]>=required[i]);
            return before!=after?"목표 충족 능력치 "+before+" → "+after+" / 5":"목표 충족 능력치 "+after+" / 5 유지";
        }
        return "목표까지 · "+string.Join(" · ",relevant.Where(i=>projected[i]<required[i])
            .Select(i=>StatNames[i]+" "+(required[i]-projected[i])+" 더 필요"));
    }

    public static string GoalShortfallLabel(Player player,int[] projected,bool stretch=false) {
        var required=stretch?RequiredStretchStats(player):RequiredStats(player);
        var shortages=Enumerable.Range(0,required.Length)
            .Where(i=>projected[i]<required[i])
            .OrderByDescending(i=>required[i]-projected[i]).ToArray();
        if(shortages.Length==0)return "";
        string summary=string.Join("·",shortages.Take(2).Select(i=>
            (i==4?"관계":StatNames[i])+" "+(required[i]-projected[i])));
        return summary+" 부족"+(shortages.Length>2?" 외 "+(shortages.Length-2)+"개":"");
    }

    public static bool GoalMet(Player player) {
        return GoalMet(player,player.stats);
    }

    public static bool GoalMet(Player player,int[] stats) {
        var required=RequiredStats(player);
        return Enumerable.Range(0,required.Length).All(i=>stats[i]>=required[i]);
    }
}
}
