using System;
using System.Collections;
using UnityEngine;
namespace IFLife {
public partial class IFLifeApp {
    OnlineAuthClient auth;
    AuthConfig authConfig;
    Texture2D loginArt;
    string authPage = "login", authEmail = "", authPassword = "", authConfirm = "", authName = "", authCode = "", authMessage = "";
    bool authBusy, authReveal, rememberEmail;
    bool recoveryOnly;
    GUIStyle authField, authAction, authGoldFrame;
    void InitializeLogin() {
        authConfig = AuthConfig.Load(); auth = new OnlineAuthClient(authConfig);
        loginArt = Resources.Load<Texture2D>("Login/login-reference");
        rememberEmail = PlayerPrefs.GetInt("login.rememberEmail", 0) == 1;
        if (rememberEmail) authEmail = PlayerPrefs.GetString("login.email", "");
    }
    bool LoginRequired { get { return !qaMode && auth != null && (!auth.SignedIn || recoveryOnly); } }
    void RememberLogin() {
        PlayerPrefs.SetInt("login.rememberEmail", rememberEmail ? 1 : 0);
        if (rememberEmail) PlayerPrefs.SetString("login.email", authEmail.Trim()); else PlayerPrefs.DeleteKey("login.email");
        PlayerPrefs.Save();
    }
    void EnterAccount() {
        var u = auth.Session.user;
        playerName = u.user_metadata != null && !string.IsNullOrWhiteSpace(u.user_metadata.display_name) ? u.user_metadata.display_name : u.email.Split('@')[0];
        if (playerName.Length > 12) playerName = playerName.Substring(0,12);
        RememberLogin(); authPassword = authConfirm = authCode = ""; authMessage = ""; recoveryOnly = false; authPage = "login";
    }
    void ChangeAuthPage(string page) { if (authBusy) return; authPage = page; authMessage = ""; authPassword = authConfirm = authCode = ""; authReveal = false; GUI.FocusControl(null); }
    void SubmitAuth() {
        if (authBusy) return;
        authEmail = authEmail.Trim();
        if (!authConfig.Ready) { authMessage = "온라인 계정 서버 연결 준비 중입니다. 설정을 완료하면 사용할 수 있습니다."; return; }
        if (!OnlineAuthClient.ValidEmail(authEmail)) { authMessage = "이메일 주소를 확인해주세요. 아이디는 이메일입니다."; return; }
        if (authPage == "login" || authPage == "signup" || authPage == "reset") {
            string issue = authPage == "login" ? (string.IsNullOrEmpty(authPassword) ? "비밀번호를 입력해주세요." : "") : OnlineAuthClient.ValidatePassword(authPassword);
            if (issue != "") { authMessage = issue; return; }
        }
        if ((authPage == "signup" || authPage == "reset") && authPassword != authConfirm) { authMessage = "비밀번호가 서로 일치하지 않습니다."; return; }
        if (authPage == "signup" && string.IsNullOrWhiteSpace(authName)) { authMessage = "게임에서 사용할 이름을 입력해주세요."; return; }
        if ((authPage == "verify" || authPage == "recovery-code") && EmailVerification.Body(authCode,authEmail,authPage == "verify" ? "signup" : "recovery",authConfig.projectUrl) == null) { authMessage = "메일 인증번호 또는 메일 버튼의 링크 주소를 붙여넣어주세요."; return; }
        StartCoroutine(PerformAuth(authPage));
    }
    IEnumerator PerformAuth(string page) {
        authBusy = true; authMessage = "처리 중입니다…"; AuthResult result = null;
        string path = "token?grant_type=password", method = "POST";
        var body = new AuthBody { email = authEmail, password = authPassword };
        if (page == "signup") { path = "signup"; body.data = new AuthMetadata { display_name = authName.Trim() }; }
        if (page == "recover") { path = "recover"; body = new AuthBody { email = authEmail }; }
        if (page == "verify" || page == "recovery-code") { path = "verify"; body = EmailVerification.Body(authCode,authEmail,page == "verify" ? "signup" : "recovery",authConfig.projectUrl); }
        if (page == "reset") { path = "user"; method = "PUT"; body = new AuthBody { password = authPassword }; }
        yield return auth.Request(path, method, body, page == "reset", r => result = r);
        authBusy = false;
        if (result == null || !result.ok) { authMessage = result == null ? "응답을 받지 못했습니다." : result.message; yield break; }
        authPassword = authConfirm = authCode = "";
        if (page == "recover") { authPage = "recovery-code"; authMessage = "가입된 이메일이라면 인증 메일이 발송됩니다. 메일 버튼의 링크 주소를 복사해 붙여넣어주세요."; yield break; }
        if (page == "reset") { authBusy = true; yield return auth.Request("logout", "POST", null, true, r => { }); auth.Clear(); recoveryOnly = false; authBusy = false; authPage = "login"; authMessage = "비밀번호를 변경했습니다. 새 비밀번호로 로그인해주세요."; yield break; }
        if (auth.AcceptSession(result.json)) {
            if (page == "recovery-code") { recoveryOnly = true; authPage = "reset"; authMessage = "새 비밀번호를 입력해주세요."; }
            else EnterAccount();
        } else if (page == "signup") { authPage = "verify"; authMessage = "인증 메일을 확인해주세요. 메일 버튼의 링크 주소를 복사하거나 메일에서 인증 후 로그인하세요."; }
        else authMessage = "인증 세션을 받지 못했습니다. 다시 로그인해주세요.";
    }
    IEnumerator RefreshAccount() {
        authBusy = true; AuthResult result = null;
        yield return auth.Request("token?grant_type=refresh_token", "POST", new AuthBody { refresh_token = auth.Session.refresh_token }, false, r => result = r);
        if (result == null || !result.ok || !auth.AcceptSession(result.json)) { ReturnHome(); auth.Clear(); authMessage = "로그인이 만료됐습니다. 다시 로그인해주세요."; }
        authBusy = false;
    }
    IEnumerator LogoutAccount() {
        authBusy = true;
        yield return auth.Request("logout", "POST", null, true, r => { if (!r.ok) Debug.LogWarning("Online logout was not acknowledged; local session cleared."); });
        ReturnHome(); auth.Clear(); recoveryOnly = false; authPassword = authConfirm = authCode = ""; authBusy = false; authPage = "login"; authMessage = "로그아웃했습니다.";
    }
    void LoginScreen() {
        if (loginArt != null) Image(new Rect(0,0,1600,900),loginArt); else Backdrop(.25f);
        // Reference artwork supplies the campus, logo and ornamental outer frame.
        Fill(new Rect(486,250,628,466),new Color(.075f,.085f,.145f,.98f));
        string title = authPage == "login" ? "로그인" : authPage == "signup" ? "회원가입" : authPage == "reset" ? "새 비밀번호" : authPage == "verify" ? "이메일 인증" : "비밀번호 찾기";
        Txt(new Rect(565,254,470,55),title,40,cream,true,TextAnchor.MiddleCenter);
        Rule(598,318,404);
        if (authField == null) {
            authField = new GUIStyle(uiInput); authField.normal.background = darkFrame.normal.background; authField.focused.background = darkFrame.normal.background;
            authField.normal.textColor = cream; authField.focused.textColor = Color.white; authField.fontSize = 20; authField.padding = new RectOffset(24,16,12,8);
            authAction = new GUIStyle { font = font, fontSize = 25, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            authGoldFrame = FrameStyle(new Color(.95f,.66f,.22f),false);
        }
        GUI.enabled = !authBusy;
        float y = 340;
        if (authPage != "reset") { AuthInput(new Rect(556,y,488,52),"email","이메일 아이디",ref authEmail,false,254); y += 65; }
        if (authPage == "signup") { AuthInput(new Rect(556,y,488,45),"name","플레이어 이름 (최대 12자)",ref authName,false,12); y += 55; }
        if (authPage == "login" || authPage == "signup" || authPage == "reset") {
            AuthInput(new Rect(556,y,488,52),"password",authPage == "reset" ? "새 비밀번호 · 8자 이상" : "비밀번호",ref authPassword,true,128);
            if (AuthButton(new Rect(984,y+8,52,36),authReveal ? "숨김" : "보기",false,15)) authReveal = !authReveal;
            y += 65;
        }
        if (authPage == "signup" || authPage == "reset") { AuthInput(new Rect(556,y,488,45),"confirm","비밀번호 확인",ref authConfirm,true,128); y += 55; }
        if (authPage == "verify" || authPage == "recovery-code") { AuthInput(new Rect(556,y,488,52),"code","인증번호 또는 메일 링크 붙여넣기",ref authCode,false,4096); y += 65; }
        if (authPage == "login") {
            Outline(new Rect(558,472,28,28),1,gold); if(rememberEmail)Txt(new Rect(558,469,28,30),"✓",23,gold,true,TextAnchor.MiddleCenter);
            if(GUI.Button(new Rect(558,469,265,34),"",GUIStyle.none))rememberEmail=!rememberEmail;
            Txt(new Rect(598,469,220,34),"아이디 저장",19,cream,false,TextAnchor.MiddleLeft);
            if (AuthButton(new Rect(858,469,186,34),"비밀번호 찾기",false,19)) ChangeAuthPage("recover");
            y = 525;
        }
        if (authPage == "recover") { Txt(new Rect(563,410,474,68),"가입한 이메일로 인증 메일을 보내드립니다.\n메일 버튼의 링크 주소를 복사해 게임에 붙여넣으세요.",19,faint,false,TextAnchor.MiddleCenter); y = 510; }
        if (authPage == "verify" || authPage == "recovery-code") y = 500;
        if (authPage == "reset") y = 510;
        string action = authBusy ? "처리 중…" : authPage == "login" ? "로그인" : authPage == "signup" ? "회원가입" : authPage == "recover" ? "인증 메일 받기" : authPage == "reset" ? "비밀번호 변경" : "인증하기";
        Rect submit = new Rect(556,y,488,62);
        if (AuthButton(submit,action,true,29)) SubmitAuth();
        if (authPage == "login") {
            Txt(new Rect(590,604,420,32),"계정이 없으신가요?",19,cream,false,TextAnchor.MiddleCenter);
            if (AuthButton(new Rect(632,654,336,43),"회원가입",false,22)) ChangeAuthPage("signup");
        } else if (AuthButton(new Rect(656,650,288,43),"로그인으로 돌아가기",false,19)) { auth.Clear(); recoveryOnly = false; ChangeAuthPage("login"); }
        GUI.enabled = true;
        if (!authConfig.Ready && string.IsNullOrEmpty(authMessage)) authMessage = "온라인 계정 서버 연결 준비 중입니다.";
        if (!string.IsNullOrEmpty(authMessage)) { Frame(new Rect(370,756,860,64)); Txt(new Rect(390,766,820,44),authMessage,18,cream,false,TextAnchor.MiddleCenter); }
        if (!authBusy && string.IsNullOrEmpty(Input.compositionString) && Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)) { SubmitAuth(); Event.current.Use(); }
    }
    bool AuthButton(Rect rect,string text,bool primary,int size) {
        if(Event.current.type==EventType.Repaint)(primary?authGoldFrame:darkFrame).Draw(rect,GUIContent.none,false,false,false,false);
        authAction.fontSize=size;authAction.normal.textColor=primary?new Color(.12f,.075f,.025f):cream;authAction.hover.textColor=primary?Color.black:gold;authAction.active.textColor=primary?Color.black:Color.white;
        return GUI.Button(rect,text,authAction);
    }
    void AuthInput(Rect rect,string control,string placeholder,ref string value,bool password,int max) {
        GUI.SetNextControlName("auth."+control);
        value = password && !authReveal ? GUI.PasswordField(rect,value,'●',max,authField) : GUI.TextField(rect,value,max,authField);
        if(GUI.GetNameOfFocusedControl()=="auth."+control){Input.imeCompositionMode=IMECompositionMode.On;Input.compositionCursorPos=GUIUtility.GUIToScreenPoint(new Vector2(rect.x+24,rect.yMax));}
        if (value.Length == 0 && GUI.GetNameOfFocusedControl() != "auth."+control) Txt(new Rect(rect.x+24,rect.y+8,rect.width-(password?100:40),rect.height-16),placeholder,20,faint,false,TextAnchor.MiddleLeft);
    }
}
}
