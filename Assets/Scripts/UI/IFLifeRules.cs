using System;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D rulesArt;
    int rulesPage;
    Rect rulesCanvas;
    readonly string[] rulesTitles={"처음 하는 법","차례와 이동","선택과 아이템","함께하는 활동","능력치 읽기","순위와 엔딩"};
    Rect RulesRect(float x,float y,float w,float h){return new Rect(rulesCanvas.x+x/1585f*rulesCanvas.width,rulesCanvas.y+y/992f*rulesCanvas.height,w/1585f*rulesCanvas.width,h/992f*rulesCanvas.height);}
    bool RulesHit(float x,float y,float w,float h,string tooltip){var r=RulesRect(x,y,w,h);if(r.Contains(Event.current.mousePosition))Fill(r,new Color(1,1,1,.05f));return GUI.Button(r,new GUIContent("",tooltip),GUIStyle.none);}
    void RulesText(float x,float y,float w,float h,string text,int size=23,bool bold=false){Txt(RulesRect(x,y,w,h),text,size,ink,bold);}
    void RulesIcon(Rect source,float x,float y,float size){Crop(RulesRect(x,y,size,size),rulesArt,source);}
    void HelpScreen(){
        if(rulesArt==null)rulesArt=Resources.Load<Texture2D>("Rules/rules-overview");
        float width=900f*1585/992;rulesCanvas=new Rect((1600-width)/2,0,width,900);
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.82f));
        Frame(RulesRect(90,69,1406,861),true);
        Rect rulesHeader=RulesRect(366,40,853,83);
        Frame(rulesHeader);
        OneLine(new Rect(rulesHeader.x+22,rulesHeader.y+4,rulesHeader.width-44,rulesHeader.height-8),
            "IF LIFE · 게임 규칙 안내",34,cream,true,TextAnchor.MiddleCenter);
        Fill(RulesRect(426,179,1,714),new Color(.77f,.58f,.31f,.65f));
        for(int i=0;i<6;i++){
            float y=187+i*76;
            bool active=i==rulesPage;
            var tab=RulesRect(128,y,280,65);
            Frame(tab,!active,active);
            OneLine(tab,rulesTitles[i],24,active?cream:ink,true,TextAnchor.MiddleCenter);
            if(RulesHit(128,y,280,65,rulesTitles[i]))rulesPage=i;
        }
        RulesDetail();
        if(rulesPage>0&&Button(RulesRect(954,838,130,58),"‹ 이전"))rulesPage--;
        if(rulesPage<rulesTitles.Length-1&&Button(RulesRect(1097,838,130,58),"다음 ›"))rulesPage++;
        if(Button(RulesRect(1240,838,214,58),"안내 닫기",true))CloseRules();
        if(Button(RulesRect(1404,100,60,54),"닫기"))CloseRules();
        if(Event.current.type==EventType.KeyDown){if(Event.current.keyCode==KeyCode.Escape){CloseRules();Event.current.Use();}else if(Event.current.keyCode==KeyCode.RightArrow){rulesPage=Math.Min(5,rulesPage+1);Event.current.Use();}else if(Event.current.keyCode==KeyCode.LeftArrow){rulesPage=Math.Max(0,rulesPage-1);Event.current.Use();}}
    }
    void CloseRules(){helpOpen=false;rulesPage=0;}

    void RulesOpening(){
        RulesText(470,269,956,49,"2~4명이 같은 도시를 걸으며 각자의 인생을 만듭니다.",24,true);
        RulesText(470,337,956,40,"첫 차례에는 오른쪽 선택지부터 눌러 보세요.",23);
        string[] steps={"첫 방학 고르기","주사위 굴리기","도착 칸에서 선택"};
        for(int i=0;i<steps.Length;i++){
            float x=470+i*326;
            var r=RulesRect(x,391,296,73);
            Frame(r,i!=0,i==0);
            OneLine(new Rect(r.x+8,r.y+4,r.width-16,r.height-8),steps[i],23,i==0?cream:ink,true,TextAnchor.MiddleCenter);
            if(i<steps.Length-1)
                OneLine(RulesRect(x+297,393,28,70),"›",28,muted,true,TextAnchor.MiddleCenter);
        }
        RulesText(470,491,956,71,"이후에는 보통 주사위부터 시작해요.\n선택지에서 능력치와 내 목표 달성률이 어떻게 바뀌는지 확인하세요.",22);
        Fill(RulesRect(470,581,960,1),new Color(.77f,.58f,.31f,.65f));
        RulesText(470,605,956,39,"같은 판에서 두 가지 결과를 확인합니다",25,true);
        RulesText(470,657,956,44,"순위   자기 목표를 가장 많이 달성한 사람이 이깁니다.",22);
        RulesText(470,705,956,69,"나의 인생   플레이 중 쌓은 선택에 따라 직업 엔딩과 함께한 장면이 달라집니다.",22);
    }

    void RulesDetail(){
        Rect[] icons={new Rect(464,187,48,44),new Rect(158,279,42,42),new Rect(157,354,43,43),new Rect(157,430,43,43),new Rect(157,505,43,43),new Rect(158,579,42,42)};
        RulesIcon(icons[rulesPage],467,187,48);RulesText(530,187,870,63,rulesTitles[rulesPage],34,true);
        if(rulesPage==0){RulesOpening();return;}
        string intro="";string[] titles,bodies;
        switch(rulesPage){
            case 1:
                intro="차례인 사람과 지금 할 일은 화면 위와 오른쪽에 표시됩니다.";
                titles=new[]{"한 PC 또는 LAN에서 시작","내 차례에 선택하고 이동","보드 끝에서 은퇴"};
                bodies=new[]{"한 PC에서는 대기실에서 인원을 정하고 차례대로 조작합니다.\n같은 네트워크에서는 LAN, 각자 다른 곳에서는 온라인으로 참가합니다. 모두 준비하면 방장이 시작합니다.","첫 방학 이후에는 주사위를 굴리고 도착 사건을 고릅니다.\n4단계에서 한 번 프로젝트를 고르면 그에 따른 후속 사건이 열립니다.","주사위 눈이 남아도 마지막 칸에서 멈춥니다.\n전원이 남은 이야기를 마치면 문화제와 노후 설계를 진행합니다."};break;
            case 2:
                intro="선택하기 전에 능력치 변화와 목표 달성률을 확인할 수 있습니다.";
                titles=new[]{"＋는 상승, −는 감소","진로와 직업, 한 번의 전환점","아이템으로 준비하기"};
                bodies=new[]{"일반 선택은 20초, 직업 선택은 35초입니다. 시간이 끝나면 화면에 표시된 선택을 적용합니다. 이벤트 칸에서는 사건이 생기거나 아이템을 얻습니다.","2단계에서 진로를, 3단계에서 해당 진로의 직업을 고릅니다. 4단계에서는 첫 플레이어가 돌린 공통 전환점의 효과를 차례로 받습니다.","가방은 최대 3칸입니다. 내 차례에 카드를 사용하거나 유료 선택 전 할인권(최대 5 할인)을 고를 수 있습니다."};break;
            case 3:
                intro="혼자 하는 선택 사이에, 친구들과 함께하는 시간이 있습니다.";
                titles=new[]{"첫 모임과 동네 산책","함께 준비하는 동네 문화제","채팅과 감정 표현"};
                bodies=new[]{"모두 처음 이동하면 첫 모임이 열립니다. 4단계에 도달하면 길 안내와 사진 기록을 맡을 수 있고, 두 역할이 모이면 함께 산책합니다.","장터 운영과 무대·안내를 한 명 이상씩 맡으면 문화제를 엽니다. 역할을 고르기 전에 목표 변화를 볼 수 있고, 역할이 겹치면 한 번 더 조율합니다.","도시의 대화에서 채팅과 박수·축하·응원 등을 모두가 볼 수 있습니다.\n대화하는 동안에도 차례의 제한 시간은 계속 흐릅니다."};break;
            case 4:
                intro="돈, 지식, 건강, 행복, 인간관계의 합이 성장도입니다.";
                titles=new[]{"처음에는 각각 10, 성장도 50","성장도의 한도는 100","목표는 화면 아래에서 확인"};
                bodies=new[]{"유료 선택은 가진 돈으로 값을 낼 수 있어야 합니다. 다른 능력치는 선택과 인생의 최종 결과에 영향을 줍니다.","성장도 100에 처음 닿으면 기록이 남고, 마지막 칸까지 이야기가 이어집니다. 손익이 함께 있는 선택으로 다른 능력치를 높일 수 있습니다.","참가자 카드에서 개인 목표 달성률을 볼 수 있습니다. 선택지에서는 현재 달성률과 선택한 뒤 달성률을 비교할 수 있습니다."};break;
            default:
                intro="노후 설계 뒤 목표 달성률로 순위를 정합니다.";
                titles=new[]{"노후 설계를 고르면 달성률 확정","여러 사람이 목표를 다 채우면","직업 엔딩은 쌓은 선택으로"};
                bodies=new[]{"문화제 이후 노후 설계를 고르면 최종 목표 달성률이 정해집니다. 목표가 여러 능력치를 요구하면 각각 얼마나 채웠는지 평균을 냅니다.","목표를 모두 채운 사람끼리는 목표를 얼마나 더 넘겼는지 비교합니다. 비교에 쓴 점수까지 같으면 공동 순위입니다.","우승 발표 뒤 각자 마지막 이야기를 고르거나 건너뛸 수 있어요. 실제로 함께한 일이 있다면 엔딩에 그 장면이 나옵니다."};break;
        }
        RulesText(470,265,968,72,intro,23,true);
        for(int i=0;i<3;i++){
            float y=365+i*143;Fill(RulesRect(472,y-15,964,1),new Color(.77f,.58f,.31f,.65f));
            RulesIcon(i==0?new Rect(528,453,44,44):i==1?new Rect(869,453,44,44):new Rect(1201,452,44,44),475,y,39);
            RulesText(531,y,889,45,titles[i],27,true);RulesText(480,y+53,950,75,bodies[i],21);
        }
    }
}
}
