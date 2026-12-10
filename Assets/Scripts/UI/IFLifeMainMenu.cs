using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    Texture2D mainMenuArt;
    GUIStyle menuInput;
    bool showAchievements;
    bool onlineEntrySelected;
    string roomCode="";
    readonly HashSet<string> unlockedEndings=new HashSet<string>();
    public static Rect MainMenuAvatarBounds(int avatar)=>new Rect(1051+avatar*112,256,106,92);

    void MainScreen(){
        if(mainMenuArt==null)mainMenuArt=Resources.Load<Texture2D>("MainMenu/campus-at-blue-hour");
        if(mainMenuArt!=null)GUI.DrawTexture(new Rect(0,0,1600,900),mainMenuArt,ScaleMode.ScaleAndCrop);
        else Backdrop(.45f);

        Txt(new Rect(83,55,638,106),"IF LIFE",82,cream,true,TextAnchor.MiddleLeft,true);
        Txt(new Rect(86,168,650,43),"같은 도시에서, 서로 다른 인생",32,cream,true);
        OneLine(new Rect(87,216,620,28),"2~4인 · 대학생활부터 은퇴까지",19,cream);
        MainMenuLibrary();

        Frame(new Rect(1020,58,520,763),true);
        OneLine(new Rect(1051,82,458,49),"새 인생 시작",36,navy,true);
        Rule(1051,145,458);
        OneLine(new Rect(1051,156,458,27),"플레이어 이름",21,ink,true);
        playerName=MainMenuField(new Rect(1051,188,458,45),"menu.playerName",playerName,12,"이름을 입력하세요");

        OneLine(new Rect(1051,235,458,23),"캐릭터",19,ink,true);
        for(int i=0;i<avatarNames.Length;i++){
            var r=MainMenuAvatarBounds(i);
            if(Button(r,"",previewAvatar==i))previewAvatar=i;
            DrawCharacterPortrait(new Rect(r.center.x-25,r.y+7,50,50),i,0);
            OneLine(new Rect(r.x+3,r.y+61,r.width-6,25),avatarNames[i],18,cream,true,TextAnchor.MiddleCenter);
        }

        OneLine(new Rect(1051,357,458,27),"내 인생 목표",21,ink,true);
        for(int i=0;i<LifeGame.Goals.Length;i++)
            if(Button(new Rect(1051+i*153,389,146,45),LifeGame.Goals[i],previewGoal==i))previewGoal=i;
        OneLine(new Rect(1051,449,458,42),LifeGame.GoalCriteria(previewGoal),20,ink,true,TextAnchor.MiddleCenter);
        Rule(1051,500,458);

        if(EventAction(new Rect(1051,507,458,62),"한 PC에서 함께하기  →",20,true,!ConnectingRoom)){
            SetupLocal();
            var first=game.s.players[0];
            first.name=string.IsNullOrWhiteSpace(playerName)?"플레이어 1":playerName.Trim();
            first.avatar=previewAvatar;
            first.goal=previewGoal;
            game.s.players[1].name="플레이어 2";
        }
        if(Button(new Rect(1051,579,223,53),"LAN 방 만들기",false,!ConnectingRoom)){
            onlineEntrySelected=false;
            Host();
        }
        if(Button(new Rect(1286,579,223,53),"온라인 방 만들기",false,!ConnectingRoom)){
            onlineEntrySelected=true;
            BeginOnlineRoom(true);
        }

        OneLine(new Rect(1051,648,458,27),"친구 방 참가",19,ink,true);
        DrawRoomEntry();

        if(Button(new Rect(1325,839,215,40),isGuest?"로그인 화면":"로그아웃",false,!authBusy))
            StartCoroutine(LogoutAccount());
        DrawDevelopmentShortcut(new Rect(1020,839,230,40));
    }

    void MainMenuLibrary(){
        Frame(new Rect(82,787,620,59));
        if(Button(new Rect(91,796,145,41),"게임 안내")){rulesPage=0;helpOpen=true;}
        if(Button(new Rect(243,796,145,41),"지난 기록")){showRecords=true;ReadRecords();}
        if(Button(new Rect(395,796,145,41),"엔딩 도감")){ReadAchievements();showAchievements=true;}
        if(Button(new Rect(547,796,145,41),"설정")){practicePickerOpen=false;settings=true;}
    }

    string MainMenuField(Rect bounds,string control,string value,int maxLength,string placeholder){
        if(menuInput==null)
            menuInput=new GUIStyle(uiInput){fontSize=23,padding=new RectOffset(14,12,8,6)};
        GUI.SetNextControlName(control);
        string entered=GUI.TextField(bounds,value,maxLength,menuInput);
        if(GUI.GetNameOfFocusedControl()==control)
            Input.compositionCursorPos=GUIUtility.GUIToScreenPoint(new Vector2(bounds.x+14,bounds.yMax));
        else if(string.IsNullOrEmpty(entered))
            OneLine(new Rect(bounds.x+14,bounds.y+5,bounds.width-28,bounds.height-10),placeholder,20,muted);
        return entered;
    }

    void DrawRoomEntry(){
        if(Button(new Rect(1299,642,96,34),"LAN",!onlineEntrySelected,!ConnectingRoom)&&onlineEntrySelected){
            onlineEntrySelected=false;
            roomCode=notice="";
        }
        if(Button(new Rect(1405,642,104,34),"온라인",onlineEntrySelected,!ConnectingRoom)&&!onlineEntrySelected){
            onlineEntrySelected=true;
            roomCode=notice="";
        }
        var key=Event.current;
        bool submit=GUI.enabled&&!ConnectingRoom&&GUI.GetNameOfFocusedControl()=="menu.roomCode"&&key.type==EventType.KeyDown&&
            (key.keyCode==KeyCode.Return||key.keyCode==KeyCode.KeypadEnter)&&string.IsNullOrEmpty(Input.compositionString);
        if(submit)key.Use();
        bool enabled=GUI.enabled;
        GUI.enabled=enabled&&!ConnectingRoom;
        string entered=MainMenuField(new Rect(1051,684,336,49),"menu.roomCode",roomCode,64,
            onlineEntrySelected?"받은 온라인 코드":"받은 LAN 코드 또는 IPv4");
        if(entered!=roomCode&&!ConnectingRoom)notice="";
        roomCode=entered;
        GUI.enabled=enabled;
        if(Button(new Rect(1397,684,112,49),ConnectingRoom?"취소":"참가",true)||submit){
            if(ConnectingRoom)LeavePendingLanRoom("방 연결을 취소했습니다.");
            else if(onlineEntrySelected){
                if(TryOnlineRoomCode(roomCode,out string onlineCode))BeginOnlineRoom(false,onlineCode);
                else notice="방장이 보내 준 온라인 코드를 확인해주세요.";
            }
            else if(TryRoomAddress(roomCode,out string target)){address=target;Join();}
            else notice="방 코드(IF-XXXXXXXX) 또는 방장의 IPv4 주소를 확인해주세요.";
        }
        if(!string.IsNullOrEmpty(notice))Txt(new Rect(1051,749,458,52),notice,19,ink,true);
    }
    public static string RoomCodeForAddress(string address){
        System.Net.IPAddress ip;if(!System.Net.IPAddress.TryParse(address,out ip)||ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork)return "";
        return "IF-"+BitConverter.ToString(ip.GetAddressBytes()).Replace("-","");
    }
    public static bool TryRoomAddress(string input,out string address){
        address="";input=(input??"").Trim();System.Net.IPAddress ip;
        if(System.Net.IPAddress.TryParse(input,out ip)&&ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork){address=ip.ToString();return true;}
        if(!System.Text.RegularExpressions.Regex.IsMatch(input,"^IF-[0-9a-fA-F]{8}$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))return false;
        var bytes=new byte[4];for(int i=0;i<4;i++)bytes[i]=Convert.ToByte(input.Substring(3+i*2,2),16);address=new System.Net.IPAddress(bytes).ToString();return true;
    }
    void ReadAchievements(){
        unlockedEndings.Clear();if(!Directory.Exists(RecordsPath))return;
        foreach(var path in Directory.GetFiles(RecordsPath,"*.json"))try{
            var record=JsonUtility.FromJson<Session>(File.ReadAllText(path));
            foreach(var p in record.players){
                if(p.systemVersion<2||!LifeGame.EndingUnlocked(p))continue;
                var ending=game.GetEnding(p);
                if(game.AllEndings.Any(authored=>authored.id==ending.id))unlockedEndings.Add(ending.title);
            }
        }catch{ /* Skip an incomplete or unreadable local record. */ }
    }
    void AchievementsScreen(){
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.75f));Frame(new Rect(310,95,980,710),true);
        Txt(new Rect(350,125,900,55),"우리의 인생 업적",33,ink,true,TextAnchor.MiddleCenter);Rule(365,205,870);
        Txt(new Rect(365,222,870,36),"이 PC에서 완료한 인생 기록 · 대표 엔딩 "+unlockedEndings.Count+" / 36",19,muted,false,TextAnchor.MiddleCenter);
        historyScroll=GUI.BeginScrollView(new Rect(350,275,900,435),historyScroll,new Rect(0,0,870,game.AllEndings.Length/2*128));
        for(int i=0;i<game.AllEndings.Length;i++){
            var ending=game.AllEndings[i];bool unlocked=unlockedEndings.Contains(ending.title);float x=5+(i%2)*433,y=5+(i/2)*128;
            Frame(new Rect(x,y,427,110));EventIcon(19,new Rect(x+22,y+26,42,40));
            Txt(new Rect(x+76,y+19,333,45),ending.title,21,unlocked?gold:faint,true);Txt(new Rect(x+76,y+69,333,28),unlocked?"✓ 달성":"아직 만나지 않은 인생",16,unlocked?cream:faint);
        }
        GUI.EndScrollView();
        if(Button(new Rect(1000,726,230,48),"로비로 돌아가기",true))showAchievements=false;
    }
}
}
