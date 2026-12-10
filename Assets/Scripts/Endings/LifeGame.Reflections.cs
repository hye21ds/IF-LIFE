using System;
using System.Linq;
namespace IFLife {
// Three finite, history-based closing scenes; no direct stat-purchase buttons.
[Serializable] public class ReflectionOption {public string text;public int[] weights;}
[Serializable] public class ReflectionTemplate {public string id,title,description;public ReflectionOption[] choices;}
[Serializable] public class ReflectionCatalog {public ReflectionTemplate[] scenes;}
public partial class LifeGame {
    public const float EpilogueSeconds=25f;
    public const float EpilogueRevealSeconds=3.2f;
    internal const string PersonalEndingCard="EPI_STORY";
    const int EpilogueSkipped=-1,EpilogueExpired=-2,EpilogueDisconnected=-3;
    public const int PersonalEndingSceneCount=3;
    const int DefaultEpilogueOption=1;
    ReflectionCatalog reflectionCatalog;
    public int ReflectionEpisode(Player p){return Math.Min(2,Math.Max(0,p.reflectionCount));}
    public string ReflectionMemory(Player p){
        int episode=ReflectionEpisode(p);
        if(episode==0){var first=p.history.FirstOrDefault(h=>h.card=="B01");if(first!=null)return first.title+" · "+first.choice;}
        if(episode==1){var major=p.history.LastOrDefault(h=>h.tags!=null&&h.tags.Contains("crisis"))??p.history.LastOrDefault(h=>h.card!=null&&h.card.StartsWith("J_"));if(major!=null)return major.title+" · "+major.choice;}
        if(episode==2&&p.activities.Count>0)return "함께했던 "+p.activities.Last();
        var latest=p.history.LastOrDefault(h=>h.card!=null&&!h.card.StartsWith("GROW")&&h.card!="B12");
        return latest!=null?latest.title+" · "+latest.choice:(CareerOf(p)?.name??"지금까지의 인생 선택");
    }
    public ReflectionTemplate ReflectionScene(Player p){
        if(reflectionCatalog==null)reflectionCatalog=UnityEngine.JsonUtility.FromJson<ReflectionCatalog>(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Careers/final-reflections").text);
        int episode=ReflectionEpisode(p);string id=episode==0?(p.vacation=="학습"?"learning":p.vacation=="근무"?"work":p.vacation=="여행"?"travel":"career"):episode==1?(p.history.Any(h=>h.tags!=null&&h.tags.Contains("crisis"))?"recovery":"career"):p.activities.Count>0?"community":"career";
        return reflectionCatalog.scenes.First(t=>t.id==id);
    }
    public int[] ReflectionDelta(Player p,int option){
        int remaining=Math.Max(0,100-Growth(p));
        int amount=(int)Math.Ceiling(remaining/(double)Math.Max(1,3-p.reflectionCount));
        return ReflectionAllocation(p,option,amount);
    }

    int[] ReflectionAllocation(Player p,int option,int amount){
        var scene=ReflectionScene(p);if(option<0||option>=scene.choices.Length)return new int[5];
        var weights=(int[])scene.choices[option].weights.Clone();
        // The achievement choice follows the career's economic/research focus.
        if(option==0&&CareerOf(p)?.route=="진학"){int swap=weights[0];weights[0]=weights[1];weights[1]=swap;}
        int total=weights.Sum();var delta=weights.Select(w=>w*amount/total).ToArray();int left=amount-delta.Sum();
        foreach(int i in Enumerable.Range(0,5).OrderByDescending(i=>weights[i]*amount%total).ThenBy(i=>i)){if(left--<=0)break;delta[i]++;}return delta;
    }

    public bool EpiloguePending=>s.phase=="ending"&&s.epiloguePendingMask!=0;
    public bool CanRetryCurrentMatch=>s.phase=="ending"&&!EpiloguePending;
    public bool UsesStoryEpilogue=>UsesCoordinatedFinale&&s.systemVersion>=CityLifeSessionVersion;

    public bool CanChooseEpilogue(int seat){
        return EpiloguePending&&seat>=0&&seat<s.players.Count&&
            (s.epiloguePendingMask&(1<<seat))!=0&&s.players[seat].connected;
    }

    public float EpilogueTimeLeft(int seat){
        if(!CanChooseEpilogue(seat))return 0;
        float maximum=EpilogueSeconds*(UsesStoryEpilogue&&s.sequentialFinale?s.players.Count:1);
        return s.epilogueTime?.Length==s.players.Count&&s.epilogueTime[seat]>=0
            ?Math.Min(maximum,s.epilogueTime[seat]):maximum;
    }

    public bool BeginEpilogue(int seat){
        if(UsesStoryEpilogue||!CanChooseEpilogue(seat))return false;
        if(s.epilogueTime?.Length!=s.players.Count)
            s.epilogueTime=Enumerable.Repeat(-1f,s.players.Count).ToArray();
        if(s.epilogueTime[seat]>=0)return false;
        s.epilogueTime[seat]=EpilogueSeconds;
        return true;
    }

    public int[] EpilogueDelta(Player player,int option){
        if(UsesStoryEpilogue)return new int[StatNames.Length];
        int remaining=HasGoalScore(player)?Math.Max(0,100-player.goalFinishStats.Sum()):0;
        return ReflectionAllocation(player,option,remaining);
    }

    public string PreviewEpilogueTitle(Player player,int option){
        if(UsesStoryEpilogue)return PreviewPersonalEndingScene(player,option).Title;
        if(!HasGoalScore(player))return GetEnding(player).title;
        var preview=new Player{
            name=player.name,systemVersion=player.systemVersion,careerId=player.careerId,route=player.route,
            history=player.history,stats=(int[])player.goalFinishStats.Clone()
        };
        Apply(preview,EpilogueDelta(player,option));
        return DescribeEnding(preview,ResolveCareerEnding(preview)).Title;
    }

    public EndingStory PreviewPersonalEndingScene(Player player,int option){
        if(option==0){
            var work=LatestCareerDecision(player);
            var authored=AuthoredCareerEpilogue(work);
            if(!string.IsNullOrWhiteSpace(authored?.line))
                return new EndingStory(authored.title,authored.line,"career",work);
            return work!=null
                ?new EndingStory("일할 때 고른 선택","일하면서 마지막으로 내린 결정을 기록에서 다시 봤습니다.","career",work)
                :new EndingStory("지금까지 고른 길","이번 판에서 내린 결정을 차례로 돌아봤습니다.","career",null);
        }
        if(option==1){
            var shared=SharedEndingMemories(player).FirstOrDefault();
            if(shared==null)
                return new EndingStory("내 선택 돌아보기","이번 판에서 내가 고른 선택을 돌아봤습니다.","relationships",null);
            if(shared.festivalEvent&&!shared.festivalSucceeded)
                return new EndingStory(shared.title,"문화제를 준비하던 사람들과 작은 동네 모임을 열었습니다.","relationships",shared);
            string role=SharedEndingRole(player,shared);
            string line="다른 참가자와 함께 모임에 참여했습니다.";
            if(shared.festivalEvent&&!string.IsNullOrEmpty(role))
                line="‘"+role+"’ 역할을 맡아 다른 참가자들과 동네 문화제를 열었습니다.";
            else if(shared.card=="C02")
                line=role==WalkRoleName(WalkGuide)?"산책길을 안내했고, 함께 걷던 사람이 사진을 찍었습니다.":
                    role==WalkRoleName(WalkPhoto)?"다른 사람이 안내한 길을 따라 걸으며 사진을 찍었습니다.":"다른 참가자와 함께 동네를 걸었습니다.";
            return new EndingStory(shared.title,line,"relationships",shared);
        }
        if(option==2){
            var retirement=player.history?.LastOrDefault(h=>h?.card==LastBoardStory);
            if(retirement?.index==2)
                return new EndingStory("작은 모임을 연 날","노후 설계에서 정한 대로 저축을 써서 작은 모임을 열었습니다.","neighbors",retirement);
            if(retirement?.index==0)
                return new EndingStory("생활비를 남겨 둔 첫 달","여가 지출을 줄이고 은퇴 후 쓸 생활비를 남겼습니다.","restart",retirement);
            if(retirement?.index==1)
                return new EndingStory("운동하고 쉬는 시간","공부 시간을 줄여 운동과 휴식에 시간을 더 썼습니다.","restart",retirement);
            if(TryGetRecovery(player,out _,out var retry))
                return new EndingStory("다시 해 보기로 한 날","어려운 일을 겪은 뒤 다시 시도하기로 한 선택을 돌아봤습니다.","restart",retry);
            return retirement!=null
                ?new EndingStory("은퇴 뒤의 계획","노후 설계에서 정한 내용을 기록에서 다시 봤습니다.","restart",retirement)
                :new EndingStory("이번 판의 마지막 기록","이번 판에서 내린 결정을 처음부터 다시 봤습니다.","restart",null);
        }
        return default;
    }

    static History PersonalEndingRecord(Player player)=>player.history?.LastOrDefault(h=>h?.card==PersonalEndingCard);

    public EndingStory ChosenPersonalEndingScene(Player player){
        var record=PersonalEndingRecord(player);
        if(record==null||record.index<0||record.index>=PersonalEndingSceneCount)return default;
        if(!string.IsNullOrEmpty(record.endingTheme)){
            var evidence=string.IsNullOrEmpty(record.endingEvidenceCard)?null:player.history.LastOrDefault(entry=>
                entry!=null&&entry.card==record.endingEvidenceCard&&entry.choice==record.endingEvidenceChoice&&
                entry.communityOccurrence==record.endingEvidenceOccurrence);
            return new EndingStory(record.choice,record.effect,record.endingTheme,evidence);
        }
        var story=PreviewPersonalEndingScene(player,record.index);
        return new EndingStory(record.choice,record.effect,story.Theme,story.Evidence);
    }

    public string EpilogueStatus(int seat){
        if(CanChooseEpilogue(seat))return "선택 중";
        var player=s.players[seat];
        var record=PersonalEndingRecord(player);
        if(record?.index==EpilogueExpired)return "시간 종료";
        if(record?.index==EpilogueDisconnected||!player.connected)return "연결 끊김";
        return record?.index==EpilogueSkipped?"건너뜀":"완료";
    }

    void OpenCoordinatedEnding(){
        s.phase="ending";
        s.card="";
        s.serial++;
        s.running=false;
        s.turn=0;
        s.epiloguePendingMask=0;
        float time=UsesStoryEpilogue?EpilogueRevealSeconds+FinaleInputWindow(EpilogueSeconds):-1f;
        s.epilogueTime=Enumerable.Repeat(time,s.players.Count).ToArray();
        for(int i=0;i<s.players.Count;i++){
            var player=s.players[i];
            if(HasGoalScore(player)&&(UsesStoryEpilogue||Growth(player)<100)){
                if(!UsesStoryEpilogue)Apply(player,EpilogueDelta(player,DefaultEpilogueOption));
                s.epiloguePendingMask|=1<<i;
            }
            player.finalEndingId=ResolveCareerEnding(player).id;
            player.finalReview=true;
        }
        s.remaining=0;
        TickEpilogue(0);
    }

    public bool SubmitEpilogue(int seat,int option){
        if(!CanChooseEpilogue(seat)||option<EpilogueSkipped)return false;
        int count=UsesStoryEpilogue?PersonalEndingSceneCount:ReflectionScene(s.players[seat]).choices.Length;
        if(option>=count)return false;
        FinishEpilogue(seat,!UsesStoryEpilogue&&option<0?DefaultEpilogueOption:option);
        return true;
    }

    public void CompletePendingEpilogues(){
        if(!EpiloguePending)return;
        for(int i=0;i<s.players.Count;i++)
            if((s.epiloguePendingMask&(1<<i))!=0)
                FinishEpilogue(i,UsesStoryEpilogue?EpilogueSkipped:DefaultEpilogueOption);
    }

    void TickEpilogue(float delta){
        if(!EpiloguePending)return;
        for(int i=0;i<s.players.Count;i++){
            if((s.epiloguePendingMask&(1<<i))==0)continue;
            if(!s.players[i].connected){
                FinishEpilogue(i,UsesStoryEpilogue?EpilogueDisconnected:DefaultEpilogueOption);
                continue;
            }
            if(s.epilogueTime?.Length!=s.players.Count||s.epilogueTime[i]<0)continue;
            s.epilogueTime[i]=Math.Max(0,s.epilogueTime[i]-Math.Max(0,delta));
            if(s.epilogueTime[i]==0)FinishEpilogue(i,UsesStoryEpilogue?EpilogueExpired:DefaultEpilogueOption);
        }
    }

    void FinishEpilogue(int seat,int option){
        var player=s.players[seat];
        if(UsesStoryEpilogue){
            var story=PreviewPersonalEndingScene(player,option);
            string choice=option==EpilogueExpired?"시간이 지나 기존 결말을 봤다":
                option==EpilogueDisconnected?"연결이 끊겨 기존 결말을 남겼다":
                option==EpilogueSkipped?"기존 결말을 그대로 봤다":story.Title;
            player.history.Add(new History{
                card=PersonalEndingCard,title="마지막 한 장면",choice=choice,index=option,
                effect=story.Line,tags=new[]{"epilogue"},endingTheme=story.Theme,
                endingEvidenceCard=story.Evidence?.card,endingEvidenceChoice=story.Evidence?.choice,
                endingEvidenceOccurrence=story.Evidence?.communityOccurrence??0
            });
            ClearEpiloguePending(seat);
            return;
        }
        var scene=ReflectionScene(player);
        string memory=ReflectionMemory(player);
        int[] delta=EpilogueDelta(player,option);
        player.stats=(int[])player.goalFinishStats.Clone();
        Apply(player,delta);
        player.reflectionCount++;
        player.history.Add(new History{
            card="GROW_"+scene.id+"_"+player.reflectionCount,title=scene.title,
            choice=scene.choices[option].text,effect=FormatEffect(delta),tags=new[]{"reflection"},cause=memory
        });
        player.recent=scene.choices[option].text;
        player.finalEndingId=ResolveCareerEnding(player).id;
        ClearEpiloguePending(seat);
    }

    void ClearEpiloguePending(int seat){
        s.epiloguePendingMask&=~(1<<seat);
        if(s.epilogueTime?.Length==s.players.Count)s.epilogueTime[seat]=-1;
    }

    int ReflectionTargetDistance(Player p,Ending target){
        if(p.reflectionCount>=3||Growth(p)>=100)return Enumerable.Range(0,5).Sum(i=>Math.Max(0,target.minStats[i]-p.stats[i])+Math.Max(0,p.stats[i]-target.maxStats[i]));
        return Enumerable.Range(0,3).Min(option=>ReflectionTargetDistance(ReflectionPreview(p,option),target));
    }
    Player ReflectionPreview(Player p,int option){
        var copy=new Player{careerId=p.careerId,route=p.route,vacation=p.vacation,stats=(int[])p.stats.Clone(),reflectionCount=p.reflectionCount+1,history=p.history,activities=p.activities};Apply(copy,ReflectionDelta(p,option));return copy;
    }
    public int BestReflectionFor(Player p,Ending target){return Enumerable.Range(0,3).OrderBy(option=>ReflectionTargetDistance(ReflectionPreview(p,option),target)).First();}
    public bool Grow(int option){
        if(s.phase!="growth"||s.stage!=5||option<0||option>=3||Current.reflectionCount>=3)return false;
        var p=Current;if(Growth(p)>=100){OpenCompletion();return false;}
        var scene=ReflectionScene(p);string memory=ReflectionMemory(p);var before=(int[])p.stats.Clone();Apply(p,ReflectionDelta(p,option));
        p.reflectionCount++;var actual=p.stats.Zip(before,(a,b)=>a-b).ToArray();
        p.history.Add(new History{card="GROW_"+scene.id+"_"+p.reflectionCount,title=scene.title,choice=scene.choices[option].text,effect=Effect(new Choice{delta=actual}),tags=new[]{"reflection"},cause=memory});
        p.recent=scene.choices[option].text;Log(p.name+" · "+scene.title+" · "+p.recent);RecordGrowthRace(scene.title);s.turn=(s.turn+1)%s.players.Count;OpenCompletion();return true;
    }
}
}
