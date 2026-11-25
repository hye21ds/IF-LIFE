using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    Texture2D boardArt,cardArt,disc; Font titleFont;
    GUIStyle darkFrame,lightFrame,goldFrame,uiText,uiButton,uiInput;
    readonly Color navy=new Color(.045f,.075f,.13f),gold=new Color(.88f,.70f,.38f),cream=new Color(1f,.94f,.79f),faint=new Color(.73f,.77f,.83f);
    readonly Color[] itemTints={new Color(.17f,.38f,.65f),new Color(.65f,.17f,.16f),new Color(.44f,.23f,.61f),new Color(.28f,.46f,.23f),new Color(.68f,.44f,.09f),new Color(.10f,.48f,.49f)};
    readonly string[] avatarNames={"새싹","햇살","구름","꽃잎"};
    // Source artwork remains intact. These rectangles select the six supplied cards at draw time.
    readonly Rect[] cardCrops={new Rect(197,110,350,380),new Rect(558,110,343,382),new Rect(914,109,354,385),new Rect(165,502,380,438),new Rect(550,501,370,442),new Rect(925,500,386,442)};
    bool inventoryOpen,helpOpen,qaMode; int selectedItem=-1,inspectedPlayer=-1; string boardHint=""; float hintUntil;
    Vector2 bagScroll; float motion; int visualSerial=-1; Vector2[] displayedPositions=new Vector2[4];

    void InitializeArtwork(){
        if(uiText!=null)return;
        boardArt=Resources.Load<Texture2D>("UI/city-board");cardArt=Resources.Load<Texture2D>("UI/item-cards");
        titleFont=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman"},60);
        darkFrame=FrameStyle(navy,false);lightFrame=FrameStyle(new Color(.97f,.94f,.86f),true);goldFrame=FrameStyle(new Color(.46f,.30f,.12f),false);
        disc=new Texture2D(64,64,TextureFormat.RGBA32,false);for(int y=0;y<64;y++)for(int x=0;x<64;x++){float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));disc.SetPixel(x,y,d>31?Color.clear:Color.white);}disc.Apply();
        uiText=new GUIStyle(GUI.skin.label){font=font,wordWrap=true,richText=false,padding=new RectOffset(0,0,0,0)};
        uiButton=new GUIStyle(GUI.skin.button){font=font,wordWrap=false,border=new RectOffset(0,0,0,0),padding=new RectOffset(10,10,3,3)};
        uiButton.normal.background=null;uiButton.hover.background=null;uiButton.active.background=null;uiButton.focused.background=null;
        uiInput=new GUIStyle(GUI.skin.textField){font=font,fontSize=19,padding=new RectOffset(16,12,11,8),border=new RectOffset(20,20,20,20)};
        uiInput.normal.background=lightFrame.normal.background;uiInput.focused.background=lightFrame.normal.background;uiInput.normal.textColor=ink;uiInput.focused.textColor=ink;
    }
    GUIStyle FrameStyle(Color fill,bool light){
        var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){
            float dx=Math.Max(Math.Abs(x-31.5f)-20,0),dy=Math.Max(Math.Abs(y-31.5f)-20,0);float distance=11.5f-Mathf.Sqrt(dx*dx+dy*dy);
            float edge=Math.Min(Math.Min(x,63-x),Math.Min(y,63-y));float d=Math.Min(edge,distance);
            Color c=Color.Lerp(fill*.78f,fill*1.14f,y/63f);c.a=1;
            if(d<0)c=Color.clear;else if(d<1.2f)c=new Color(.15f,.10f,.055f);else if(d<2.7f)c=new Color(.98f,.83f,.52f);else if(d<4)c=new Color(.52f,.34f,.13f);else if(d<5)c=light?new Color(.82f,.71f,.49f):new Color(.28f,.34f,.43f);else if(d<6)c=light?new Color(1,.98f,.90f):new Color(.08f,.12f,.19f);
            tex.SetPixel(x,y,c);
        }tex.Apply();return new GUIStyle{normal={background=tex},border=new RectOffset(20,20,20,20)};
    }
    void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,white);GUI.color=old;}
    void Frame(Rect r,bool light=false,bool bright=false){if(Event.current.type==EventType.Repaint)(bright?goldFrame:light?lightFrame:darkFrame).Draw(r,GUIContent.none,false,false,false,false);}
    void Txt(Rect r,string text,int size=18,Color? color=null,bool bold=false,TextAnchor align=TextAnchor.UpperLeft,bool serif=false){uiText.font=serif?titleFont:font;uiText.fontSize=size;uiText.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;uiText.alignment=align;uiText.normal.textColor=color??cream;GUI.Label(r,text??"",uiText);}
    void OneLine(Rect r,string text,int size=18,Color? color=null,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft){uiText.font=font;uiText.fontSize=size;uiText.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;uiText.alignment=align;uiText.normal.textColor=color??cream;uiText.wordWrap=false;while(uiText.fontSize>12&&uiText.CalcSize(new GUIContent(text)).x>r.width)uiText.fontSize--;string display=text;while(display.Length>2&&uiText.CalcSize(new GUIContent(display)).x>r.width)display=display.Substring(0,display.Length-2)+"…";GUI.Label(r,new GUIContent(display,text),uiText);uiText.wordWrap=true;}
    bool Button(Rect r,string text,bool primary=false,bool enabled=true){
        bool hover=r.Contains(Event.current.mousePosition);var old=GUI.color;GUI.color=enabled?(hover?new Color(1.12f,1.10f,1.04f):Color.white):new Color(.58f,.58f,.58f);Frame(r,false,primary);GUI.color=old;
        uiButton.fontSize=r.height<39?15:18;uiButton.fontStyle=primary?FontStyle.Bold:FontStyle.Normal;while(uiButton.fontSize>12&&uiButton.CalcSize(new GUIContent(text)).x>r.width)uiButton.fontSize--;uiButton.normal.textColor=enabled?cream:faint;uiButton.hover.textColor=gold;uiButton.active.textColor=Color.white;uiButton.focused.textColor=cream;
        bool previous=GUI.enabled;GUI.enabled=previous&&enabled;bool result=GUI.Button(r,text,uiButton);GUI.enabled=previous;return result;
    }
    void Image(Rect rect,Texture2D tex){if(tex!=null)GUI.DrawTexture(rect,tex,ScaleMode.StretchToFill);}
    void Crop(Rect rect,Texture2D tex,Rect pixels){if(tex==null)return;GUI.DrawTextureWithTexCoords(rect,tex,new Rect(pixels.x/tex.width,1-(pixels.y+pixels.height)/tex.height,pixels.width/tex.width,pixels.height/tex.height));}
    void Circle(float x,float y,float radius,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(new Rect(x-radius,y-radius,radius*2,radius*2),disc);GUI.color=old;}
    void Rule(float x,float y,float width){Fill(new Rect(x,y,width,1),new Color(gold.r,gold.g,gold.b,.48f));Txt(new Rect(x+width/2-15,y-10,30,22),"◆",14,gold,false,TextAnchor.MiddleCenter);}
    void Brand(Rect r,bool small=false){Txt(new Rect(r.x+2,r.y+3,r.width,r.height),"IF LIFE",small?34:84,new Color(0,0,0,.7f),true,TextAnchor.MiddleCenter,true);Txt(r,"IF LIFE",small?34:84,gold,true,TextAnchor.MiddleCenter,true);}
    void Backdrop(float shade=.65f){Image(new Rect(0,0,1600,900),boardArt);Fill(new Rect(0,0,1600,900),new Color(.025f,.04f,.075f,shade));}
    void OnGUI(){
        if(game==null)return;InitializeArtwork();GUI.color=Color.white;GUI.backgroundColor=Color.white;GUI.contentColor=Color.white;
        Fill(new Rect(0,0,Screen.width,Screen.height),navy);uiScale=Math.Min(Screen.width/1600f,Screen.height/900f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*uiScale)/2,(Screen.height-900*uiScale)/2,0),Quaternion.identity,Vector3.one*uiScale);
        bool modal=inventoryOpen||helpOpen||settings||showRecords||inspectedPlayer>=0||boardOnly;
        bool chatHit=chatOpen&&(Event.current.isMouse||Event.current.isKey)&&(new Rect(26,377,650,480).Contains(Event.current.mousePosition)||new Rect(700,666,462,190).Contains(Event.current.mousePosition));GUI.enabled=!modal&&!chatHit;
        if(!started)MainScreen();else if(game.s.phase=="lobby")LobbyScreen();else {Backdrop(.8f);TopBar();if(game.s.phase=="ending"){Frame(new Rect(18,100,1140,48));OneLine(new Rect(40,107,1095,32),"LIFE MEMORIES  ·  우리의 선택, 서로 다른 삶",18,gold,true,TextAnchor.MiddleCenter);EndingScreen();}else{StageBar();CityBoard();EventScreen();PlayerStrip();}}
        GUI.enabled=true;
        if(boardOnly){Fill(new Rect(0,0,1600,900),navy);Image(new Rect(5,0,1591,900),boardArt);if(Button(new Rect(1352,28,214,48),"게임으로 돌아가기"))boardOnly=false;}
        if(started&&game.s.phase!="lobby"&&chatOpen)ChatScreen();
        if(inspectedPlayer>=0&&started&&game.s.phase!="lobby")PlayerDetails();
        if(inventoryOpen)InventoryScreen();if(helpOpen)HelpScreen();if(settings)SettingsScreen();if(showRecords)RecordsScreen();
        if(!string.IsNullOrEmpty(notice)&&!inventoryOpen&&!showRecords&&!settings) {Frame(new Rect(350,869,900,26));Txt(new Rect(362,871,876,22),notice,13,faint,false,TextAnchor.MiddleCenter);}
        if(Time.unscaledTime<hintUntil&&!string.IsNullOrEmpty(boardHint)){Frame(new Rect(495,755,610,54));Txt(new Rect(513,766,575,35),boardHint,16,cream,false,TextAnchor.MiddleCenter);}
        GUI.matrix=Matrix4x4.identity;
    }
    void ReturnHome(){net?.Dispose();net=null;network=false;client=false;started=false;game.s=new Session();inventoryOpen=false;chatOpen=false;inspectedPlayer=-1;notice="";}
    void TopBar(){
        Frame(new Rect(14,10,1572,76));Brand(new Rect(35,18,180,55),true);Txt(new Rect(225,31,330,28),"CHOOSE · EXPERIENCE · LOOK BACK",12,gold,false,TextAnchor.MiddleLeft);
        if(started&&game.s.players.Count>0){string title=game.s.phase=="lobby"?"우리의 시작을 준비하는 공간":game.s.phase=="ending"?"우리의 인생 회고":game.s.phase=="social"?"함께하는 동네 모임":game.Current.name+"의 차례";OneLine(new Rect(550,29,430,35),title,22,cream,true,TextAnchor.MiddleCenter);}
        if(Button(new Rect(1012,27,122,41),"아이템 카드"))inventoryOpen=true;
        if(Button(new Rect(1142,27,102,41),"게임 안내"))helpOpen=true;
        if(Button(new Rect(1252,27,90,41),"설정"))settings=true;
        if(Button(new Rect(1350,27,208,41),"처음으로 돌아가기"))ReturnHome();
    }
    void MainScreen(){
        Backdrop(.26f);Frame(new Rect(35,30,565,803));Fill(new Rect(52,47,531,769),new Color(.02f,.035f,.065f,.4f));
        Txt(new Rect(85,72,465,40),"CHOOSE · EXPERIENCE · LOOK BACK",15,gold,false,TextAnchor.MiddleCenter);Brand(new Rect(65,119,505,115));Rule(115,250,405);
        Txt(new Rect(85,280,465,108),"당신의 선택이\n하나의 인생이 됩니다",32,cream,true,TextAnchor.MiddleCenter);
        Txt(new Rect(102,414,430,80),"첫 여름방학부터 은퇴 이후까지.\n같은 도시에서, 서로 다른 이야기를 만들어보세요.",17,faint,false,TextAnchor.MiddleCenter);
        for(int i=0;i<3;i++){float x=84+i*163;Frame(new Rect(x,531,148,104));Txt(new Rect(x,541,148,39),new[]{"40","3","6"}[i],30,gold,true,TextAnchor.MiddleCenter,true);Txt(new Rect(x,586,148,28),new[]{"인생의 칸","진로의 갈림길","대표 엔딩"}[i],15,cream,false,TextAnchor.MiddleCenter);}
        if(Button(new Rect(95,680,445,58),"지난 인생 기록 보기")){showRecords=true;ReadRecords();}
        if(Button(new Rect(95,750,216,45),"게임 안내"))helpOpen=true;if(Button(new Rect(324,750,216,45),"설정"))settings=true;
        Frame(new Rect(986,66,570,746),true);Txt(new Rect(1027,97,490,50),"우리의 다음 이야기",31,ink,true,TextAnchor.MiddleCenter);Rule(1030,163,480);
        Txt(new Rect(1035,185,470,25),"플레이어 이름",16,muted,true);playerName=GUI.TextField(new Rect(1030,219,482,48),playerName,12,uiInput);
        Txt(new Rect(1035,287,470,27),"함께할 캐릭터",16,muted,true);
        for(int i=0;i<4;i++){float x=1031+i*123;Medallion(x+53,352,32,i);if(Button(new Rect(x,397,112,40),(previewAvatar==i?"✓ ":"")+avatarNames[i],previewAvatar==i))previewAvatar=i;}
        if(Button(new Rect(1030,466,482,63),"한 PC에서 함께 시작하기  →",true)){SetupLocal();game.s.players[0].name=string.IsNullOrWhiteSpace(playerName)?"혜나":playerName;game.s.players[0].avatar=previewAvatar;}
        if(Button(new Rect(1030,545,482,52),"친구들과 LAN 방 만들기"))Host();
        Txt(new Rect(1036,620,470,27),"친구의 방 주소 · 같은 네트워크",15,muted);address=GUI.TextField(new Rect(1030,656,319,47),address,64,uiInput);if(Button(new Rect(1361,656,151,47),"방 참가"))Join();
        Txt(new Rect(1035,728,472,48),"2~4인 보드게임 · 개인 사건 12회 · 공동 활동 3회",14,muted,false,TextAnchor.MiddleCenter);
        Txt(new Rect(640,822,900,32),"IF LIFE  /  우리만의 인생 보드게임",15,cream,false,TextAnchor.MiddleRight);
    }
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
        Txt(new Rect(75,755,930,50),network?"방 주소  "+(client?address:LocalIP())+"  ·  TCP 24740":"로컬 플레이 · 각자의 차례에 번갈아 선택합니다.",18,cream);
        if(Button(new Rect(1085,751,455,66),client?"방장의 시작을 기다리는 중":"우리의 인생 시작하기  →",true,!client&&game.s.players.Count>=2&&game.s.players.All(p=>p.ready)))StartGame();
    }
    void StageBar(){
        for(int i=0;i<6;i++){float x=18+i*263;bool active=game.s.stage==i;Frame(new Rect(x,100,250,48),false,active);Txt(new Rect(x+9,109,232,32),(i+1)+"단계  "+LifeGame.Stages[i],17,active?cream:faint,active,TextAnchor.MiddleCenter);}
    }
    Vector2 BoardPoint(int position){
        // Forty logical positions follow the perimeter of the illustrated isometric board.
        Vector2[] corners={new Vector2(.499f,.875f),new Vector2(.936f,.437f),new Vector2(.496f,.136f),new Vector2(.125f,.443f),new Vector2(.499f,.875f)};
        int edge=Mathf.Clamp(position/10,0,3);float t=(position%10)/10f;Vector2 p=Vector2.Lerp(corners[edge],corners[edge+1],t);return new Vector2(23+p.x*1120,169+p.y*631);
    }
    void CityBoard(){
        Frame(new Rect(16,159,1140,649));Image(new Rect(23,166,1126,635),boardArt);
        for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];Vector2 target=BoardPoint(p.position)+new Vector2((i%2)*19-9,(i/2)*15-8);
            if(displayedPositions[i]==Vector2.zero)displayedPositions[i]=target;
            if(Event.current.type==EventType.Repaint)displayedPositions[i]=Vector2.Lerp(displayedPositions[i],target,Mathf.Clamp01(Time.unscaledDeltaTime*9));
            var pos=displayedPositions[i];bool active=game.s.turn==i&&game.s.phase!="social";
            if(active){float pulse=28+Mathf.Sin(Time.unscaledTime*3)*3;Circle(pos.x,pos.y,pulse,new Color(1,.8f,.4f,.32f));}
            Circle(pos.x+2,pos.y+5,19,new Color(0,0,0,.5f));Circle(pos.x,pos.y,19,gold);Circle(pos.x,pos.y,16,itemTints[p.avatar]);Txt(new Rect(pos.x-15,pos.y-14,30,29),(i+1).ToString(),19,Color.white,true,TextAnchor.MiddleCenter);
            float nameX=pos.x+(i%2==0?-48:48),nameY=pos.y-48-(i/2)*31;Frame(new Rect(nameX-42,nameY,84,27));OneLine(new Rect(nameX-37,nameY+4,74,20),p.name,12,cream,true,TextAnchor.MiddleCenter);
            if(GUI.Button(new Rect(pos.x-30,pos.y-27,60,54),GUIContent.none,GUIStyle.none))inspectedPlayer=i;
            if(p.reactionUntil>0){Frame(new Rect(pos.x-40,pos.y-81,80,28));Txt(new Rect(pos.x-36,pos.y-77,72,22),p.reaction,14,gold,true,TextAnchor.MiddleCenter);}
        }
        Frame(new Rect(38,179,282,43));OneLine(new Rect(49,185,260,30),"40칸 도시 보드 · "+(game.s.round+1)+" / 2 라운드",14,cream,true,TextAnchor.MiddleCenter);
        if(Button(new Rect(930,744,198,42),"보드 자세히 보기")){boardOnly=true;}
    }
    bool boardOnly;
    bool MyTurn {get{return !network||game.s.turn==me;}}
    int FocusPlayer {get{return network?Mathf.Clamp(me,0,game.s.players.Count-1):game.s.turn;}}
    void PlayerStrip(){
        int count=game.s.players.Count;float width=1138f/count;
        for(int i=0;i<count;i++){var p=game.s.players[i];float x=18+i*width;Frame(new Rect(x,817,width-8,65),false,i==game.s.turn);Medallion(x+32,849,21,p.avatar);OneLine(new Rect(x+65,824,width-155,25),p.name+" · "+(p.route==""?"진로 미정":p.route),17,cream,true);OneLine(new Rect(x+65,853,width-155,21),p.connected?LifeGame.Goals[p.goal]:"연결 끊김",12,faint);if(Button(new Rect(x+width-82,833,62,34),"보기"))inspectedPlayer=i;}
        if(Button(new Rect(1170,817,191,49),chatOpen?"대화 닫기":"도시의 대화"))chatOpen=!chatOpen;
        if(Button(new Rect(1372,817,201,49),"나의 가방  "+game.s.players[FocusPlayer].items.Count+" / 3",true))inventoryOpen=true;
    }
    void Medallion(float x,float y,float size,int avatar){
        Circle(x+2,y+4,size+2,new Color(0,0,0,.35f));Circle(x,y,size,gold);Circle(x,y,size-3,navy);Circle(x,y,size-7,itemTints[avatar]);
        Circle(x,y-size*.17f,size*.24f,new Color(1,.87f,.65f));Circle(x,y+size*.34f,size*.36f,new Color(.95f,.92f,.82f));
        Circle(x-size*.07f,y-size*.2f,size*.025f,ink);Circle(x+size*.07f,y-size*.2f,size*.025f,ink);
        if(avatar==0){Fill(new Rect(x-size*.27f,y-size*.4f,size*.54f,size*.09f),navy);Fill(new Rect(x-size*.2f,y-size*.55f,size*.4f,size*.2f),navy);}else if(avatar==1){Circle(x,y-size*.38f,size*.25f,new Color(.47f,.28f,.10f));}else if(avatar==2){Fill(new Rect(x-size*.28f,y-size*.39f,size*.56f,size*.12f),new Color(.75f,.78f,.88f));}else{Circle(x+size*.25f,y-size*.28f,size*.12f,new Color(.95f,.51f,.65f));}
    }
    void Stats(Player p,Rect r,bool light=true){
        float step=r.width/5;
        for(int i=0;i<5;i++){float x=r.x+i*step;Color c=itemTints[i==0?4:i==1?0:i==2?1:i==3?2:3];OneLine(new Rect(x+2,r.y,step-4,27),LifeGame.StatNames[i],13,light?muted:faint,true,TextAnchor.MiddleCenter);Txt(new Rect(x+4,r.y+29,step-8,36),p.stats[i].ToString(),25,light?ink:cream,true,TextAnchor.MiddleCenter);Fill(new Rect(x+4,r.y+69,step-10,4),light?new Color(.78f,.73f,.62f):new Color(.18f,.22f,.29f));Fill(new Rect(x+4,r.y+69,(step-10)*Mathf.Clamp01(p.stats[i]/100f),4),c);}
    }
    void EventScreen(){
        Frame(new Rect(1168,159,408,649),true);var s=game.s;float x=1193,w=358;
        Frame(new Rect(1182,173,380,53));Txt(new Rect(1191,183,362,34),s.phase=="social"?"함께하는 동네 모임":s.phase=="reward"?"새로운 인생의 선물":"IF LIFE  ·  "+game.Current.name+"의 이야기",19,cream,true,TextAnchor.MiddleCenter);
        if(s.phase=="social"){SocialScreen(x,w);return;}
        if(s.phase=="reward"){RewardScreen(x,w);return;}
        if(s.phase=="roll"){
            Txt(new Rect(x,249,w,52),"어떤 하루가 기다릴까요?",25,ink,true,TextAnchor.MiddleCenter);Txt(new Rect(x+8,315,w-16,72),"주사위를 굴려 도시를 걸어보세요.\n도착한 칸에서 새로운 선택을 만납니다.",17,muted,false,TextAnchor.MiddleCenter);Dice(new Rect(x+130,410,98,98),s.dice==0?5:s.dice);
            if(Button(new Rect(x,546,w,59),MyTurn?"주사위 굴리기  →":"친구의 차례를 기다리는 중",true,MyTurn))Send("roll");
            Stats(game.s.players[FocusPlayer],new Rect(x+2,635,w-4,78));
            Txt(new Rect(x+2,743,w-4,38),LifeGame.Goals[game.s.players[FocusPlayer].goal]+"을 향한 여정",15,muted,false,TextAnchor.MiddleCenter);return;
        }
        if(s.phase=="result"){
            Txt(new Rect(x,252,w,40),"선택이 기록되었습니다",25,ink,true,TextAnchor.MiddleCenter);Rule(x+12,309,w-24);Txt(new Rect(x+12,338,w-24,157),s.result,20,ink,true,TextAnchor.MiddleCenter);
            if(game.pendingItem>=0){RewardScreen(x,w,true);return;}Stats(game.Current,new Rect(x+2,537,w-4,80));if(Button(new Rect(x,682,w,61),"확인 · 다음 이야기  →",true,MyTurn))Send("next");return;
        }
        var card=game.content.Get(s.card);Txt(new Rect(x,245,w,53),card.title,26,ink,true,TextAnchor.MiddleCenter);
        float y=312;if(!string.IsNullOrEmpty(card.cause)){Frame(new Rect(x,y,w,46));Txt(new Rect(x+12,y+10,w-24,30),"첫 방학의 기억 · "+game.Current.vacation,15,gold,true,TextAnchor.MiddleCenter);y+=60;}
        Txt(new Rect(x+6,y,w-12,91),card.description,17,muted);y+=110;
        for(int i=0;i<card.choices.Length;i++){
            var choice=card.choices[i];bool affordable=game.Affordable(game.Current,choice,s.discount);float h=card.choices.Length==3?87:107;
            if(Button(new Rect(x,y,w,49),choice.text,i==0,MyTurn&&affordable))Send("choose",i);
            Txt(new Rect(x+9,y+55,w-18,h-56),LifeGame.Effect(choice,s.discount)+(affordable?"":" · 돈 부족"),13,affordable?muted:itemTints[1]);y+=h;
        }
        Fill(new Rect(x,761,w,5),new Color(.8f,.74f,.61f));Fill(new Rect(x,761,w*Mathf.Clamp01(s.remaining/20f),5),new Color(.64f,.37f,.12f));Txt(new Rect(x,775,w,23),Mathf.CeilToInt(s.remaining)+"초 남음 · 미선택 시 무료 기본 선택",13,muted,false,TextAnchor.MiddleCenter);
    }
    void Dice(Rect r,int value){
        Frame(r,true);var points=new List<Vector2>();if(value==1||value==3||value==5)points.Add(new Vector2(.5f,.5f));if(value>=2){points.Add(new Vector2(.3f,.3f));points.Add(new Vector2(.7f,.7f));}if(value>=4){points.Add(new Vector2(.7f,.3f));points.Add(new Vector2(.3f,.7f));}if(value==6){points.Add(new Vector2(.3f,.5f));points.Add(new Vector2(.7f,.5f));}foreach(var p in points)Circle(r.x+r.width*p.x,r.y+r.height*p.y,r.width*.057f,new Color(.63f,.39f,.1f));
    }
    void RewardScreen(float x,float w,bool inResult=false){
        float y=inResult?491:253;Txt(new Rect(x,y,w,75),"새 보상 · "+LifeGame.ItemNames[Mathf.Clamp(game.pendingItem,0,5)],21,ink,true,TextAnchor.MiddleCenter);y+=80;
        Txt(new Rect(x,y,w,51),"가방이 가득 찼습니다. 교체할 카드를 고르세요.",15,muted);y+=56;
        for(int i=0;i<game.Current.items.Count;i++)if(Button(new Rect(x,y+i*42,w,36),LifeGame.ItemNames[game.Current.items[i]],false,MyTurn))Send("reward",i);
        if(Button(new Rect(x,y+game.Current.items.Count*42+12,w,43),"새 보상은 받지 않기",true,MyTurn))Send("reward",-1);
    }
    void SocialScreen(float x,float w){
        var s=game.s;var card=game.content.Get(s.card);Txt(new Rect(x,249,w,40),card.title,25,ink,true,TextAnchor.MiddleCenter);Txt(new Rect(x+4,305,w-8,82),card.description,16,muted);
        for(int i=0;i<s.players.Count;i++){var p=s.players[i];float y=401+i*75;Txt(new Rect(x+3,y,w-6,26),p.name+" · "+(s.votes[i]<0?"생각하는 중":s.votes[i]==0?"함께할게요":"이번에는 쉬어요"),16,ink,true);bool editable=!network||i==me;if(Button(new Rect(x,y+31,173,34),"참여하기",s.votes[i]==0,editable&&game.Affordable(p,card.choices[0])))Send("vote",0,player:i);if(Button(new Rect(x+185,y+31,173,34),"쉬어가기",s.votes[i]==1,editable))Send("vote",1,player:i);}
        Txt(new Rect(x,717,w,70),"참여  "+LifeGame.Effect(card.choices[0])+"\n휴식  "+LifeGame.Effect(card.choices[1])+"  ·  "+Mathf.CeilToInt(s.remaining)+"초",13,muted);
    }
    void PlayerDetails(){
        if(inspectedPlayer>=game.s.players.Count){inspectedPlayer=-1;return;}var p=game.s.players[inspectedPlayer];Fill(new Rect(0,0,1600,900),new Color(0,0,0,.62f));Frame(new Rect(410,185,780,530),true);Medallion(503,282,53,p.avatar);Txt(new Rect(585,235,520,50),p.name+"의 인생 카드",30,ink,true);Txt(new Rect(585,299,520,40),(p.route==""?"아직 정하지 않은 길":p.route)+"  ·  "+LifeGame.Goals[p.goal],18,muted);Rule(450,370,700);Stats(p,new Rect(460,400,680,85));Txt(new Rect(465,526,670,80),"최근의 선택\n"+(string.IsNullOrEmpty(p.recent)?"아직 새로운 이야기를 기다리는 중입니다.":p.recent),19,ink);if(Button(new Rect(926,637,214,47),"도시로 돌아가기",true))inspectedPlayer=-1;
    }
    void InventoryScreen(){
        Fill(new Rect(0,0,1600,900),new Color(.025f,.035f,.055f,.98f));Image(new Rect(200,0,1200,900),cardArt);
        Frame(new Rect(10,13,180,873));Brand(new Rect(24,29,152,50),true);OneLine(new Rect(24,111,152,58),"아이템 카드",22,cream,true,TextAnchor.MiddleCenter);Rule(32,191,136);
        Player p=started&&game.s.players.Count>0?game.s.players[FocusPlayer]:null;
        Txt(new Rect(32,222,137,74),p==null?"아이템 안내":p.name+"의 가방\n"+p.items.Count+" / 3",18,cream,true,TextAnchor.MiddleCenter);
        if(p!=null)for(int i=0;i<p.items.Count;i++)if(Button(new Rect(25,326+i*74,150,62),LifeGame.ItemNames[p.items[i]],selectedItem==p.items[i]))selectedItem=p.items[i];
        Txt(new Rect(30,679,140,143),"개인 차례마다 1개\n\n공동 활동 중에는\n사용할 수 없습니다.",15,faint,false,TextAnchor.MiddleCenter);
        for(int item=0;item<6;item++){
            Rect src=cardCrops[item];Rect target=new Rect(200+src.x*1200/1448f,src.y*900/1086f,src.width*1200/1448f,src.height*900/1086f);
            if(GUI.Button(target,GUIContent.none,GUIStyle.none))selectedItem=item;
            if(p!=null){int count=p.items.Count(v=>v==item);Frame(new Rect(target.xMax-79,target.yMax-31,66,28),false,count>0);Txt(new Rect(target.xMax-73,target.yMax-27,54,21),"보유 "+count,13,cream,true,TextAnchor.MiddleCenter);}
            if(selectedItem==item){Outline(target,3,gold);}
        }
        Frame(new Rect(1410,13,180,873));if(Button(new Rect(1427,30,146,46),"닫기  ×"))inventoryOpen=false;
        if(selectedItem<0)selectedItem=p!=null&&p.items.Count>0?p.items[0]:0;int selected=Mathf.Clamp(selectedItem,0,5);
        Txt(new Rect(1425,146,150,78),LifeGame.ItemNames[selected],25,cream,true,TextAnchor.MiddleCenter);Rule(1430,244,140);Txt(new Rect(1428,277,145,128),LifeGame.ItemEffects[selected],22,gold,true,TextAnchor.MiddleCenter);
        string reason="아이템 안내입니다.";bool usable=false;int inventoryIndex=p==null?-1:p.items.IndexOf(selected);
        if(p!=null){if(inventoryIndex<0)reason="보유하지 않은 카드입니다.";else if(game.s.phase!="roll"&&game.s.phase!="choice")reason="개인 사건을 선택하기 전에 사용할 수 있습니다.";else if(!MyTurn)reason="나의 차례에 사용할 수 있습니다.";else if(game.s.itemUsed)reason="이번 차례에는 이미 아이템을 사용했습니다.";else if(selected==5&&(game.s.phase!="choice"||!game.content.Get(game.s.card).choices.Any(c=>c.delta[0]<0)))reason="돈을 사용하는 개인 사건에서 선택할 수 있습니다.";else{usable=true;reason=selected==5?"유료 선택의 비용을 5 줄입니다. 선택 확정 시 소모됩니다.":"사용 즉시 효과가 적용됩니다.";}}
        Txt(new Rect(1426,462,148,160),reason,16,faint,false,TextAnchor.MiddleCenter);if(Button(new Rect(1425,702,150,64),selected==5&&game.s.discount?"할인 선택 취소":"카드 사용하기",true,usable)){Send("item",inventoryIndex);if(selected!=5)inventoryOpen=false;}
    }
    void Outline(Rect r,float thickness,Color color){Fill(new Rect(r.x,r.y,r.width,thickness),color);Fill(new Rect(r.x,r.yMax-thickness,r.width,thickness),color);Fill(new Rect(r.x,r.y,thickness,r.height),color);Fill(new Rect(r.xMax-thickness,r.y,thickness,r.height),color);}
    void ChatScreen(){
        Frame(new Rect(26,377,650,480));Txt(new Rect(52,398,480,38),"도시의 이야기",25,gold,true);if(Button(new Rect(551,395,98,36),"닫기 ×"))chatOpen=false;Rule(52,446,596);
        var messages=game.s.feed.Select(t=>"[선택] "+t).Concat(game.s.chat).ToList();chatScroll=GUI.BeginScrollView(new Rect(52,468,596,278),chatScroll,new Rect(0,0,570,Math.Max(278,messages.Count*56)));for(int i=0;i<messages.Count;i++){Frame(new Rect(0,i*56,567,49));Txt(new Rect(12,i*56+9,542,40),messages[i],14,cream);}GUI.EndScrollView();chatInput=GUI.TextField(new Rect(52,775,456,48),chatInput,60,uiInput);if(Button(new Rect(523,775,126,48),"보내기",true,Time.unscaledTime-lastChat>=2&&!string.IsNullOrWhiteSpace(chatInput))){lastChat=Time.unscaledTime;Send("chat",text:chatInput);chatInput="";chatScroll.y=10000;}
        Frame(new Rect(700,666,462,190));Txt(new Rect(724,685,413,31),"친구의 선택에 마음을 전해보세요",18,gold,true);for(int i=0;i<6;i++)if(Button(new Rect(722+(i%3)*144,731+(i/3)*53,134,43),reactions[i],false,Time.unscaledTime-lastReaction>=2)){lastReaction=Time.unscaledTime;Send("reaction",i,player:FocusPlayer);}
    }
    void EndingScreen(){
        Frame(new Rect(19,161,1558,696),true);Txt(new Rect(55,181,1490,55),"우리의 인생 회고 게시판",34,ink,true,TextAnchor.MiddleCenter);Txt(new Rect(55,242,1490,28),"정답 대신, 당신이 만들어온 선택과 사람들을 기억합니다.",17,muted,false,TextAnchor.MiddleCenter);
        float step=1490f/game.s.players.Count;for(int i=0;i<game.s.players.Count;i++){
            var p=game.s.players[i];float x=55+i*step;Frame(new Rect(x,293,step-16,226));Medallion(x+44,339,28,p.avatar);Txt(new Rect(x+86,316,step-110,45),p.name+" · "+p.route,21,cream,true);Txt(new Rect(x+21,379,step-57,72),game.GetEnding(p).title,25,gold,true,TextAnchor.MiddleCenter);if(Button(new Rect(x+21,467,step-57,36),LifeGame.GoalMet(p)?"✓ 목표 달성 · 이야기 보기":"나의 선택과 이야기 보기",selectedPlayer==i))selectedPlayer=i;
        }
        selectedPlayer=Mathf.Clamp(selectedPlayer,0,game.s.players.Count-1);var person=game.s.players[selectedPlayer];Txt(new Rect(57,545,850,53),game.GetEnding(person).description,20,ink,true);Stats(person,new Rect(975,546,526,78));
        string follow=person.history.FirstOrDefault(h=>h.card=="G04"||h.card=="G05"||h.card=="G06")?.title;
        Txt(new Rect(57,609,850,60),"첫 방학의 기억  "+person.vacation+"  →  "+follow+"\n함께한 모임  "+(person.activities.Count==0?"나만의 휴식":string.Join(" · ",person.activities)),16,muted);
        historyScroll=GUI.BeginScrollView(new Rect(57,691,1447,122),historyScroll,new Rect(0,0,1417,person.history.Count*59));for(int i=0;i<person.history.Count;i++){var h=person.history[i];Txt(new Rect(0,i*59,1400,53),h.title+"  /  "+h.choice+"\n"+h.effect,16,ink);}GUI.EndScrollView();
        if(Button(new Rect(1167,105,195,39),"다시 시작하기",true)){SetupLocal();}if(Button(new Rect(1373,105,200,39),"함께 대화하기"))chatOpen=true;
    }
    void HelpScreen(){
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.75f));Frame(new Rect(250,105,1100,688),true);Txt(new Rect(300,135,1000,57),"IF LIFE · 게임 안내",33,ink,true,TextAnchor.MiddleCenter);Rule(310,211,980);
        string[] titles={"01  도시를 걸어보세요","02  나만의 선택을 남기세요","03  같은 도시에 함께하세요"};string[] bodies={"6단계, 40칸의 도시에서 인생을 경험합니다.\n각 단계의 첫 라운드에는 주사위를 굴립니다.\n둘째 라운드에는 주요 분기 사건을 만납니다.","사건마다 돈·지식·건강·행복·인간관계가 바뀝니다.\n선택 시간은 20초이며 미입력 시 무료 선택을 합니다.\n첫 방학은 다음 사건으로, 진로 선택은 엔딩으로 이어집니다.","1·3·5단계가 끝나면 함께하는 모임이 열립니다.\n채팅과 감정표현으로 친구의 선택에 반응해보세요.\n마지막에는 서로의 인생 카드를 함께 돌아봅니다."};
        for(int i=0;i<3;i++){float y=248+i*147;Txt(new Rect(310,y,980,35),titles[i],23,ink,true);Txt(new Rect(317,y+48,970,80),bodies[i],18,muted);}if(Button(new Rect(1080,717,210,48),"알겠어요",true))helpOpen=false;
    }
    void SettingsScreen(){
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.7f));Frame(new Rect(465,216,670,468),true);Txt(new Rect(505,248,590,55),"게임 설정",31,ink,true,TextAnchor.MiddleCenter);Rule(510,323,580);Txt(new Rect(520,355,560,35),"화면 크기",19,ink,true);if(Button(new Rect(520,403,270,49),"1280 × 720"))Screen.SetResolution(1280,720,FullScreenMode.Windowed);if(Button(new Rect(808,403,270,49),"1600 × 900"))Screen.SetResolution(1600,900,FullScreenMode.Windowed);if(Button(new Rect(520,474,558,49),Screen.fullScreen?"창 모드로 전환":"전체 화면으로 전환"))Screen.fullScreen=!Screen.fullScreen;Txt(new Rect(520,553,558,35),"창 크기에 맞춰 화면 비율이 유지됩니다.",15,muted,false,TextAnchor.MiddleCenter);if(Button(new Rect(833,604,245,49),"설정 닫기",true))settings=false;
    }
    void ReadRecords(){try{recordText=Directory.Exists(RecordsPath)?string.Join("\n\n",Directory.GetFiles(RecordsPath,"*.json").OrderByDescending(f=>f).Take(10).Select(f=>{var s=JsonUtility.FromJson<Session>(File.ReadAllText(f));return Path.GetFileNameWithoutExtension(f)+"\n"+string.Join("\n",s.players.Select(p=>p.name+" · "+game.GetEnding(p).title));})):"아직 완료한 인생이 없습니다.";if(string.IsNullOrEmpty(recordText))recordText="아직 완료한 인생이 없습니다.";}catch(Exception e){recordText=e.Message;}}
    void RecordsScreen(){Fill(new Rect(0,0,1600,900),new Color(0,0,0,.72f));Frame(new Rect(330,105,940,688),true);Txt(new Rect(375,135,850,56),"지난 인생의 기록",33,ink,true,TextAnchor.MiddleCenter);Rule(383,213,834);recordScroll=GUI.BeginScrollView(new Rect(383,244,834,435),recordScroll,new Rect(0,0,800,Math.Max(435,recordText.Split('\n').Length*32)));Txt(new Rect(0,0,790,2500),recordText,19,ink);GUI.EndScrollView();if(Button(new Rect(1003,716,214,48),"닫기",true))showRecords=false;}

    IEnumerator ReviewScreens(){
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/ui-review"));Directory.CreateDirectory(root);
        foreach(string name in new[]{"01-main","02-lobby","03-board","04-event","05-followup","06-social","07-inventory","08-ending","09-records","10-settings","11-chat","12-four-player-social","13-help","14-player","15-reward","16-result","17-four-ending","18-four-lobby","19-board-full"}){
            settings=false;showRecords=false;chatOpen=false;inventoryOpen=false;helpOpen=false;inspectedPlayer=-1;boardOnly=false;
            SetupLocal();if(name=="17-four-ending"||name=="18-four-lobby"){game.Add("하늘",2,2);game.Add("나래",3,0);game.s.players[2].ready=true;game.s.players[3].ready=true;}if(name=="01-main")started=false;else if(name=="02-lobby"||name=="18-four-lobby"){}else{
                StartGame();if(name=="04-event"){game.s.round=1;game.s.phase="choice";game.s.card="B01";}
                if(name=="05-followup"){game.s.stage=1;game.Current.vacation="근무";game.s.phase="choice";game.s.card="G05";}
                if(name=="06-social"||name=="12-four-player-social"){if(name.StartsWith("12")){game.s.players.Add(new Player{name="하늘",avatar=2,ready=true});game.s.players.Add(new Player{name="나래",avatar=3,ready=true});}game.s.phase="social";game.s.card="C01";game.s.votes=Enumerable.Repeat(-1,game.s.players.Count).ToArray();game.s.remaining=15;}
                if(name=="07-inventory"){inventoryOpen=true;game.Current.items=new List<int>{0,4,5};selectedItem=0;}
                if(name=="08-ending"||name=="17-four-ending"){int guard=0;while(game.s.phase!="ending"&&guard++<1000){switch(game.s.phase){case "roll":game.Roll(6);break;case "choice":game.Choose(game.content.Get(game.s.card).defaultChoice);break;case "result":if(game.pendingItem>=0)game.ResolveReward(-1);game.Next();break;case "reward":game.ResolveReward(-1);break;case "social":for(int i=0;i<game.s.players.Count;i++)game.Vote(i,0);game.ResolveSocial();break;}}}
                if(name=="09-records"){showRecords=true;ReadRecords();}if(name=="10-settings")settings=true;
                if(name=="11-chat"){chatOpen=true;game.s.chat.Add("종서  이번에는 창업해볼까?");game.Log("혜나 · 아르바이트 / 돈 +20 · 행복 -5");}
                if(name=="13-help")helpOpen=true;if(name=="14-player")inspectedPlayer=0;if(name=="19-board-full")boardOnly=true;
                if(name=="15-reward"){game.Current.items=new List<int>{0,1,4};game.s.phase="reward";game.s.pendingPlayer=game.Current.name;game.pendingItem=2;game.s.remaining=20;}
                if(name=="16-result"){game.Roll(3);game.Choose(game.content.Get(game.s.card).defaultChoice);}
            }
            notice="";for(int i=0;i<displayedPositions.Length;i++)displayedPositions[i]=Vector2.zero;yield return new WaitForSecondsRealtime(.6f);yield return new WaitForEndOfFrame();var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);t.Apply();File.WriteAllBytes(Path.Combine(root,name+".png"),t.EncodeToPNG());Destroy(t);Debug.Log("UI REVIEW SAVED: "+name);
        }
        SetupLocal();StartGame();qaMode=false;notice="새로운 디자인으로 IF LIFE를 시작합니다.";
    }
}
}
