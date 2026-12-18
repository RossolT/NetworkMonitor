using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;

namespace NetworkMonitor
{
    public static class SNMPHelper
    {
        // SNMP OIDs для получения информации о коммутаторе
        public const string OID_SYSTEM_DESCRIPTION = "1.3.6.1.2.1.1.1.0"; // Описание системы
        public const string OID_SYSTEM_NAME = "1.3.6.1.2.1.1.5.0"; // Имя системы
        public const string OID_IF_NUMBER = "1.3.6.1.2.1.2.1.0"; // Количество интерфейсов
        public const string OID_IF_DESCRIPTION = "1.3.6.1.2.1.2.2.1.2"; // Описание интерфейса
        public const string OID_IF_TYPE = "1.3.6.1.2.1.2.2.1.3"; // Тип интерфейса (6 = Ethernet)
        public const string OID_IF_OPER_STATUS = "1.3.6.1.2.1.2.2.1.8"; // Статус порта (1-up, 2-down)
        public const string OID_IF_SPEED = "1.3.6.1.2.1.2.2.1.5"; // Скорость порта (64-битная)
        public const string OID_IF_HIGH_SPEED = "1.3.6.1.2.1.31.1.1.1.15"; // Скорость порта в Mbps

        // OIDs для трафика (64-битные счетчики для высокоскоростных интерфейсов)
        public const string OID_IF_HC_IN_OCTETS = "1.3.6.1.2.1.31.1.1.1.6"; // Входящие октеты (64-bit)
        public const string OID_IF_HC_OUT_OCTETS = "1.3.6.1.2.1.31.1.1.1.10"; // Исходящие октеты (64-bit)

        // Стандартные 32-битные счетчики (для резерва)
        public const string OID_IF_IN_OCTETS = "1.3.6.1.2.1.2.2.1.10"; // Входящие октеты (32-bit)
        public const string OID_IF_OUT_OCTETS = "1.3.6.1.2.1.2.2.1.16"; // Исходящие октеты (32-bit)

        // Дополнительные OIDs для информации о портах
        public const string OID_IF_LAST_CHANGE = "1.3.6.1.2.1.2.2.1.9"; // Время последнего изменения статуса
        public const string OID_IF_ADMIN_STATUS = "1.3.6.1.2.1.2.2.1.7"; // Административный статус

        // MAC-таблица коммутатора (BRIDGE-MIB / Q-BRIDGE-MIB)
        public const string OID_DOT1D_TP_FDB_PORT = "1.3.6.1.2.1.17.4.3.1.2"; // MAC -> bridge port
        public const string OID_DOT1D_BASE_PORT_IF_INDEX = "1.3.6.1.2.1.17.1.4.1.2"; // bridge port -> ifIndex
        public const string OID_DOT1Q_TP_FDB_PORT = "1.3.6.1.2.1.17.7.1.2.2.1.2"; // VLAN + MAC -> bridge port

        // ARP-таблица (на L3-коммутаторах и маршрутизаторах)
        public const string OID_IP_NET_TO_MEDIA_PHYS_ADDRESS = "1.3.6.1.2.1.4.22.1.2"; // ifIndex + IP -> MAC

        private const int SnmpPort = 161;
        private const int SnmpTimeoutMs = 5000;

        /// <summary>
        /// Разрешает доменное имя в IP-адрес. Раньше здесь использовался
        /// IPAddress.Parse, поэтому устройства, добавленные по имени,
        /// не работали с SNMP вообще.
        /// </summary>
        private static IPAddress ResolveAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("Адрес не задан", nameof(address));

            if (IPAddress.TryParse(address, out IPAddress parsed))
                return parsed;

            var addresses = Dns.GetHostAddresses(address);
            var ipv4 = addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
            if (ipv4 == null && addresses.Length > 0)
                ipv4 = addresses[0];

            if (ipv4 == null)
                throw new Exception($"Не удалось разрешить адрес {address}");

            return ipv4;
        }

