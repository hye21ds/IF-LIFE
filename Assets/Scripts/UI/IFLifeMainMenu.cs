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
    string roomCode="";
    readonly HashSet<string> unlockedEndings=new HashSet<string>();
    // The source is a Unity screenshot. Exclude its toolbar and letterboxing.
    public static Rect MainMenuViewport=new Rect(0,99,1540,859);
    public static Rect MainMenuRect(Rect source){return new Rect((source.x-MainMenuViewport.x)*1600/MainMenuViewport.width,(source.y-MainMenuViewport.y)*900/MainMenuViewport.height,source.width*1600/MainMenuViewport.width,source.height*900/MainMenuViewport.height);}
    Rect MenuRect(float x,float y,float w,float h){return MainMenuRect(new Rect(x,y,w,h));}
    void MenuCrop(Rect target,Rect source){if(mainMenuArt!=null)GUI.DrawTextureWithTexCoords(target,mainMenuArt,new Rect(source.x/1540f,1-(source.y+source.height)/1021f,source.width/1540f,source.height/1021f));}
    bool MenuHit(float x,float y,float w,float h,string tooltip){
        Rect r=MenuRect(x,y,w,h);
        if(GUI.enabled&&r.Contains(Event.current.mousePosition))Fill(r,new Color(1,1,1,.075f));
        bool hit=GUI.Button(r,new GUIContent("",tooltip),GUIStyle.none);if(hit)PlaySound("ui-click",.4f);return hit;
    }
    void MainScreen(){
        if(mainMenuArt==null)mainMenuArt=Resources.Load<Texture2D>("MainMenu/lobby-daylight-reference");
        if(mainMenuArt!=null)MenuCrop(new Rect(0,0,1600,900),MainMenuViewport);else Backdrop(.2f);
        MenuCrop(MenuRect(1114,147,190,47),new Rect(1114,147,3,47));
        OneLine(MenuRect(1114,144,190,52),"플레이어 설정",32,ink,true,TextAnchor.MiddleCenter);
        if(menuInput==null){menuInput=new GUIStyle{font=font,fontSize=21,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(12,12,0,0)};menuInput.normal.textColor=ink;menuInput.focused.textColor=ink;}
        // Blank only the input interiors: the gold field borders remain original artwork.
        MenuCrop(MenuRect(984,256,439,24),new Rect(1180,259,5,17));
        GUI.SetNextControlName("menu.playerName");
        playerName=GUI.TextField(MenuRect(977,250,452,36),playerName,12,menuInput);
        if(GUI.GetNameOfFocusedControl()=="menu.playerName")Input.compositionCursorPos=GUIUtility.GUIToScreenPoint(new Vector2(MenuRect(977,250,452,36).x,MenuRect(977,250,452,36).yMax));
        for(int i=0;i<4;i++){
            float x=987+i*115;
            DrawCharacterPortrait(MenuRect(x+20,346,59,59),i,0);
            MenuCrop(MenuRect(x+4,412,91,22),new Rect(1134,414,3,18));
            OneLine(MenuRect(x+1,408,99,30),(previewAvatar==i?"✓ ":"")+avatarNames[i],19,cream,true,TextAnchor.MiddleCenter);
            if(previewAvatar==i)Outline(MenuRect(x+19,345,61,61),2,gold);
            if(MenuHit(x,343,101,98,avatarNames[i]+" 선택"))previewAvatar=i;
        }
        for(int i=0;i<3;i++){
            float x=969+i*161;
            if(previewGoal==i)Outline(MenuRect(x+2,498,150,41),2,new Color(.72f,.46f,.14f));
            if(MenuHit(x,496,155,47,LifeGame.Goals[i]))previewGoal=i;
        }
        Fill(MenuRect(968,545,468,26),paper);
        OneLine(MenuRect(978,545,448,26),LifeGame.GoalCriteria(previewGoal),17,ink,true,TextAnchor.MiddleCenter);
        Fill(MenuRect(116,711,94,26),navy);
        OneLine(MenuRect(114,709,99,28),"이름 설정",15,cream,true,TextAnchor.MiddleCenter);
        if(MenuHit(111,652,107,94,"플레이어 이름 설정"))GUI.FocusControl("menu.playerName");
        if(MenuHit(224,652,115,94,"규칙 안내")){rulesPage=0;helpOpen=true;}
        if(MenuHit(341,652,113,94,"엔딩 업적")){ReadAchievements();showAchievements=true;}
        if(MenuHit(456,652,100,94,"설정"))settings=true;
        if(MenuHit(111,778,442,54,"지난 인생 기록 보기")){showRecords=true;ReadRecords();}
        if(Button(MenuRect(976,602,461,44),"한 PC에서 함께하기  →",true,!JoiningLanRoom)){
            SetupLocal();
            var first=game.s.players[0];
            first.name=string.IsNullOrWhiteSpace(playerName)?"플레이어 1":playerName.Trim();
            first.avatar=previewAvatar;
            first.goal=previewGoal;
            game.s.players[1].name="플레이어 2";
        }
        if(Button(MenuRect(976,657,461,44),"같은 Wi-Fi/LAN 방 만들기  →",true,!JoiningLanRoom))Host();
        MenuCrop(MenuRect(986,766,312,25),new Rect(1180,259,5,17));
        bool joinInputEnabled=GUI.enabled;
        var key=Event.current;
        bool submitCode=joinInputEnabled&&!JoiningLanRoom&&GUI.GetNameOfFocusedControl()=="menu.roomCode"&&key.type==EventType.KeyDown&&
            (key.keyCode==KeyCode.Return||key.keyCode==KeyCode.KeypadEnter)&&string.IsNullOrEmpty(Input.compositionString);
        if(submitCode)key.Use();
        GUI.enabled=joinInputEnabled&&!JoiningLanRoom;
        GUI.SetNextControlName("menu.roomCode");
        string enteredCode=GUI.TextField(MenuRect(976,761,333,36),roomCode,64,menuInput);
        if(enteredCode!=roomCode&&!JoiningLanRoom)notice="";
        roomCode=enteredCode;
        GUI.enabled=joinInputEnabled;
        bool roomCodeFocused=GUI.GetNameOfFocusedControl()=="menu.roomCode";
        if(string.IsNullOrEmpty(roomCode)&&!roomCodeFocused)OneLine(MenuRect(991,765,307,28),"받은 방 코드를 입력하세요",20,muted,true,TextAnchor.MiddleLeft);
        if(Button(MenuRect(1321,760,120,39),JoiningLanRoom?"취소":"방 참가",true)||submitCode){
            if(JoiningLanRoom)LeavePendingLanRoom("방 참가를 취소했습니다.");
            else if(TryRoomAddress(roomCode,out string target)){address=target;Join();}
            else notice="방 코드(IF-XXXXXXXX) 또는 방장의 IPv4 주소를 확인해주세요.";
        }
        Fill(MenuRect(962,809,491,38),paper);
        Txt(MenuRect(969,808,477,41),string.IsNullOrEmpty(notice)?"2~4명 · 방장을 포함해 같은 Wi-Fi/LAN에서 참가":notice,17,ink,true,TextAnchor.MiddleCenter);
        bool previous=GUI.enabled;GUI.enabled=previous&&!authBusy;
        if(MenuHit(1286,886,188,37,"로그아웃"))StartCoroutine(LogoutAccount());GUI.enabled=previous;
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
            Frame(new Rect(x,y,427,110));if(mainMenuArt!=null)MenuCrop(new Rect(x+18,y+24,44,44),new Rect(380,665,40,35));
            Txt(new Rect(x+76,y+19,333,45),ending.title,21,unlocked?gold:faint,true);Txt(new Rect(x+76,y+69,333,28),unlocked?"✓ 달성":"아직 만나지 않은 인생",16,unlocked?cream:faint);
        }
        GUI.EndScrollView();
        if(Button(new Rect(1000,726,230,48),"로비로 돌아가기",true))showAchievements=false;
    }
}
}
