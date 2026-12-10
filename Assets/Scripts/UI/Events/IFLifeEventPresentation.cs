using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 사건 화면의 배치와 장식만 담당합니다. 선택 결과와 타이머는 기존 게임 규칙을 사용합니다.
public partial class IFLifeApp {
    Texture2D eventReference;
    readonly int[] observedGrowthFinish=new int[4];
    string growthMilestoneNames="";
    float growthMilestoneDetected=-1,growthMilestoneStarted=-1;
    bool choiceDetailsShown;
    int choiceDetailsSerial=-1,choiceDetailsSeat=-1;
    string choiceDetailsCard;
    readonly Rect[] eventIcons={new Rect(1111,21,27,29),new Rect(1263,22,32,27),new Rect(1398,19,31,30),new Rect(1491,21,31,29),new Rect(81,94,32,24),new Rect(350,92,32,27),new Rect(893,92,32,28),new Rect(1153,92,35,28),new Rect(1430,92,32,28),new Rect(1257,654,30,31),new Rect(1218,851,36,35),new Rect(1442,847,36,39),new Rect(1358,408,39,33),new Rect(1344,522,38,35),new Rect(65,864,26,27),new Rect(166,864,27,27),new Rect(264,861,29,28),new Rect(365,864,27,27),new Rect(465,861,29,29),new Rect(977,695,30,28),new Rect(684,16,29,32),new Rect(31,8,28,48)};
    void EventIcon(int id,Rect target){if(eventReference==null)eventReference=Resources.Load<Texture2D>("Events/event-reference");if(eventReference!=null)Crop(target,eventReference,eventIcons[Mathf.Clamp(id,0,eventIcons.Length-1)]);}
    bool EventAction(Rect r,string text,int icon,bool primary=false,bool enabled=true){
        bool hit=Button(r,"",primary,enabled);
        EventIcon(icon,new Rect(r.x+12,r.y+(r.height-25)/2,27,25));
        int size=r.height>48?23:r.width>320?21:16;
        OneLine(new Rect(r.x+44,r.y+3,r.width-51,r.height-6),text,size,enabled?cream:faint,true,TextAnchor.MiddleCenter);
        return hit;
    }

    bool MyReservedRoll=>network&&MyTurn&&game.s.phase=="roll"&&game.HasRollReservation(me);
    int TurnSeconds=>Mathf.Max(0,Mathf.CeilToInt(MyReservedRoll?game.RollReservationSecondsLeft:game.s.remaining));
    bool ChoosingFirstVacation=>game.s.positionPrelude&&game.s.card=="B01"&&game.s.phase=="choice";

    void TopBar(){
        Fill(new Rect(0,0,1600,65),navy);
        Brand(new Rect(47,5,166,47),true);
        EventIcon(21,new Rect(25,9,26,43));
        if(CanUseDevelopmentTools)DrawDevelopmentShortcut(new Rect(227,12,228,40));
        else Txt(new Rect(240,23,310,23),"CHOOSE · EXPERIENCE · LOOK BACK",12,gold);
        if(started&&game.s.players.Count>0){
            var s=game.s;
            string status=s.phase=="ending"?(EndingCeremonyVisible?"이번 판 결과":"게임 종료"):
                s.phase=="lobby"?"대기실":
                s.phase=="retirement"?"모두의 차례 · 노후 설계":
                game.FestivalActive?(s.phase=="social"?"모두의 차례 · 문화제 준비":"동네 문화제 · 결과"):
                s.phase=="social"?"모두의 차례 · 공동 활동":
                s.phase=="social-result"?"공동 활동 결과":
                (network&&MyTurn?"내 차례":game.Current.name+"의 차례")+" · "+TurnActionLabel();
            if(s.freeStageNavigation&&s.running)status+=" · 자유 진행";
            Frame(new Rect(572,4,455,54));
            EventIcon(20,new Rect(606,14,27,30));
            OneLine(new Rect(644,12,372,35),status,27,cream,true,TextAnchor.MiddleCenter);
        }
        if(!started||game.s.phase!="ending"){
            if(EventAction(new Rect(1053,12,134,39),"아이템 카드",0))inventoryOpen=true;
            if(EventAction(new Rect(1197,12,119,39),"게임 안내",1)){rulesPage=0;helpOpen=true;}
        }
        if(EventAction(new Rect(1327,12,81,39),"설정",2)){practicePickerOpen=false;settings=true;}
        if(EventAction(new Rect(1418,12,164,39),"메인 메뉴",3)){
            GUI.FocusControl(null);
            RequestReturnHome();
        }
        Fill(new Rect(0,64,1600,1),gold*.6f);
    }

