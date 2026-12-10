using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 사건 화면의 배치와 장식만 담당합니다. 선택 결과와 타이머는 기존 게임 규칙을 사용합니다.
public partial class IFLifeApp {
    Texture2D eventReference;
    readonly Rect[] eventIcons={new Rect(1111,21,27,29),new Rect(1263,22,32,27),new Rect(1398,19,31,30),new Rect(1491,21,31,29),new Rect(81,94,32,24),new Rect(350,92,32,27),new Rect(893,92,32,28),new Rect(1153,92,35,28),new Rect(1430,92,32,28),new Rect(1257,654,30,31),new Rect(1218,851,36,35),new Rect(1442,847,36,39),new Rect(1358,408,39,33),new Rect(1344,522,38,35),new Rect(65,864,26,27),new Rect(166,864,27,27),new Rect(264,861,29,28),new Rect(365,864,27,27),new Rect(465,861,29,29),new Rect(977,695,30,28),new Rect(684,16,29,32),new Rect(31,8,28,48)};
    void EventIcon(int id,Rect target){if(eventReference==null)eventReference=Resources.Load<Texture2D>("Events/event-reference");if(eventReference!=null)Crop(target,eventReference,eventIcons[Mathf.Clamp(id,0,eventIcons.Length-1)]);}
    bool EventAction(Rect r,string text,int icon,bool primary=false,bool enabled=true){
        bool hit=Button(r,"",primary,enabled);
        EventIcon(icon,new Rect(r.x+12,r.y+(r.height-25)/2,27,25));
        int size=r.height>48?23:r.width>320?21:16;
        OneLine(new Rect(r.x+44,r.y+3,r.width-51,r.height-6),text,size,enabled?cream:faint,true,TextAnchor.MiddleCenter);
        return hit;
    }

    int TurnSeconds {get{return Mathf.Max(0,Mathf.CeilToInt(game.s.remaining));}}

    void TopBar(){
        Fill(new Rect(0,0,1600,65),navy);
        Brand(new Rect(47,5,166,47),true);
        EventIcon(21,new Rect(25,9,26,43));
        Txt(new Rect(240,23,310,23),"CHOOSE · EXPERIENCE · LOOK BACK",12,gold);
        if(started&&game.s.players.Count>0){
            var s=game.s;
            string status=s.phase=="ending"?"게임 종료":
                s.phase=="lobby"?"대기실":
                s.phase=="social"?"모두의 차례 · 공동 활동":
                s.phase=="social-result"?"공동 활동 결과":
                (network&&MyTurn?"내 차례":game.Current.name+"의 차례")+" · "+TurnActionLabel();
            if(s.freeStageNavigation&&s.running)status+=" · 자유 진행";
            Frame(new Rect(572,4,455,54));
            EventIcon(20,new Rect(606,14,27,30));
            OneLine(new Rect(644,12,372,35),status,27,cream,true,TextAnchor.MiddleCenter);
        }
        if(EventAction(new Rect(1053,12,134,39),"아이템 카드",0))inventoryOpen=true;
        if(EventAction(new Rect(1197,12,119,39),"게임 안내",1)){rulesPage=0;helpOpen=true;}
        if(EventAction(new Rect(1327,12,81,39),"설정",2)){practicePickerOpen=false;settings=true;}
        if(EventAction(new Rect(1418,12,164,39),"메인 메뉴",3)){
            GUI.FocusControl(null);
            RequestReturnHome();
        }
        Fill(new Rect(0,64,1600,1),gold*.6f);
    }

    string TurnActionLabel(){
        if(DiceVisible)return "주사위 결과";
        if(BoardMoving)return "이동 중";
        switch(game.s.phase){
            case "roll":return "주사위";
            case "choice":return "이야기 선택";
            case "result":return "선택 확인";
            case "reward":return "가방 정리";
            case "career":return "직업 선택";
            case "navigation-route":return "진로 선택";
            case "roulette":return "전환점 추첨";
            case "roulette-result":return "전환점 확인";
            case "growth":return "마지막 성장";
            case "review":return "회고";
            default:return "진행 중";
        }
    }

    void DrawEventHeader(float x,float w){
        var s=game.s;
        var player=game.Current;
        bool social=s.phase=="social"||s.phase=="social-result";
        string actor=social?"함께하는 도시":network&&MyTurn?"내 차례":player.name+"의 차례";
        string context=social?(s.phase=="social-result"?"모임 정산":"공동 투표"):
            (player.boardComplete?"완주":player.position+"번 "+BoardLayout.Names[BoardLayout.Index(player.position)]);
        if(!social&&network&&!MyTurn)context+=" · 대기 중";
        Frame(new Rect(1152,149,423,54));
        EventIcon(1,new Rect(x+10,162,25,25));
        OneLine(new Rect(x+46,150,w-140,28),actor,22,cream,true);
        OneLine(new Rect(x+46,177,w-52,23),context,17,faint);
        if(s.phase!="rolling"&&s.running)
            OneLine(new Rect(x+w-85,152,76,25),TurnSeconds+"초",20,gold,true,TextAnchor.MiddleRight);
    }

