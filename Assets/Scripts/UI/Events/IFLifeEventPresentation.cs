using System;
using UnityEngine;

namespace IFLife {
// 사건 화면의 배치와 장식만 담당합니다. 선택 결과와 타이머는 기존 게임 규칙을 사용합니다.
public partial class IFLifeApp {
    Texture2D eventReference;
    readonly Rect[] eventIcons={new Rect(1111,21,27,29),new Rect(1263,22,32,27),new Rect(1398,19,31,30),new Rect(1491,21,31,29),new Rect(81,94,32,24),new Rect(350,92,32,27),new Rect(893,92,32,28),new Rect(1153,92,35,28),new Rect(1430,92,32,28),new Rect(1257,654,30,31),new Rect(1218,851,36,35),new Rect(1442,847,36,39),new Rect(1358,408,39,33),new Rect(1344,522,38,35),new Rect(65,864,26,27),new Rect(166,864,27,27),new Rect(264,861,29,28),new Rect(365,864,27,27),new Rect(465,861,29,29),new Rect(977,695,30,28),new Rect(684,16,29,32),new Rect(31,8,28,48)};
    void EventIcon(int id,Rect target){if(eventReference==null)eventReference=Resources.Load<Texture2D>("Events/event-reference");if(eventReference!=null)Crop(target,eventReference,eventIcons[Mathf.Clamp(id,0,eventIcons.Length-1)]);}
    bool EventAction(Rect r,string text,int icon,bool primary=false,bool enabled=true){bool hit=Button(r,"",primary,enabled);EventIcon(icon,new Rect(r.x+12,r.y+(r.height-25)/2,27,25));OneLine(new Rect(r.x+44,r.y+3,r.width-51,r.height-6),text,r.height>48?23:16,enabled?cream:faint,true,TextAnchor.MiddleCenter);return hit;}

    void TopBar(){
        Fill(new Rect(0,0,1600,65),navy);Brand(new Rect(47,5,166,47),true);EventIcon(21,new Rect(25,9,26,43));
        Txt(new Rect(240,23,310,23),"CHOOSE · EXPERIENCE · LOOK BACK",12,gold);
        if(started&&game.s.players.Count>0){Frame(new Rect(572,4,455,54));EventIcon(20,new Rect(620,14,27,30));OneLine(new Rect(657,12,348,35),game.s.phase=="lobby"?"우리의 시작을 준비하는 공간":game.Current.name+"의 차례",27,cream,true,TextAnchor.MiddleCenter);}
        if(EventAction(new Rect(1053,12,134,39),"아이템 카드",0))inventoryOpen=true;
        if(EventAction(new Rect(1197,12,119,39),"게임 안내",1)){rulesPage=0;helpOpen=true;}
        if(EventAction(new Rect(1327,12,81,39),"설정",2))settings=true;
        if(EventAction(new Rect(1418,12,164,39),"처음으로 돌아가기",3))ReturnHome();
        Fill(new Rect(0,64,1600,1),gold*.6f);
    }
    void StageBar(){for(int i=0;i<6;i++){float x=30+i*258;bool active=game.s.stage==i;Frame(new Rect(x,78,246,46),false,active);EventIcon(i==0?4:i<3?5:i==3?6:i==4?7:8,new Rect(x+17,90,29,25));OneLine(new Rect(x+51,87,185,29),(i+1)+"단계  "+LifeGame.Stages[i],17,cream,active,TextAnchor.MiddleCenter);bool previous=GUI.enabled;GUI.enabled=previous&&(!network||!client);if(GUI.Button(new Rect(x,78,246,46),new GUIContent("","이 단계로 이동 · 자유 진행"),GUIStyle.none))Send("jump-stage",i);GUI.enabled=previous;}}

