using System;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace NetworkMonitor
{
    /// <summary>
    /// Определяет MAC-адрес устройства по его адресу.
    /// Сначала выполняется ARP-запрос через SendARP (работает в пределах
    /// одного L2-сегмента), затем читается локальный ARP-кэш.
    /// Для устройств за маршрутизатором используйте ARP-таблицу самого
    /// коммутатора (SNMPHelper.GetIpMacTableAsync).
    /// </summary>
    internal static class MacAddressResolver
    {
        [DllImport("iphlpapi.dll", ExactSpelling = true)]
        private static extern int SendARP(int destIp, int srcIp, byte[] macAddr, ref int phyAddrLen);

        private static readonly Regex MacRegex = new Regex(
            @"^(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Возвращает MAC в формате "AA-BB-CC-DD-EE-FF" или null,
        /// если адрес не разрешается или устройство не отвечает на ARP.
        /// </summary>
        public static string Resolve(string address)
        {
            IPAddress ip = ResolveIPv4(address);
            return ip == null ? null : Resolve(ip);
        }

        /// <summary>
        /// Возвращает MAC для уже разрешённого IPv4-адреса.
        /// </summary>
        public static string Resolve(IPAddress ip)
        {
            if (ip == null || ip.AddressFamily != AddressFamily.InterNetwork)
                return null;

            string mac = SendArp(ip);
            if (!string.IsNullOrEmpty(mac))
                return mac;

            return ReadFromArpCache(ip.ToString());
        }

        /// <summary>
        /// Разрешает имя хоста или IP-строку в IPv4-адрес.
        /// </summary>
        public static IPAddress ResolveIPv4(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
                return null;

            string value = address.Trim();

            if (IPAddress.TryParse(value, out IPAddress parsed))
                return parsed.AddressFamily == AddressFamily.InterNetwork ? parsed : null;

            try
            {
                var addresses = Dns.GetHostAddresses(value);
                foreach (var candidate in addresses)
                {
                    if (candidate.AddressFamily == AddressFamily.InterNetwork)
                        return candidate;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Не удалось разрешить {address}: {ex.Message}");
            }

            return null;
        }

        private static string SendArp(IPAddress ip)
        {
            try
            {
                var mac = new byte[6];
                int length = mac.Length;
                int destination = BitConverter.ToInt32(ip.GetAddressBytes(), 0);

                int result = SendARP(destination, 0, mac, ref length);
                if (result != 0 || length < 6)
                    return null;

                return FormatMac(mac);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SendARP для {ip}: {ex.Message}");
                return null;
            }
        }

        private static string ReadFromArpCache(string ip)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "arp",
                    Arguments = "-a " + ip,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process == null)
                        return null;

                    string output = process.StandardOutput.ReadToEnd();

                    if (!process.WaitForExit(3000))
                    {
                        try { process.Kill(); } catch { }
                        return null;
                    }

                    foreach (string line in output.Split('\n'))
                    {
                        if (!line.Contains(ip))
                            continue;

                        var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (string part in parts)
                        {
                            if (MacRegex.IsMatch(part))
                                return part.Replace(':', '-').ToUpperInvariant();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Чтение ARP-кэша для {ip}: {ex.Message}");
            }

            return null;
        }

        private static string FormatMac(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 6)
                return null;

            var parts = new string[6];
            for (int i = 0; i < 6; i++)
                parts[i] = bytes[i].ToString("X2", CultureInfo.InvariantCulture);

            return string.Join("-", parts);
        }
    }
}
