using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
// 메인, 로비, 안내와 설정 화면
public partial class IFLifeApp {
    public static string BuildVersionLabel=>"빌드 "+Application.version+" · LAN "+LanProtocolVersion+" · Unity "+Application.unityVersion;

    void LobbyScreen(){
        Backdrop(.63f);
        TopBar();
        if(!started)return;
        OneLine(new Rect(200,109,1200,55),network?"LAN 대기실":"한 PC 대기실",36,cream,true,TextAnchor.MiddleCenter);
        string instruction=network?"내 캐릭터와 목표를 정한 뒤 준비하세요. 모두 준비하면 방장이 시작합니다.":
            "참가자마다 이름, 캐릭터, 목표를 정하세요. 한 PC에서 차례대로 조작합니다.";
        OneLine(new Rect(200,175,1200,35),instruction,21,cream,false,TextAnchor.MiddleCenter);
        OneLine(new Rect(200,215,1200,30),"기본 목표 달성률로 순위를 정하고, 기본 100%끼리는 심화 달성률을 비교합니다.",19,gold,true,TextAnchor.MiddleCenter);
        Rule(420,255,760);
        var players=game.s.players;
        for(int i=0;i<4;i++){
            float x=55+i*376;
            bool occupied=i<players.Count;
            Frame(new Rect(x,268,360,438),occupied);
            if(!occupied){
                OneLine(new Rect(x+20,410,320,46),network?"참가자 대기":"플레이어 "+(i+1)+" 자리",21,faint,true,TextAnchor.MiddleCenter);
                if(!network&&i==players.Count&&Button(new Rect(x+40,511,280,55),"+ 플레이어 추가")){
                    int nextAvatar=Enumerable.Range(0,avatarNames.Length).First(index=>players.All(p=>p.avatar!=index));
                    int nextNumber=3;
                    while(players.Any(p=>p.name=="플레이어 "+nextNumber))nextNumber++;
                    game.Add("플레이어 "+nextNumber,nextAvatar,players.Count%LifeGame.Goals.Length);
                    GUI.FocusControl(null);
                    return;
                }
                continue;
            }
            var p=players[i];bool editable=!network||i==me;Medallion(x+180,345,51,p.avatar);
            string seat=network?(i==0?"방장":"참가자")+(i==me?(p.ready?" · 나 · 준비 완료":" · 나"):""):"플레이어 "+(i+1);
            Txt(new Rect(x+30,410,300,32),seat,16,muted,true,TextAnchor.MiddleCenter);
            if(!network){
                string inputName="lobby.name."+i;
                GUI.SetNextControlName(inputName);
                p.name=GUI.TextField(new Rect(x+33,447,294,44),p.name,12,uiInput);
                if(GUI.GetNameOfFocusedControl()==inputName)
                    Input.compositionCursorPos=GUIUtility.GUIToScreenPoint(new Vector2(x+46,491));
            }else Txt(new Rect(x+30,445,300,46),p.name,26,ink,true,TextAnchor.MiddleCenter);
            LobbyPicker(new Rect(x+33,498,294,39),"캐릭터",avatarNames,p.avatar,editable,"avatar",i);
            LobbyPicker(new Rect(x+33,542,294,41),"목표",LifeGame.Goals,p.goal,editable,"goal",i);
            OneLine(new Rect(x+28,585,304,22),"기본 · "+LifeGame.GoalCriteria(p),16,ink,true,TextAnchor.MiddleCenter);
            OneLine(new Rect(x+28,608,304,23),"심화 · "+LifeGame.StretchGoalCriteria(p),16,ink,false,TextAnchor.MiddleCenter);
            if(network){
                if(editable){
                    if(Button(new Rect(x+33,637,294,46),p.ready?"준비 취소":"준비 완료",!p.ready))Send("ready",player:i);
                }else OneLine(new Rect(x+33,637,294,46),p.ready?"준비 완료":"준비 중",18,ink,true,TextAnchor.MiddleCenter);
            }else if(i>=2&&Button(new Rect(x+67,637,226,46),"이 플레이어 빼기")){
                players.RemoveAt(i);
                GUI.FocusControl(null);
                return;
            }
        }
        if(network){
            string lanAddress=client?address:LocalIP();
            string code=RoomCodeForAddress(lanAddress);
            if(code.Length==0){
                OneLine(new Rect(75,751,715,33),"활성 LAN 주소가 없습니다. Wi-Fi 또는 이더넷을 확인해주세요.",18,cream,true);
                if(!client&&Button(new Rect(770,751,240,45),"주소 새로 찾기"))RefreshLanAddresses();
            }else{
                OneLine(new Rect(75,747,460,36),"방 코드  "+code,24,cream,true);
                OneLine(new Rect(75,787,900,31),client?"같은 Wi-Fi/LAN · "+lanAddress:"같은 Wi-Fi/LAN에 있는 친구에게 방 코드를 보내세요.",18,cream);
                if(Button(new Rect(530,754,225,45),"방 코드 복사")){
                    GUIUtility.systemCopyBuffer=code;
                    notice="방 코드를 복사했습니다.";
                }
                if(!client&&hostLanAddresses.Length>1&&Button(new Rect(765,754,245,45),"다른 LAN 주소")){
                    hostLanAddressIndex=(hostLanAddressIndex+1)%hostLanAddresses.Length;
                    notice="";
                }
            }
        }else OneLine(new Rect(75,752,930,47),"게임이 시작되면 각자 첫 여름방학을 선택한 뒤 주사위를 굴립니다.",21,cream);
        int readyCount=players.Count(p=>p.ready&&p.connected);
        bool canStart=players.Count>=2&&(!network||readyCount==players.Count);
        if(network){
            string readySummary=readyCount+" / "+players.Count+"명 준비";
            if(players.Count<2)readySummary+=" · 최소 2명 필요";
            else if(!canStart)readySummary+=" · 준비 대기";
            OneLine(new Rect(1085,718,455,30),readySummary,19,cream,true,TextAnchor.MiddleCenter);
        }
        string startAction=client?(players[FocusPlayer].ready?"방장의 게임 시작을 기다리는 중":"위에서 내 준비를 완료하세요"):
            (network?"게임 시작  →":players.Count+"명으로 게임 시작  →");
        if(Button(new Rect(1085,752,455,66),startAction,true,!client&&canStart)){
            if(!network)
                foreach(var player in players)player.ready=true;
            StartGame();
        }
        OneLine(new Rect(75,833,1000,31),BuildVersionLabel,18,faint);
    }