    void StageBar(){
        for(int i=0;i<LifeGame.Stages.Length;i++){
            float x=30+i*258;
            bool active=BoardPositionStage==i;
            Frame(new Rect(x,78,246,46),false,active);
            EventIcon(i==0?4:i<3?5:i==3?6:i==4?7:8,new Rect(x+17,90,29,25));
            OneLine(new Rect(x+51,87,185,29),(i+1)+"단계  "+LifeGame.Stages[i],18,cream,active,TextAnchor.MiddleCenter);
        }
    }

    void DecisionClock(float x,float y,float width,string text,float duration){
        EventIcon(9,new Rect(x+9,y+3,25,25));
        OneLine(new Rect(x+43,y,width-47,31),TurnSeconds+"초 · "+text,19,ink,true);
        Frame(new Rect(x+5,y+33,width-10,14),true);
        Fill(new Rect(x+8,y+36,(width-16)*Mathf.Clamp01(game.s.remaining/duration),8),new Color(.80f,.51f,.13f));
    }

    void EventScreen(){
        var s=game.s;
        if(s.phase=="result"){ResultScreen();return;}
        float x=1161,w=402;
        Frame(new Rect(1140,138,448,576),true);
        DrawEventHeader(x,w);
        if(s.phase=="social"){EventSocial(x,w);return;}
        if(s.phase=="social-result"){EventSocialResult(x,w);return;}
        if(s.phase=="reward"){EventReward(x,w);return;}
        if(s.phase=="roll"||s.phase=="rolling"){
            Txt(new Rect(x,229,w,49),"어떤 하루가 기다릴까요?",27,ink,true,TextAnchor.MiddleCenter);
            string rollGuide=s.positionProgress&&game.Current.positionRolls==0
                ?"주사위 눈만큼 1~6칸 이동합니다.\n이동한 뒤 새 이야기를 선택하세요."
                :game.Current.growthFinishRound>0
                    ?"성장도 100 도달 라운드는 기록했습니다.\n남은 선택은 내 목표와 엔딩에 이어집니다."
                    :"주사위 눈만큼 이동합니다.\n도착한 칸이나 새 단계에서 이야기가 열립니다.";
            Txt(new Rect(x+13,294,w-26,70),rollGuide,20,ink,false,TextAnchor.MiddleCenter);
            GoldDice(s.singleDie?new Rect(x+50,347,302,172):new Rect(x+102,370,198,141));
            bool ready=MyTurn&&s.phase=="roll";
            string rollLabel=MyTurn?(s.singleDie?"주사위 굴리기":"주사위 두 개 굴리기"):"친구의 주사위 굴림 대기";
            if(EventAction(new Rect(x,540,w,58),rollLabel,4,true,ready))Send("roll");
            if(s.phase=="roll")DecisionClock(x,622,w,"시간이 지나면 자동으로 굴립니다",20f);
            return;
        }

        var card=game.content.Get(s.card);
        var player=game.Current;
        string context=s.positionPrelude&&card.id=="B01"?"첫 차례 · 이야기를 고른 뒤 주사위":
            card.id.StartsWith("J_",StringComparison.Ordinal)?"직업 이야기":
            !string.IsNullOrEmpty(card.cause)?"첫 방학에서 이어진 이야기":
            s.round==1?"단계 주요 사건":
            "도착 칸 · "+BoardLayout.Names[BoardLayout.Index(game.Current.position)];
        if(s.positionProgress&&card.id.Length==4&&card.id[0]=='G'&&int.TryParse(card.id.Substring(1),out int tileCard)&&
            tileCard>=100&&tileCard<100+BoardLayout.Count){
            int tile=tileCard-100;
            string label=s.positionLanding&&tile==game.Current.position?"도착 칸":"이전 도착 칸";
            context=label+" · "+BoardLayout.Names[tile];
        }
        if(card.id=="B02")context="2단계 진로 준비 · 진로 선택";
        if(card.id=="B12")context="마지막 칸 · 회고 주제 선택";
        if(card.id=="G102")context="개인 사건 · 동아리 활동 칸";
        OneLine(new Rect(x+9,205,w-18,26),context,18,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,234,w,42),card.title,29,navy,true,TextAnchor.MiddleCenter);
        Rule(x+51,278,w-102);
        string story=game.ChoiceStoryContext(player,card);
        if(string.IsNullOrEmpty(story))
            Txt(new Rect(x+9,294,w-18,73),card.description,21,ink);
        else{
            Txt(new Rect(x+9,289,w-18,49),card.description,20,ink);
            Txt(new Rect(x+9,340,w-18,47),story,17,new Color(.36f,.25f,.14f),true);
        }
        int count=card.choices.Length;
        float gap=count>2?84:113,y=382;
        for(int i=0;i<count;i++){
            var choice=card.choices[i];
            bool affordable=game.Affordable(player,choice,s.discount);
            float buttonHeight=count>2?33:48;
            Frame(new Rect(x,y,w,gap-2),true);
            if(EventAction(new Rect(x+3,y+3,w-6,buttonHeight),choice.text,i==0?12:13,false,MyTurn&&affordable))Send("choose",i);
            float effectY=y+buttonHeight+3;
            string effect=game.PreviewChoiceEffect(player,choice,s.discount);
            string goal="";
            if(affordable){
                var projected=game.PreviewChoiceStats(player,choice,s.discount);
                goal=LifeGame.GoalChoiceProgress(player,projected);
                if(LifeGame.Growth(player)==100&&choice.item<0&&string.IsNullOrEmpty(choice.route)&&
                    choice.delta.Any(change=>change>0)&&projected.SequenceEqual(player.stats))
                    effect="성장 한도에 도달해 변화 없음";
            }
            OneLine(new Rect(x+8,effectY,w-16,24),effect,18,ink,true,TextAnchor.MiddleCenter);
            if(!string.IsNullOrEmpty(goal))
                OneLine(new Rect(x+8,effectY+21,w-16,24),goal,17,new Color(.14f,.30f,.22f),true,TextAnchor.MiddleCenter);
            y+=gap;
        }
        int defaultIndex=game.DefaultChoiceIndex(card);
        string timeoutAction=defaultIndex>=0?"자동 선택 · "+card.choices[defaultIndex].text:"자동으로 이야기를 넘깁니다";
        DecisionClock(x,644,w,timeoutAction,20f);
    }

    void PlayerStrip(){
        var s=game.s;
        int count=s.players.Count;
        int detailedCount=network&&me!=s.turn?2:1;
        float detailedWidth=count<=2?1114f/count:count==3?397f:330f;
        float summaryWidth=count<=2?detailedWidth:(1114-detailedWidth*detailedCount)/(count-detailedCount);
        float x=16;
        const float top=740,height=142,badge=53;
        for(int i=0;i<count;i++){
            var p=s.players[i];
            bool active=s.turn==i&&s.phase!="social"&&s.phase!="social-result";
            bool detailed=count<=2||s.turn==i||network&&i==me;
            float width=detailed?detailedWidth:summaryWidth;
            Frame(new Rect(x,top,width-10,height),false,active);
            DrawCharacterPortrait(new Rect(x+13,top+13,badge,badge),p.avatar,CharacterStageFor(p));
            float textX=x+badge+25;
            string status=p.boardComplete?"은퇴 · 완주":!p.connected?"연결 끊김":active?"현재 차례":network&&i==me?"내 인생":"";
            if(Button(new Rect(x+width-70,top+11,53,32),"보기"))inspectedPlayer=i;
            OneLine(new Rect(textX,top+8,x+width-74-textX,31),p.name,21,cream,true);
            string growth="성장 "+LifeGame.Growth(p)+"/100";
            OneLine(new Rect(textX,top+40,x+width-24-textX,24),growth+(string.IsNullOrEmpty(status)?"":" · "+status),17,gold,true);
            Fill(new Rect(x+15,top+73,width-40,1),gold*.65f);
            if(detailed){
                OneLine(new Rect(x+15,top+76,width-40,21),LifeGame.GoalProgress(p),16,cream,true);
                float unit=(width-30)/5;
                for(int j=0;j<5;j++){
                    float sx=x+13+j*unit;
                    EventIcon(14+j,new Rect(sx,top+101,22,22));
                    OneLine(new Rect(sx+23,top+98,unit-26,29),p.stats[j].ToString(),18,cream,true);
                }
            }else{
                string detail=p.boardComplete?"엔딩 준비 중":game.CareerOf(p)?.name??(string.IsNullOrEmpty(p.route)?"진로 미정":p.route);
                OneLine(new Rect(x+16,top+79,width-37,30),detail,18,cream);
            }
            x+=width;
        }
    }

    void EventSocial(float x,float w){
        var s=game.s;
        var card=game.content.Get(s.card);
        const int minimumGroupSize=2;
        int joined=s.votes.Count(vote=>vote==0);
        int ready=s.players.Select((player,index)=>s.votes[index]>=0||!player.connected).Count(value=>value);
        OneLine(new Rect(x,206,w,42),card.title,28,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,253,w,28),"선택 "+ready+"/"+s.players.Count+" · 참여 "+joined+"명",20,ink,true,TextAnchor.MiddleCenter);
        string group=joined==0?"두 명부터 관계 보너스":joined==1?"한 명 더 참여하면 관계 보너스":"함께 참여한 사람에게 관계 최대 +3";
        OneLine(new Rect(x+5,283,w-10,25),group,18,muted,true,TextAnchor.MiddleCenter);
        float half=w/2-4;
        for(int i=0;i<s.players.Count;i++){
            var p=s.players[i];
            float y=318+i*74;
            int vote=s.votes[i];
            bool mine=network&&i==me;
            string status=vote<0?(p.connected?"미선택":"연결 종료 · 자동 휴식"):vote==0?"참여":"휴식";
            OneLine(new Rect(x+5,y,w-10,23),p.name+(mine?" · 나":"")+" · "+status,18,ink,true);
            bool editable=(!network||mine)&&p.connected;
            bool canJoin=game.Affordable(p,card.choices[0]);
            bool getsBonus=joined-(vote==0?1:0)+1>=minimumGroupSize;
            float second=x+w-half;
            if(Button(new Rect(x,y+24,half,28),"참여하기",vote==0,editable&&canJoin))Send("vote",0,player:i);
            if(Button(new Rect(second,y+24,half,28),"쉬어가기",vote==1,editable))Send("vote",1,player:i);
            OneLine(new Rect(x+2,y+53,half-4,19),ShortCommunityEffect(game.PreviewCommunityEffect(p,card.choices[0],getsBonus)),16,ink,false,TextAnchor.MiddleCenter);
            OneLine(new Rect(second+2,y+53,half-4,19),ShortCommunityEffect(game.PreviewCommunityEffect(p,card.choices[1])),16,ink,false,TextAnchor.MiddleCenter);
        }
        DecisionClock(x,630,w,"전원 선택 또는 시간 종료 시 정산",15f);
        OneLine(new Rect(x,679,w,26),"버튼 아래는 현재 투표 기준 예상 · 미선택은 휴식",15,ink,false,TextAnchor.MiddleCenter);
    }

    static string ShortCommunityEffect(string effect) {
        return effect.Replace("인간관계","관계").Replace("능력치 변화 없음","변화 없음");
    }

    void EventSocialResult(float x,float w) {
        var s=game.s;
        var card=game.content.Get(s.card);
        OneLine(new Rect(x,207,w,42),card.title,28,ink,true,TextAnchor.MiddleCenter);
        string participants=string.Join(" · ",s.communityParticipants.Select(i=>s.players[i].name));
        string summary=s.communityParticipants.Length==0?"모두 쉬어 갔습니다.":
            s.communityParticipants.Length==1?participants+" · 혼자 참여":participants+" · 함께 참여";
        Txt(new Rect(x+8,252,w-16,60),summary,19,ink,true,TextAnchor.MiddleCenter);
        for(int i=0;i<s.communityOutcomes.Length;i++){
            var p=s.players[i];
            var outcome=s.communityOutcomes[i];
            float y=324+i*71;
            Frame(new Rect(x,y,w,64),true);
            string choice=outcome.joined?"참여":outcome.automaticRest?"자동 휴식":"휴식";
            OneLine(new Rect(x+12,y+5,w-24,26),p.name+(network&&i==me?" · 나":"")+" · "+choice,19,ink,true);
            OneLine(new Rect(x+12,y+32,w-24,24),outcome.effect,18,ink);
        }
        DecisionClock(x,637,w,"모임 결과를 기록한 뒤 다음 차례",LifeGame.SocialResultDuration);
    }
    void EventReward(float x,float w){
        OneLine(new Rect(x,223,w,43),"새 보상 · "+LifeGame.ItemNames[Mathf.Clamp(game.pendingItem,0,5)],23,ink,true,TextAnchor.MiddleCenter);
        Txt(new Rect(x+10,296,w-20,70),"가방이 가득 찼습니다.\n교체할 카드를 고르세요.",18,ink,false,TextAnchor.MiddleCenter);
        for(int i=0;i<game.Current.items.Count;i++)if(Button(new Rect(x,389+i*58,w,47),LifeGame.ItemNames[game.Current.items[i]],false,MyTurn))Send("reward",i);
        if(Button(new Rect(x,573,w,49),"새 보상은 받지 않기",true,MyTurn))Send("reward",-1);
        DecisionClock(x,646,w,"미선택 시 새 보상을 받지 않습니다",20f);
    }
}
}