    string TurnActionLabel(){
        if(DiceVisible)return game.s.phase=="rolling"?"주사위 굴리기":"주사위 결과";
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
            case "retirement":return "노후 설계";
            case "growth":return "마지막 성장";
            case "review":return "회고";
            default:return "진행 중";
        }
    }

    void DrawEventHeader(float x,float w){
        var s=game.s;
        var player=game.Current;
        bool social=s.phase=="social"||s.phase=="social-result";
        bool project=s.phase=="choice"&&LifeGame.IsProjectStory(s.card);
        string actor=social?"함께하는 도시":s.phase=="reward"?"보상 받기":project?"프로젝트":"현재 위치";
        string context=social?(s.phase=="social-result"?"모임 결과":"함께 고르기"):
            (player.boardComplete?"완주 준비":player.position+"번 · "+BoardLayout.Names[BoardLayout.Index(player.position)]);
        if(ChoosingFirstVacation)context="대학생활 · 시작 칸";
        if(!social&&network&&!MyTurn)context+=" · 관전";
        Frame(new Rect(1152,149,423,54));
        EventIcon(1,new Rect(x+10,162,25,25));
        OneLine(new Rect(x+46,150,w-140,28),actor,22,cream,true);
        OneLine(new Rect(x+46,177,w-52,23),context,17,faint);
        if(s.phase!="rolling"&&s.running)
            OneLine(new Rect(x+w-85,152,76,25),TurnSeconds+"초",20,
                TurnSeconds<=5?new Color(1f,.72f,.57f):gold,true,TextAnchor.MiddleRight);
    }

    void StageBar(){
        bool opening=ChoosingFirstVacation&&!boardOnly;
        for(int i=0;i<LifeGame.Stages.Length;i++){
            float x=30+i*258;
            bool active=BoardPositionStage==i;
            if(opening&&!active){
                OneLine(new Rect(x,87,246,29),(i+1)+"단계",17,faint,false,TextAnchor.MiddleCenter);
                continue;
            }
            Frame(new Rect(x,78,246,46),false,active);
            EventIcon(i==0?4:i<3?5:i==3?6:i==4?7:8,new Rect(x+17,90,29,25));
            OneLine(new Rect(x+51,87,185,29),(i+1)+"단계  "+LifeGame.Stages[i],18,active?cream:faint,active,TextAnchor.MiddleCenter);
            if(active)Fill(new Rect(x+17,120,210,2),gold*.7f);
        }
    }

    void DecisionClock(float x,float y,float width,string text,float duration){
        EventIcon(9,new Rect(x+9,y+3,25,25));
        OneLine(new Rect(x+43,y,width-47,31),TurnSeconds+"초 · "+text,19,ink,true);
        DecisionProgress(x,y+33,width,duration);
    }

    void DecisionProgress(float x,float y,float width,float duration){
        Frame(new Rect(x+5,y,width-10,14),true);
        Fill(new Rect(x+8,y+3,(width-16)*Mathf.Clamp01(game.s.remaining/duration),8),new Color(.80f,.51f,.13f));
    }

    void EventScreen(){
        var s=game.s;
        if(s.phase!="choice")choiceDetailsShown=false;
        if(s.phase=="result"){ResultScreen();return;}
        float x=1161,w=402;
        Frame(new Rect(1140,138,448,576),true);
        DrawEventHeader(x,w);
        if(s.phase=="social"){EventSocial(x,w);return;}
        if(s.phase=="social-result"){EventSocialResult(x,w);return;}
        if(s.phase=="reward"){EventReward(x,w);return;}
        if(s.phase=="retirement-arrival"){
            OneLine(new Rect(x,244,w,58),"마지막 칸 도착",32,ink,true,TextAnchor.MiddleCenter);
            Txt(new Rect(x+14,326,w-28,94),"남은 이야기를 모두 마쳤습니다.\n전원이 완주하면 문화제를 준비합니다.",22,ink,false,TextAnchor.MiddleCenter);
            return;
        }
        if(s.phase=="roll"||s.phase=="rolling"){
            bool firstMove=s.positionProgress&&game.Current.positionRolls==0;
            if(firstMove)OpeningSteps(x,212,w,1);
            Txt(new Rect(x,firstMove?253:229,w,49),firstMove?"첫 주사위를 굴려요":"주사위를 굴릴 차례",27,ink,true,TextAnchor.MiddleCenter);
            string rollGuide=firstMove
                ?"주사위 눈만큼 이동합니다. 새로 멈춘 칸에서 무엇을 할지 고르세요."
                :game.Current.growthFinishRound>0
                    ?"성장도 100 도달을 기록했어요.\n남은 선택이 내 목표와 엔딩을 바꿉니다."
                    :"주사위 눈만큼 이동합니다.\n도착한 칸이나 새 단계에서 이야기가 열립니다.";
            Txt(new Rect(x+13,firstMove?305:294,w-26,70),rollGuide,20,ink,false,TextAnchor.MiddleCenter);
            GoldDice(s.singleDie?new Rect(x+50,347,302,172):new Rect(x+102,370,198,141));
            bool ready=MyTurn&&s.phase=="roll";
            string rollLabel=MyTurn?(s.singleDie?"주사위 굴리기":"주사위 두 개 굴리기"):"친구의 주사위 굴림 대기";
            if(EventAction(new Rect(x,540,w,58),rollLabel,4,true,ready))Send("roll");
            if(s.phase=="roll"){
                if(MyReservedRoll){
                    EventIcon(9,new Rect(x+9,620,25,25));
                    OneLine(new Rect(x+43,618,w-47,29),TurnSeconds+"초 뒤 예약한 주사위를 굴립니다",19,ink,true);
                    OneLine(new Rect(x+43,651,w-47,30),"시간이 더 필요하면 예약을 취소하세요.",16,muted);
                }else{
                    string waitingHint=network&&game.HasRollReservation(me)?"내 다음 주사위 예약됨":"시간이 지나면 자동으로 굴립니다";
                    DecisionClock(x,622,w,waitingHint,LifeGame.RollDecisionSeconds);
                }
            }
            return;
        }

        var card=game.content.Get(s.card);
        var player=game.Current;
        if(choiceDetailsSerial!=s.serial||choiceDetailsSeat!=s.turn||choiceDetailsCard!=card.id)SetChoiceDetails(false);
        bool firstChoice=ChoosingFirstVacation;
        bool firstArrival=s.positionProgress&&player.positionRolls==1&&s.positionLanding&&s.boardMoveFrom==0;
        bool routeChoice=card.id==LifeGame.ProjectRouteCard;
        bool careerStory=card.id.StartsWith("J_",StringComparison.Ordinal);
        string context=careerStory?"직업 이야기":
            !string.IsNullOrEmpty(card.cause)?"첫 방학에서 이어진 이야기":
            s.round==1?"단계 주요 사건":
            "도착한 칸의 이야기";
        if(s.positionProgress&&card.id.Length==4&&card.id[0]=='G'&&int.TryParse(card.id.Substring(1),out int tileCard)&&
            tileCard>=100&&tileCard<100+BoardLayout.Count){
            int tile=tileCard-100;
            context=s.positionLanding&&tile==game.Current.position?"도착한 칸의 이야기":"이전 칸에서 이어진 이야기";
        }
        if(card.id=="B02")context="2단계 진로 준비 · 진로 선택";
        if(card.id=="B12"||card.id=="G131")context="마지막 칸 · 노후 설계";
        if(routeChoice)context="일반 도착 사건을 대신하는 갈림길";
        else if(LifeGame.IsProjectStory(card.id))context=game.HasReachedBoardEnd(player)
            ?"노후 설계 전 · 프로젝트 마무리":"일반 도착 사건 대신 · 프로젝트 후속";
        if(card.id=="G102")context="개인 사건 · 동아리 활동 칸";
        bool goalFrozen=game.UsesGoalRanking&&player.goalFinishStats?.Length==5;
        if(goalFrozen)context+=" · 목표 "+game.FinalGoalPercentText(player)+" 확정";
        if(firstChoice||firstArrival)OpeningSteps(x,208,w,firstChoice?0:2);
        else OneLine(new Rect(x+9,205,w-18,26),context,18,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,234,w,42),card.title,29,navy,true,TextAnchor.MiddleCenter);
        Rule(x+51,278,w-102);
        string story=game.ChoiceStoryContext(player,card);
        bool showHints=card.id=="B01"||routeChoice;
        if(firstChoice){
            OneLine(new Rect(x+10,288,w-20,28),"내 목표 · "+GoalName(player),19,ink,true);
        }else if(showHints){
            Txt(new Rect(x+10,289,w-20,53),card.description,19,ink);
        }else if(string.IsNullOrEmpty(story)){
            Txt(new Rect(x+9,289,w-18,73),card.description,21,ink);
        }
        else{
            Txt(new Rect(x+9,289,w-18,49),card.description,20,ink);
            Txt(new Rect(x+9,338,w-18,42),story,17,new Color(.36f,.25f,.14f),true);
        }
        bool showGoalImpact=game.UsesGoalRanking?!goalFrozen:!firstChoice&&(!s.positionProgress||s.stage>=2||player.growthFinishRound>0);
        bool atGrowthCap=LifeGame.Growth(player)==100;
        float startY=firstChoice?321:showHints?345:382;
        float gap=firstChoice?106:routeChoice?144:showHints?(card.choices.Length>2?98:126):card.choices.Length>2?84:113;
        int defaultIndex=game.DefaultChoiceIndex(card);
        for(int i=0;i<card.choices.Length;i++){
            var choice=card.choices[i];
            bool affordable=game.Affordable(player,choice,s.discount);
            string effect=game.PreviewChoiceEffect(player,choice,s.discount);
            string outcome=effect,details="";
            int direction=0;
            if(affordable&&(showGoalImpact||atGrowthCap)){
                var projected=game.PreviewChoiceStats(player,choice,s.discount);
                if(atGrowthCap&&choice.item<0&&string.IsNullOrEmpty(choice.route)&&
                    choice.delta.Any(change=>change>0)&&projected.SequenceEqual(player.stats))
                    effect="성장도 100 · 능력치 유지";
                outcome=effect;
                if(showGoalImpact&&game.UsesGoalRanking){
                    string forecast=LifeGame.ChoiceImpactSummary(player,projected,game.UsesStretchGoalRanking,out direction);
                    if(!string.IsNullOrEmpty(forecast)){
                        outcome=forecast;
                        int moneySpent=player.stats[0]-projected[0];
                        if(moneySpent>0&&!forecast.Contains("돈 "))outcome+=" · 돈 -"+moneySpent;
                        if(choice.item>=0)outcome+=" · 카드 +1";
                    }
                    details=GoalChangeLabel(player,projected,includeGoalName:false);
                }else if(showGoalImpact)details=LifeGame.GoalChoiceProgress(player,projected);
            }
            string hint=ChoicePathHint(card,i);
            if(DrawChoiceCard(new Rect(x-6,startY+i*gap,w+12,gap-6),choice.text,effect,outcome,details,hint,direction,affordable,i==defaultIndex,i))Send("choose",i);
        }
        string timeoutAction=defaultIndex>=0?"시간 초과 시 자동 선택":"시간 초과 시 이야기 건너뜀";
        OneLine(new Rect(x+8,646,w-174,29),timeoutAction,17,ink,true);
        if(Button(new Rect(x+w-157,645,151,30),choiceDetailsShown?"선택 요약 보기":"효과 자세히",choiceDetailsShown))
            SetChoiceDetails(!choiceDetailsShown);
        DecisionProgress(x,680,w,20f);
    }

    void SetChoiceDetails(bool show){
        choiceDetailsShown=show;
        choiceDetailsSerial=game.s.serial;
        choiceDetailsSeat=game.s.turn;
        choiceDetailsCard=game.s.card;
    }

    string ChoicePathHint(Card card,int index){
        if(card.id!="B01")return game.ProjectChoiceHint(card,index);
        if(index<0||index>=card.choices.Length)return "";
        string record=card.choices[index].record;
        string followup=record=="근무"?"G05":record=="여행"?"G06":"G04";
        return "이후 기회 · "+game.content.Get(followup).title;
    }

    void OpeningSteps(float x,float y,float width,int active){
        string step=active==0?"방학 선택  ›  다음은 주사위":active==1?"주사위  ›  다음은 도착 칸 선택":"도착 칸에서 선택";
        OneLine(new Rect(x,y,width,29),"첫 차례 "+(active+1)+"/3 · "+step,18,muted,true,TextAnchor.MiddleCenter);
    }

    bool DrawChoiceCard(Rect r,string title,string effect,string outcome,string details,string hint,int direction,bool affordable,bool automatic,int index){
        string control="event.choice."+index;
        bool canClick=GUI.enabled&&MyTurn&&affordable;
        bool highlight=canClick&&(r.Contains(Event.current.mousePosition)||GUI.GetNameOfFocusedControl()==control);
        Frame(r,true);
        if(highlight)Fill(new Rect(r.x+8,r.y+6,r.width-16,r.height-12),new Color(.97f,.86f,.59f,.54f));
        Color stripe=affordable?new Color(.63f,.44f,.18f):new Color(.55f,.31f,.24f);
        Fill(new Rect(r.x+9,r.y+10,3,r.height-20),stripe);

        bool showGoalDetails=choiceDetailsShown&&!string.IsNullOrEmpty(details);
        int hintBreak=hint.IndexOf('\n');
        int hintLines=hintBreak>=0?2:hint.Length>0?1:0;
        float titleHeight=showGoalDetails?27:31;
        float outcomeHeight=showGoalDetails?24:28;
        const float secondaryHeight=22;
        float textTop=r.y+(r.height-titleHeight-outcomeHeight-(hintLines+(showGoalDetails?1:0))*secondaryHeight)/2;
        float outcomeY=textTop+titleHeight;
        OneLine(new Rect(r.x+20,textTop,r.width-47,titleHeight),title,25,affordable?navy:muted,true);
        string headline=!affordable?"비용 부족 · "+effect:choiceDetailsShown?effect:outcome;
        Color headlineColor=!affordable||!choiceDetailsShown&&direction<0?new Color(.54f,.24f,.16f):
            !choiceDetailsShown&&direction>0?new Color(.12f,.34f,.23f):ink;
        OneLine(new Rect(r.x+20,outcomeY,r.width-(automatic?82:39),outcomeHeight),headline,
            choiceDetailsShown?20:23,headlineColor,true);
        if(automatic){
            var badge=new Rect(r.xMax-61,outcomeY+(outcomeHeight-21)/2,46,21);
            Fill(badge,new Color(.89f,.79f,.60f));
            OneLine(badge,"자동",14,ink,true,TextAnchor.MiddleCenter);
        }
        float secondaryY=outcomeY+outcomeHeight;
        if(showGoalDetails){
            OneLine(new Rect(r.x+20,secondaryY,r.width-40,secondaryHeight),details,18,ink);
            secondaryY+=secondaryHeight;
        }
        if(hintLines>0){
            var hintColor=new Color(.34f,.28f,.19f);
            OneLine(new Rect(r.x+20,secondaryY,r.width-40,secondaryHeight),hintBreak>=0?hint.Substring(0,hintBreak):hint,18,hintColor,true);
            if(hintBreak>=0)OneLine(new Rect(r.x+20,secondaryY+secondaryHeight,r.width-40,secondaryHeight),hint.Substring(hintBreak+1),18,hintColor,true);
        }
        if(canClick)OneLine(new Rect(r.xMax-32,textTop,22,29),"›",25,stripe,true,TextAnchor.MiddleCenter);

        bool wasEnabled=GUI.enabled;
        GUI.enabled=canClick;
        GUI.SetNextControlName(control);
        bool picked=GUI.Button(r,new GUIContent("",title+" · "+effect+(!string.IsNullOrEmpty(details)?" · "+details:"")+(hintLines>0?" · "+hint:"")),GUIStyle.none);
        GUI.enabled=wasEnabled;
        if(picked)PlaySound("ui-click",.4f);
        return picked;
    }

    string GoalName(Player player)=>LifeGame.Goals[Mathf.Clamp(player.goal,0,LifeGame.Goals.Length-1)];

    string GoalChangeLabel(Player player,int[] after,int[] before=null,bool includeGoalName=true){
        if(player.goalFinishStats?.Length==5)return PlayerGoalLabel(player);
        string name=includeGoalName?GoalName(player):"목표";
        bool stretch=game.UsesStretchGoalRanking&&LifeGame.GoalMet(player,before??player.stats)&&LifeGame.GoalMet(player,after);
        string current=stretch?LifeGame.StretchGoalPercentText(player,before):LifeGame.GoalPercentText(player,before);
        string next=stretch?LifeGame.StretchGoalPercentText(player,after):LifeGame.GoalPercentText(player,after);
        return name+(stretch?" 심화":"")+" · "+(next==current?next+" 유지":current+" → "+next);
    }

    string PlayerGoalLabel(Player player,bool includeStretch=true){
        if(!game.UsesGoalRanking)return "개인 목표 · "+LifeGame.GoalProgress(player);
        bool frozen=player.goalFinishStats?.Length==5;
        int[] stats=frozen?player.goalFinishStats:player.stats;
        string score=game.FinalGoalPercentText(player);
        if(includeStretch&&game.UsesStretchGoalRanking&&LifeGame.GoalMet(player,stats))
            score+=" · 심화 "+LifeGame.StretchGoalPercentText(player,stats);
        return GoalName(player)+" · "+score+(frozen?" 확정":"");
    }

    void ObserveGrowthMilestones(){
        if(Event.current.type!=EventType.Repaint||qaMode)return;
        if(!started||game.s.phase=="lobby"){
            Array.Clear(observedGrowthFinish,0,observedGrowthFinish.Length);
            growthMilestoneNames="";
            return;
        }
        string newlyReached="";
        for(int i=0;i<game.s.players.Count;i++){
            var player=game.s.players[i];
            if(player.growthFinishStep>0&&observedGrowthFinish[i]==0)
                newlyReached+=(newlyReached.Length==0?"":" · ")+player.name;
            observedGrowthFinish[i]=player.growthFinishStep;
        }
        if(newlyReached.Length==0)return;
        growthMilestoneNames=newlyReached;
        growthMilestoneDetected=Time.unscaledTime;
        growthMilestoneStarted=-1;
    }

    void DrawGrowthMilestone(Rect area){
        if(Event.current.type!=EventType.Repaint||growthMilestoneNames.Length==0||
            Time.unscaledTime-growthMilestoneDetected>8f)return;
        if(growthMilestoneStarted<0){
            growthMilestoneStarted=Time.unscaledTime;
            PlaySound("stage-up",.38f);
        }
        float elapsed=Time.unscaledTime-growthMilestoneStarted;
        if(elapsed>2.4f)return;
        float entrance=reduceMotion?1:Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.24f));
        area.y+=(1-entrance)*7f;
        Frame(area,false,true);
        EventIcon(20,new Rect(area.x+16,area.y+10,24,26));
        OneLine(new Rect(area.x+51,area.y+2,area.width-69,area.height-4),
            growthMilestoneNames+" · 성장도 100 첫 도달",20,cream,true);
        if(reduceMotion||elapsed>=.8f)return;
        float flash=Mathf.Sin(elapsed/.8f*Mathf.PI)*.64f;
        for(int i=0;i<5;i++){
            float x=area.xMax-17-i*26;
            float y=area.y+6-i%2*4-elapsed*12f;
            DrawMotionGlint(new Vector2(x,y),i%2==0?6:4,gold,flash);
        }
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
            bool active=s.turn==i&&s.phase!="social"&&s.phase!="social-result"&&s.phase!="retirement"&&!p.boardComplete;
            bool detailed=count<=2||s.turn==i||network&&i==me;
            float width=detailed?detailedWidth:summaryWidth;
            Frame(new Rect(x,top,width-10,height),false,active);
            DrawCharacterPortrait(new Rect(x+13,top+13,badge,badge),p.avatar,CharacterStageFor(p));
            float textX=x+badge+25;
            string status=!p.connected?"연결 끊김":p.boardComplete?"완주 준비":network&&i==me?"내 인생":"";
            if(Button(new Rect(x+width-70,top+11,53,32),"보기"))inspectedPlayer=i;
            OneLine(new Rect(textX,top+8,x+width-74-textX,31),p.name,21,cream,true);
            string growth="성장 "+LifeGame.Growth(p)+"/100";
            string score=game.UsesGoalRanking?(detailed?GoalName(p)+" ":"목표 ")+game.FinalGoalPercentText(p):growth;
            OneLine(new Rect(textX,top+39,x+width-22-textX,29),score,21,gold,true);
            Fill(new Rect(x+15,top+73,width-40,1),gold*.65f);
            if(detailed){
                string next=game.UsesGoalRanking?game.GoalNextStep(p):status;
                if(status=="연결 끊김"||status=="완주 준비")next=status+(next.Length>0&&next!=status?" · "+next:"");
                OneLine(new Rect(x+15,top+77,width-143,22),next,16,cream);
                if(game.UsesGoalRanking)
                    OneLine(new Rect(x+width-122,top+77,99,22),growth,15,faint,false,TextAnchor.MiddleRight);
                float unit=(width-30)/5;
                for(int j=0;j<5;j++){
                    float sx=x+13+j*unit;
                    EventIcon(14+j,new Rect(sx,top+101,22,22));
                    OneLine(new Rect(sx+23,top+98,unit-26,29),p.stats[j].ToString(),18,cream,true);
                }
            }else{
                string detail=game.UsesGoalRanking?GoalName(p):p.boardComplete?"엔딩 준비 중":
                    game.CareerOf(p)?.name??(string.IsNullOrEmpty(p.route)?"진로 미정":p.route);
                OneLine(new Rect(x+16,top+77,width-37,24),detail,17,cream);
                OneLine(new Rect(x+16,top+102,width-37,23),string.IsNullOrEmpty(status)?growth:status,15,faint);
            }
            x+=width;
        }
    }

    void EventSocial(float x,float w){
        if(game.WalkActive){NeighborhoodWalk(x,w);return;}
        var s=game.s;
        var card=game.content.Get(s.card);
        const int minimumGroupSize=2;
        int joined=s.votes.Count(vote=>vote==0);
        int ready=s.players.Select((player,index)=>s.votes[index]>=0||!player.connected).Count(value=>value);
        OneLine(new Rect(x,206,w,42),card.title,28,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,253,w,28),"참여 "+joined+"명 · "+ready+"/"+s.players.Count+"명 선택 완료",20,ink,true,TextAnchor.MiddleCenter);
        string group=joined==0?"두 명부터 관계 보너스":joined==1?"한 명 더 참여하면 관계 보너스":"함께 참여한 사람에게 관계 최대 +3";
        OneLine(new Rect(x+5,283,w-10,25),group,19,muted,true,TextAnchor.MiddleCenter);
        float half=w/2-4;
        float rowHeight=s.players.Count>=4?74:s.players.Count==3?91:116;
        float buttonHeight=s.players.Count>=4?30:s.players.Count==3?40:48;
        for(int i=0;i<s.players.Count;i++){
            var p=s.players[i];
            float y=316+i*rowHeight;
            int vote=s.votes[i];
            bool mine=network&&i==me;
            string status=vote<0?(p.connected?"미선택":"연결 종료 · 자동 휴식"):vote==0?"참여":"휴식";
            OneLine(new Rect(x+5,y,w-10,23),p.name+(mine?" · 나":"")+" · "+status,18,ink,true);
            bool editable=(!network||mine)&&p.connected;
            bool canJoin=game.Affordable(p,card.choices[0]);
            bool getsBonus=joined-(vote==0?1:0)+1>=minimumGroupSize;
            float second=x+w-half;
            if(Button(new Rect(x,y+24,half,buttonHeight),"참여하기",vote==0,editable&&canJoin))Send("vote",0,player:i);
            if(Button(new Rect(second,y+24,half,buttonHeight),"쉬어가기",vote==1,editable))Send("vote",1,player:i);
            float effectY=y+24+buttonHeight;
            OneLine(new Rect(x+2,effectY,half-4,20),ShortCommunityEffect(game.PreviewCommunityEffect(p,card.choices[0],getsBonus)),17,ink,false,TextAnchor.MiddleCenter);
            OneLine(new Rect(second+2,effectY,half-4,20),ShortCommunityEffect(game.PreviewCommunityEffect(p,card.choices[1])),17,ink,false,TextAnchor.MiddleCenter);
        }
        OneLine(new Rect(x,633,w,27),"모두 고르면 결과 공개 · 시간이 끝나면 미선택은 휴식",17,ink,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,660,w,23),"버튼 아래는 현재 투표 기준의 예상 효과입니다.",16,muted,false,TextAnchor.MiddleCenter);
        DecisionProgress(x,686,w,15f);
    }

    static string ShortCommunityEffect(string effect) {
        return effect.Replace("인간관계","관계").Replace("능력치 변화 없음","변화 없음");
    }

    void EventSocialResult(float x,float w) {
        if(game.WalkActive){NeighborhoodWalkResult(x,w);return;}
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

public partial class LifeGame {
    public static string ChoiceImpactSummary(Player player,int[] projected,bool allowStretch,out int direction){
        bool beforeMet=GoalMet(player),afterMet=GoalMet(player,projected);
        if(!beforeMet&&afterMet){direction=1;return "기본 목표 달성";}
        if(beforeMet&&!afterMet){direction=-1;return "기본 목표 미달 · "+GoalShortfallLabel(player,projected);}

        bool stretch=allowStretch&&beforeMet;
        decimal before=stretch?StretchGoalCompletion(player,player.stats):GoalCompletion(player,player.stats);
        decimal after=stretch?StretchGoalCompletion(player,projected):GoalCompletion(player,projected);
        direction=after.CompareTo(before);
        if(direction==0)return "";
        if(stretch&&after==1)return "심화 목표 달성";

        var target=stretch?RequiredStretchStats(player):RequiredStats(player);
        int affected=-1,previousGap=0,nextGap=0;
        for(int stat=0;stat<target.Length;stat++){
            int from=Math.Max(0,target[stat]-player.stats[stat]),to=Math.Max(0,target[stat]-projected[stat]);
            if(from==to)continue;
            if(affected>=0)return (stretch?"심화 ":"목표 ")+FormatGoalPercent(before)+" → "+FormatGoalPercent(after);
            affected=stat;
            previousGap=from;
            nextGap=to;
        }
        if(affected<0)return "";
        string statName=(stretch?"심화 · ":"")+(affected==4?"관계":StatNames[affected]);
        if(nextGap==0)return statName+" 기준 충족";
        if(previousGap==0)return statName+" "+nextGap+" 부족해짐";
        return statName+" 부족 "+previousGap+" → "+nextGap;
    }
}
}





