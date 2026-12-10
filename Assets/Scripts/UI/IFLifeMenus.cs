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
        var players=game.s.players;
        for(int i=0;i<4;i++){
            float x=55+i*376;Frame(new Rect(x,268,360,438),true);
            if(i>=players.Count){Txt(new Rect(x+20,400,320,80),"함께할 친구를 기다리는 중",21,muted,false,TextAnchor.MiddleCenter);if(!network&&Button(new Rect(x+40,535,280,55),"플레이어 추가 +",true)){int next=players.Count;game.Add(names[next],next,next%3);players[next].ready=true;}continue;}
            var p=players[i];bool editable=!network||i==me;Medallion(x+180,345,51,p.avatar);
            string seat=network?(i==0?"방장":"참가자")+(i==me?" · 나":""):"플레이어 "+(i+1);
            Txt(new Rect(x+30,410,300,32),seat,16,muted,true,TextAnchor.MiddleCenter);
            if(!network)p.name=GUI.TextField(new Rect(x+33,447,294,44),p.name,12,uiInput);else Txt(new Rect(x+30,445,300,46),p.name,26,ink,true,TextAnchor.MiddleCenter);
            if(Button(new Rect(x+33,506,294,43),"캐릭터 · "+avatarNames[p.avatar],false,editable))Send("avatar",(p.avatar+1)%4,player:i);
            if(Button(new Rect(x+33,558,294,45),"목표 · "+LifeGame.Goals[p.goal],false,editable))Send("goal",(p.goal+1)%3,player:i);
            OneLine(new Rect(x+33,605,294,25),LifeGame.GoalCriteria(p.goal),16,ink,false,TextAnchor.MiddleCenter);
            if(Button(new Rect(x+33,637,294,46),p.ready?"✓  준비 완료":"준비하기",p.ready,editable))Send("ready",player:i);
        }
        if(network){
            string lanAddress=client?address:LocalIP();
            string code=RoomCodeForAddress(lanAddress);
            if(code.Length==0){
                OneLine(new Rect(75,751,715,33),"활성 LAN 주소가 없습니다. Wi-Fi 또는 이더넷을 확인해주세요.",18,cream,true);
                if(!client&&Button(new Rect(770,751,240,45),"주소 새로 찾기"))RefreshLanAddresses();
            }else{
                OneLine(new Rect(75,747,460,36),"방 코드  "+code,24,cream,true);
                OneLine(new Rect(75,790,680,28),"같은 Wi-Fi/LAN · "+lanAddress,17,faint);
                if(Button(new Rect(530,754,225,45),"방 코드 복사")){
                    GUIUtility.systemCopyBuffer=code;
                    notice="방 코드를 복사했습니다.";
                }
                if(!client&&hostLanAddresses.Length>1&&Button(new Rect(765,754,245,45),"다른 LAN 주소")){
                    hostLanAddressIndex=(hostLanAddressIndex+1)%hostLanAddresses.Length;
                    notice="";
                }
            }
        }else Txt(new Rect(75,755,930,50),"로컬 플레이 · 각자의 차례에 번갈아 선택합니다.",18,cream);
        int readyCount=players.Count(p=>p.ready&&p.connected);
        bool canStart=players.Count>=2&&readyCount==players.Count;
        string readySummary=players.Count+"명 중 "+readyCount+"명 준비";
        if(players.Count<2)readySummary+=" · 최소 2명 필요";
        else if(!canStart)readySummary+=" · 준비 대기";
        OneLine(new Rect(1085,718,455,30),readySummary,18,cream,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(1085,752,455,66),client?"방장의 시작을 기다리는 중":"우리의 인생 시작하기  →",true,!client&&canStart))StartGame();
    }

    bool practicePickerOpen;

    bool CanOpenPractice {get{return MatchInProgress&&!network&&!DiceVisible&&!BoardMoving&&!CharacterGrowthVisible&&!ItemPopupVisible;}}

    void PracticeStagePicker(){
        Frame(new Rect(425,125,750,650),true);
        OneLine(new Rect(476,157,648,57),"연습 · 자유 진행",33,ink,true,TextAnchor.MiddleCenter);
        Rule(486,225,628);
        Txt(new Rect(492,251,616,78),"단계를 고르면 모든 말이 그 단계 시작 칸으로 이동합니다. 이 판의 공식 순위는 기록하지 않습니다.",22,ink,false,TextAnchor.MiddleCenter);
        for(int stage=0;stage<LifeGame.Stages.Length;stage++){
            Rect action=new Rect(492+stage%2*318,351+stage/2*83,298,58);
            if(Button(action,(stage+1)+"단계 · "+LifeGame.Stages[stage],false,CanOpenPractice&&stage!=BoardPositionStage)){
                Send("jump-stage",stage);
                practicePickerOpen=settings=false;
                return;
            }
        }
        if(Button(new Rect(878,667,224,48),"설정으로 돌아가기"))practicePickerOpen=false;
    }

    void SettingsScreen(){
        InitializeAudio();
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.7f));
        if(practicePickerOpen){PracticeStagePicker();return;}
        Frame(new Rect(465,125,670,650),true);
        Txt(new Rect(505,151,590,55),"게임 설정",31,ink,true,TextAnchor.MiddleCenter);Rule(510,224,580);
        Txt(new Rect(520,247,560,35),"화면 크기",19,ink,true);
        if(Button(new Rect(520,291,270,49),"1280 × 720"))Screen.SetResolution(1280,720,FullScreenMode.Windowed);
        if(Button(new Rect(808,291,270,49),"1600 × 900"))Screen.SetResolution(1600,900,FullScreenMode.Windowed);
        if(Button(new Rect(520,359,558,49),Screen.fullScreen?"창 모드로 전환":"전체 화면으로 전환"))Screen.fullScreen=!Screen.fullScreen;
        Rule(520,431,558);AudioSettingsPanel();
        OneLine(new Rect(520,661,558,28),"음악과 효과음 설정은 이 PC에 저장됩니다.",16,muted,false,TextAnchor.MiddleCenter);
        if(CanOpenPractice&&Button(new Rect(520,711,265,43),"단계 연습 · 자유 진행"))practicePickerOpen=true;
        if(Button(new Rect(833,711,245,43),"설정 닫기",true))settings=false;
    }
}
}
