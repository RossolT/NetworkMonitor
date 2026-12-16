using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace NetworkMonitor
{
    /// <summary>
    /// Тип события в журнале.
    /// </summary>
    public enum NetworkEventType
    {
        Offline,
        Recovered
    }

    /// <summary>
    /// Одна запись журнала: недоступность или восстановление устройства.
    /// </summary>
    public class NetworkEvent
    {
        public DateTime Time { get; set; }
        public NetworkEventType Type { get; set; }
        public string DeviceName { get; set; }
        public string Address { get; set; }
        public TimeSpan Downtime { get; set; }

        public string TimeText => Time.ToString("dd.MM.yyyy HH:mm:ss");

        public string TypeText => Type == NetworkEventType.Offline
            ? "Недоступно"
            : "Восстановлено";

        public string DeviceText => string.IsNullOrEmpty(Address)
            ? DeviceName ?? string.Empty
            : $"{DeviceName} ({Address})";

        public string DowntimeText => Type == NetworkEventType.Recovered
            ? NetworkDevice.FormatDuration(Downtime)
            : "—";
    }

    /// <summary>
    /// Журнал событий: события текущей и предыдущих сессий.
    /// Хранится в %APPDATA%\NetworkMonitor\events.log — путь не зависит
    /// от версии приложения, поэтому история не теряется при обновлении.
    /// </summary>
    public static class EventJournal
    {
        private const int MaxEvents = 1000;
        private static readonly List<NetworkEvent> eventList = new List<NetworkEvent>();
        private static bool isLoaded;

        public static IList<NetworkEvent> Events
        {
            get
            {
                EnsureLoaded();
                return eventList;
            }
        }

        private static string JournalPath
        {
            get
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "NetworkMonitor");

                Directory.CreateDirectory(folder);
                return Path.Combine(folder, "events.log");
            }
        }

        /// <summary>
        /// Чтение журнала с диска (один раз за сессию).
        /// </summary>
        public static void EnsureLoaded()
        {
            if (isLoaded)
                return;

            isLoaded = true;

            try
            {
                string path = JournalPath;
                if (!File.Exists(path))
                    return;

                var lines = File.ReadAllLines(path, Encoding.UTF8);
                int start = Math.Max(0, lines.Length - MaxEvents);

                for (int i = start; i < lines.Length; i++)
                {
                    NetworkEvent item = Parse(lines[i]);
                    if (item != null)
                        eventList.Add(item);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка чтения журнала: {ex.Message}");
            }
        }

        /// <summary>
        /// Добавление события в память и в файл журнала.
        /// </summary>
        public static void Add(NetworkEvent item)
        {
            if (item == null)
                return;

            EnsureLoaded();

            eventList.Add(item);
            if (eventList.Count > MaxEvents)
                eventList.RemoveRange(0, eventList.Count - MaxEvents);

            try
            {
                File.AppendAllText(JournalPath, Serialize(item) + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка записи журнала: {ex.Message}");
            }
        }

        /// <summary>
        /// Очистка журнала (память и файл).
        /// </summary>
        public static void Clear()
        {
            eventList.Clear();

            try
            {
                string path = JournalPath;
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка очистки журнала: {ex.Message}");
            }
        }

        private static string Serialize(NetworkEvent item)
        {
            return string.Join("|",
                item.Time.Ticks.ToString(CultureInfo.InvariantCulture),
                ((int)item.Type).ToString(CultureInfo.InvariantCulture),
                item.Downtime.Ticks.ToString(CultureInfo.InvariantCulture),
                Sanitize(item.DeviceName),
                Sanitize(item.Address));
        }

        private static NetworkEvent Parse(string line)
        {
            try
            {
                string[] parts = line.Split('|');
                if (parts.Length < 5)
                    return null;

                long ticks;
                int type;
                long downtimeTicks;

                if (!long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks) ||
                    !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out type) ||
                    !long.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out downtimeTicks))
                {
                    return null;
                }

                return new NetworkEvent
                {
                    Time = new DateTime(ticks),
                    Type = type == (int)NetworkEventType.Recovered
                        ? NetworkEventType.Recovered
                        : NetworkEventType.Offline,
                    Downtime = TimeSpan.FromTicks(downtimeTicks),
                    DeviceName = parts[3],
                    Address = parts[4]
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка разбора строки журнала: {ex.Message}");
                return null;
            }
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value.Replace('|', '/').Replace('\r', ' ').Replace('\n', ' ');
        }
    }
}
