using System;
using UnityEngine;
namespace IFLife {
    [Serializable] public sealed class AuthConfig {
        public string projectUrl = "";
        public string publishableKey = "";
        public bool Ready { get { Uri u; return Uri.TryCreate(projectUrl, UriKind.Absolute, out u) && u.Scheme == "https" && !string.IsNullOrWhiteSpace(publishableKey) && !publishableKey.StartsWith("sb_secret_"); } }
        public static AuthConfig Load() { var asset = Resources.Load<TextAsset>("Login/auth-config"); return asset == null ? new AuthConfig() : JsonUtility.FromJson<AuthConfig>(asset.text); }
    }
    [Serializable] public sealed class AuthUser { public string id, email; public AuthMetadata user_metadata; }
    [Serializable] public sealed class AuthMetadata { public string display_name, credential_scheme; }
    [Serializable] public sealed class AuthSession { public string access_token, refresh_token; public int expires_in; public AuthUser user; }
    [Serializable] public sealed class AuthBody { public string email, password, token, token_hash, type, refresh_token; public AuthMetadata data; }
    [Serializable] public sealed class AuthError { public string error_code, error_description, msg, message; }
    public sealed class AuthResult { public bool ok; public string message, json, errorCode; public long status; }
}
