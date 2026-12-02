using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
namespace IFLife {
    public static class AccountIdentity {
        public static string Normalize(string username) { return (username??"").Trim().Normalize(NormalizationForm.FormKC).ToLowerInvariant(); }
        public static bool Valid(string username) { return Regex.IsMatch(Normalize(username), @"^[\p{L}\p{Nd}_]{3,20}$"); }
        // Supabase's password provider requires an email-shaped identifier internally.
        // This reserved, non-deliverable alias is never presented as a real mailbox.
        // Versioned password prehash: server still salts/hashes this credential with bcrypt.
        // It preserves the user's chosen password entropy; it does not strengthen a short password.
        public static string Credential(string username,string password) {
            if(!Valid(username)||password==null)throw new ArgumentException("Invalid credentials");
            using(var sha=SHA256.Create())return "iflife1:"+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("IF-LIFE/password/v1\0"+Normalize(username)+"\0"+password))).Replace("-","").ToLowerInvariant();
        }
        public static string Address(string username) {
            if(!Valid(username))throw new ArgumentException("Invalid username");
            using(var sha=SHA256.Create()) { return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Normalize(username)))).Replace("-","").ToLowerInvariant()+"@accounts.iflife.invalid"; }
        }
    }
}
