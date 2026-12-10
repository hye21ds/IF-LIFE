using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class LifeGame {
    public Content content; public Session s=new Session(); public System.Random rng=new System.Random();
    public static readonly int[] Starts={0,5,9,17,24,27},Ends={4,8,16,23,26,31};
    public static readonly string[] Stages={"대학생활","진로 준비","진로 첫걸음","자립과 생활","관계와 안정","은퇴 이후"};
    public static readonly string[] StatNames={"돈","지식","건강","행복","인간관계"};
    public static readonly string[] Goals={"경제적 안정","행복한 일상","균형 있는 생활"};
    const int PreviousRankingPlayerVersion=3;
    const int RebalancedGoalsPlayerVersion=4;
    const int CompetitiveGoalsPlayerVersion=5;
    public const int CurrentPlayerVersion=CompetitiveGoalsPlayerVersion;
    public const int CityLifeSessionVersion=5;
    public static readonly string[] ItemNames={"자격증 교재","헬스 이용권","취미 이용권","모임 초대권","생활비 지원권","비용 할인권"};
    public static readonly string[] ItemEffects={"지식 +10","건강 +10","행복 +10","인간관계 +10","돈 +10","이번 유료 선택 비용 -5"};
    public CareerCatalog careers;public Ending[] AllEndings;
    public LifeGame(Content c) {
        content=c;
        careers=JsonUtility.FromJson<CareerCatalog>(Resources.Load<TextAsset>("Careers/careers").text);
        var endingCatalog=JsonUtility.FromJson<EndingCatalog>(Resources.Load<TextAsset>("Careers/endings").text);
        AllEndings=endingCatalog.endings;
        generalEpilogues=endingCatalog.generalEpilogues??Array.Empty<GeneralCareerEpilogue>();
    }
    public Player Current { get { return s.players[s.turn]; } }
    public void Add(string name,int avatar,int goal) { if(s.players.Count<4 && s.phase=="lobby") { var p=new Player{name=name,avatar=avatar,goal=goal,systemVersion=CurrentPlayerVersion}; p.items.Add(rng.Next(4)); s.players.Add(p); } }
    public void Log(string t) { s.feed.Add(t); if(s.feed.Count>5)s.feed.RemoveAt(0);var player=s.players.FirstOrDefault(p=>t.StartsWith(p.name+" · ",StringComparison.Ordinal));RecordConversation("record",player,player==null?t:t.Substring(player.name.Length+3)); }
    public bool Start() {
        if(s.players.Count<2||s.players.Any(p=>!p.ready))return false;
        s.matchId=Guid.NewGuid().ToString("N");
        s.systemVersion=UsesCoordinatedFinale?CityLifeSessionVersion:StretchRankingSessionVersion;
        foreach(var player in s.players)player.systemVersion=UsesCoordinatedFinale?CurrentPlayerVersion:PreviousRankingPlayerVersion;
        s.goalRanking=true;s.running=true;s.stage=0;s.round=0;s.turn=0;
        BeginTurn();
        return true;
    }
    public static int Growth(Player p){return p.stats.Sum();}
    public static void Apply(Player p,int[] delta) {ApplyToStats(p.stats,delta);}
    static void ApplyToStats(int[] stats,int[] delta) {
        // Losses release capacity first. Positive gains share remaining capacity proportionally;
        // largest remainders, then stat index, resolve rounding deterministically.
        for(int i=0;i<5;i++)if(delta[i]<0)stats[i]=Math.Max(0,stats[i]+delta[i]);
        int capacity=Math.Max(0,100-stats.Sum()),positive=delta.Where(x=>x>0).Sum();
        if(positive==0)return;
        if(positive<=capacity){for(int i=0;i<5;i++)stats[i]+=Math.Max(0,delta[i]);return;}
        int[] gains=new int[5];for(int i=0;i<5;i++)gains[i]=(int)((long)Math.Max(0,delta[i])*capacity/positive);
        int left=capacity-gains.Sum();foreach(int i in Enumerable.Range(0,5).OrderByDescending(i=>(long)Math.Max(0,delta[i])*capacity%positive).ThenBy(i=>i)){if(left--<=0)break;gains[i]++;}
        for(int i=0;i<5;i++)stats[i]+=gains[i];
    }
    public int pendingItem {get{return s.rewardItem;}set{s.rewardItem=value;}}
    public void Tick(float dt){
        if(s.phase=="ending"){TickEpilogue(dt);return;}
        if(s.itemPopupRemaining>0){s.itemPopupRemaining=Mathf.Max(0,s.itemPopupRemaining-Math.Max(0,dt));return;}
        if(!s.running)return;s.remaining=Math.Max(0,s.remaining-dt);
        TickCareer();
        if(s.phase=="roll"&&(s.remaining<=0||!Current.connected))Roll();
        else if(s.phase=="choice"&&(s.remaining<=0||!Current.connected))ChooseAutomatically();
        else if(s.phase=="result"){
            if(ShowsChoiceAndRewardTogether&&(s.remaining<=0||!Current.connected))ResolveReward(-1);
            else if(s.choiceResultPending&&s.remaining<=0)ConfirmChoiceResult();
            else if(!s.choiceResultPending&&pendingItem>=0&&(s.remaining<=0||!Current.connected))ResolveReward(-1);
            else if(s.remaining<=0)Next();
        }
        else if(s.phase=="reward"&&(s.remaining<=0||!Current.connected))ResolveReward(-1);
        else if(s.phase=="social"||s.phase=="social-result")TickSocial();
    }
}
}
