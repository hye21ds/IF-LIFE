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
        public static string Address(string username) {
            if(!Valid(username))throw new ArgumentException("Invalid username");
            using(var sha=SHA256.Create()) { return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Normalize(username)))).Replace("-","").ToLowerInvariant()+"@accounts.iflife.invalid"; }
        }
    }
}