    void EventScreen(){
        var s=game.s;if(s.phase=="result"){ResultScreen();return;}float x=1161,w=402;Frame(new Rect(1140,138,448,576),true);
        Frame(new Rect(1152,149,423,49));EventIcon(1,new Rect(1176,162,29,25));OneLine(new Rect(1215,158,346,34),"IF LIFE · "+game.Current.name+"의 이야기",20,cream,true,TextAnchor.MiddleCenter);
        if(s.phase=="social"){EventSocial(x,w);return;}if(s.phase=="reward"){EventReward(x,w);return;}
        if(s.phase=="roll"||s.phase=="rolling"){
            Txt(new Rect(x,232,w,49),"어떤 하루가 기다릴까요?",26,ink,true,TextAnchor.MiddleCenter);
            Txt(new Rect(x+13,301,w-26,75),"두 개의 주사위를 굴려 도시를 걸어보세요.\n도착한 칸에서 새로운 선택을 만납니다.",18,ink,false,TextAnchor.MiddleCenter);
            GoldDice(new Rect(x+102,383,198,151));
            if(EventAction(new Rect(x,551,w,58),MyTurn?"주사위 두 개 굴리기":"친구의 차례를 기다리는 중",4,true,MyTurn&&s.phase=="roll"))Send("roll");
            OneLine(new Rect(x,644,w,29),"각 주사위 1·2 · 합계 2~4칸 (25%·50%·25%)",16,muted,false,TextAnchor.MiddleCenter);return;
        }

        var card=game.content.Get(s.card);bool followup=card.id=="G04"||card.id=="G05"||card.id=="G06";OneLine(new Rect(x+9,194,w-18,19),followup?"도착 사건 완료 · 첫 방학에서 이어지는 후속 이야기":s.round==1?"단계 주요 사건":"도착 칸 · "+BoardLayout.Names[BoardLayout.Index(game.Current.position)],12,muted,false,TextAnchor.MiddleCenter);OneLine(new Rect(x,211,w,43),card.title,28,navy,true,TextAnchor.MiddleCenter);Rule(x+51,261,w-102);
        string description=card.description;if(!string.IsNullOrEmpty(card.cause))description="첫 방학의 기억 · "+game.Current.vacation+"\n"+description;
        Txt(new Rect(x+9,280,w-18,91),description,18,ink);
        int count=card.choices.Length;float gap=count>2?77:108;float y=379;
        for(int i=0;i<count;i++){
            var choice=card.choices[i];bool affordable=game.Affordable(game.Current,choice,s.discount);
            Frame(new Rect(x,y,w,gap-10),true);if(EventAction(new Rect(x+3,y+3,w-6,count>2?37:52),choice.text,i==0?12:13,false,MyTurn&&affordable))Send("choose",i);
            OneLine(new Rect(x+8,y+(count>2?41:59),w-16,26),LifeGame.Effect(choice,s.discount)+(affordable?"":" · 돈 부족"),16,ink,true,TextAnchor.MiddleCenter);y+=gap;
        }
        EventIcon(9,new Rect(x+39,625,27,29));OneLine(new Rect(x+77,625,w-87,31),Mathf.CeilToInt(s.remaining)+"초 남음 · 미선택 시 무료 기본 선택",17,ink,true);
        Frame(new Rect(x+4,663,w-8,20),true);Fill(new Rect(x+7,666,(w-14)*Mathf.Clamp01(s.remaining/20f),14),new Color(.80f,.51f,.13f));
    }
    void PlayerStrip(){
        int count=game.s.players.Count;float width=1114f/count;
        for(int i=0;i<count;i++){
            var p=game.s.players[i];float x=16+i*width;bool active=i==game.s.turn;Frame(new Rect(x,740,width-10,142),false,active);
            Medallion(x+49,784,30,p.avatar);OneLine(new Rect(x+105,752,width-201,30),p.name+"  ·  "+(game.CareerOf(p)?.name??(p.route==""?"진로 미정":p.route)),21,cream,true);
            OneLine(new Rect(x+105,786,width-125,24),"성장 "+LifeGame.Growth(p)+"/100 · "+(p.growthFinishStep>0&&!game.s.freeStageNavigation?"100 도달 "+game.RaceRank(p)+"위":LifeGame.Goals[p.goal]),14,cream);
            if(Button(new Rect(x+width-88,754,66,33),"보기"))inspectedPlayer=i;
            Fill(new Rect(x+16,817,width-43,1),gold);
            float step=(width-33)/5;for(int j=0;j<5;j++){float sx=x+13+j*step;EventIcon(14+j,new Rect(count>2?sx+(step-21)/2:sx+6,828,21,21));if(count<=2)OneLine(new Rect(sx+29,826,step-32,25),LifeGame.StatNames[j],14,cream,true,TextAnchor.MiddleCenter);OneLine(new Rect(sx,852,step-3,24),p.stats[j].ToString(),18,cream,true,TextAnchor.MiddleCenter);if(j>0)Fill(new Rect(sx,830,1,40),gold*.6f);}
        }
        Frame(new Rect(1134,738,455,41));OneLine(new Rect(1148,747,426,24),"리액션과 함께하기 활동으로 다른 플레이어와 소통할 수 있어요!",13,gold,true,TextAnchor.MiddleCenter);
        if(EventAction(new Rect(1137,799,207,68),chatOpen?"대화 닫기":"도시의 대화",10))chatOpen=!chatOpen;
        if(EventAction(new Rect(1356,799,231,68),"나의 가방  "+game.s.players[FocusPlayer].items.Count+" / 3",11))inventoryOpen=true;
    }
    void EventSocial(float x,float w){
        var s=game.s;var card=game.content.Get(s.card);bool followup=card.id=="G04"||card.id=="G05"||card.id=="G06";OneLine(new Rect(x+9,194,w-18,19),followup?"도착 사건 완료 · 첫 방학에서 이어지는 후속 이야기":s.round==1?"단계 주요 사건":"도착 칸 · "+BoardLayout.Names[BoardLayout.Index(game.Current.position)],12,muted,false,TextAnchor.MiddleCenter);OneLine(new Rect(x,215,w,43),card.title,26,ink,true,TextAnchor.MiddleCenter);Txt(new Rect(x+7,274,w-14,72),card.description,17,ink);
        for(int i=0;i<s.players.Count;i++){var p=s.players[i];float y=354+i*69;OneLine(new Rect(x+4,y,w-8,25),p.name+" · "+(s.votes[i]<0?"생각하는 중":s.votes[i]==0?"함께할게요":"이번에는 쉬어요"),16,ink,true);bool editable=!network||i==me;if(Button(new Rect(x,y+26,w/2-5,35),"참여하기",s.votes[i]==0,editable&&game.Affordable(p,card.choices[0])))Send("vote",0,player:i);if(Button(new Rect(x+w/2+5,y+26,w/2-5,35),"쉬어가기",s.votes[i]==1,editable))Send("vote",1,player:i);}
        Txt(new Rect(x+4,640,w-8,62),"참여  "+LifeGame.Effect(card.choices[0])+"\n휴식  "+LifeGame.Effect(card.choices[1])+" · "+Mathf.CeilToInt(s.remaining)+"초",14,ink);
    }
    void EventReward(float x,float w){
        OneLine(new Rect(x,223,w,43),"새 보상 · "+LifeGame.ItemNames[Mathf.Clamp(game.pendingItem,0,5)],23,ink,true,TextAnchor.MiddleCenter);
        Txt(new Rect(x+10,296,w-20,70),"가방이 가득 찼습니다.\n교체할 카드를 고르세요.",18,ink,false,TextAnchor.MiddleCenter);
        for(int i=0;i<game.Current.items.Count;i++)if(Button(new Rect(x,389+i*58,w,47),LifeGame.ItemNames[game.Current.items[i]],false,MyTurn))Send("reward",i);
        if(Button(new Rect(x,617,w,49),"새 보상은 받지 않기",true,MyTurn))Send("reward",-1);
    }
}
}




