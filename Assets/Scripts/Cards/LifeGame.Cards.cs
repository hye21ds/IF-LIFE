using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// Cards 기능의 게임 규칙
public partial class LifeGame {
    const int CareerFollowThroughBonus=2;
    public const float ChoiceRewardSeconds=20f;
    public const string BoardItemEventCard="G206";
    public const int BoardItemEventFrequency=4;
    const int BoardPenaltyCardCount=6;

    public string Major(Player p) {
        if(s.stage>=2&&s.stage<=4&&!string.IsNullOrEmpty(p.careerId))return "J_"+p.careerId+"_"+s.stage;
        if(s.stage==0)return "B01";if(s.stage==1)return "B02";if(s.stage==5)return "B12";
        int start=p.route=="취업"?3:p.route=="창업"?6:9;return "B"+(start+s.stage-2).ToString("00");
    }

    public string General(Player p) {
        if(!BoardLayout.IsWarning(p.position))return BoardLayout.CardId(p.position);
        bool mixedEvents=s.positionProgress&&UsesCoordinatedFinale;
        int draw=rng.Next(BoardPenaltyCardCount*(mixedEvents?BoardItemEventFrequency:1));
        if(mixedEvents&&draw<BoardPenaltyCardCount)return BoardItemEventCard;
        return "G"+(200+draw%BoardPenaltyCardCount);
    }

    void Open(string id) {
        s.choiceResultPending=false;
        s.negativeCard="";
        s.card=id;
        s.phase="choice";
        s.remaining=20;
        var card=content.Get(id);
        if(card.kind=="negative")ApplyNegativeEvent();
        else if(id==BoardItemEventCard)Choose(rng.Next(card.choices.Length));
    }

    static int ChoiceMoneyDelta(Choice choice,bool discount) {
        int money=choice.delta[0];
        return money<0&&discount?Math.Min(0,money+5):money;
    }

    static int[] ChoiceDelta(Choice choice,bool discount) {
        if(!discount)return choice.delta;
        var delta=(int[])choice.delta.Clone();
        delta[0]=ChoiceMoneyDelta(choice,true);
        return delta;
    }

    static History PreviousCareerChoice(Player player,Card card) {
        if(card==null||card.careerLeadIns==null||card.stage<3||string.IsNullOrEmpty(player.careerId))return null;
        string careerPrefix="J_"+player.careerId+"_";
        if(card.id!=careerPrefix+card.stage)return null;
        string previousCard=careerPrefix+(card.stage-1);
        return player.history.LastOrDefault(entry=>entry!=null&&entry.card==previousCard&&
            entry.index>=0&&entry.index<card.careerLeadIns.Length);
    }

    public string ChoiceStoryContext(Player player,Card card) {
        var previous=PreviousCareerChoice(player,card);
        if(previous!=null)
            return "이전 선택 · "+previous.choice+"\n"+card.careerLeadIns[previous.index];
        string project=ProjectStoryContext(player,card);
        if(project.Length>0)return project;
        return card.cause=="B01"&&!string.IsNullOrEmpty(player.vacation)?"첫 여름방학의 선택 · "+player.vacation:"";
    }

    static int[] ChoiceDelta(Player player,Card card,Choice choice,int index,bool discount) {
        var delta=ChoiceDelta(choice,discount);
        int stat=choice.careerFollowStat;
        if(index<0||stat<0||stat>=delta.Length||PreviousCareerChoice(player,card)?.index!=index)return delta;
        if(!discount)delta=(int[])delta.Clone();
        delta[stat]+=CareerFollowThroughBonus;
        return delta;
    }

    int[] PreviewChoiceDelta(Player player,Choice choice,bool discount) {
        var card=(s.phase=="choice"||s.phase=="retirement")&&!string.IsNullOrEmpty(s.card)?content.Get(s.card):null;
        int index=card==null?-1:Array.IndexOf(card.choices,choice);
        return ChoiceDelta(player,card,choice,index,discount);
    }

