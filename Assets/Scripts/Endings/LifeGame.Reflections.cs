using System;
using System.Linq;
namespace IFLife {
// Three finite, history-based closing scenes; no direct stat-purchase buttons.
[Serializable] public class ReflectionOption {public string text;public int[] weights;}
[Serializable] public class ReflectionTemplate {public string id,title,description;public ReflectionOption[] choices;}
[Serializable] public class ReflectionCatalog {public ReflectionTemplate[] scenes;}
public partial class LifeGame {
    public const float EpilogueSeconds=25f;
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

    public bool CanChooseEpilogue(int seat){
        return EpiloguePending&&seat>=0&&seat<s.players.Count&&
            (s.epiloguePendingMask&(1<<seat))!=0&&s.players[seat].connected;
    }

    public float EpilogueTimeLeft(int seat){
        if(!CanChooseEpilogue(seat))return 0;
        return s.epilogueTime?.Length==s.players.Count&&s.epilogueTime[seat]>=0
            ?s.epilogueTime[seat]:EpilogueSeconds;
    }

    public bool BeginEpilogue(int seat){
        if(!CanChooseEpilogue(seat))return false;
        if(s.epilogueTime?.Length!=s.players.Count)
            s.epilogueTime=Enumerable.Repeat(-1f,s.players.Count).ToArray();
        if(s.epilogueTime[seat]>=0)return false;
        s.epilogueTime[seat]=EpilogueSeconds;
        return true;
    }

    public int[] EpilogueDelta(Player player,int option){
        int remaining=HasGoalScore(player)?Math.Max(0,100-player.goalFinishStats.Sum()):0;
        return ReflectionAllocation(player,option,remaining);
    }

    public string PreviewEpilogueTitle(Player player,int option){
        if(!HasGoalScore(player))return GetEnding(player).title;
        var preview=new Player{
            name=player.name,systemVersion=player.systemVersion,careerId=player.careerId,route=player.route,
            history=player.history,stats=(int[])player.goalFinishStats.Clone()
        };
        Apply(preview,EpilogueDelta(player,option));
        return DescribeEnding(preview,ResolveCareerEnding(preview)).Title;
    }

    void OpenCoordinatedEnding(){
        s.phase="ending";
        s.card="";
        s.serial++;
        s.running=false;
        s.turn=0;
        s.epiloguePendingMask=0;
        s.epilogueTime=Enumerable.Repeat(-1f,s.players.Count).ToArray();
        for(int i=0;i<s.players.Count;i++){
            var player=s.players[i];
            if(Growth(player)<100&&HasGoalScore(player)){
                Apply(player,EpilogueDelta(player,DefaultEpilogueOption));
                s.epiloguePendingMask|=1<<i;
            }
            player.finalEndingId=ResolveCareerEnding(player).id;
            player.finalReview=true;
        }
        s.remaining=0;
        TickEpilogue(0);
    }

    public bool SubmitEpilogue(int seat,int option){
        if(!CanChooseEpilogue(seat)||option< -1||option>=ReflectionScene(s.players[seat]).choices.Length)return false;
        FinishEpilogue(seat,option<0?DefaultEpilogueOption:option);
        return true;
    }

    public void CompletePendingEpilogues(){
        if(!EpiloguePending)return;
        for(int i=0;i<s.players.Count;i++)
            if((s.epiloguePendingMask&(1<<i))!=0)FinishEpilogue(i,DefaultEpilogueOption);
    }

    void TickEpilogue(float delta){
        if(!EpiloguePending)return;
        for(int i=0;i<s.players.Count;i++){
            if((s.epiloguePendingMask&(1<<i))==0)continue;
            if(!s.players[i].connected){
                FinishEpilogue(i,DefaultEpilogueOption);
                continue;
            }
            if(s.epilogueTime?.Length!=s.players.Count||s.epilogueTime[i]<0)continue;
            s.epilogueTime[i]=Math.Max(0,s.epilogueTime[i]-Math.Max(0,delta));
            if(s.epilogueTime[i]==0)FinishEpilogue(i,DefaultEpilogueOption);
        }
    }

    void FinishEpilogue(int seat,int option){
        var player=s.players[seat];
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
