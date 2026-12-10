using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
namespace IFLife {
    // Only the publishable client key belongs in the game. Never add a server admin key.
    public sealed class OnlineAuthClient {
        public const int MinimumSignupPasswordLength = 8;
        public const int MaximumPasswordLength = 128;
        readonly AuthConfig config;
        public AuthSession Session { get; private set; }
        float expiresAt,refreshAfter;
        public bool SignedIn { get { return Session != null && Session.user != null && !string.IsNullOrEmpty(Session.access_token); } }
        public bool NeedsRefresh { get { return SignedIn && Time.realtimeSinceStartup >= Mathf.Max(expiresAt - 60,refreshAfter); } }
        public OnlineAuthClient(AuthConfig config) { this.config = config; }
        public static bool ValidEmail(string email) { try { var a = new System.Net.Mail.MailAddress(email); return a.Address == email && email.IndexOf('@') > 0 && email.Length <= 254; } catch { return false; } }
        public static string ValidatePassword(string password, bool signup) {
            if (!signup) return string.IsNullOrEmpty(password) ? "비밀번호를 입력해 주세요." : "";
            if (password == null || password.Length < MinimumSignupPasswordLength)
                return $"비밀번호는 {MinimumSignupPasswordLength}자 이상 입력해 주세요.";
            if (password.Length > MaximumPasswordLength)
                return $"비밀번호는 {MaximumPasswordLength}자 이하로 입력해 주세요.";
            return "";
        }
        public IEnumerator Request(string path, string method, AuthBody body, bool authorized, Action<AuthResult> done) {
            if (!config.Ready) { done(new AuthResult { message = "온라인 계정 서버 연결 준비 중입니다. 서버 설정 후 이용할 수 있습니다." }); yield break; }
            using (var req = new UnityWebRequest(config.projectUrl.TrimEnd('/') + "/auth/v1/" + path, method)) {
                req.timeout = 20;
                req.downloadHandler = new DownloadHandlerBuffer();
                if (body != null) { req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body))); req.SetRequestHeader("Content-Type", "application/json"); }
                req.SetRequestHeader("apikey", config.publishableKey);
                if (authorized && SignedIn) req.SetRequestHeader("Authorization", "Bearer " + Session.access_token);
                yield return req.SendWebRequest();
                bool ok = req.result == UnityWebRequest.Result.Success;
                string payload = req.downloadHandler.text;
                string errorCode="";if(!ok){try{errorCode=JsonUtility.FromJson<AuthError>(payload).error_code;}catch{}}
                done(new AuthResult { errorCode=errorCode, ok = ok, status = req.responseCode, json = ok ? payload : "", message = ok ? "" : Explain(req.responseCode, payload) });
            }
        }
        public bool AcceptSession(string json) {
            try { var s = JsonUtility.FromJson<AuthSession>(json); if (s == null || s.user == null || string.IsNullOrEmpty(s.access_token)) return false; Session = s; expiresAt = Time.realtimeSinceStartup + Math.Max(60, s.expires_in); refreshAfter=0; return true; } catch { return false; }
        }
        public void DelayRefresh(float seconds) { refreshAfter=Time.realtimeSinceStartup+seconds; }
        public void Clear() { Session = null; expiresAt = refreshAfter = 0; }
        public static bool CanRetryRefresh(AuthResult result) {
            return result==null||result.ok||result.status==0||result.status==408||result.status==429||result.status>=500;
        }
        static string Explain(long status, string payload) {
            if (status == 0) return "서버에 연결하지 못했습니다. 인터넷 연결을 확인하고 다시 시도해주세요.";
            if (status == 429) return "요청이 많습니다. 잠시 후 다시 시도해주세요.";
            string code = ""; try { code = JsonUtility.FromJson<AuthError>(payload).error_code; } catch { }
            switch (code) {
                case "invalid_credentials": return "아이디 또는 비밀번호가 올바르지 않습니다.";
                case "email_not_confirmed": return "아이디 가입 서버 설정을 확인해주세요.";
                case "user_already_exists": case "email_exists": return "이미 사용 중인 아이디입니다. 다른 아이디를 입력해주세요.";
                case "weak_password": return "비밀번호를 처리하지 못했습니다. 다시 시도해주세요.";
                case "otp_expired": return "인증번호가 올바르지 않거나 만료됐습니다. 다시 요청해주세요.";
                case "over_email_send_rate_limit": return "메일 발송 제한에 도달했습니다. 잠시 후 다시 시도해주세요.";
                case "same_password": return "기존 비밀번호와 다른 비밀번호를 입력해주세요.";
                case "signup_disabled": return "현재 회원가입을 받을 수 없습니다. 잠시 후 다시 시도해주세요.";
            }
            return status >= 500 ? "인증 서버에 문제가 있습니다. 잠시 후 다시 시도해주세요." : status == 401 || status == 403 ? "인증에 실패했습니다. 입력 정보와 서버 설정을 확인해주세요." : "요청을 완료하지 못했습니다. 입력한 정보나 인증번호를 확인해주세요.";
        }
    }
}