    static string FormatEffect(int[] delta,int item=-1,string route=null) {
        var effects=new List<string>();
        for(int i=0;i<delta.Length;i++) {
            int value=delta[i];
            if(value!=0)effects.Add(StatNames[i]+" "+(value>0?"+":"")+value);
        }
        if(item>=0)effects.Add(ItemNames[item]+" 1개");
        if(!string.IsNullOrEmpty(route))effects.Add("진로 확정");
        return effects.Count==0?"능력치 변화 없음":string.Join(" · ",effects);
    }

    public static string Effect(Choice choice,bool discount=false) {
        return FormatEffect(ChoiceDelta(choice,discount),choice.item,choice.route);
    }

    public bool Affordable(Player player,Choice choice,bool discount=false) {
        return player.stats[0]>=Math.Max(0,-ChoiceMoneyDelta(choice,discount));
    }

    static int[] ActualDelta(Player player,int[] delta,int[] followup=null) {
        var after=(int[])player.stats.Clone();
        ApplyToStats(after,delta);
        if(followup!=null)ApplyToStats(after,followup);
        for(int i=0;i<after.Length;i++)after[i]-=player.stats[i];
        return after;
    }

    public string PreviewChoiceEffect(Player player,Choice choice,bool discount=false) {
        if(!Affordable(player,choice,discount))return "돈 "+(-ChoiceMoneyDelta(choice,discount))+" 필요";
        return FormatEffect(ActualDelta(player,PreviewChoiceDelta(player,choice,discount)),choice.item,choice.route);
    }

    public int[] PreviewChoiceStats(Player player,Choice choice,bool discount=false) {
        var stats=(int[])player.stats.Clone();
        if(Affordable(player,choice,discount))ApplyToStats(stats,PreviewChoiceDelta(player,choice,discount));
        return stats;
    }

    static readonly int[] CommunityRelationBonus={0,0,0,0,3};

    public string PreviewCommunityEffect(Player player,Choice choice,bool relationBonus=false) {
        if(!Affordable(player,choice))return "돈 "+(-ChoiceMoneyDelta(choice,false))+" 필요";
        return FormatEffect(ActualDelta(player,choice.delta,relationBonus?CommunityRelationBonus:null));
    }

    public static int ItemStat(int item){return item==4?0:item+1;}
    public static int ItemGrowthGain(Player player)=>Math.Min(10,Math.Max(0,100-Growth(player)));

    public string PreviewItemEffect(Player player,int item) {
        if(item==5)return "유료 선택 비용 최대 5 감소";
        return StatNames[ItemStat(item)]+" +"+ItemGrowthGain(player);
    }

    public bool HasBasicItemExchangeNeed(Player player,int item){
        if(player==null||item<0||item>=5||!UsesGoalRanking||HasGoalScore(player))return false;
        int target=ItemStat(item);
        return player.stats[target]<RequiredStats(player)[target];
    }

    public int[] PreviewItemExchange(Player player,int item,int donor){
        if(!HasBasicItemExchangeNeed(player,item)||player.itemExchangeUsed||!player.items.Contains(item)||Growth(player)!=100)
            return null;
        int target=ItemStat(item);
        if(donor<0||donor>=StatNames.Length||donor==target)return null;

        var basic=RequiredStats(player);
        int gap=basic[target]-player.stats[target];
        int surplus=player.stats[donor]-basic[donor];
        int amount=Math.Min(3,Math.Min(gap,surplus));
        if(amount<=0)return null;

        var projected=(int[])player.stats.Clone();
        projected[donor]-=amount;
        projected[target]+=amount;
        return projected;
    }

    public bool ReceiveItemExchange(int index,string request){
        if(request==null||request.Length!=3||request[1]!=':')return false;
        return UseItemExchange(index,request[2]-'0',request[0]-'0');
    }

