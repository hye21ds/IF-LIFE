using System;
using System.Collections.Generic;
namespace IFLife {
    public static class EmailVerification {
        // Accept only an unused verification link belonging to this project's auth server.
        public static AuthBody Body(string input, string email, string type, string projectUrl) {
            input = (input ?? "").Trim();
            if (System.Text.RegularExpressions.Regex.IsMatch(input,"^[0-9]{6,10}$")) return new AuthBody {email=email,token=input,type=type};
            Uri link, project;
            if (!Uri.TryCreate(input,UriKind.Absolute,out link) || !Uri.TryCreate(projectUrl,UriKind.Absolute,out project) || link.Scheme!="https" || !string.Equals(link.Host,project.Host,StringComparison.OrdinalIgnoreCase) || link.AbsolutePath!="/auth/v1/verify") return null;
            var fields=new Dictionary<string,string>();
            foreach(var pair in link.Query.TrimStart('?').Split('&')) { var parts=pair.Split(new[]{'='},2); if(parts.Length==2)fields[parts[0]]=Uri.UnescapeDataString(parts[1]); }
            string token, linkType;
            if(!fields.TryGetValue("token",out token)||string.IsNullOrWhiteSpace(token)||!fields.TryGetValue("type",out linkType)||linkType!=type)return null;
            return new AuthBody {token_hash=token,type=type};
        }
    }
}
