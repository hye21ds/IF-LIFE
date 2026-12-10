using System;
using System.Collections.Generic;
using System.Linq;

namespace IFLife
{
    [Serializable] public class Choice
    {
        public string text; public int money, knowledge, health, happiness, relations; public int item=-1;
        public Choice(string text, int m=0, int k=0, int h=0, int happy=0, int r=0)
        { this.text=text; money=m; knowledge=k; health=h; happiness=happy; relations=r; }
    }
    [Serializable] public class Card
    {
        public string id, title, kind; public int stage,route=-1,vacation=-1,defaultChoice; public Choice[] choices;
        public Card(string id,string title,params Choice[] choices) { this.id=id;this.title=title;this.choices=choices; }
    }
    [Serializable] public class DecisionOutcome
    {
        public string playerId, cardId, cardTitle, choiceText;
        public int stage, revision, choiceIndex;
        public int money, knowledge, health, happiness, relations;
        public bool automatic, community;
    }
    [Serializable] public class Player
    {
        public string id,name; public int goal,avatar,position,vacation=-1,route=-1,aCount;
        public int money=50,knowledge=50,health=50,happiness=50,relations=50;
        public bool ready,connected=true; public string ending="";
        public DecisionOutcome latestDecision;
        public List<string> history=new List<string>();
        public List<int> items=new List<int>();
        public List<int> pendingRewards=new List<int>();
    }
    [Serializable] public class GameState
    {
        public List<Player> players=new List<Player>();
        public int revision,stage=1,round,turn,dice;
        public bool started,finished,community,itemUsed,discount;
        public Card card; public int[] votes;
        public DecisionOutcome[] latestDecisions=Array.Empty<DecisionOutcome>();
        public string rewardOwner="";
        public List<string> feed=new List<string>();
    }
    // Only the authority owns this object; clients receive snapshots, never editable authority state.
    public sealed class LifeGame
    {
        public readonly GameState State=new GameState();
        readonly Random random;
        readonly Catalog catalog;
        static readonly int[] Starts={0,7,14,21,28,34};
        static readonly int[] Ends={6,13,20,27,33,39};
        public LifeGame(Catalog catalog,int seed=1) { this.catalog=catalog??throw new ArgumentNullException(nameof(catalog));random=new Random(seed); }
        public Player Join(string id,string name,int goal,int avatar=0)
        {
            if(State.started||State.players.Count>=4||State.players.Any(p=>p.id==id)) throw new InvalidOperationException("Room unavailable");
            name=(name??"").Trim();
            if(string.IsNullOrWhiteSpace(id)||id.Length>64||string.IsNullOrWhiteSpace(name)||name.Length>20||name.Any(char.IsControl)||goal<0||goal>2) throw new ArgumentException("Invalid player");
            if (!AvatarCatalog.IsValid(avatar)) throw new ArgumentException("선택할 수 없는 캐릭터입니다.");
            var p=new Player{id=id,name=name,goal=goal,avatar=avatar};State.players.Add(p);State.revision++;return p;
        }
        public bool SelectAvatar(string id, int avatar)
        {
            if (State.started || !AvatarCatalog.IsValid(avatar)) return false;
            var player = State.players.Find(p => p.id == id && p.connected);
            if (player == null) return false;
            if (player.avatar == avatar) return true;
            player.avatar = avatar;
            player.ready = false;
            State.revision++;
            return true;
        }
        public void Ready(string id) { if(State.started)return;State.players.Single(p=>p.id==id).ready=true;State.revision++; }
        public void Start()
        {
            if(State.started||State.players.Count<2||State.players.Any(p=>!p.ready)) throw new InvalidOperationException("Need 2–4 ready players");
            State.started=true;foreach(var p in State.players)p.items.Add(random.Next(0,4));OpenCard();
        }
        void OpenCard()
        {
            State.itemUsed=false;State.discount=false;
            var p=State.players[State.turn];
            State.dice=State.round==0?random.Next(1,7):0;
            p.position=State.round==0?Math.Min(Starts[State.stage-1]+State.dice,Ends[State.stage-1]):Ends[State.stage-1];
            State.card=catalog.For(State.stage,State.round,p,State.dice);State.revision++;
        }
        public bool Choose(string id,int revision,int index)
        {
            return Choose(id, revision, index, automatic: false);
        }
        bool Choose(string id,int revision,int index,bool automatic)
        {
            if(!State.started||State.finished||State.community||State.rewardOwner!=""||revision!=State.revision||State.players[State.turn].id!=id)return false;
            var p=State.players[State.turn];var c=State.card;
            if(index<0||index>=c.choices.Length)return false;
            var selected=c.choices[index];int reduction=State.discount&&selected.money<0?Math.Min(5,-selected.money):0;
            if(p.money+selected.money+reduction<0)return false;
            State.latestDecisions = new[] { ApplyDecision(p, c, index, automatic, moneyDiscount: reduction) };
            if(reduction>0)p.items.Remove(5);
            if(selected.item>=0)Grant(p,selected.item);
            if(c.id=="B01")p.vacation=index;
            if(c.id=="B02")p.route=index;
            if(State.round==1&&State.stage>=3&&State.stage<=5&&index==0)p.aCount++;
            Log(p.name+": "+c.title+" / "+c.choices[index].text);
            State.turn++;
            if(State.turn==State.players.Count)
            {
                State.turn=0;
                if(State.round==0)State.round=1;
                else if(State.stage==1||State.stage==3||State.stage==5)
                {State.community=true;State.votes=Enumerable.Repeat(-1,State.players.Count).ToArray();State.card=catalog.Community(State.stage);State.revision++;return true;}
                else AdvanceStage();
            }
            if(!State.finished)OpenCard();return true;
        }
        public bool Vote(string id,int revision,int choice)
        {
            if(!State.community||State.rewardOwner!=""||revision!=State.revision||choice<0||choice>1)return false;
            int i=State.players.FindIndex(p=>p.id==id);
            if(i<0||State.players[i].money+State.card.choices[choice].money<0)return false;
            State.votes[i]=choice;return true;
        }
        public void FinishCommunity()
        {
            if(!State.community)return;
            int count=State.votes.Count(v=>v==0);
            var results = new DecisionOutcome[State.players.Count];
            for(int i=0;i<State.players.Count;i++)
            {
                bool automatic = State.votes[i] < 0;
                int choice = automatic ? 1 : State.votes[i];
                int participationBonus = choice == 0 && count >= 2 ? 3 : 0;
                results[i] = ApplyDecision(State.players[i], State.card, choice, automatic, participationBonus: participationBonus);
            }
            State.latestDecisions = results;
            Log(State.card.title+": "+count+" participants");State.community=false;AdvanceStage();if(!State.finished)OpenCard();
        }
        void AdvanceStage()
        {
            if(State.stage==6)
            {State.finished=true;foreach(var p in State.players)p.ending=Ending(p.route,p.aCount);State.revision++;return;}
            if(State.stage==2||State.stage==4)foreach(var p in State.players)Grant(p,random.Next(0,4));
            State.stage++;State.round=0;
            foreach(var player in State.players)player.position=Starts[State.stage-1];
        }
        public void Timeout()
        {
            if(!State.started||State.finished)return;
            if(State.rewardOwner!=""){ResolveReward(State.rewardOwner,State.revision,-1);return;}
            if(State.community){FinishCommunity();return;}
            Choose(State.players[State.turn].id,State.revision,State.card.defaultChoice,automatic:true);
        }
        public bool UseItem(string id,int revision,int item)
        {
            if(!State.started||State.finished||State.community||State.rewardOwner!=""||State.itemUsed||State.discount||revision!=State.revision)return false;
            var p=State.players[State.turn];if(p.id!=id||!p.items.Contains(item)||item<0||item>5)return false;
            if(item==5){State.discount=true;State.revision++;return true;}
            var effects=new[]{new Choice("교재",0,10),new Choice("헬스",0,0,10),new Choice("취미",0,0,0,10),new Choice("모임",0,0,0,0,10),new Choice("생활비",10)};
            Apply(p,effects[item]);p.items.Remove(item);State.itemUsed=true;State.revision++;return true;
        }
        public void Disconnect(string id) { var p=State.players.Find(x=>x.id==id);if(p!=null){if(!State.started)State.players.Remove(p);else p.connected=false;State.revision++;} }
        void Grant(Player p,int item)
        {
            if(p.items.Count<3)p.items.Add(item);
            else{p.pendingRewards.Add(item);RefreshRewardOwner();}
        }
        void RefreshRewardOwner(){var owner=State.players.Find(p=>p.pendingRewards.Count>0);State.rewardOwner=owner==null?"":owner.id;}
        public bool ResolveReward(string id,int revision,int replaceIndex)
        {
            if(State.rewardOwner!=id||revision!=State.revision)return false;
            var p=State.players.Find(x=>x.id==id);
            if(p==null||p.pendingRewards.Count==0||replaceIndex < -1||replaceIndex>=p.items.Count)return false;
            if(replaceIndex>=0)p.items[replaceIndex]=p.pendingRewards[0];
            p.pendingRewards.RemoveAt(0);RefreshRewardOwner();State.revision++;return true;
        }
        public void Log(string text) { State.feed.Add(text);if(State.feed.Count>30)State.feed.RemoveAt(0); }
        DecisionOutcome ApplyDecision(Player player, Card card, int index, bool automatic, int moneyDiscount = 0, int participationBonus = 0)
        {
            var choice = card.choices[index];
            int money = player.money, knowledge = player.knowledge, health = player.health;
            int happiness = player.happiness, relations = player.relations;
            Apply(player, choice);
            player.money += moneyDiscount;
            if (participationBonus > 0) player.relations = Math.Min(100, player.relations + participationBonus);
            player.history.Add(card.id + ":" + index);

            var result = new DecisionOutcome {
                playerId = player.id, cardId = card.id, cardTitle = card.title, choiceText = choice.text,
                stage = State.stage, revision = State.revision, choiceIndex = index, automatic = automatic,
                community = State.community, money = player.money - money, knowledge = player.knowledge - knowledge,
                health = player.health - health, happiness = player.happiness - happiness, relations = player.relations - relations
            };
            player.latestDecision = result;
            return result;
        }
        static void Apply(Player p,Choice c)
        {p.money+=c.money;p.knowledge=Clamp(p.knowledge+c.knowledge);p.health=Clamp(p.health+c.health);p.happiness=Clamp(p.happiness+c.happiness);p.relations=Clamp(p.relations+c.relations);}
        static int Clamp(int x){return Math.Max(0,Math.Min(100,x));}
        public static string Ending(int route,int a)
        {
            if(route<0||route>2||a<0||a>3)throw new ArgumentException("Incomplete route");
            return new[]{"전문성을 쌓은 삶","일과 생활을 함께 지킨 삶","가게를 키운 삶","단골과 함께한 작은 가게","연구를 이어간 삶","배움을 현장으로 옮긴 삶"}[route*2+(a>=2?0:1)];
        }
        public static bool GoalMet(Player p)
        {return p.goal==0?p.money>=90:p.goal==1?p.happiness>=70&&p.relations>=60:p.money>=40&&p.health>=60&&p.knowledge>=50&&p.happiness>=50&&p.relations>=50;}
    }
}
