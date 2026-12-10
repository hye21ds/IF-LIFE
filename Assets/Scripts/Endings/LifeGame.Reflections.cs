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
            if(!string.IsNullOrWhiteSpace(authored?.line)){
                int sentenceEnd=authored.line.IndexOf(". ",StringComparison.Ordinal);
                string line=sentenceEnd<0?authored.line:authored.line.Substring(0,sentenceEnd+1);
                return new EndingStory(authored.title,line,"career",work);
            }
            return new EndingStory("일의 기록을 남긴 저녁","오래 이어 온 일에서 배운 것들을 한 권의 노트에 정리했습니다.","career",work);
        }
        if(option==1){
            var shared=SharedEndingMemories(player).FirstOrDefault();
            return shared!=null
                ?new EndingStory(shared.title+"의 기억","서로 맡았던 일과 함께 웃었던 순간을 오래 간직했습니다.","relationships",shared)
                :new EndingStory("가까운 사람에게 안부를 전한다","여유가 생긴 저녁, 미뤄 두었던 안부를 전했습니다.","relationships",null);
        }
        if(option==2){
            var retirement=player.history?.LastOrDefault(h=>h?.card==LastBoardStory);
            if(retirement?.index==2)
                return new EndingStory("작은 모임을 기다리는 저녁","아껴 둔 저축으로 마련한 자리에 이웃을 초대했습니다.","neighbors",retirement);
            if(TryGetRecovery(player,out _,out var retry))
                return new EndingStory("다시 걸음을 맞춘 저녁","힘든 일을 지나 새로 찾은 걸음으로 도시를 천천히 걸었습니다.","restart",retry);
            if(retirement?.index==0)
                return new EndingStory("생활의 여유를 남긴 저녁","남겨 둔 생활비 덕분에 서두를 일 없는 저녁을 보냈습니다.","restart",retirement);
            if(retirement?.index==1)
                return new EndingStory("내 몸을 돌보는 저녁","시간을 조금 비워, 산책이 일상으로 돌아왔습니다.","restart",retirement);
            return new EndingStory("내 속도로 저녁을 보낸다","하루 일을 일찍 마치고, 저녁에는 천천히 도시를 걸었습니다.","restart",retirement);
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