        public static async Task<int> GetPortCountAsync(string address, string community = "public")
        {
            try
            {
                var result = await GetSNMPValueAsync(address, community, OID_IF_NUMBER);
                if (int.TryParse(result, out int portCount) && portCount > 0)
                {
                    // Некоторые коммутаторы возвращают общее количество интерфейсов включая виртуальные
                    // Обычно физических портов меньше, поэтому ограничиваем разумным значением
                    return Math.Min(portCount, 48);
                }
                return 24; // Значение по умолчанию если не удалось получить
            }
            catch (Exception)
            {
                return 24; // Значение по умолчанию при ошибке
            }
        }

        public static async Task<string> GetSystemNameAsync(string address, string community = "public")
        {
            try
            {
                return await GetSNMPValueAsync(address, community, OID_SYSTEM_NAME);
            }
            catch (Exception)
            {
                return address; // Возвращаем адрес если не удалось получить имя
            }
        }

        public static async Task<string> GetSystemDescriptionAsync(string address, string community = "public")
        {
            try
            {
                return await GetSNMPValueAsync(address, community, OID_SYSTEM_DESCRIPTION);
            }
            catch (Exception)
            {
                return "Unknown Switch";
            }
        }

        public static async Task<string> GetSNMPValueAsync(string address, string community, string oid)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var endpoint = new IPEndPoint(ResolveAddress(address), SnmpPort);
                    var communityOctet = new OctetString(community);
                    var oidObject = new ObjectIdentifier(oid);

                    var result = Messenger.Get(VersionCode.V2, endpoint, communityOctet,
                        new List<Variable> { new Variable(oidObject) }, SnmpTimeoutMs);

