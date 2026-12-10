using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    void ResetMatchViews(){saved=false;ResetPhysicalDice();ResetCharacterPresentation();inventoryOpen=helpOpen=settings=showRecords=showAchievements=boardOnly=chatOpen=false;inspectedPlayer=-1;negativeBagTab=false;notice="새로운 인생에 다시 도전합니다. 준비 후 시작하세요.";}
    void NavigationRouteScreen(){
        Fill(new Rect(0,130,1600,770),new Color(.02f,.035f,.07f,.97f));Frame(new Rect(180,190,1240,555));
        OneLine(new Rect(230,225,1140,65),game.Current.name+" · "+(game.s.stage+1)+"단계 진로 준비",33,gold,true,TextAnchor.MiddleCenter);
        Txt(new Rect(260,320,1080,82),"선택한 단계에서 진행하려면 진로와 직업이 필요합니다.\n능력치와 기존 기록을 유지한 채 원하는 진로를 골라 주세요.",25,cream,false,TextAnchor.MiddleCenter);
        string[] routes={"취업","창업","대학원 진학"};for(int i=0;i<3;i++)if(Button(new Rect(270+i*365,485,330,96),routes[i],true,MyTurn))Send("navigation-route",i);
    }
    string RaceHeader(){if(game.s.freeStageNavigation)return "자유 진행 · 우리의 인생 기록";var winners=game.s.players.Where(game.RaceWinner).Select(p=>p.name).ToArray();return winners.Length==0?"우리의 인생 도전 결과":(winners.Length>1?"공동 승리 · ":"승리 · ")+string.Join(" · ",winners)+" · 가장 이른 라운드에 성장도 100 달성!";}
}
}