    void LobbyPicker(Rect rect,string label,string[] values,int selected,bool editable,string command,int player){
        if(!editable){
            OneLine(rect,label+" · "+values[selected],18,ink,true,TextAnchor.MiddleCenter);
            return;
        }
        const float arrowWidth=43;
        var value=new Rect(rect.x+arrowWidth+4,rect.y,rect.width-2*arrowWidth-8,rect.height);
        Frame(value);
        OneLine(value,label+" · "+values[selected],18,cream,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(rect.x,rect.y,arrowWidth,rect.height),"◀"))
            Send(command,(selected+values.Length-1)%values.Length,player:player);
        if(Button(new Rect(rect.xMax-arrowWidth,rect.y,arrowWidth,rect.height),"▶"))
            Send(command,(selected+1)%values.Length,player:player);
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
        if(Button(new Rect(520,650,558,47),reduceMotion?"화면 효과 · 간소화":"화면 효과 · 기본")){
            reduceMotion=!reduceMotion;
            PlayerPrefs.SetInt(ReduceMotionPreference,reduceMotion?1:0);
            PlayerPrefs.Save();
        }
        if(CanOpenPractice&&Button(new Rect(520,711,265,43),"단계 연습 · 자유 진행"))practicePickerOpen=true;
        if(Button(new Rect(833,711,245,43),"설정 닫기",true))settings=false;
    }
}
}
