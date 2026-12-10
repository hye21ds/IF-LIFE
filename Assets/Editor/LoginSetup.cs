using System;
using System.IO;
using IFLife;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class LoginSetup {
    [MenuItem("IF LIFE/로그인 화면 실행")]
    public static void PlayLogin() { if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; } EditorSceneManager.OpenScene("Assets/Scenes/IFLife.unity"); IFLifeApp.BootToDemo = false; EditorApplication.delayCall += () => EditorApplication.isPlaying = true; }
    [MenuItem("IF LIFE/온라인 로그인 설정 파일 열기")]
    public static void OpenConfig() { AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Login/auth-config.json")); }
    [MenuItem("IF LIFE/로그인 검사")]
    public static void Tests() {
        Require(OnlineAuthClient.ValidEmail("player@example.com"),"valid email");
        Require(!OnlineAuthClient.ValidEmail("wrong") && !OnlineAuthClient.ValidEmail("a <b@example.com>"),"invalid email");
        Require(OnlineAuthClient.ValidatePassword(null,signup:true).Length>0 && OnlineAuthClient.ValidatePassword("1234567",signup:true).Length>0,"short signup passwords rejected");
        Require(OnlineAuthClient.ValidatePassword("12345678",signup:true)=="" && OnlineAuthClient.ValidatePassword("가나다라마바사아",signup:true)=="","eight-character signup passwords accepted");
        Require(OnlineAuthClient.ValidatePassword(new string('a',128),signup:true)=="" && OnlineAuthClient.ValidatePassword(new string('a',129),signup:true).Length>0,"signup upper password limit");
        Require(OnlineAuthClient.ValidatePassword("1234",signup:false)=="" && OnlineAuthClient.ValidatePassword("123456",signup:false)=="" && OnlineAuthClient.ValidatePassword("",signup:false).Length>0,"existing passwords still accepted on login");
        Require(!new AuthConfig().Ready,"unconfigured server fails closed");
        Require(!new AuthConfig{projectUrl="http://example.com",publishableKey="key"}.Ready,"HTTPS required");
        Require(!new AuthConfig{projectUrl="https://example.com",publishableKey="sb_secret_bad"}.Ready,"secret key rejected");
        var client=new OnlineAuthClient(new AuthConfig());
        Require(!client.AcceptSession("{}") && !client.SignedIn,"invalid session rejected");
        Require(client.AcceptSession("{\"access_token\":\"unit-test-only\",\"refresh_token\":\"unit-test-only\",\"expires_in\":3600,\"user\":{\"id\":\"test\",\"email\":\"player@example.com\"}}"),"valid response parsing");
        Require(client.SignedIn && !client.NeedsRefresh,"session active");client.Clear();Require(!client.SignedIn,"logout clears session");
        Require(Resources.Load<Texture2D>("Login/login-reference")!=null,"login artwork imported");
        Require(Resources.Load<TextAsset>("Login/auth-config")!=null,"config imported");
        Require(AccountIdentity.Valid("한글아이디") && AccountIdentity.Valid("Player_123"),"Korean and English usernames");
        Require(!AccountIdentity.Valid("a@b.com") && !AccountIdentity.Valid("ab") && !AccountIdentity.Valid("has space"),"reject email and invalid usernames");
        Require(AccountIdentity.Address(" Player_123 ")==AccountIdentity.Address("player_123"),"username canonicalization");
        Require(AccountIdentity.Address("한글아이디")!=AccountIdentity.Address("다른아이디"),"distinct account aliases");
        Require(AccountIdentity.Credential(" PLAYER_123 ","1234")=="iflife1:30fafd4dfeddbc1a7c3f1c2567baf1e5f5cdf8e1d85454066f317d28af0402be","versioned credential test vector");
        Require(AccountIdentity.Credential("player_123","1234")!=AccountIdentity.Credential("player_123","1235"),"wrong password distinct credential");
        string roomAddress;
        Require(IFLifeApp.RoomCodeForAddress("192.168.0.25")=="IF-C0A80019","room code generation");
        Require(IFLifeApp.TryRoomAddress("if-c0a80019",out roomAddress)&&roomAddress=="192.168.0.25","room code decoding");
        Require(!IFLifeApp.TryRoomAddress("IF-invalid",out roomAddress),"bad room code rejected");
        Require(Resources.Load<Texture2D>("MainMenu/lobby-reference")!=null,"reference lobby art imported");
        Require(Resources.Load<Texture2D>("Rules/rules-overview")!=null,"rules overview and icons imported");
        Require(Resources.Load<Texture2D>("Dice/dice-gold")!=null,"gold dice image imported");
        Require(Resources.Load<Material>("Dice/physical-dice-material")!=null,"physical dice material included");
        Require(Resources.Load<Texture2D>("Events/event-reference")!=null,"event reference icons imported");
        var diceContent=JsonUtility.FromJson<Content>(Resources.Load<TextAsset>("Cards/events").text);
        for(int first=1;first<=6;first++)for(int second=1;second<=6;second++){
            var g=new LifeGame(diceContent);g.Add("A",0,0);g.Add("B",1,1);foreach(var player in g.s.players)player.ready=true;g.Start();g.Roll(first,second);
            Require(g.s.diceA==first&&g.s.diceB==second&&g.s.dice==first+second,"two independent faces and sum");
            Require(g.Current.position==first+second&&(g.s.phase=="choice"||g.s.phase=="result"),"sum controls exact board movement");
            g.Roll(1,1);Require(g.s.dice==first+second,"duplicate roll rejected");
        }
        Require(PhysicalDiceTable.UpperFace(Quaternion.identity)==1,"physical top face");
        Require(PhysicalDiceTable.UpperFace(Quaternion.Euler(180,0,0))==6,"physical opposite face");
        for(int seed=1;seed<=8;seed++)using(var tray=new PhysicalDiceTable(false)){
            tray.Throw(seed);bool moved=false;Vector3 initial=tray.Position(0);Quaternion rotation=tray.Rotation(0);
            for(int step=0;step<900&&!tray.Settled;step++){tray.Step();moved|=Vector3.Distance(initial,tray.Position(0))>.2f&&Quaternion.Angle(rotation,tray.Rotation(0))>10;}
            Require(tray.Settled&&moved,"rigidbodies really move rotate and settle");
            Require(tray.First>=1&&tray.First<=6&&tray.Second>=1&&tray.Second<=6,"physical faces in range");
            Require(tray.Position(0).y>.35f&&tray.Position(1).y>.35f,"both dice collide with floor");
            Require(PhysicalDiceTable.FaceAlignment(tray.Rotation(0))>.96f&&PhysicalDiceTable.FaceAlignment(tray.Rotation(1))>.96f,"both dice settle on faces");
        }
        ProjectSetup.Tests();
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/login-validation.txt","PASS: signup password boundaries, existing login input, HTTPS/config checks, session parsing/clear, imported art/config, existing game regression checks. No live Supabase requests were made.");
        Debug.Log("IF LIFE LOGIN CHECKS PASSED");
    }
    public static void Build() {
        Tests();
        ProjectSetup.BuildWindows();
    }
    static void Require(bool ok,string name){if(!ok)throw new Exception("Login check failed: "+name);}
}

