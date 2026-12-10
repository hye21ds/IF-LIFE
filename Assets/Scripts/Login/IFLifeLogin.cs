using System;
using System.Collections;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    OnlineAuthClient auth;
    AuthConfig authConfig;
    Texture2D loginArt;
    string authPage="login",authUsername="",authPassword="",authConfirm="",authName="",authMessage="";
    bool authBusy,authReveal,authConfirmReveal,rememberUsername,isGuest;
    GUIStyle authField,authAction,authGoldFrame;
    void InitializeLogin(){
        authConfig=AuthConfig.Load();auth=new OnlineAuthClient(authConfig);loginArt=Resources.Load<Texture2D>("Login/login-reference");
        rememberUsername=PlayerPrefs.GetInt("login.rememberUsername",0)==1;
        if(rememberUsername)authUsername=PlayerPrefs.GetString("login.username","");
    }
    bool LoginRequired {get{return !qaMode&&!isGuest&&(auth==null||!auth.SignedIn);}}
    void EnterAccount(){
        var u=auth.Session.user;playerName=u.user_metadata!=null&&!string.IsNullOrWhiteSpace(u.user_metadata.display_name)?u.user_metadata.display_name:authUsername;
        if(playerName.Length>12)playerName=playerName.Substring(0,12);
        PlayerPrefs.SetInt("login.rememberUsername",rememberUsername?1:0);
        if(rememberUsername)PlayerPrefs.SetString("login.username",authUsername);else PlayerPrefs.DeleteKey("login.username");
        PlayerPrefs.Save();isGuest=false;authPassword=authConfirm="";authReveal=authConfirmReveal=false;authMessage="";authPage="login";
    }
    void EnterGuest(){
        if(authBusy)return;ReturnHome();auth.Clear();isGuest=true;
        playerName="게스트"+UnityEngine.Random.Range(1000,10000);authPassword=authConfirm="";authReveal=authConfirmReveal=false;authMessage="";
        notice="게스트로 시작했습니다. 완료한 인생 기록은 이 PC에 저장됩니다.";
        GUI.FocusControl(null);
    }
    void ChangeAuthPage(string page){if(authBusy)return;authPage=page;authMessage="";authPassword=authConfirm="";authReveal=authConfirmReveal=false;GUI.FocusControl(null);}
    void SubmitAuth(){
        if(authBusy)return;authUsername=AccountIdentity.Normalize(authUsername);
        if(!AccountIdentity.Valid(authUsername)){authMessage="아이디는 한글·영문·숫자·밑줄로 3~20자 입력해주세요.";return;}
        if(!authConfig.Ready){authMessage="계정 서버에 연결할 수 없습니다. 게스트로 시작할 수 있습니다.";return;}
        string issue=OnlineAuthClient.ValidatePassword(authPassword,signup:authPage=="signup");
        if(issue!=""){authMessage=issue;return;}
        if(authPage=="signup"&&authPassword!=authConfirm){authMessage="비밀번호가 서로 일치하지 않습니다.";return;}
        if(authPage=="signup"&&string.IsNullOrWhiteSpace(authName)){authMessage="플레이어 이름을 입력해주세요.";return;}
        StartCoroutine(PerformAuth(authPage));
    }
    IEnumerator PerformAuth(string page){
        authBusy=true;authMessage="처리 중입니다…";AuthResult result=null;
        var body=new AuthBody{email=AccountIdentity.Address(authUsername),password=AccountIdentity.Credential(authUsername,authPassword)};
        if(page=="signup")body.data=new AuthMetadata{display_name=authName.Trim(),credential_scheme="iflife-v1"};
        yield return auth.Request(page=="signup"?"signup":"token?grant_type=password","POST",body,false,r=>result=r);
        // Older releases sent the original password. Retain access to those existing accounts.
        if(page=="login"&&result!=null&&!result.ok&&result.errorCode=="invalid_credentials"&&authPassword.Length>=6){
            yield return auth.Request("token?grant_type=password","POST",new AuthBody{email=AccountIdentity.Address(authUsername),password=authPassword},false,r=>result=r);
        }
        authBusy=false;
        if(result==null||!result.ok){authMessage=result==null?"응답을 받지 못했습니다.":result.message;yield break;}
        if(auth.AcceptSession(result.json))EnterAccount();
        else {authPassword=authConfirm="";authMessage="아이디 가입 서버 설정을 완료하지 못했습니다. 관리자에게 문의해주세요.";}
    }
    IEnumerator RefreshAccount(){
        authBusy=true;AuthResult result=null;
        yield return auth.Request("token?grant_type=refresh_token","POST",new AuthBody{refresh_token=auth.Session.refresh_token},false,r=>result=r);
        authBusy=false;
        if(result!=null&&result.ok&&auth.AcceptSession(result.json))yield break;
        if(OnlineAuthClient.CanRetryRefresh(result)){
            auth.DelayRefresh(15);
            yield break;
        }
        auth.Clear();
        if(started){
            isGuest=true;
            notice="로그인이 만료되어 이 방에서는 게스트로 계속합니다.";
        }else{
            ReturnHome();
            authMessage="로그인이 만료됐습니다. 다시 로그인해주세요.";
        }
    }
    IEnumerator LogoutAccount(){
        authBusy=true;if(auth.SignedIn)yield return auth.Request("logout","POST",null,true,r=>{});
        ReturnHome();auth.Clear();isGuest=false;authPassword=authConfirm="";authReveal=authConfirmReveal=false;authBusy=false;authPage="login";authMessage="로그아웃했습니다.";
    }
    void LoginScreen(){
        if(loginArt!=null)Image(new Rect(0,0,1600,900),loginArt);else Backdrop(.25f);
        Fill(new Rect(486,250,628,466),new Color(.075f,.085f,.145f,.98f));
        Txt(new Rect(565,254,470,55),authPage=="signup"?"회원가입":"로그인",40,cream,true,TextAnchor.MiddleCenter);Rule(598,318,404);
        if(authField==null){
            authField=new GUIStyle(uiInput);authField.normal.background=darkFrame.normal.background;authField.focused.background=darkFrame.normal.background;
            authField.normal.textColor=cream;authField.focused.textColor=Color.white;authField.fontSize=20;authField.padding=new RectOffset(24,16,12,8);
            authAction=new GUIStyle{font=font,fontSize=25,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};authGoldFrame=FrameStyle(new Color(.95f,.66f,.22f),false);
        }
        GUI.enabled=!authBusy;float y=340;
        AuthInput(new Rect(556,y,488,52),"username","아이디 · 한글/영문/숫자/밑줄 3~20자",ref authUsername,false,20);y+=65;
        if(authPage=="signup"){AuthInput(new Rect(556,y,488,45),"name","플레이어 이름 (최대 12자)",ref authName,false,12);y+=55;}
        string passwordLabel=authPage=="signup"?$"비밀번호 · {OnlineAuthClient.MinimumSignupPasswordLength}자 이상":"비밀번호";
        AuthPassword(new Rect(556,y,488,52),"password",passwordLabel,ref authPassword,ref authReveal);y+=65;
        if(authPage=="signup"){AuthPassword(new Rect(556,y,488,45),"confirm","비밀번호 확인",ref authConfirm,ref authConfirmReveal);y+=55;}
        else {
            Outline(new Rect(558,472,28,28),1,gold);if(rememberUsername)Txt(new Rect(558,469,28,30),"✓",23,gold,true,TextAnchor.MiddleCenter);
            if(GUI.Button(new Rect(558,469,265,34),"",GUIStyle.none))rememberUsername=!rememberUsername;
            Txt(new Rect(598,469,220,34),"아이디 저장",19,cream,false,TextAnchor.MiddleLeft);y=525;
        }
        if(AuthButton(new Rect(556,y,488,62),authBusy?"처리 중…":authPage=="signup"?"회원가입":"로그인",true,29))SubmitAuth();
        if(authPage=="login"){
            if(AuthButton(new Rect(556,610,318,43),"계정 없이 게임 시작",false,21))EnterGuest();
            if(AuthButton(new Rect(890,610,154,43),"회원가입",false,19))ChangeAuthPage("signup");
            Txt(new Rect(556,669,488,29),"게스트로도 친구와 함께 플레이할 수 있습니다.",17,faint,false,TextAnchor.MiddleCenter);
        }else if(AuthButton(new Rect(656,650,288,43),"로그인으로 돌아가기",false,19))ChangeAuthPage("login");
        GUI.enabled=true;
        if(!string.IsNullOrEmpty(authMessage)){Frame(new Rect(370,756,860,64));Txt(new Rect(390,766,820,44),authMessage,18,cream,false,TextAnchor.MiddleCenter);}
        if(!authBusy&&string.IsNullOrEmpty(Input.compositionString)&&Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.Return||Event.current.keyCode==KeyCode.KeypadEnter)){SubmitAuth();Event.current.Use();}
    }
    void AuthPassword(Rect rect,string control,string placeholder,ref string value,ref bool reveal){
        // Keep the button outside the text field so the field cannot consume its click.
        AuthInput(new Rect(rect.x,rect.y,rect.width-86,rect.height),control+(reveal?".visible":".masked"),placeholder,ref value,!reveal,OnlineAuthClient.MaximumPasswordLength);
        if(AuthButton(new Rect(rect.xMax-78,rect.y,78,rect.height),reveal?"숨김":"보기",false,17)){reveal=!reveal;GUI.FocusControl(null);}
    }
    bool AuthButton(Rect rect,string text,bool primary,int size){
        if(Event.current.type==EventType.Repaint)(primary?authGoldFrame:darkFrame).Draw(rect,GUIContent.none,false,false,false,false);
        authAction.fontSize=size;authAction.normal.textColor=primary?new Color(.12f,.075f,.025f):cream;authAction.hover.textColor=primary?Color.black:gold;authAction.active.textColor=primary?Color.black:Color.white;
        string display=FitLabel(authAction,text,rect,size,false);return GUI.Button(rect,new GUIContent(display,text),authAction);
    }
    void AuthInput(Rect rect,string control,string placeholder,ref string value,bool masked,int max){
        GUI.SetNextControlName("auth."+control);value=masked?GUI.PasswordField(rect,value,'●',max,authField):GUI.TextField(rect,value,max,authField);
        if(GUI.GetNameOfFocusedControl()=="auth."+control){Input.imeCompositionMode=IMECompositionMode.On;Input.compositionCursorPos=GUIUtility.GUIToScreenPoint(new Vector2(rect.x+24,rect.yMax));}
        if(value.Length==0&&GUI.GetNameOfFocusedControl()!="auth."+control)Txt(new Rect(rect.x+24,rect.y+8,rect.width-40,rect.height-16),placeholder,18,faint,false,TextAnchor.MiddleLeft);
    }
}
}
