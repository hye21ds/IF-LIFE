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
    // Pixel coordinates refer to the supplied 1672 x 941 artwork, including its icons.
    Rect MenuRect(float x,float y,float w,float h){return new Rect(x*1600/1672,y*900/941,w*1600/1672,h*900/941);}
    bool MenuHit(float x,float y,float w,float h,string tooltip){
        Rect r=MenuRect(x,y,w,h);
        if(GUI.enabled&&r.Contains(Event.current.mousePosition))Fill(r,new Color(1,1,1,.075f));
        return GUI.Button(r,new GUIContent("",tooltip),GUIStyle.none);
    }
    void MainScreen(){
        if(mainMenuArt==null)mainMenuArt=Resources.Load<Texture2D>("MainMenu/lobby-reference");
        if(mainMenuArt!=null)Image(new Rect(0,0,1600,900),mainMenuArt);else Backdrop(.2f);
        Frame(MenuRect(463,453,140,88));Txt(MenuRect(468,455,130,52),"36",34,gold,true,TextAnchor.MiddleCenter);
        Frame(MenuRect(125,453,140,88));Txt(MenuRect(130,455,130,52),"32",34,gold,true,TextAnchor.MiddleCenter);
        if(menuInput==null){menuInput=new GUIStyle{font=font,fontSize=21,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(12,12,0,0)};menuInput.normal.textColor=ink;menuInput.focused.textColor=ink;}
        GUI.SetNextControlName("menu.playerName");
        playerName=GUI.TextField(MenuRect(1072,168,488,35),playerName,12,menuInput);
        if(GUI.GetNameOfFocusedControl()=="menu.playerName")Input.compositionCursorPos=GUIUtility.GUIToScreenPoint(new Vector2(MenuRect(1072,168,488,35).x,MenuRect(1072,168,488,35).yMax));
        for(int i=0;i<4;i++){
            float x=1078+i*126;
            DrawCharacterPortrait(MenuRect(x+20,270,68,65),i,0);
            // Redraw only label interiors so the baked default checkmark follows the actual selection.
            if(mainMenuArt!=null)Crop(MenuRect(x+3,340,102,29),mainMenuArt,new Rect(1210,340,4,29));
            Txt(MenuRect(x+1,339,106,32),(previewAvatar==i?"✓ ":"")+avatarNames[i],19,cream,true,TextAnchor.MiddleCenter);
            if(previewAvatar==i&&i!=0)Outline(MenuRect(x+20,271,68,65),2,gold);
            if(MenuHit(x,268,110,107,avatarNames[i]+" 선택"))previewAvatar=i;
        }
        for(int i=0;i<3;i++){
            float x=1058+i*177;
            if(previewGoal==i)Outline(MenuRect(x+2,436,168,46),2,new Color(.72f,.46f,.14f));
            if(MenuHit(x,434,171,51,LifeGame.Goals[i]))previewGoal=i;
        }
        if(MenuHit(126,614,116,99,"게임 시작 준비"))GUI.FocusControl("menu.playerName");
        if(MenuHit(244,614,126,99,"규칙 안내")){rulesPage=0;helpOpen=true;}
        if(MenuHit(372,614,128,99,"엔딩 업적")){ReadAchievements();showAchievements=true;}
        if(MenuHit(502,614,105,99,"설정"))settings=true;
        if(MenuHit(123,744,480,58,"지난 인생 기록 보기")){showRecords=true;ReadRecords();}
        if(MenuHit(1065,548,509,51,"한 PC에서 시작하기")){
            SetupLocal();game.s.players[0].name=string.IsNullOrWhiteSpace(playerName)?"플레이어 1":playerName.Trim();game.s.players[0].avatar=previewAvatar;game.s.players[0].goal=previewGoal;
        }
        if(MenuHit(1065,608,509,53,"같은 Wi-Fi / LAN 방 만들기")){Host();if(network&&!client)notice="같은 Wi-Fi/LAN 방을 만들었습니다. 방 코드: "+RoomCodeForAddress(LocalIP());}
        // Replace the reference placeholder with a real editable field, using the blank name field's artwork.
        if(mainMenuArt!=null)Crop(MenuRect(1066,722,365,42),mainMenuArt,new Rect(1069,164,498,43));
        GUI.SetNextControlName("menu.roomCode");roomCode=GUI.TextField(MenuRect(1070,724,354,37),roomCode,64,menuInput);
        if(string.IsNullOrEmpty(roomCode)&&GUI.GetNameOfFocusedControl()!="menu.roomCode")Txt(MenuRect(1082,727,336,30),"방 코드를 입력하세요",20,muted,true,TextAnchor.MiddleLeft);
        if(MenuHit(1443,721,134,44,"같은 Wi-Fi / LAN 방 참가")){
            string target;if(TryRoomAddress(roomCode,out target)){address=target;Join();}else notice="방 코드(IF-XXXXXXXX) 또는 방장의 IPv4 주소를 확인해주세요.";
        }
        bool previous=GUI.enabled;GUI.enabled=previous&&!authBusy;
        if(MenuHit(1400,866,208,41,"로그아웃"))StartCoroutine(LogoutAccount());GUI.enabled=previous;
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
        foreach(var path in Directory.GetFiles(RecordsPath,"*.json"))try{var record=JsonUtility.FromJson<Session>(File.ReadAllText(path));foreach(var p in record.players)if(p.systemVersion>=2&&LifeGame.EndingUnlocked(p))unlockedEndings.Add(game.GetEnding(p).title);}catch{ /* Skip an incomplete or unreadable local record. */ }
    }
    void AchievementsScreen(){
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.75f));Frame(new Rect(310,95,980,710),true);
        Txt(new Rect(350,125,900,55),"우리의 인생 업적",33,ink,true,TextAnchor.MiddleCenter);Rule(365,205,870);
        Txt(new Rect(365,222,870,36),"이 PC에서 완료한 인생 기록 · 대표 엔딩 "+unlockedEndings.Count+" / 36",19,muted,false,TextAnchor.MiddleCenter);
        historyScroll=GUI.BeginScrollView(new Rect(350,275,900,435),historyScroll,new Rect(0,0,870,game.AllEndings.Length/2*128));
        for(int i=0;i<game.AllEndings.Length;i++){
            var ending=game.AllEndings[i];bool unlocked=unlockedEndings.Contains(ending.title);float x=5+(i%2)*433,y=5+(i/2)*128;
            Frame(new Rect(x,y,427,110));if(mainMenuArt!=null)Crop(new Rect(x+18,y+24,44,44),mainMenuArt,new Rect(414,627,44,44));
            Txt(new Rect(x+76,y+19,333,45),ending.title,21,unlocked?gold:faint,true);Txt(new Rect(x+76,y+69,333,28),unlocked?"✓ 달성":"아직 만나지 않은 인생",16,unlocked?cream:faint);
        }
        GUI.EndScrollView();
        if(Button(new Rect(1000,726,230,48),"로비로 돌아가기",true))showAchievements=false;
    }
}
}