                    if (result != null && result.Count > 0)
                    {
                        return result[0].Data.ToString();
                    }
                }
                catch (SocketException)
                {
                    throw new Exception("Не удалось подключиться к коммутатору");
                }
                catch (Lextm.SharpSnmpLib.Messaging.TimeoutException)
                {
                    throw new Exception("Таймаут SNMP запроса");
                }
                catch (Exception ex)
                {
                    throw new Exception($"SNMP ошибка: {ex.Message}");
                }

                return string.Empty;
            });
        }

        public static async Task<List<Variable>> GetSNMPTableAsync(string address, string community, string baseOid)
        {
            return await Task.Run(() =>
            {
                var result = new List<Variable>();

                try
                {
                    var endpoint = new IPEndPoint(ResolveAddress(address), SnmpPort);
                    var communityOctet = new OctetString(community);
                    var oidObject = new ObjectIdentifier(baseOid);

                    Messenger.Walk(VersionCode.V2, endpoint, communityOctet, oidObject, result,
                        SnmpTimeoutMs, WalkMode.WithinSubtree);
                }
                catch (SocketException)
                {
                    throw new Exception("Не удалось подключиться к коммутатору");
                }
                catch (Lextm.SharpSnmpLib.Messaging.TimeoutException)
                {
                    throw new Exception("Таймаут SNMP запроса при получении таблицы");
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка получения SNMP таблицы: {ex.Message}");
                }

                return result;
            });
        }

        public static async Task<Dictionary<int, string>> GetPortDescriptionsAsync(string address, string community = "public")
        {
            var descriptions = new Dictionary<int, string>();

            try
            {
                var table = await GetSNMPTableAsync(address, community, OID_IF_DESCRIPTION);

                foreach (var variable in table)
                {
                    // Извлекаем номер порта из OID
                    if (int.TryParse(variable.Id.ToString().Split('.').Last(), out int portNumber))
                    {
                        descriptions[portNumber] = variable.Data.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка получения описаний портов: {ex.Message}");
            }

            return descriptions;
        }

        /// <summary>
        /// Типы интерфейсов (ifType). Нужны, чтобы отличить физические
        /// Ethernet-порты (6) от VLAN/туннельных псевдоинтерфейсов,
        /// которые коммутаторы тоже отдают по SNMP.
        /// </summary>
        public static async Task<Dictionary<int, int>> GetPortTypesAsync(string address, string community = "public")
        {
            var types = new Dictionary<int, int>();

            try
            {
                var table = await GetSNMPTableAsync(address, community, OID_IF_TYPE);

                foreach (var variable in table)
                {
                    if (!int.TryParse(variable.Id.ToString().Split('.').Last(), out int portNumber))
                        continue;

                    if (int.TryParse(variable.Data.ToString(), out int portType))
                        types[portNumber] = portType;
                }
            }
            catch (Exception ex)
            {
                // ifType нужен только для фильтрации: если коммутатор его
                // не отдаёт, панель покажет все интерфейсы как раньше.
                System.Diagnostics.Debug.WriteLine($"Ошибка получения типов портов: {ex.Message}");
            }

            return types;
        }

        public static async Task<Dictionary<int, bool>> GetPortStatusesAsync(string address, string community = "public")
        {
            var statuses = new Dictionary<int, bool>();

            try
            {
                var table = await GetSNMPTableAsync(address, community, OID_IF_OPER_STATUS);

                foreach (var variable in table)
                {
                    if (int.TryParse(variable.Id.ToString().Split('.').Last(), out int portNumber))
                    {
                        // 1 = up, 2 = down, 3 = testing
                        statuses[portNumber] = variable.Data.ToString() == "1";
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка получения статусов портов: {ex.Message}");
            }

            return statuses;
        }

        public static async Task<Dictionary<int, int>> GetPortSpeedsAsync(string address, string community = "public")
        {
            var speeds = new Dictionary<int, int>();

            // Сначала пробуем высокоскоростные OID (Mbps).
            try
            {
                var highSpeedTable = await GetSNMPTableAsync(address, community, OID_IF_HIGH_SPEED);
                ParseSpeeds(highSpeedTable, speeds, false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ifHighSpeed недоступен: {ex.Message}");
            }

            // Если высокоскоростные OID не поддерживаются или их нет —
            // используем стандартные (bps).
            if (speeds.Count == 0)
            {
                try
                {
                    var speedTable = await GetSNMPTableAsync(address, community, OID_IF_SPEED);
                    ParseSpeeds(speedTable, speeds, true);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"ifSpeed недоступен: {ex.Message}");
                }
            }

            return speeds;
        }

        private static void ParseSpeeds(List<Variable> table, Dictionary<int, int> speeds, bool bitsPerSecond)
        {
            if (table == null)
                return;

            foreach (var variable in table)
            {
                if (!int.TryParse(variable.Id.ToString().Split('.').Last(), out int portNumber))
                    continue;

                // Data может быть Gauge32/Integer32/Counter32 — приводим через TryParse.
                if (!long.TryParse(variable.Data.ToString(), out long value))
                    continue;

                speeds[portNumber] = bitsPerSecond
                    ? (int)(value / 1000000)   // bps -> Mbps
                    : (int)value;              // уже Mbps
            }
        }

        // Новые методы для получения трафика портов

        // Добавьте эти методы в класс SNMPHelper:

        public static async Task<Dictionary<int, long>> GetPortInOctetsAsync(string address, string community = "public")
        {
            return await GetPortOctetsWithRetryAsync(address, community, OID_IF_HC_IN_OCTETS, OID_IF_IN_OCTETS);
        }

        public static async Task<Dictionary<int, long>> GetPortOutOctetsAsync(string address, string community = "public")
        {
            return await GetPortOctetsWithRetryAsync(address, community, OID_IF_HC_OUT_OCTETS, OID_IF_OUT_OCTETS);
        }

        private static async Task<Dictionary<int, long>> GetPortOctetsWithRetryAsync(string address, string community,
            string highSpeedOid, string standardOid)
        {
            var octets = new Dictionary<int, long>();

            try
            {
                // Сначала пробуем получить 64-битные счетчики
                List<Variable> table;
                try
                {
                    table = await GetSNMPTableAsync(address, community, highSpeedOid);
                    if (!table.Any())
                    {
                        throw new Exception("Таблица пуста");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"64-битные счетчики не поддерживаются: {ex.Message}");
                    // Если 64-битные не поддерживаются, используем 32-битные
                    table = await GetSNMPTableAsync(address, community, standardOid);
                }

                foreach (var variable in table)
                {
                    if (int.TryParse(variable.Id.ToString().Split('.').Last(), out int portNumber))
                    {
                        if (long.TryParse(variable.Data.ToString(), out long octetCount))
                        {
                            octets[portNumber] = octetCount;
                        }
                        else
                        {
                            octets[portNumber] = 0;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка получения счетчиков трафика: {ex.Message}");
                // Возвращаем пустой словарь вместо исключения
            }

            return octets;
        }

        // Метод для расчета загрузки порта
        public static double CalculatePortUsage(long previousOctets, long currentOctets, int portSpeedMbps, double timeIntervalSeconds)
        {
            if (portSpeedMbps <= 0 || timeIntervalSeconds <= 0)
                return 0;

            // Рассчитываем разницу в октетах
            long octetDifference = currentOctets - previousOctets;

            // Если счетчик сбросился или пошел вспять, игнорируем
            if (octetDifference < 0)
                return 0;

            // Конвертируем октеты в биты и рассчитываем процент использования
            double bitsTransferred = octetDifference * 8;
            double maxPossibleBits = portSpeedMbps * 1000000 * timeIntervalSeconds; // Mbps to bps

            if (maxPossibleBits <= 0)
                return 0;

            double usagePercent = (bitsTransferred / maxPossibleBits) * 100;

            // Ограничиваем 100% на случай всплесков
            return Math.Min(usagePercent, 100);
        }

        // Метод для получения полной информации о портах за один запрос (оптимизация)
        public static async Task<Dictionary<int, PortCompleteInfo>> GetPortsCompleteInfoAsync(string address, string community = "public")
        {
            var portsInfo = new Dictionary<int, PortCompleteInfo>();

            try
            {
                // Получаем все данные параллельно для максимальной производительности
                var descriptionsTask = GetPortDescriptionsAsync(address, community);
                var statusesTask = GetPortStatusesAsync(address, community);
                var speedsTask = GetPortSpeedsAsync(address, community);
                var inOctetsTask = GetPortInOctetsAsync(address, community);
                var outOctetsTask = GetPortOutOctetsAsync(address, community);

                await Task.WhenAll(descriptionsTask, statusesTask, speedsTask, inOctetsTask, outOctetsTask);

                var descriptions = descriptionsTask.Result;
                var statuses = statusesTask.Result;
                var speeds = speedsTask.Result;
                var inOctets = inOctetsTask.Result;
                var outOctets = outOctetsTask.Result;

                // Объединяем все данные
                var allPortNumbers = new HashSet<int>();
                allPortNumbers.UnionWith(descriptions.Keys);
                allPortNumbers.UnionWith(statuses.Keys);
                allPortNumbers.UnionWith(speeds.Keys);
                allPortNumbers.UnionWith(inOctets.Keys);
                allPortNumbers.UnionWith(outOctets.Keys);

                foreach (int portNumber in allPortNumbers)
                {
                    portsInfo[portNumber] = new PortCompleteInfo
                    {
                        PortNumber = portNumber,
                        Description = descriptions.TryGetValue(portNumber, out string desc) ? desc : $"Port {portNumber}",
                        IsUp = statuses.TryGetValue(portNumber, out bool up) ? up : false,
                        SpeedMbps = speeds.TryGetValue(portNumber, out int speed) ? speed : 0,
                        InOctets = inOctets.TryGetValue(portNumber, out long inOct) ? inOct : 0,
                        OutOctets = outOctets.TryGetValue(portNumber, out long outOct) ? outOct : 0
                    };
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка получения полной информации о портах: {ex.Message}");
            }

            return portsInfo;
        }

        // Метод для проверки доступности SNMP агента
        public static async Task<bool> CheckSNMPAvailabilityAsync(string address, string community = "public", int timeout = 3000)
        {
            try
            {
                return await Task.Run(() =>
                {
                    var endpoint = new IPEndPoint(ResolveAddress(address), SnmpPort);
                    var result = Messenger.Get(VersionCode.V2, endpoint, new OctetString(community),
                        new List<Variable> { new Variable(new ObjectIdentifier(OID_SYSTEM_NAME)) }, timeout);

                    return result != null && result.Count > 0 &&
                           !string.IsNullOrEmpty(result[0].Data.ToString());
                });
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Читает MAC-таблицу коммутатора (FDB): какие MAC-адреса изучены
        /// на каждом порту. Сначала используется BRIDGE-MIB (dot1d), затем
        /// Q-BRIDGE-MIB (dot1q) — для коммутаторов с VLAN.
        /// </summary>
        public static async Task<MacTableResult> GetMacTableAsync(string address, string community = "public")
        {
            var result = new MacTableResult();

            try
            {
                // Все три обхода запускаем параллельно: на больших коммутаторах
                // MAC-таблица может читаться заметное время.
                var ifMapTask = GetBridgePortIfIndexMapAsync(address, community);
                var dot1dTask = GetSNMPTableAsync(address, community, OID_DOT1D_TP_FDB_PORT);
                var dot1qTask = GetSNMPTableAsync(address, community, OID_DOT1Q_TP_FDB_PORT);

                var bridgePortToIfIndex = new Dictionary<int, int>();
                try
                {
                    bridgePortToIfIndex = await ifMapTask;
                }
                catch (Exception ex)
                {
                    // Без этой таблицы считаем, что bridge port = ifIndex.
                    System.Diagnostics.Debug.WriteLine($"dot1dBasePortIfIndex недоступен: {ex.Message}");
                }

                // Сначала dot1d (BRIDGE-MIB), затем dot1q (Q-BRIDGE-MIB):
                // у dot1q есть номер VLAN, поэтому он имеет приоритет.
                var merged = new Dictionary<string, MacTableEntry>(StringComparer.OrdinalIgnoreCase);
                bool anySuccess = false;

                try
                {
                    var table = await dot1dTask;
                    foreach (var entry in ParseDot1dFdbTable(table, bridgePortToIfIndex))
                    {
                        if (!merged.ContainsKey(entry.MacAddress))
                            merged[entry.MacAddress] = entry;
                    }
                    anySuccess = true;
                }
                catch (Exception ex)
                {
                    result.Error = ex.Message;
                }

                try
                {
                    var table = await dot1qTask;
                    foreach (var entry in ParseDot1qFdbTable(table, bridgePortToIfIndex))
                    {
                        merged[entry.MacAddress] = entry;
                    }
                    anySuccess = true;
                }
                catch (Exception ex)
                {
                    result.Error = ex.Message;
                }

                result.Entries.AddRange(merged.Values);
                result.Available = anySuccess;
            }
            catch (Exception ex)
            {
                result.Available = false;
                result.Error = ex.Message;
            }

            return result;
        }

        /// <summary>
        /// Читает ARP-таблицу коммутатора/маршрутизатора (ipNetToMediaTable):
        /// IP -> MAC. На обычных L2-коммутаторах таблица обычно пустая.
        /// </summary>
        public static async Task<Dictionary<string, string>> GetIpMacTableAsync(string address, string community = "public")
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                var table = await GetSNMPTableAsync(address, community, OID_IP_NET_TO_MEDIA_PHYS_ADDRESS);
                foreach (var pair in ParseArpTable(table))
                {
                    result[pair.Key] = pair.Value;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ipNetToMediaTable недоступен: {ex.Message}");
            }

            return result;
        }

        private static async Task<Dictionary<int, int>> GetBridgePortIfIndexMapAsync(string address, string community)
        {
            var map = new Dictionary<int, int>();
            var table = await GetSNMPTableAsync(address, community, OID_DOT1D_BASE_PORT_IF_INDEX);

            foreach (var variable in table)
            {
                var parts = GetOidParts(variable);
                if (parts.Length == 0)
                    continue;

                if (int.TryParse(parts[parts.Length - 1], out int bridgePort) &&
                    int.TryParse(variable.Data.ToString(), out int ifIndex) &&
                    bridgePort > 0 && ifIndex > 0)
                {
                    map[bridgePort] = ifIndex;
                }
            }

            return map;
        }

        /// <summary>
        /// Разбирает dot1dTpFdbPort: индекс — MAC (6 октетов), значение — bridge port.
        /// </summary>
        private static List<MacTableEntry> ParseDot1dFdbTable(
            IEnumerable<Variable> table, Dictionary<int, int> bridgePortToIfIndex)
        {
            var entries = new List<MacTableEntry>();

            foreach (var variable in table)
            {
                var parts = GetOidParts(variable);
                if (parts.Length < 6)
                    continue;

                string mac = FormatMac(parts, parts.Length - 6, 6);
                if (!IsUnicastMac(mac))
                    continue;

                if (!int.TryParse(variable.Data.ToString(), out int bridgePort) || bridgePort <= 0)
                    continue;

                entries.Add(new MacTableEntry
                {
                    MacAddress = mac,
                    BridgePort = bridgePort,
                    IfIndex = MapBridgePortToIfIndex(bridgePort, bridgePortToIfIndex),
                    VlanId = 0
                });
            }

            return entries;
        }

        /// <summary>
        /// Разбирает dot1qTpFdbPort: индекс — FDB ID (VLAN) + MAC, значение — bridge port.
        /// </summary>
        private static List<MacTableEntry> ParseDot1qFdbTable(
            IEnumerable<Variable> table, Dictionary<int, int> bridgePortToIfIndex)
        {
            var entries = new List<MacTableEntry>();

            foreach (var variable in table)
            {
                var parts = GetOidParts(variable);
                if (parts.Length < 7)
                    continue;

                string mac = FormatMac(parts, parts.Length - 6, 6);
                if (!IsUnicastMac(mac))
                    continue;

                if (!int.TryParse(parts[parts.Length - 7], out int vlanId))
                    vlanId = 0;

                if (!int.TryParse(variable.Data.ToString(), out int bridgePort) || bridgePort <= 0)
                    continue;

                entries.Add(new MacTableEntry
                {
                    MacAddress = mac,
                    BridgePort = bridgePort,
                    IfIndex = MapBridgePortToIfIndex(bridgePort, bridgePortToIfIndex),
                    VlanId = vlanId
                });
            }

            return entries;
        }

        /// <summary>
        /// Разбирает ipNetToMediaPhysAddress: индекс — ifIndex + IP, значение — MAC.
        /// </summary>
        private static Dictionary<string, string> ParseArpTable(IEnumerable<Variable> table)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var variable in table)
            {
                var parts = GetOidParts(variable);
                if (parts.Length < 4)
                    continue;

                var ipParts = new string[4];
                bool validIp = true;
                for (int i = 0; i < 4; i++)
                {
                    if (!byte.TryParse(parts[parts.Length - 4 + i], out byte octet))
                    {
                        validIp = false;
                        break;
                    }
                    ipParts[i] = octet.ToString(CultureInfo.InvariantCulture);
                }

                if (!validIp)
                    continue;

                string mac = FormatMac(variable.Data as OctetString);
                if (string.IsNullOrEmpty(mac))
                    continue;

                result[string.Join(".", ipParts)] = mac;
            }

            return result;
        }

        private static int MapBridgePortToIfIndex(int bridgePort, Dictionary<int, int> bridgePortToIfIndex)
        {
            return bridgePortToIfIndex.TryGetValue(bridgePort, out int ifIndex) && ifIndex > 0
                ? ifIndex
                : bridgePort;
        }

        private static string[] GetOidParts(Variable variable)
        {
            return variable.Id.ToString().Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static string FormatMac(string[] oidParts, int startIndex, int count)
        {
            if (oidParts == null || startIndex < 0 || startIndex + count > oidParts.Length)
                return null;

            var octets = new byte[count];
            for (int i = 0; i < count; i++)
            {
                if (!byte.TryParse(oidParts[startIndex + i], out byte value))
                    return null;
                octets[i] = value;
            }

            return FormatMac(octets);
        }

        private static string FormatMac(OctetString octetString)
        {
            if (octetString == null)
                return null;

            var bytes = octetString.GetRaw();
            return FormatMac(bytes);
        }

        private static string FormatMac(byte[] bytes)
        {
            if (bytes == null || bytes.Length != 6)
                return null;

            return string.Join("-", bytes.Select(b => b.ToString("X2", CultureInfo.InvariantCulture)));
        }

        private static bool IsUnicastMac(string mac)
        {
            if (string.IsNullOrEmpty(mac) || mac == "00-00-00-00-00-00")
                return false;

            // Первый октет с установленным младшим битом — multicast/broadcast.
            if (!byte.TryParse(mac.Substring(0, 2), NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture, out byte firstOctet))
                return false;

            return (firstOctet & 0x01) == 0;
        }
    }

    /// <summary>
    /// Запись MAC-таблицы коммутатора: MAC изучен на порту с данным ifIndex.
    /// </summary>
    public class MacTableEntry
    {
        public string MacAddress { get; set; }
        public int BridgePort { get; set; }
        public int IfIndex { get; set; }
        public int VlanId { get; set; }
    }

    /// <summary>
    /// Результат чтения MAC-таблицы: признак доступности и список записей.
    /// </summary>
    public class MacTableResult
    {
        public bool Available { get; set; }
        public string Error { get; set; }
        public List<MacTableEntry> Entries { get; } = new List<MacTableEntry>();
    }

    // Класс для хранения полной информации о порте
    public class PortCompleteInfo
    {
        public int PortNumber { get; set; }
        public string Description { get; set; }
        public bool IsUp { get; set; }
        public int SpeedMbps { get; set; }
        public long InOctets { get; set; }
        public long OutOctets { get; set; }

        public string StatusText => IsUp ? "Up" : "Down";
        public string SpeedText => IsUp ? $"{SpeedMbps} Mbps" : "Down";
    }

    // Класс для расчета и хранения статистики загрузки
    public class PortUsageCalculator
    {
        private readonly Dictionary<int, PortUsageData> _usageHistory;

        public PortUsageCalculator()
        {
            _usageHistory = new Dictionary<int, PortUsageData>();
        }

        public PortUsageStats CalculateUsage(int portNumber, long currentInOctets, long currentOutOctets,
            int portSpeedMbps, DateTime currentTime)
        {
            if (!_usageHistory.ContainsKey(portNumber))
            {
                _usageHistory[portNumber] = new PortUsageData
                {
                    LastInOctets = currentInOctets,
                    LastOutOctets = currentOutOctets,
                    LastUpdate = currentTime
                };

                return new PortUsageStats { InUsagePercent = 0, OutUsagePercent = 0 };
            }

            var history = _usageHistory[portNumber];
            var timeDiff = (currentTime - history.LastUpdate).TotalSeconds;

            double inUsage = 0;
            double outUsage = 0;

            if (timeDiff > 0 && portSpeedMbps > 0)
            {
                inUsage = SNMPHelper.CalculatePortUsage(history.LastInOctets, currentInOctets, portSpeedMbps, timeDiff);
                outUsage = SNMPHelper.CalculatePortUsage(history.LastOutOctets, currentOutOctets, portSpeedMbps, timeDiff);
            }

            // Обновляем историю
            history.LastInOctets = currentInOctets;
            history.LastOutOctets = currentOutOctets;
            history.LastUpdate = currentTime;

            return new PortUsageStats
            {
                InUsagePercent = inUsage,
                OutUsagePercent = outUsage,
                TotalUsagePercent = Math.Max(inUsage, outUsage)
            };
        }

        public void ClearHistory()
        {
            _usageHistory.Clear();
        }

        public void RemovePort(int portNumber)
        {
            _usageHistory.Remove(portNumber);
        }
    }

    public class PortUsageData
    {
        public long LastInOctets { get; set; }
        public long LastOutOctets { get; set; }
        public DateTime LastUpdate { get; set; }
    }

    public class PortUsageStats
    {
        public double InUsagePercent { get; set; }
        public double OutUsagePercent { get; set; }
        public double TotalUsagePercent { get; set; }
    }
}