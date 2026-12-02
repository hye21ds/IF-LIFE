using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 메인, 로비, 안내와 설정 화면
public partial class IFLifeApp {
    void LobbyScreen(){
        Backdrop(.57f);TopBar();Txt(new Rect(200,114,1200,55),"같은 도시, 서로 다른 시작",34,cream,true,TextAnchor.MiddleCenter);Txt(new Rect(200,179,1200,30),"캐릭터와 인생 목표를 선택하고 준비해주세요. 모두 같은 능력치로 시작합니다.",18,faint,false,TextAnchor.MiddleCenter);Rule(420,229,760);
        for(int i=0;i<4;i++){
            float x=55+i*376;Frame(new Rect(x,268,360,438),true);
            if(i>=game.s.players.Count){Txt(new Rect(x+20,400,320,80),"함께할 친구를 기다리는 중",21,muted,false,TextAnchor.MiddleCenter);if(!network&&Button(new Rect(x+40,535,280,55),"플레이어 추가 +",true)){int next=game.s.players.Count;game.Add(names[next],next,next%3);game.s.players[next].ready=true;}continue;}
            var p=game.s.players[i];bool editable=!network||i==me;Medallion(x+180,345,51,p.avatar);Txt(new Rect(x+30,410,300,32),"PLAYER "+(i+1).ToString("00"),14,muted,true,TextAnchor.MiddleCenter);
            if(!network)p.name=GUI.TextField(new Rect(x+33,447,294,44),p.name,12,uiInput);else Txt(new Rect(x+30,445,300,46),p.name,26,ink,true,TextAnchor.MiddleCenter);
            if(Button(new Rect(x+33,506,294,43),"캐릭터 · "+avatarNames[p.avatar],false,editable))Send("avatar",(p.avatar+1)%4,player:i);
            if(Button(new Rect(x+33,562,294,48),"목표 · "+LifeGame.Goals[p.goal],false,editable))Send("goal",(p.goal+1)%3,player:i);
            if(Button(new Rect(x+33,637,294,46),p.ready?"✓  준비 완료":"준비하기",p.ready,editable))Send("ready",player:i);
        }
        Txt(new Rect(75,755,930,50),network?"방 주소  "+(client?address:LocalIP())+"  ·  방 코드 "+RoomCodeForAddress(client?address:LocalIP())+" · 같은 Wi-Fi/LAN":"로컬 플레이 · 각자의 차례에 번갈아 선택합니다.",18,cream);
        if(Button(new Rect(1085,751,455,66),client?"방장의 시작을 기다리는 중":"우리의 인생 시작하기  →",true,!client&&game.s.players.Count>=2&&game.s.players.All(p=>p.ready)))StartGame();
    }

    void HelpScreen(){
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.75f));Frame(new Rect(250,105,1100,688),true);Txt(new Rect(300,135,1000,57),"IF LIFE · 게임 안내",33,ink,true,TextAnchor.MiddleCenter);Rule(310,211,980);
        string[] titles={"01  도시를 걸어보세요","02  나만의 선택을 남기세요","03  같은 도시에 함께하세요"};string[] bodies={"6단계, 40칸의 도시에서 인생을 경험합니다.\n각 단계의 첫 라운드에는 주사위를 굴립니다.\n둘째 라운드에는 주요 분기 사건을 만납니다.","사건마다 돈·지식·건강·행복·인간관계가 바뀝니다.\n선택 시간은 20초이며 미입력 시 무료 선택을 합니다.\n첫 방학은 다음 사건으로, 진로 선택은 엔딩으로 이어집니다.","1·3·5단계가 끝나면 함께하는 모임이 열립니다.\n채팅과 감정표현으로 친구의 선택에 반응해보세요.\n마지막에는 서로의 인생 카드를 함께 돌아봅니다."};
        for(int i=0;i<3;i++){float y=248+i*147;Txt(new Rect(310,y,980,35),titles[i],23,ink,true);Txt(new Rect(317,y+48,970,80),bodies[i],18,muted);}if(Button(new Rect(1080,717,210,48),"알겠어요",true))helpOpen=false;
    }

    void SettingsScreen(){
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.7f));Frame(new Rect(465,216,670,468),true);Txt(new Rect(505,248,590,55),"게임 설정",31,ink,true,TextAnchor.MiddleCenter);Rule(510,323,580);Txt(new Rect(520,355,560,35),"화면 크기",19,ink,true);if(Button(new Rect(520,403,270,49),"1280 × 720"))Screen.SetResolution(1280,720,FullScreenMode.Windowed);if(Button(new Rect(808,403,270,49),"1600 × 900"))Screen.SetResolution(1600,900,FullScreenMode.Windowed);if(Button(new Rect(520,474,558,49),Screen.fullScreen?"창 모드로 전환":"전체 화면으로 전환"))Screen.fullScreen=!Screen.fullScreen;Txt(new Rect(520,553,558,35),"창 크기에 맞춰 화면 비율이 유지됩니다.",15,muted,false,TextAnchor.MiddleCenter);if(Button(new Rect(833,604,245,49),"설정 닫기",true))settings=false;
    }
}
}
