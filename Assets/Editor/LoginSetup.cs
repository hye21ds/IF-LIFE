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
        Require(OnlineAuthClient.ValidatePassword("short").Length>0 && OnlineAuthClient.ValidatePassword("Strong-password-123")=="","password rules");
        Require(!new AuthConfig().Ready,"unconfigured server fails closed");
        Require(!new AuthConfig{projectUrl="http://example.com",publishableKey="key"}.Ready,"HTTPS required");
        Require(!new AuthConfig{projectUrl="https://example.com",publishableKey="sb_secret_bad"}.Ready,"secret key rejected");
        var client=new OnlineAuthClient(new AuthConfig());
        Require(!client.AcceptSession("{}") && !client.SignedIn,"invalid session rejected");
        Require(client.AcceptSession("{\"access_token\":\"unit-test-only\",\"refresh_token\":\"unit-test-only\",\"expires_in\":3600,\"user\":{\"id\":\"test\",\"email\":\"player@example.com\"}}"),"valid response parsing");
        Require(client.SignedIn && !client.NeedsRefresh,"session active");client.Clear();Require(!client.SignedIn,"logout clears session");
        Require(Resources.Load<Texture2D>("Login/login-reference")!=null,"login artwork imported");
        Require(Resources.Load<TextAsset>("Login/auth-config")!=null,"config imported");
        Require(EmailVerification.Body("123456","p@example.com","signup","https://example.com").token=="123456","OTP verification");
        Require(EmailVerification.Body("https://example.com/auth/v1/verify?token=hash&type=recovery","p@example.com","recovery","https://example.com").token_hash=="hash","recovery link parsing");
        Require(EmailVerification.Body("https://wrong.com/auth/v1/verify?token=hash&type=recovery","p@example.com","recovery","https://example.com")==null,"reject another project link");
        Require(EmailVerification.Body("https://example.com/auth/v1/verify?token=hash&type=signup","p@example.com","recovery","https://example.com")==null,"reject wrong link purpose");
        ProjectSetup.Tests();
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/login-validation.txt","PASS: input validation, HTTPS/config checks, session parsing/clear, imported art/config, existing game regression checks. Live Supabase signup/login/recovery require configured server and email inbox; not tested here.");
        Debug.Log("IF LIFE LOGIN CHECKS PASSED");
    }
    public static void Build() {
        Tests();
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/IFLife.unity"},locationPathName="Builds/Windows/IF LIFE.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed: "+r.summary.result);
    }
    static void Require(bool ok,string name){if(!ok)throw new Exception("Login check failed: "+name);}
}
