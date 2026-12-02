using System;
using System.Collections.Generic;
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
    }

    public class DeviceSettings
    {
        public string Name { get; set; } = "";
        public string Address { get; set; } = "";
        public string IconName { get; set; } = "";
        public bool IsAvailable { get; set; } = true;
        public DateTime LastCheck { get; set; } = DateTime.Now;
        public DateTime OfflineSince { get; set; } = DateTime.MinValue;
        public bool NotificationSent { get; set; } = false;
    }
}