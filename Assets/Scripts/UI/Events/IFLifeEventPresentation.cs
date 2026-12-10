using System;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 사건 화면의 배치와 장식만 담당합니다. 선택 결과와 타이머는 기존 게임 규칙을 사용합니다.
public partial class IFLifeApp {
    Texture2D eventReference;
    readonly Rect[] eventIcons={new Rect(1111,21,27,29),new Rect(1263,22,32,27),new Rect(1398,19,31,30),new Rect(1491,21,31,29),new Rect(81,94,32,24),new Rect(350,92,32,27),new Rect(893,92,32,28),new Rect(1153,92,35,28),new Rect(1430,92,32,28),new Rect(1257,654,30,31),new Rect(1218,851,36,35),new Rect(1442,847,36,39),new Rect(1358,408,39,33),new Rect(1344,522,38,35),new Rect(65,864,26,27),new Rect(166,864,27,27),new Rect(264,861,29,28),new Rect(365,864,27,27),new Rect(465,861,29,29),new Rect(977,695,30,28),new Rect(684,16,29,32),new Rect(31,8,28,48)};
    void EventIcon(int id,Rect target){if(eventReference==null)eventReference=Resources.Load<Texture2D>("Events/event-reference");if(eventReference!=null)Crop(target,eventReference,eventIcons[Mathf.Clamp(id,0,eventIcons.Length-1)]);}
    bool EventAction(Rect r,string text,int icon,bool primary=false,bool enabled=true){bool hit=Button(r,"",primary,enabled);EventIcon(icon,new Rect(r.x+12,r.y+(r.height-25)/2,27,25));OneLine(new Rect(r.x+44,r.y+3,r.width-51,r.height-6),text,r.height>48?23:16,enabled?cream:faint,true,TextAnchor.MiddleCenter);return hit;}

    int TurnSeconds {get{return Mathf.Max(0,Mathf.CeilToInt(game.s.remaining));}}

    void TopBar(){
        Fill(new Rect(0,0,1600,65),navy);
        Brand(new Rect(47,5,166,47),true);
        EventIcon(21,new Rect(25,9,26,43));
        Txt(new Rect(240,23,310,23),"CHOOSE · EXPERIENCE · LOOK BACK",12,gold);
        if(started&&game.s.players.Count>0){
            var s=game.s;
            string status=s.phase=="ending"?"게임 종료":
                s.phase=="lobby"?"우리의 시작을 준비하는 공간":
                s.phase=="social"?"모두의 차례 · 공동 활동":
                network&&MyTurn?"내 차례 · "+game.Current.name:game.Current.name+"의 차례";
            if(s.freeStageNavigation&&s.running)status+=" · 자유 진행";
            Frame(new Rect(572,4,455,54));
            EventIcon(20,new Rect(606,14,27,30));
            OneLine(new Rect(644,12,372,35),status,27,cream,true,TextAnchor.MiddleCenter);
        }
        if(EventAction(new Rect(1053,12,134,39),"아이템 카드",0))inventoryOpen=true;
        if(EventAction(new Rect(1197,12,119,39),"게임 안내",1)){rulesPage=0;helpOpen=true;}
        if(EventAction(new Rect(1327,12,81,39),"설정",2)){practicePickerOpen=false;settings=true;}
        if(EventAction(new Rect(1418,12,164,39),"처음으로 돌아가기",3))ReturnHome();
        Fill(new Rect(0,64,1600,1),gold*.6f);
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
        Frame(new Rect(1152,149,423,49));
        EventIcon(1,new Rect(1176,162,29,25));
        OneLine(new Rect(1215,158,346,34),s.phase=="social"?"함께하는 도시":game.Current.name+"의 이야기",23,cream,true,TextAnchor.MiddleCenter);
        if(s.phase=="social"){EventSocial(x,w);return;}
        if(s.phase=="reward"){EventReward(x,w);return;}
        if(s.phase=="roll"||s.phase=="rolling"){
            Txt(new Rect(x,229,w,49),"어떤 하루가 기다릴까요?",27,ink,true,TextAnchor.MiddleCenter);
            Txt(new Rect(x+13,294,w-26,70),"주사위를 굴려 도시를 걸어보세요.\n도착한 칸에서 새로운 선택을 만납니다.",20,ink,false,TextAnchor.MiddleCenter);
            GoldDice(s.singleDie?new Rect(x+50,347,302,172):new Rect(x+102,370,198,141));
            bool ready=MyTurn&&s.phase=="roll";
            string rollLabel=MyTurn?(s.singleDie?"주사위 굴리기":"주사위 두 개 굴리기"):"친구의 주사위 굴림 대기";
            if(EventAction(new Rect(x,540,w,58),rollLabel,4,true,ready))Send("roll");
            if(s.phase=="roll")DecisionClock(x,622,w,"시간이 지나면 자동으로 굴립니다",20f);
            return;
        }

        var card=game.content.Get(s.card);
        bool followup=!string.IsNullOrEmpty(card.cause);
        string context=s.positionPrelude&&card.id=="B01"?"시작 이야기":
            followup?"이전 방학의 선택에서 이어진 이야기":
            s.round==1?"단계 주요 사건":
            "도착 칸 · "+BoardLayout.Names[BoardLayout.Index(game.Current.position)];
        if(s.positionProgress&&card.id.Length==4&&card.id[0]=='G'&&int.TryParse(card.id.Substring(1),out int tileCard)&&
            tileCard>=100&&tileCard<100+BoardLayout.Count){
            int tile=tileCard-100;
            string label=s.positionLanding&&tile==game.Current.position?"도착 칸":"이전 도착 칸";
            context=label+" · "+BoardLayout.Names[tile];
        }
        if(card.id=="B02")context="2단계 진로 준비 · 진로 선택";
        OneLine(new Rect(x+9,197,w-18,27),context,17,muted,true,TextAnchor.MiddleCenter);
        OneLine(new Rect(x,225,w,40),card.title,28,navy,true,TextAnchor.MiddleCenter);
        Rule(x+51,270,w-102);
        string description=followup?"첫 방학의 기억 · "+game.Current.vacation+"\n"+card.description:card.description;
        Txt(new Rect(x+9,288,w-18,81),description,20,ink);
        int count=card.choices.Length;
        float gap=count>2?79:112,y=371;
        for(int i=0;i<count;i++){
            var choice=card.choices[i];
            bool affordable=game.Affordable(game.Current,choice,s.discount);
            Frame(new Rect(x,y,w,gap-8),true);
            if(EventAction(new Rect(x+3,y+3,w-6,count>2?39:53),choice.text,i==0?12:13,false,MyTurn&&affordable))Send("choose",i);
            string effect=affordable?game.PreviewChoiceEffect(game.Current,choice,s.discount):"돈 부족 · "+LifeGame.Effect(choice,s.discount);
            OneLine(new Rect(x+8,y+(count>2?41:59),w-16,27),effect,18,ink,true,TextAnchor.MiddleCenter);
            y+=gap;
        }
        DecisionClock(x,625,w,"미선택 시 무료 기본 선택",20f);
    }

