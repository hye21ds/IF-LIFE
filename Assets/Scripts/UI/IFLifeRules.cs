using System;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D rulesArt;
    int rulesPage;
    Rect rulesCanvas;
    readonly string[] rulesTitles={"게임 개요","게임 진행","선택과 분기","공동 활동","능력치","목표와 엔딩"};
    Rect RulesRect(float x,float y,float w,float h){return new Rect(rulesCanvas.x+x/1585f*rulesCanvas.width,rulesCanvas.y+y/992f*rulesCanvas.height,w/1585f*rulesCanvas.width,h/992f*rulesCanvas.height);}
    bool RulesHit(float x,float y,float w,float h,string tooltip){var r=RulesRect(x,y,w,h);if(r.Contains(Event.current.mousePosition))Fill(r,new Color(1,1,1,.05f));return GUI.Button(r,new GUIContent("",tooltip),GUIStyle.none);}
    void RulesText(float x,float y,float w,float h,string text,int size=23,bool bold=false){Txt(RulesRect(x,y,w,h),text,size,ink,bold);}
    void RulesIcon(Rect source,float x,float y,float size){Crop(RulesRect(x,y,size,size),rulesArt,source);}
    void HelpScreen(){
        if(rulesArt==null)rulesArt=Resources.Load<Texture2D>("Rules/rules-overview");
        float width=900f*1585/992;rulesCanvas=new Rect((1600-width)/2,0,width,900);
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.82f));
        if(rulesArt==null){Frame(new Rect(250,100,1100,700),true);Txt(new Rect(300,200,1000,100),"규칙 안내 이미지를 찾을 수 없습니다.",24,ink);if(Button(new Rect(1100,700,180,48),"닫기"))helpOpen=false;return;}
        Image(rulesCanvas,rulesArt);
        Crop(RulesRect(120,174,301,470),rulesArt,new Rect(416,174,3,470));
        for(int i=0;i<6;i++){
            float y=187+i*76;
            bool active=i==rulesPage;
            var tab=RulesRect(128,y,280,65);
            Frame(tab,!active,active);
            OneLine(tab,rulesTitles[i],24,active?cream:ink,true,TextAnchor.MiddleCenter);
            if(RulesHit(128,y,280,65,rulesTitles[i]))rulesPage=i;
        }
        RulesDetail();
        // Six real sections, with clickable page indicators.
        Crop(RulesRect(785,842,158,42),rulesArt,new Rect(440,820,3,3));
        for(int i=0;i<6;i++){
            var dot=RulesRect(795+i*25,854,16,16);Circle(dot.center.x,dot.center.y,dot.width/2,i==rulesPage?navy:new Color(.85f,.74f,.57f));
            if(RulesHit(790+i*25,847,25,30,rulesTitles[i]))rulesPage=i;
        }
        if(rulesPage>0){Frame(RulesRect(1015,836,200,62));Txt(RulesRect(1025,844,180,45),"‹  이전",24,cream,true,TextAnchor.MiddleCenter);if(RulesHit(1015,836,200,62,"이전 안내"))rulesPage--;}
        if(rulesPage==5){Frame(RulesRect(1240,836,214,62));Txt(RulesRect(1250,844,194,45),"닫기  ×",24,cream,true,TextAnchor.MiddleCenter);}
        if(RulesHit(1240,836,214,62,rulesPage==5?"닫기":"다음 안내")){if(rulesPage<5)rulesPage++;else CloseRules();}
        if(RulesHit(1404,100,60,60,"규칙 안내 닫기"))CloseRules();
        if(Event.current.type==EventType.KeyDown){if(Event.current.keyCode==KeyCode.Escape){CloseRules();Event.current.Use();}else if(Event.current.keyCode==KeyCode.RightArrow){rulesPage=Math.Min(5,rulesPage+1);Event.current.Use();}else if(Event.current.keyCode==KeyCode.LeftArrow){rulesPage=Math.Max(0,rulesPage-1);Event.current.Use();}}
    }
    void CloseRules(){helpOpen=false;rulesPage=0;}
    void RulesDetail(){
        Crop(RulesRect(445,171,1020,651),rulesArt,new Rect(440,820,3,3));
        Rect[] icons={new Rect(464,187,48,44),new Rect(158,279,42,42),new Rect(157,354,43,43),new Rect(157,430,43,43),new Rect(157,505,43,43),new Rect(158,579,42,42)};
        RulesIcon(icons[rulesPage],467,187,48);RulesText(530,187,870,63,rulesTitles[rulesPage],34,true);
        string intro="";string[] titles,bodies;
        switch(rulesPage){
            case 0:
                intro="2~4명이 32칸의 도시를 걸으며 대학생활부터 은퇴까지 함께합니다.";
                titles=new[]{"첫 선택은 여름방학","주사위와 도착 사건","순위와 인생 목표"};
                bodies=new[]{"각자 첫 차례에 여름방학을 어떻게 보내고 싶은지 먼저 고릅니다.\n선택 결과를 확인한 뒤 그 자리에서 주사위를 굴립니다.","주사위 하나로 1~6칸을 이동하고, 도착한 칸의 이야기를 만납니다.\n같은 판에서 세 번의 공동 활동과 한 번의 공통 전환점이 열립니다.","성장도 100에 처음 도달한 라운드로 순위를 정합니다.\n모두 은퇴와 회고까지 끝내면 각자의 목표 달성과 엔딩을 확인합니다."};break;
            case 1:
                intro="차례인 사람과 지금 할 일은 화면 위와 오른쪽에 표시됩니다.";
                titles=new[]{"한 PC 또는 LAN에서 시작","내 차례에 선택하고 이동","보드 끝에서 은퇴"};
                bodies=new[]{"한 PC에서는 대기실에서 인원을 정하고 차례대로 조작합니다.\nLAN에서는 같은 Wi-Fi의 방에 참가하고 모두 준비하면 방장이 시작합니다.","첫 방학 이후에는 주사위를 굴리고 도착 사건을 고릅니다.\n진로·직업 같은 주요 이야기가 열리면 먼저 진행하고 남은 사건은 이어집니다.","주사위가 마지막 칸을 넘는 경우에도 보드 끝에서 멈춥니다.\n남은 이야기를 마치면 완주하며, 다른 사람이 끝낼 때까지 기다립니다."};break;
            case 2:
                intro="선택마다 다른 변화가 쌓이고, 나만의 인생으로 이어집니다.";
                titles=new[]{"20초 선택 · 주의 이벤트는 즉시 적용","3개 진로 · 12개 직업","아이템으로 준비하기"};
                bodies=new[]{"일반 사건은 20초, 직업은 35초 안에 선택합니다.\n시간을 넘기면 기본 선택이 적용되고, 주의 이벤트는 도착 즉시 효과가 적용됩니다.","2단계에서 진로를, 3단계에서 해당 진로의 직업을 선택합니다.\n4단계에서 만나는 전환점은 첫 추첨 결과를 모두에게 차례로 적용합니다.","가방에는 아이템을 최대 3개 보관하며 개인 차례에 사용합니다.\n할인권은 유료 선택 확정 때 소모되어 돈 비용을 최대 5 줄입니다."};break;
            case 3:
                intro="혼자 하는 선택 사이에, 친구들과 함께하는 시간이 있습니다.";
                titles=new[]{"세 번의 공동 활동","각자의 참여 선택","채팅과 감정 표현"};
                bodies=new[]{"모두 처음 이동한 뒤 첫 모임이 열립니다.\n두 번째와 세 번째 모임은 전원이 각각 3단계와 5단계에 도달하면 열립니다.","15초 안에 참여 또는 휴식을 고릅니다. 시간이 지나면 쉬게 됩니다.\n두 명 이상 참여하면 인간관계가 3 증가하며, 함께한 사람과 결과가 기록됩니다.","도시의 대화에서 채팅과 박수·축하·응원 등을 모두가 볼 수 있습니다.\n대화하는 동안에도 차례의 제한 시간은 계속 흐릅니다."};break;
            case 4:
                intro="다섯 가지 능력치가 선택과 목표 달성에 영향을 줍니다.";
                titles=new[]{"돈 · 지식","건강 · 행복 · 인간관계","효과를 확인하는 습관"};
                bodies=new[]{"시작 능력치는 다섯 가지 모두 10, 총 성장도 50/100입니다.\n돈도 다른 능력치와 함께 총합 100의 한도를 공유합니다.","모든 능력치는 0 이상이며, 다섯 능력치의 총합은 100 이하입니다.\n증가분은 남은 성장 여유만큼만 반영됩니다.","선택지와 아이템의 효과를 먼저 살펴보세요.\n높은 점수뿐 아니라 자신이 선택한 인생 목표도 함께 생각해보세요."};break;
            default:
                intro="성장도 100에 가장 이른 라운드에 도달한 사람이 승리합니다.";
                titles=new[]{"같은 라운드에 도달하면 공동 순위","나의 인생 목표","마지막 성장, 회고, 엔딩"};
                bodies=new[]{"같은 라운드에 100에 도달하면 공동 순위입니다.\n이후 성장도가 내려가도 처음 도달한 라운드는 기록에 남습니다.","최종 능력치로 판정합니다. 경제적 안정은 돈 35, 행복한 일상은 행복·인간관계 각 25, 균형 있는 생활은 모든 능력치 15 이상입니다.","모두 완주한 뒤 필요한 사람만 최대 세 번 더 성장합니다.\n모두 회고를 마치면 직업, 선택 기록, 최종 능력치에 맞는 엔딩이 열립니다."};break;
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
