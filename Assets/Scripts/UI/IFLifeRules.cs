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
        for(int i=0;i<6;i++){
            if(i==rulesPage&&i>0)Outline(RulesRect(128,187+i*76,280,69),3,gold);
            if(RulesHit(128,187+i*76,280,69,rulesTitles[i]))rulesPage=i;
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
                intro="32칸 도시 보드에서 선택을 쌓아 나만의 인생을 만듭니다.";
                titles=new[]{"32칸 · 6단계의 인생","두 주사위의 합계로 이동","12번의 개인 사건과 3번의 공동 활동"};
                bodies=new[]{"대학생활부터 은퇴 이후까지 6단계를 차례로 진행합니다.\n각 칸의 이름에 맞는 이야기와 두 가지 선택지가 나옵니다.","각 주사위는 1 또는 2가 50%씩 나옵니다. 합계 2·3·4칸은 25%·50%·25%입니다.\n단계의 마지막 칸을 넘으면 그 칸에서 멈춥니다.","각 단계는 일반 사건과 주요 분기 사건을 한 번씩 경험합니다.\n3단계 뒤 전환점 룰렛을 거치며, 100이 되어도 6단계까지 진행합니다."};break;
            case 1:
                intro="2~4명이 32칸 보드의 6단계를 함께 경험합니다.";
                titles=new[]{"01  함께 시작 준비","02  주사위와 개인 사건","03  인생을 돌아보기"};
                bodies=new[]{"이름·캐릭터·인생 목표를 고른 뒤 모두 준비합니다.\n한 PC에서는 차례대로 선택하고, 방 접속은 같은 Wi-Fi/LAN에서 이용합니다.","1라운드: 주사위 두 개의 합계로 이동하고 도착 칸의 사건을 선택합니다.\n2라운드: 단계의 마지막 칸에서 주요 분기 사건을 선택합니다.","개인 사건 12회에 방학 후속 이야기 1회, 공동 활동 3회가 이어집니다.\n마지막에는 서로의 선택과 대표 엔딩을 함께 확인합니다."};break;
            case 2:
                intro="선택마다 다른 변화가 쌓이고, 나만의 인생으로 이어집니다.";
                titles=new[]{"20초 선택 · 주의 이벤트는 즉시 적용","3개 진로 · 12개 직업","아이템으로 준비하기"};
                bodies=new[]{"일반 사건은 20초 안에 선택하며 미선택 시 무료 기본 선택이 진행됩니다.\n주의표시 칸은 부정 카드가 즉시 적용되며 감소 전·후 값이 표시됩니다.","도착 칸의 사건을 먼저 처리하고 2단계에는 방학 후속 사건도 이어집니다. 3단계에서 직업을 고르면 전용 사건과 엔딩에 반영됩니다.\n돈이 부족한 유료 선택지는 선택할 수 없습니다.","가방에는 아이템을 최대 3개 보관하며 개인 차례에 사용합니다.\n할인권은 돈을 쓰는 선택 확정 시 소모되어 비용을 5 줄입니다."};break;
            case 3:
                intro="혼자 하는 선택 사이에, 친구들과 함께하는 시간이 있습니다.";
                titles=new[]{"세 번의 공동 활동","각자의 참여 선택","채팅과 감정 표현"};
                bodies=new[]{"1·3·5단계가 끝나면 함께하는 모임이 열립니다.\n플레이어의 참여 선택에 따라 결과가 달라집니다.","모임의 비용과 효과를 확인하고 참여 여부를 고릅니다.\n공동 활동의 결과는 한 번만 적용되고 다음 단계로 넘어갑니다.","친구의 선택에 박수·축하·응원 등으로 반응할 수 있습니다.\n같은 도시에 살아가는 서로의 이야기를 나눠보세요."};break;
            case 4:
                intro="다섯 가지 능력치가 선택과 목표 달성에 영향을 줍니다.";
                titles=new[]{"돈 · 지식","건강 · 행복 · 인간관계","효과를 확인하는 습관"};
                bodies=new[]{"시작 능력치는 다섯 가지 모두 10, 총 성장도 50/100입니다.\n돈도 다른 능력치와 함께 총합 100의 한도를 공유합니다.","모든 능력치는 0 이상이며, 다섯 능력치의 총합은 100 이하입니다.\n증가분은 남은 성장 여유만큼만 반영됩니다.","선택지와 아이템의 효과를 먼저 살펴보세요.\n높은 점수뿐 아니라 자신이 선택한 인생 목표도 함께 생각해보세요."};break;
            default:
                intro="6단계를 마치면 가장 이른 라운드에 성장도100을 기록한 사람이 승리합니다.";
                titles=new[]{"나의 인생 목표","직업마다 세 가지 엔딩","마지막 성장과 기록"};
                bodies=new[]{"경제적 안정: 돈 35 이상. 행복한 일상: 행복 25·인간관계 25 이상.\n균형 있는 생활: 다섯 능력치가 모두 15 이상.","12개 직업마다 능력치와 주요 선택 기록으로 3개 중 하나가 결정됩니다.\n같은 라운드에100을 채우면 입력 순서와 관계없이 공동 승리합니다.","6단계 후 과거 선택과 연결된 마지막 이야기 최대3개로 성장합니다.\n마지막 회고를 완료해야 공개되며, 완료 기록은 이 PC에 저장됩니다."};break;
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
