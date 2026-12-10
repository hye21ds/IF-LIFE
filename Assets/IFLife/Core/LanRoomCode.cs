using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace IFLife
{
    /// <summary> Encodes the host's IPv4 address. The game still uses direct TCP on its usual port. </summary>
    public static class LanRoomCode
    {
        public static string Format(IPAddress address)
        {
            if (!IsEncodable(address))
                throw new ArgumentException("A unicast IPv4 address is required.", nameof(address));

            return "IF-" + BitConverter.ToString(address.GetAddressBytes()).Replace("-", "");
        }

        public static bool TryDecode(string input, out string ipv4)
        {
            ipv4 = null;
            string code = input?.Trim();
            if (code == null || code.Length != 11 || !code.StartsWith("IF-", StringComparison.OrdinalIgnoreCase))
                return false;

            var bytes = new byte[4];
            for (int i = 0; i < bytes.Length; i++)
            {
                if (!byte.TryParse(code.Substring(3 + i * 2, 2), NumberStyles.AllowHexSpecifier,
                    CultureInfo.InvariantCulture, out bytes[i]))
                    return false;
            }

            var address = new IPAddress(bytes);
            if (!IsEncodable(address))
                return false;

            ipv4 = address.ToString();
            return true;
        }

        public static IReadOnlyList<IPAddress> GetLocalAddresses()
        {
            NetworkInterface[] adapters;
            try { adapters = NetworkInterface.GetAllNetworkInterfaces(); }
            catch (NetworkInformationException) { return Array.Empty<IPAddress>(); }
            catch (NotSupportedException) { return Array.Empty<IPAddress>(); }

            var ranked = new Dictionary<IPAddress, int>();
            foreach (var adapter in adapters)
            {
                if (adapter.OperationalStatus != OperationalStatus.Up ||
                    adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;

                try
                {
                    var properties = adapter.GetIPProperties();
                    int adapterRank = adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? 2 : 0;
                    if (HasIPv4Gateway(properties))
                        adapterRank += 4;

                    foreach (var entry in properties.UnicastAddresses)
                    {
                        var address = entry.Address;
                        if (!IsEncodable(address) || IPAddress.IsLoopback(address))
                            continue;

                        byte[] bytes = address.GetAddressBytes();
                        int rank = adapterRank + (bytes[0] == 169 && bytes[1] == 254 ? 0 : 8);
                        if (!ranked.TryGetValue(address, out int existingRank) || rank > existingRank)
                            ranked[address] = rank;
                    }
                }
                catch (NetworkInformationException) { }
                catch (NotSupportedException) { }
            }

            return ranked.OrderByDescending(pair => pair.Value)
                .ThenBy(pair => pair.Key.ToString(), StringComparer.Ordinal)
                .Select(pair => pair.Key).ToArray();
        }

        static bool HasIPv4Gateway(IPInterfaceProperties properties)
        {
            try { return properties.GatewayAddresses.Any(gateway => IsEncodable(gateway.Address)); }
            catch (NetworkInformationException) { return false; }
            catch (NotSupportedException) { return false; }
        }

        static bool IsEncodable(IPAddress address)
        {
            if (address == null || address.AddressFamily != AddressFamily.InterNetwork)
                return false;

            // Exclude the 0/8 block, multicast and reserved/broadcast addresses.
            // Loopback is useful for local two-process tests and is only filtered from discovery.
            byte first = address.GetAddressBytes()[0];
            return first > 0 && first < 224;
        }
    }
}
