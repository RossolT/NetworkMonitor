using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace NetworkMonitor
{
    [XmlRoot("NetworkMonitorSettings")]
    public class AppSettings
    {
        public string TelegramBotToken { get; set; } = "";
        public string TelegramChatId { get; set; } = "";
        public bool TelegramNotificationsEnabled { get; set; } = false;

        public string VkAccessToken { get; set; } = "";
        public string VkUserId { get; set; } = "";
        public bool VkNotificationsEnabled { get; set; } = false;

        [XmlArray("Devices")]
        [XmlArrayItem("Device")]
        public List<DeviceSettings> Devices { get; set; } = new List<DeviceSettings>();

        // Настройки окна
        public int WindowState { get; set; } = 0;
        public System.Drawing.Point WindowLocation { get; set; } = new System.Drawing.Point(100, 100);
        public System.Drawing.Size WindowSize { get; set; } = new System.Drawing.Size(1024, 600);

        public DeviceSettings ToDeviceSettings(NetworkDevice device)
        {
            return new DeviceSettings
            {
                Name = device.Name ?? "",
                Address = device.Address ?? "",
                IconName = device.IconName ?? "",
                SnmpCommunity = string.IsNullOrEmpty(device.SnmpCommunity) ? "public" : device.SnmpCommunity,
                IsAvailable = device.IsAvailable,
                LastCheck = device.LastCheck,
                OfflineSince = device.OfflineSince,
                NotificationSent = device.NotificationSent,
                LastDowntimeSeconds = (long)Math.Max(0, device.LastDowntimeDuration.TotalSeconds)
            };
        }

        public static NetworkDevice ToNetworkDevice(DeviceSettings settings)
        {
            return new NetworkDevice
            {
                Name = settings.Name ?? "",
                Address = settings.Address ?? "",
                IconName = settings.IconName ?? "",
                SnmpCommunity = string.IsNullOrEmpty(settings.SnmpCommunity) ? "public" : settings.SnmpCommunity,
                IsAvailable = settings.IsAvailable,
                LastCheck = settings.LastCheck,
                OfflineSince = settings.OfflineSince,
                NotificationSent = settings.NotificationSent,
                LastDowntimeDuration = TimeSpan.FromSeconds(Math.Max(0, settings.LastDowntimeSeconds))
            };
        }
    }

    public class DeviceSettings
    {
        public string Name { get; set; } = "";
        public string Address { get; set; } = "";
        public string IconName { get; set; } = "";
        public string SnmpCommunity { get; set; } = "public";
        public bool IsAvailable { get; set; } = false;
        public DateTime LastCheck { get; set; } = DateTime.MinValue;
        public DateTime OfflineSince { get; set; } = DateTime.MinValue;
        public bool NotificationSent { get; set; } = false;
        public long LastDowntimeSeconds { get; set; } = 0;
    }

    /// <summary>
    /// Сериализация списка устройств. Использует XML вместо самодельного
    /// формата с разделителями, поэтому имена и адреса с '|', ';', кавычками
    /// и другими спецсимволами сохраняются корректно.
    /// </summary>
    public static class DeviceStorage
    {
        private static readonly XmlSerializer Serializer = new XmlSerializer(typeof(List<DeviceSettings>));

        public static string Serialize(IEnumerable<NetworkDevice> devices)
        {
            var list = new List<DeviceSettings>();
            var holder = new AppSettings();

            foreach (var device in devices ?? Enumerable.Empty<NetworkDevice>())
            {
                list.Add(holder.ToDeviceSettings(device));
            }

            using (var writer = new StringWriter())
            {
                Serializer.Serialize(writer, list);
                return writer.ToString();
            }
        }

        public static List<NetworkDevice> Deserialize(string data)
        {
            var result = new List<NetworkDevice>();

            if (string.IsNullOrWhiteSpace(data))
                return result;

            // Новый формат — XML.
            if (data.TrimStart().StartsWith("<", StringComparison.Ordinal))
            {
                try
                {
                    using (var reader = new StringReader(data))
                    {
                        var list = Serializer.Deserialize(reader) as List<DeviceSettings>;
                        if (list != null)
                        {
                            result.AddRange(list.Select(AppSettings.ToNetworkDevice));
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка чтения XML устройств: {ex.Message}");
                }

                return result;
            }

            // Старый формат "Name|Address|Icon|..." — импортируем для совместимости.
            foreach (var line in data.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split('|');
                if (parts.Length < 3)
                    continue;

                var device = new NetworkDevice
                {
                    Name = parts[0],
                    Address = parts[1],
                    IconName = parts[2]
                };

                if (parts.Length > 3 && bool.TryParse(parts[3], out bool isAvailable))
                    device.IsAvailable = isAvailable;

                if (parts.Length > 4 && DateTime.TryParse(parts[4], out DateTime lastCheck))
                    device.LastCheck = lastCheck;

                if (parts.Length > 5 && DateTime.TryParse(parts[5], out DateTime offlineSince))
                    device.OfflineSince = offlineSince;

                if (parts.Length > 6 && bool.TryParse(parts[6], out bool notificationSent))
                    device.NotificationSent = notificationSent;

                result.Add(device);
            }

            return result;
        }
    }
}
