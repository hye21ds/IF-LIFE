using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace IFLife {
[Serializable] public class Choice { public string text, record, route; public int[] delta; public int item=-1; }
[Serializable] public class Card { public string id,title,description,kind,cause; public int stage,defaultChoice; public Choice[] choices; }
[Serializable] public class Ending { public string route,title,description; public bool a; }
[Serializable] public class Content { public Card[] cards; public Ending[] endings; public Card Get(string id) { return cards.First(c=>c.id==id); } }
[Serializable] public class History { public string card,title,choice,effect; public int index; }
[Serializable] public class Player {
    public string name, vacation="",route="",reaction="",recent="",review="";
    public int avatar,goal,position,a,b; public int[] stats={50,50,50,50,50};
    public bool ready,connected=true; public float reactionUntil;
    public List<int> items=new List<int>(); public List<History> history=new List<History>(); public List<string> activities=new List<string>();
}
[Serializable] public class Session {
    public List<Player> players=new List<Player>(); public List<string> feed=new List<string>(),chat=new List<string>();
    public int stage,round,turn,serial,dice; public string phase="lobby",card="",result="",pendingPlayer="";
    public bool itemUsed,discount; public float remaining=20; public int[] votes; public bool running; public int rewardItem=-1; public List<int> rewardPlayers=new List<int>();
}
public class LifeGame {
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
    public void Log(string t) { s.feed.Add(t); if(s.feed.Count>5)s.feed.RemoveAt(0); }
    public bool Start() { if(s.players.Count<2 || s.players.Any(p=>!p.ready)) return false; s.running=true;s.stage=0;s.round=0;s.turn=0; BeginTurn(); return true; }
    void BeginTurn() { s.serial++;s.itemUsed=false;s.discount=false;s.remaining=20;s.result="";if(s.round==0){s.phase="roll";s.card="";} else {Current.position=Ends[s.stage];Open(Major(Current));} }
    public void Roll(int forced=0) { if(s.phase!="roll")return;s.dice=forced==0?rng.Next(1,7):forced;Current.position=Math.Min(Ends[s.stage],Current.position+s.dice); Open(General(Current)); }
    public string Major(Player p) {
        if(s.stage==0)return "B01";if(s.stage==1)return "B02";if(s.stage==5)return "B12";
        int start=p.route=="취업"?3:p.route=="창업"?6:9;return "B"+(start+s.stage-2).ToString("00");
    }
    public string General(Player p) {
        if(s.stage==1)return p.vacation=="근무"?"G05":p.vacation=="여행"?"G06":"G04";
        int[][] groups={new[]{1,2,3},new[]{4,5,6},new[]{7,8,9},new[]{10,11},new[]{12,13},new[]{14,15}};
        var group=groups[s.stage]; // Tile icons and card families use the same deterministic mapping.
        int n=group[(p.position-Starts[s.stage])%group.Length];return "G"+n.ToString("00");
    }
    void Open(string id) {s.card=id;s.phase="choice";s.remaining=20;}
    public static string Effect(Choice c,bool discount=false) {
        var l=new List<string>();for(int i=0;i<5;i++){int v=c.delta[i];if(i==0&&v<0&&discount)v=Math.Min(0,v+5);if(v!=0)l.Add(StatNames[i]+" "+(v>0?"+":"")+v);}
        if(c.item>=0)l.Add(ItemNames[c.item]+" 1개");if(!string.IsNullOrEmpty(c.route))l.Add("진로 확정");return l.Count==0?"능력치 변화 없음":string.Join("  ·  ",l);
    }
    public bool Affordable(Player p,Choice c,bool discount=false) {return p.stats[0]>=Math.Max(0,-c.delta[0]-(discount?5:0));}
    public static void Apply(Player p,int[] delta) {for(int i=0;i<5;i++)p.stats[i]=i==0?Math.Max(0,p.stats[i]+delta[i]):Math.Max(0,Math.Min(100,p.stats[i]+delta[i]));}
    public bool Choose(int index) {
        if(s.phase!="choice")return false;var c=content.Get(s.card);if(index<0||index>=c.choices.Length)return false;var ch=c.choices[index];var p=Current;
        bool disc=s.discount&&ch.delta[0]<0;if(!Affordable(p,ch,disc))return false;
        var delta=(int[])ch.delta.Clone();if(disc){delta[0]=Math.Min(0,delta[0]+5);p.items.Remove(5);s.itemUsed=true;}
        Apply(p,delta);if(!string.IsNullOrEmpty(ch.route))p.route=ch.route;if(c.id=="B01")p.vacation=ch.record;if(c.id=="B12")p.review=ch.record;
        int num=c.id.StartsWith("B")?int.Parse(c.id.Substring(1)):0;if(num>=3&&num<=11){if(index==0)p.a++;else p.b++;}
        string effect=Effect(ch,disc);p.history.Add(new History{card=c.id,title=c.title,choice=ch.text,effect=effect,index=index});p.recent=ch.text;
        Log(p.name+" · "+ch.text+"  /  "+effect);s.result=ch.text+"\n"+effect;s.phase="result";s.remaining=3;s.discount=false;
        if(ch.item>=0)Reward(p,ch.item);return true;
    }
    void Reward(Player p,int item){if(p.items.Count<3)p.items.Add(item);else{s.pendingPlayer=p.name;s.result+="\n가방이 가득 찼습니다. 새 보상을 받으려면 하나를 교체하세요.";pendingItem=item;}}
    public int pendingItem {get{return s.rewardItem;}set{s.rewardItem=value;}}
    public void ResolveReward(int discard) {var p=s.players.Find(x=>x.name==s.pendingPlayer);if(p==null||pendingItem<0)return;if(discard>=0&&discard<p.items.Count){p.items.RemoveAt(discard);p.items.Add(pendingItem);}pendingItem=-1;s.pendingPlayer="";if(s.phase=="reward")NextStageReward();}
    public bool UseItem(int index) {
        if((s.phase!="roll"&&s.phase!="choice")||s.itemUsed||index<0||index>=Current.items.Count)return false;
        int it=Current.items[index];if(it==5){if(s.phase!="choice"||!content.Get(s.card).choices.Any(c=>c.delta[0]<0))return false;s.discount=!s.discount;return true;}
        var delta=new int[5];delta[it==4?0:it+1]=10;Apply(Current,delta);Current.items.RemoveAt(index);s.itemUsed=true;s.discount=false;Log(Current.name+" · "+ItemNames[it]+" 사용");return true;
    }
    public void Next() {
        if(s.phase!="result"||pendingItem>=0)return;
        s.turn++;if(s.turn<s.players.Count){BeginTurn();return;}s.turn=0;
        if(s.round==0){s.round=1;BeginTurn();return;}
        if(s.stage==0||s.stage==2||s.stage==4){s.phase="social";s.card="C0"+(s.stage/2+1);s.votes=Enumerable.Repeat(-1,s.players.Count).ToArray();s.remaining=15;s.serial++;return;}
        AdvanceStage();
    }
    void AdvanceStage(){
        if(s.stage==1||s.stage==3){s.rewardPlayers=Enumerable.Range(0,s.players.Count).ToList();NextStageReward();return;}FinishStage();
    }
    void NextStageReward(){
        while(s.rewardPlayers.Count>0){int index=s.rewardPlayers[0];s.rewardPlayers.RemoveAt(0);var p=s.players[index];int item=rng.Next(4);if(p.items.Count<3)p.items.Add(item);else{s.phase="reward";s.turn=index;s.pendingPlayer=p.name;pendingItem=item;s.remaining=20;s.serial++;return;}}
        FinishStage();
    }
    void FinishStage(){
        s.stage++;if(s.stage==6){s.stage=5;s.phase="ending";s.running=false;return;}s.round=0;s.turn=0;foreach(var p in s.players)p.position=Starts[s.stage];BeginTurn();
    }
    public bool Vote(int player,int value){if(s.phase!="social"||player<0||player>=s.players.Count||value<0||value>1)return false;if(value==0&&!Affordable(s.players[player],content.Get(s.card).choices[0]))return false;s.votes[player]=value;return true;}
    public void ResolveSocial() {if(s.phase!="social")return;var c=content.Get(s.card);int count=s.votes.Count(v=>v==0);var names=new List<string>();for(int i=0;i<s.players.Count;i++){bool join=s.votes[i]==0;Apply(s.players[i],c.choices[join?0:1].delta);if(join){names.Add(s.players[i].name);s.players[i].activities.Add(c.title);if(count>=2)s.players[i].stats[4]=Math.Min(100,s.players[i].stats[4]+3);}}Log(c.title+" · "+(names.Count==0?"모두 쉬었습니다":string.Join(", ",names)));AdvanceStage();}
    public void Tick(float dt){
        if(!s.running)return;s.remaining=Math.Max(0,s.remaining-dt);
        if(s.phase=="roll"&&(s.remaining<=0||!Current.connected))Roll();
        else if(s.phase=="choice"&&(s.remaining<=0||!Current.connected))Choose(content.Get(s.card).defaultChoice);
        else if(s.phase=="result"&&s.remaining<=0){if(pendingItem>=0)ResolveReward(-1);Next();}
        else if(s.phase=="reward"&&s.remaining<=0)ResolveReward(-1);
        else if(s.phase=="social"&&(s.remaining<=0||s.votes.All(v=>v>=0)))ResolveSocial();
    }
    public Ending GetEnding(Player p){if(p.a+p.b!=3)throw new InvalidOperationException("진로 선택 기록은 3개여야 합니다.");return content.endings.First(e=>e.route==p.route&&e.a==(p.a>=2));}
    public static bool GoalMet(Player p){var v=p.stats;return p.goal==0?v[0]>=90:p.goal==1?v[3]>=70&&v[4]>=60:v[2]>=60&&v[1]>=50&&v[3]>=50&&v[4]>=50&&v[0]>=40;}
}
}