    void PlayerStrip(bool compact){
        var s=game.s;
        int count=s.players.Count;
        int detailedCount=network&&me!=s.turn?2:1;
        float detailedWidth=count<=2?1114f/count:count==3?397f:330f;
        float summaryWidth=count<=2?detailedWidth:(1114-detailedWidth*detailedCount)/(count-detailedCount);
        float x=16,top=compact?812:740,height=compact?70:142;
        for(int i=0;i<count;i++){
            var p=s.players[i];
            bool active=s.turn==i&&s.phase!="social";
            bool detailed=count<=2||s.turn==i||network&&i==me;
            float width=detailed?detailedWidth:summaryWidth;
            Frame(new Rect(x,top,width-10,height),false,active);
            float badge=compact?42:53;
            DrawCharacterPortrait(new Rect(x+13,top+(compact?12:13),badge,badge),p.avatar,CharacterStageFor(p));
            float textX=x+badge+25;
            string status=p.boardComplete?"은퇴 · 완주":!p.connected?"연결 끊김":active?"현재 차례":network&&i==me?"내 인생":"";
            if(Button(new Rect(x+width-70,top+11,53,32),"보기"))inspectedPlayer=i;
            OneLine(new Rect(textX,top+8,x+width-74-textX,31),p.name,21,cream,true);
            string growth="성장 "+LifeGame.Growth(p)+"/100";
            OneLine(new Rect(textX,top+40,x+width-24-textX,24),growth+(string.IsNullOrEmpty(status)?"":" · "+status),17,gold,true);
            if(!compact){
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
            }
            x+=width;
        }
    }

    void EventSocial(float x,float w){
        var s=game.s;
        var card=game.content.Get(s.card);
        OneLine(new Rect(x,210,w,47),card.title,28,ink,true,TextAnchor.MiddleCenter);
        Txt(new Rect(x+7,260,w-14,65),card.description,19,ink);
        for(int i=0;i<s.players.Count;i++){
            var p=s.players[i];
            float y=331+i*61;
            int vote=s.votes[i];
            string status=vote<0?"미선택":vote==0?"참여":"휴식";
            OneLine(new Rect(x+5,y,w-10,24),p.name+" · "+status,17,ink,true);
            bool editable=!network||i==me;
            if(Button(new Rect(x,y+24,w/2-5,34),"참여하기",vote==0,editable&&game.Affordable(p,card.choices[0])))Send("vote",0,player:i);
            if(Button(new Rect(x+w/2+5,y+24,w/2-5,34),"쉬어가기",vote==1,editable))Send("vote",1,player:i);
        }
        var focus=s.players[FocusPlayer];
        bool bonus=s.votes.Where((vote,index)=>index!=FocusPlayer&&vote==0).Any();
        string join=game.PreviewCommunityEffect(focus,card.choices[0],bonus);
        string rest=game.PreviewCommunityEffect(focus,card.choices[1]);
        OneLine(new Rect(x+5,577,w-10,24),"참여 "+join+" · 휴식 "+rest,16,ink,true);
        OneLine(new Rect(x+5,605,w-10,25),"2명 이상 함께하면 인간관계 +3",17,ink,true);
        DecisionClock(x,637,w,"미선택 시 쉬어가기",15f);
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





