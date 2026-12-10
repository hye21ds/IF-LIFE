using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace IFLife {
public partial class IFLifeApp {
    Texture2D boardArt,cardArt,disc; Font titleFont;
    GUIStyle darkFrame,lightFrame,goldFrame,buttonFrame,uiText,uiButton,uiInput;
    readonly Color navy=new Color(.048f,.072f,.113f),gold=new Color(.89f,.72f,.43f),cream=new Color(.97f,.95f,.90f),faint=new Color(.73f,.77f,.83f);
    readonly Color[] itemTints={new Color(.17f,.38f,.65f),new Color(.65f,.17f,.16f),new Color(.44f,.23f,.61f),new Color(.28f,.46f,.23f),new Color(.68f,.44f,.09f),new Color(.10f,.48f,.49f)};
    // Source artwork remains intact. These rectangles select the six supplied cards at draw time.
    bool inventoryOpen,helpOpen,qaMode; int selectedItem=-1,inspectedPlayer=-1; string boardHint=""; float hintUntil;
    Vector2 bagScroll; float motion; int visualSerial=-1;

    void InitializeArtwork(){
        if(uiText!=null)return;
        boardArt=Resources.Load<Texture2D>("Board/city-board");balancedBoardArt=BuildBoardDisplay(boardArt);boardArt=balancedBoardArt;cardArt=Resources.Load<Texture2D>("Cards/item-cards");
        titleFont=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman"},60);
        var paper=new Color(.96f,.94f,.89f);
        darkFrame=FrameStyle(navy,false);
        lightFrame=FrameStyle(paper,true);
        buttonFrame=FrameStyle(new Color(.090f,.127f,.181f),false,new Color(.27f,.33f,.41f));
        goldFrame=FrameStyle(new Color(.33f,.24f,.14f),false,new Color(.73f,.57f,.32f));
        disc=new Texture2D(64,64,TextureFormat.RGBA32,false);for(int y=0;y<64;y++)for(int x=0;x<64;x++){float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));disc.SetPixel(x,y,d>31?Color.clear:Color.white);}disc.Apply();
        uiText=new GUIStyle(GUI.skin.label){font=font,wordWrap=true,richText=false,padding=new RectOffset(0,0,0,0)};
        uiButton=new GUIStyle(GUI.skin.button){font=font,wordWrap=false,border=new RectOffset(0,0,0,0),padding=new RectOffset(10,10,3,3)};
        uiButton.normal.background=null;uiButton.hover.background=null;uiButton.active.background=null;uiButton.focused.background=null;
        uiInput=new GUIStyle(GUI.skin.textField){font=font,fontSize=19,padding=new RectOffset(16,12,11,8),border=new RectOffset(8,8,8,8)};
        uiInput.normal.background=FrameStyle(new Color(.985f,.973f,.944f),true).normal.background;
        uiInput.focused.background=FrameStyle(new Color(1f,.987f,.955f),true,new Color(.70f,.53f,.27f)).normal.background;
        uiInput.normal.textColor=ink;uiInput.focused.textColor=ink;
    }
    GUIStyle FrameStyle(Color fill,bool light,Color? border=null){
        const int textureSize=32;
        const float radius=6f;
        var stroke=border??(light?new Color(.71f,.69f,.63f):new Color(.22f,.28f,.36f));
        var tex=new Texture2D(textureSize,textureSize,TextureFormat.RGBA32,false){
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        for(int y=0;y<textureSize;y++)for(int x=0;x<textureSize;x++){
            float dx=Mathf.Max(Mathf.Abs(x+.5f-textureSize*.5f)-(textureSize*.5f-radius),0);
            float dy=Mathf.Max(Mathf.Abs(y+.5f-textureSize*.5f)-(textureSize*.5f-radius),0);
            float distance=radius-Mathf.Sqrt(dx*dx+dy*dy);
            Color pixel=Color.Lerp(stroke,fill,Mathf.Clamp01(distance-1.15f));
            pixel.a=Mathf.Clamp01(distance+.5f);
            tex.SetPixel(x,y,pixel);
        }
        tex.Apply();
        return new GUIStyle{normal={background=tex},border=new RectOffset(8,8,8,8)};
    }
    void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,white);GUI.color=old;}
    void Frame(Rect r,bool light=false,bool bright=false){if(Event.current.type==EventType.Repaint)(bright?goldFrame:light?lightFrame:darkFrame).Draw(r,GUIContent.none,false,false,false,false);}
    void Txt(Rect r,string text,int size=18,Color? color=null,bool bold=false,TextAnchor align=TextAnchor.UpperLeft,bool serif=false){
        uiText.font=serif?titleFont:font;uiText.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;uiText.alignment=align;uiText.normal.textColor=color??cream;
        string display=FitLabel(uiText,text,r,size,true);GUI.Label(r,new GUIContent(display,text??""),uiText);
    }
    void OneLine(Rect r,string text,int size=18,Color? color=null,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft){
        uiText.font=font;uiText.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;uiText.alignment=align;uiText.normal.textColor=color??cream;
        string display=FitLabel(uiText,text,r,size,false);GUI.Label(r,new GUIContent(display,text??""),uiText);uiText.wordWrap=true;
    }
    bool Button(Rect r,string text,bool primary=false,bool enabled=true){
        bool hover=GUI.enabled&&enabled&&r.Contains(Event.current.mousePosition);
        if(Event.current.type==EventType.Repaint){
            var old=GUI.color;
            GUI.color=enabled?(hover?new Color(1.20f,1.17f,1.12f):Color.white):new Color(.68f,.68f,.70f);
            (primary?goldFrame:buttonFrame).Draw(r,GUIContent.none,false,false,false,false);
            GUI.color=old;
        }
        uiButton.fontSize=r.height<39?15:18;uiButton.fontStyle=primary?FontStyle.Bold:FontStyle.Normal;while(uiButton.fontSize>12&&uiButton.CalcSize(new GUIContent(text)).x>r.width)uiButton.fontSize--;uiButton.normal.textColor=enabled?cream:faint;uiButton.hover.textColor=gold;uiButton.active.textColor=Color.white;uiButton.focused.textColor=cream;
        bool previous=GUI.enabled;GUI.enabled=previous&&enabled;string display=FitLabel(uiButton,text,r,uiButton.fontSize,false);bool result=GUI.Button(r,new GUIContent(display,text),uiButton);GUI.enabled=previous;if(result)PlaySound("ui-click",.4f);return result;
    }
    void Image(Rect rect,Texture2D tex){if(tex!=null)GUI.DrawTexture(rect,tex,ScaleMode.StretchToFill);}
    void Crop(Rect rect,Texture2D tex,Rect pixels){if(tex==null)return;GUI.DrawTextureWithTexCoords(rect,tex,new Rect(pixels.x/tex.width,1-(pixels.y+pixels.height)/tex.height,pixels.width/tex.width,pixels.height/tex.height));}
    void Circle(float x,float y,float radius,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(new Rect(x-radius,y-radius,radius*2,radius*2),disc);GUI.color=old;}
    void Rule(float x,float y,float width){Fill(new Rect(x,y,width,1),new Color(.60f,.56f,.48f,.50f));}
    void Brand(Rect r,bool small=false){Txt(new Rect(r.x+2,r.y+3,r.width,r.height),"IF LIFE",small?34:84,new Color(0,0,0,.7f),true,TextAnchor.MiddleCenter,true);Txt(r,"IF LIFE",small?34:84,gold,true,TextAnchor.MiddleCenter,true);}
    void Backdrop(float shade=.65f){Image(new Rect(0,0,1600,900),boardArt);Fill(new Rect(0,0,1600,900),new Color(.025f,.04f,.075f,shade));}
    bool MatchInProgress {get{return started&&game.s.players.Count>0&&game.s.running;}}
    bool leaveMatchOpen;
    bool MenuOverlayOpen {get{return showAchievements||inventoryOpen||helpOpen||settings||showRecords||leaveMatchOpen||DevelopmentMenuVisible||inspectedPlayer>=0||inspectedBoardTile>=0;}}
    bool LocalDecisionPaused {get{return !network&&MatchInProgress&&MenuOverlayOpen;}}
    bool ConversationVisible=>started&&game.s.players.Count>0&&game.s.phase!="lobby"&&chatOpen&&!boardOnly&&
        !CareerScreenVisible&&!BoardMoving&&!MenuOverlayOpen&&!NegativeEventVisible&&!ItemPopupVisible&&!DiceVisible;
    bool BoardChatDockVisible=>ConversationVisible&&game.s.phase!="ending";

    void CloseMatchOverlay(){
        showAchievements=inventoryOpen=helpOpen=settings=showRecords=leaveMatchOpen=false;
        CloseItemExchange();
        developmentMenuOpen=false;
        inspectedPlayer=inspectedBoardTile=-1;
        practicePickerOpen=false;
    }

    void OverlayTurnStatus(){
        if(!MatchInProgress)return;
        var s=game.s;
        string phase=s.phase=="retirement"?"함께 마치는 노후 설계":s.phase=="social"?"공동 활동":s.phase=="social-result"?"공동 활동 결과":game.Current.name+"의 차례";
        string status=phase+" · "+(network?TurnSeconds+"초 남음":"선택 시간 일시 정지");
        Frame(new Rect(334,843,932,48),false,true);
        OneLine(new Rect(353,850,691,34),status,20,cream,true);
        if(Button(new Rect(1053,849,198,36),"게임으로 돌아가기"))CloseMatchOverlay();
    }

    void OnGUI(){
        if(game==null)return;Input.imeCompositionMode=IMECompositionMode.On;InitializeArtwork();GUI.color=Color.white;GUI.backgroundColor=Color.white;GUI.contentColor=Color.white;
        Fill(new Rect(0,0,Screen.width,Screen.height),navy);uiScale=Math.Min(Screen.width/1600f,Screen.height/900f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*uiScale)/2,(Screen.height-900*uiScale)/2,0),Quaternion.identity,Vector3.one*uiScale);
        if(LoginRequired||previewGuestEntry){
            GUI.enabled=true;
            if(DevelopmentMenuVisible){
                Backdrop(.55f);
                DrawDevelopmentMenu();
            }else{
                LoginScreen();
                DrawDevelopmentShortcut(new Rect(43,827,221,47));
            }
            GUI.matrix=Matrix4x4.identity;
            return;
        }
        ObserveGrowthMilestones();
        if(CharacterGrowthVisible&&!MenuOverlayOpen){GUI.enabled=true;Backdrop(.77f);CharacterGrowthScreen();TransitionReactions();GUI.matrix=Matrix4x4.identity;return;}
        bool featureResult=ChoiceResultVisible&&!boardOnly&&(game.s.card=="B01"||game.s.card=="B02"||game.s.card=="B12");
        if(featureResult&&!ItemPopupVisible&&!DiceVisible&&!BoardMoving&&!MenuOverlayOpen){GUI.enabled=true;Backdrop(.78f);ChoiceResultScreen();TransitionReactions();DrawGrowthMilestone(new Rect(857,76,580,49));GUI.matrix=Matrix4x4.identity;return;}
        if(ItemPopupVisible)inventoryOpen=false;
        if(!inventoryOpen&&itemExchangeCard>=0)CloseItemExchange();
        if(!NegativeEventVisible)negativeVisualSerial=-1;
        bool blockingTransition=NegativeEventVisible||ItemPopupVisible||DiceVisible;
        bool boardVisible=started&&game.s.players.Count>0&&game.s.phase!="lobby";
        if(boardVisible&&game.s.phase=="ending")InitializeEndingPresentation(game.s.players.Count);
        bool conversationVisible=ConversationVisible;
        bool chatHit=ChatInputCapturesEvent(conversationVisible);
        GUI.enabled=!MenuOverlayOpen&&!blockingTransition&&!chatHit;
        if(!started)MainScreen();
        else if(game.s.phase=="lobby")LobbyScreen();
        else{
            Fill(new Rect(0,0,1600,900),navy);TopBar();
            if(!started||game.s.players.Count==0){GUI.matrix=Matrix4x4.identity;return;}
            if(game.s.phase=="ending")EndingScreen();
            else if(FinaleSettlementVisible){
                DrawFinaleSettlement();
                if(!conversationVisible)PlayerStrip();
                MatchConversationControls();
            }
            else{
                StageBar();
                GUI.enabled=!MenuOverlayOpen&&!blockingTransition&&!chatHit&&!CareerScreenVisible&&!BoardMoving;
                CityBoard();
                GUI.enabled=!MenuOverlayOpen&&!blockingTransition&&!chatHit;
                if(CareerScreenVisible){
                    CareerScreen();
                    if(!MenuOverlayOpen&&!blockingTransition)TransitionReactions();
                }else{
                    if(BoardMoving)BoardMovementPanel();
                    else EventScreen();
                    if(!boardOnly&&!conversationVisible)PlayerStrip();
                    MatchConversationControls();
                }
            }
        }
        if(conversationVisible&&chatOpen&&!MenuOverlayOpen){GUI.enabled=true;ChatScreen();}
        GUI.enabled=!ItemPopupVisible&&!DiceVisible&&!MenuOverlayOpen;
        if(NegativeEventVisible&&!DiceVisible&&!BoardMoving)NegativeEventScreen();
        GUI.enabled=!ItemPopupVisible&&!DiceVisible;
        if(inspectedBoardTile>=0&&MatchInProgress)BoardStackScreen();
        if(inspectedPlayer>=0&&started&&game.s.phase!="lobby")PlayerDetails();
        if(showAchievements)AchievementsScreen();if(inventoryOpen)InventoryScreen();if(helpOpen)HelpScreen();if(settings)SettingsScreen();if(showRecords)RecordsScreen();
        if(leaveMatchOpen)LeaveMatchScreen();
        else if(MenuOverlayOpen&&!DevelopmentMenuVisible&&!ItemPopupVisible&&!DiceVisible)OverlayTurnStatus();
        if(started&&!string.IsNullOrEmpty(notice)&&!MenuOverlayOpen){Frame(new Rect(350,873,900,26));Txt(new Rect(362,875,876,22),notice,13,faint,false,TextAnchor.MiddleCenter);}
        if(Time.unscaledTime<hintUntil&&!string.IsNullOrEmpty(boardHint)){Frame(new Rect(495,755,610,54));Txt(new Rect(513,766,575,35),boardHint,16,cream,false,TextAnchor.MiddleCenter);}
        if(boardVisible&&game.s.phase!="ending"&&!FinaleSettlementVisible&&!CareerScreenVisible&&!blockingTransition&&!MenuOverlayOpen)CharacterSceneOverlay();
        if(DiceVisible&&!DevelopmentMenuVisible){GUI.enabled=true;DiceAnimationScreen();TransitionReactions();}
        GUI.enabled=true;
        if(ItemPopupVisible&&!DevelopmentMenuVisible)ItemCardPopup();
        if(boardVisible&&game.s.running&&!FinaleSettlementVisible&&!BoardMoving&&!blockingTransition&&!MenuOverlayOpen){
            float milestoneY=CareerScreenVisible?840:game.s.players.Any(player=>player.boardComplete)?BoardArea.yMax-176:659;
            DrawGrowthMilestone(new Rect(32,milestoneY,530,46));
        }
        if(DevelopmentMenuVisible)DrawDevelopmentMenu();
        GUI.matrix=Matrix4x4.identity;
    }
    void ReturnHome(){
        SaveExitingEnding();
        net?.Dispose();
        net=null;
        ResetOnlineRoom();
        network=client=started=false;
        ResetPhysicalDice();
        ResetCharacterPresentation();
        CloseMatchOverlay();
        ResetDevelopmentPreview();
        boardOnly=chatOpen=false;
        ResetConversationView();
        game.s=new Session();
        notice="";
    }

    void RequestReturnHome(){
        if(MatchInProgress||network&&!client&&game.s.phase=="lobby"&&game.s.players.Count>1){
            leaveMatchOpen=true;
        }else ReturnHome();
    }

    void LeaveMatchScreen(){
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.73f));
        Frame(new Rect(453,272,694,355),true);
        OneLine(new Rect(490,307,620,53),"메인 메뉴로 돌아갈까요?",32,ink,true,TextAnchor.MiddleCenter);
        Rule(503,381,594);
        string detail=network&&!client
            ?"방이 닫히면 모든 참가자의 연결이 끊어집니다."
            :network?"내가 나가면 남은 차례는 기본 선택으로 진행됩니다.":"지금까지 진행한 판은 이어서 할 수 없습니다.";
        if(MatchInProgress&&network)detail+="\n진행 중인 판은 완료 기록으로 저장되지 않습니다.";
        Txt(new Rect(500,408,600,77),detail,22,ink,false,TextAnchor.MiddleCenter);
        if(Button(new Rect(505,516,281,58),"계속하기",true))leaveMatchOpen=false;
        if(Button(new Rect(810,516,281,58),network&&!client?"방 닫기":"게임 나가기"))ReturnHome();
        if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape){
            leaveMatchOpen=false;
            Event.current.Use();
        }
    }

    bool boardOnly;
    bool MyTurn {get{return !network||game.s.turn==me;}}
    int FocusPlayer {get{return network?Mathf.Clamp(me,0,game.s.players.Count-1):game.s.turn;}}
    void Outline(Rect r,float thickness,Color color){Fill(new Rect(r.x,r.y,r.width,thickness),color);Fill(new Rect(r.x,r.yMax-thickness,r.width,thickness),color);Fill(new Rect(r.x,r.y,thickness,r.height),color);Fill(new Rect(r.xMax-thickness,r.y,thickness,r.height),color);}
}
}