    public bool UseItemExchange(int index,int donor,int expectedItem){
        if(!s.running||s.remaining<=0||s.itemUsed||s.itemPopupRemaining>0||
            (s.phase!="roll"&&s.phase!="choice")||s.turn<0||s.turn>=s.players.Count)return false;
        var player=Current;
        if(!player.connected||index<0||index>=player.items.Count||player.items[index]!=expectedItem)return false;
        var projected=PreviewItemExchange(player,expectedItem,donor);
        if(projected==null)return false;

        int target=ItemStat(expectedItem);
        string effect=StatNames[donor]+" "+player.stats[donor]+" → "+projected[donor]+" · "+
            StatNames[target]+" "+player.stats[target]+" → "+projected[target];
        player.stats[donor]=projected[donor];
        player.stats[target]=projected[target];
        player.items.RemoveAt(index);
        player.itemExchangeUsed=true;
        s.itemUsed=true;
        s.discount=false;
        ClearRollReservation(s.turn);
        ShowItemCard(expectedItem,"used",effect);
        Log(player.name+" · "+ItemNames[expectedItem]+" 교환  /  "+effect);
        RecordGrowthRace(ItemNames[expectedItem]+" 교환");
        return true;
    }

    public int DefaultChoiceIndex(Card card)=>DefaultChoiceIndex(card,Current,s.discount);

    public int DefaultChoiceIndex(Card card,Player player,bool discount=false) {
        int preferred=card.defaultChoice;
        if(preferred>=0&&preferred<card.choices.Length&&Affordable(player,card.choices[preferred],discount))return preferred;
        return Array.FindIndex(card.choices,choice=>Affordable(player,choice,discount));
    }

    void ChooseAutomatically() {
        var card=content.Get(s.card);
        int index=DefaultChoiceIndex(card);
        if(index>=0){Choose(index);return;}

        var player=Current;
        const string action="비용이 부족해 이번 이야기를 건너뛰었다";
        string effect="능력치 변화 없음";
        // A missing affordable route must never stop the rest of the match.
        if(card.id=="B02"&&s.positionProgress&&string.IsNullOrEmpty(player.route)){
            player.route=careers.careers[0].route;
            effect="기본 진로 · "+player.route;
        }
        player.history.Add(new History{card=card.id,title=card.title,choice=action,effect=effect,index=-1});
        player.recent=action;
        RecordPositionGoal(card.id);
        s.choiceBefore=(int[])player.stats.Clone();
        s.choiceAfter=(int[])player.stats.Clone();
        s.choiceResultPending=true;
        s.result=action+"\n"+effect;
        s.phase="result";
        s.remaining=ChoiceResultSeconds(card);
        s.discount=false;
        Log(player.name+" · "+action+"  /  "+effect);
    }

    public bool Choose(int index) {
        if(s.phase!="choice")return false;var c=content.Get(s.card);if(index<0||index>=c.choices.Length)return false;var ch=c.choices[index];var p=Current;
        bool disc=s.discount&&ch.delta[0]<0;if(!Affordable(p,ch,disc))return false;
        var delta=ChoiceDelta(p,c,ch,index,disc);if(disc){p.items.Remove(5);s.itemUsed=true;ShowItemCard(5,"used","이번 선택의 돈 비용 "+(ChoiceMoneyDelta(ch,true)-ch.delta[0])+" 감소 · 할인권 1개 소모");}
        var before=(int[])p.stats.Clone();Apply(p,delta);s.choiceBefore=before;s.choiceAfter=(int[])p.stats.Clone();s.choiceResultPending=true;
        var actual=p.stats.Zip(before,(after,old)=>after-old).ToArray();
        if(!string.IsNullOrEmpty(ch.route)){if(p.route!=ch.route){p.careerId="";p.finalEndingId="";p.finalReview=false;}p.route=ch.route;}if(c.id=="B01")p.vacation=ch.record;if(c.id=="B12")p.review=ch.record;
        int num=c.id.StartsWith("B")?int.Parse(c.id.Substring(1)):0;if(num>=3&&num<=11){if(index==0)p.a++;else p.b++;}
        bool discovered=c.id==BoardItemEventCard;
        string action=discovered?ItemNames[ch.item]+" 발견":ch.text;
        string effect=discovered?(p.items.Count<3?"가방에 보관":"교체할 카드 선택"):FormatEffect(actual,ch.item,ch.route);
        p.history.Add(new History{card=c.id,title=c.title,choice=action,effect=effect,index=index,tags=ch.tags,cause=ChoiceStoryContext(p,c)});p.recent=action;
        RecordPositionGoal(c.id);
        Log(p.name+" · "+action+"  /  "+effect);s.result=action+"\n"+effect;s.phase="result";s.remaining=ChoiceResultSeconds(c);s.discount=false;
        if(ch.item>=0)Reward(p,ch.item);if(s.positionProgress&&(c.id=="B02"||c.id.StartsWith("J_")&&c.id.EndsWith("_3")))Reward(p,rng.Next(4));
        if(ShowsChoiceAndRewardTogether)s.remaining=ChoiceRewardSeconds;
        RecordGrowthRace(c.title);return true;
    }

