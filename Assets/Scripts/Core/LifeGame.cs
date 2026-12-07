using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class LifeGame {
    public Content content; public Session s=new Session(); public System.Random rng=new System.Random();
    public static readonly int[] Starts={0,7,14,21,28,34},Ends={6,13,20,27,33,39};
    public static readonly string[] Stages={"대학생활","진로 준비","진로 첫걸음","자립과 생활","관계와 안정","은퇴 이후"};
    public static readonly string[] StatNames={"돈","지식","건강","행복","인간관계"};
    public static readonly string[] Goals={"경제적 안정","행복한 일상","균형 있는 생활"};
    public static readonly string[] ItemNames={"자격증 교재","헬스 이용권","취미 이용권","모임 초대권","생활비 지원권","비용 할인권"};
    public static readonly string[] ItemEffects={"지식 +10","건강 +10","행복 +10","인간관계 +10","돈 +10","이번 유료 선택 비용 -5"};
    public LifeGame(Content c) { content=c; }
    public Player Current { get { return s.players[s.turn]; } }
    public void Add(string name,int avatar,int goal) { if(s.players.Count<4 && s.phase=="lobby") { var p=new Player{name=name,avatar=avatar,goal=goal}; p.items.Add(rng.Next(4)); s.players.Add(p); } }
    public void Log(string t) { s.feed.Add(t); if(s.feed.Count>5)s.feed.RemoveAt(0);var player=s.players.FirstOrDefault(p=>t.StartsWith(p.name+" · ",StringComparison.Ordinal));RecordConversation("record",player,player==null?t:t.Substring(player.name.Length+3)); }
    public bool Start() { if(s.players.Count<2 || s.players.Any(p=>!p.ready)) return false; s.running=true;s.stage=0;s.round=0;s.turn=0; BeginTurn(); return true; }
    public static void Apply(Player p,int[] delta) {for(int i=0;i<5;i++)p.stats[i]=i==0?Math.Max(0,p.stats[i]+delta[i]):Math.Max(0,Math.Min(100,p.stats[i]+delta[i]));}
    public int pendingItem {get{return s.rewardItem;}set{s.rewardItem=value;}}
    public void Tick(float dt){
        if(s.itemPopupRemaining>0){s.itemPopupRemaining=Mathf.Max(0,s.itemPopupRemaining-Math.Max(0,dt));return;}
        if(!s.running)return;s.remaining=Math.Max(0,s.remaining-dt);
        if(s.phase=="roll"&&(s.remaining<=0||!Current.connected))Roll();
        else if(s.phase=="choice"&&(s.remaining<=0||!Current.connected))Choose(content.Get(s.card).defaultChoice);
        else if(s.phase=="result"&&s.remaining<=0){if(pendingItem>=0)ResolveReward(-1);Next();}
        else if(s.phase=="reward"&&s.remaining<=0)ResolveReward(-1);
        else if(s.phase=="social"&&(s.remaining<=0||s.votes.All(v=>v>=0)))ResolveSocial();
    }
}
}
