using System;
using System.Linq;
using System.Net;
using IFLife;

static class LanRoomCodeTests
{
    public static void Run()
    {
        Check(LanRoomCode.Format(IPAddress.Parse("192.168.1.23")) == "IF-C0A80117", "format LAN IPv4");
        Check(LanRoomCode.TryDecode("  if-c0a80117\n", out string address) && address == "192.168.1.23",
            "decode lower-case code with surrounding space");
        Check(LanRoomCode.TryDecode("IF-7F000001", out address) && address == "127.0.0.1",
            "allow loopback for local tests");
        Check(LanRoomCode.TryDecode("IF-A9FE0102", out address) && address == "169.254.1.2",
            "allow link-local IPv4 if available");
        foreach (string input in new[] { null, "", "localhost", "192.168.1.23", "IF-C0A8011", "IF-C0A80117:7777",
            "IF-C0A80G17", "IF-C0 A0117", "IF-00000000", "IF-E0000001", "IF-FFFFFFFF" })
            Check(!LanRoomCode.TryDecode(input, out address) && address == null, "reject malformed code: " + input);

        foreach (IPAddress input in new[] { null, IPAddress.Any, IPAddress.IPv6Loopback, IPAddress.Broadcast })
        {
            bool rejected = false;
            try { LanRoomCode.Format(input); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "reject unsupported address: " + input);
        }

        var local = LanRoomCode.GetLocalAddresses();
        Check(local.Distinct().Count() == local.Count && local.All(ip => !IPAddress.IsLoopback(ip)),
            "advertise unique non-loopback addresses");
        foreach (var ip in local)
            Check(LanRoomCode.TryDecode(LanRoomCode.Format(ip), out address) && address == ip.ToString(),
                "local IPv4 round-trip");
    }

    static void Check(bool condition, string description)
    {
        if (!condition)
            throw new Exception("LAN room code: " + description);
    }
}