    bool ShortLanChoiceFeedback(string cardId)=>UsesQuickBoardPacing(s,s.turn)&&!s.sequentialFinale&&
        cardId!="B01"&&cardId!="B02"&&cardId!="B12"&&cardId!=LastBoardStory;

    public bool ShowsChoiceAndRewardTogether=>s.phase=="result"&&s.choiceResultPending&&pendingItem>=0&&
        (s.card==BoardItemEventCard||ShortLanChoiceFeedback(s.card));

    float ChoiceResultSeconds(Card card){
        if(card.id=="B01")return 12f;
        if(UsesQuickBoardPacing(s,s.turn)&&card.kind=="general"&&card.id.StartsWith("G1",StringComparison.Ordinal)&&
            card.id!=LastBoardStory)return 3f;
        return ShortLanChoiceFeedback(card.id)?4f:8f;
    }
    public bool ConfirmChoiceResult(){
        if(s.phase!="result"||!s.choiceResultPending)return false;
        bool sharedDeadline=ShowsChoiceAndRewardTogether;
        s.choiceResultPending=false;
        if(pendingItem>=0){if(!sharedDeadline)s.remaining=ChoiceRewardSeconds;return true;}
        Next();
        return true;
    }
    void Reward(Player p,int item){if(p.items.Count<3)p.items.Add(item);else{s.pendingPlayer=p.name;s.result+="\n가방이 가득 찼습니다. 새 보상을 받으려면 하나를 교체하세요.";pendingItem=item;}}

    public void ResolveReward(int discard)
    {
        if (pendingItem < 0 || (s.phase != "reward" && s.phase != "result") ||
            s.turn < 0 || s.turn >= s.players.Count)
            return;

        // The turn stays with the recipient while the reward is pending.
        var items = Current.items;
        if (discard < -1 || discard >= items.Count)
            return;
        if (discard >= 0)
        {
            items.RemoveAt(discard);
            items.Add(pendingItem);
        }
        if (ShowsChoiceAndRewardTogether)
            s.choiceResultPending = false;
        pendingItem = -1;
        s.pendingPlayer = "";
        if (s.phase == "reward")
            NextStageReward();
        else if (!s.choiceResultPending)
            Next();
    }

    public bool UseItem(int index) {
        if((s.phase!="roll"&&s.phase!="choice")||s.itemUsed||index<0||index>=Current.items.Count)return false;
        int it=Current.items[index];if(it==5){if(s.phase!="choice"||!content.Get(s.card).choices.Any(c=>c.delta[0]<0))return false;s.discount=!s.discount;if(s.discount)ShowItemCard(5,"prepared","유료 선택의 돈 비용 최대 5 감소\n선택을 확정하면 카드가 소모됩니다.");return true;}
        int gain=ItemGrowthGain(Current);
        if(gain==0)return false;
        int stat=ItemStat(it),before=Current.stats[stat];
        Current.stats[stat]+=gain;
        ClearRollReservation(s.turn);
        ShowItemCard(it,"used",StatNames[stat]+" +"+gain+" · "+before+" → "+Current.stats[stat]);Current.items.RemoveAt(index);s.itemUsed=true;s.discount=false;Log(Current.name+" · "+ItemNames[it]+" 사용");RecordGrowthRace(ItemNames[it]+" 사용");return true;
    }
}
}
