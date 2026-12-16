using System;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace NetworkMonitor
{
    /// <summary>
    /// Класс, представляющий сетевое устройство для мониторинга
    /// </summary>
    public class NetworkDevice
    {
        // Не даём двум проверкам одного устройства выполняться одновременно.
        private readonly SemaphoreSlim checkLock = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Название устройства (отображаемое имя)
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Сетевой адрес устройства (IP или доменное имя)
        /// </summary>
        public string Address { get; set; }

        /// <summary>
        /// Тип иконки устройства (для отображения)
        /// </summary>
        public string IconName { get; set; }

        /// <summary>
        /// SNMP community string для этого устройства
        /// </summary>
        public string SnmpCommunity { get; set; } = "public";

        /// <summary>
        /// Флаг доступности устройства
        /// </summary>
        public bool IsAvailable { get; set; } = false;

        /// <summary>
        /// Время последней проверки устройства. DateTime.MinValue — устройство ещё не проверялось.
        /// </summary>
        public DateTime LastCheck { get; set; } = DateTime.MinValue;

        /// <summary>
        /// Время, когда устройство стало недоступным
        /// </summary>
        public DateTime OfflineSince { get; set; } = DateTime.MinValue;

        /// <summary>
        /// Флаг, указывающий было ли отправлено уведомление о недоступности
        /// </summary>
        public bool NotificationSent { get; set; } = false;

        /// <summary>
        /// Длительность последнего простоя, зафиксированная в момент восстановления.
        /// Используется для уведомления "снова доступно".
        /// </summary>
        public TimeSpan LastDowntimeDuration { get; set; } = TimeSpan.Zero;

        /// <summary>
        /// Проверялось ли устройство хотя бы один раз
        /// </summary>
        public bool HasBeenChecked => LastCheck != DateTime.MinValue;

        /// <summary>
        /// Продолжительность текущей недоступности (растёт динамически, пока устройство offline)
        /// </summary>
        public TimeSpan OfflineDuration
        {
            get
            {
                if (IsAvailable || !HasBeenChecked || OfflineSince == DateTime.MinValue)
                    return TimeSpan.Zero;

                var duration = DateTime.Now - OfflineSince;
                return duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
            }
        }

        /// <summary>
        /// Текстовое представление статуса устройства
        /// </summary>
        public string StatusText
        {
            get
            {
                if (!HasBeenChecked)
                    return "Ожидание проверки";

                return IsAvailable ? "Доступно" : "Недоступно";
            }
        }

        /// <summary>
        /// Текстовое представление времени недоступности
        /// </summary>
        public string OfflineDurationText => !IsAvailable && HasBeenChecked
            ? FormatDuration(OfflineDuration)
            : "—";

        /// <summary>
        /// Текстовое представление времени последней проверки
        /// </summary>
        public string LastCheckText => HasBeenChecked
            ? LastCheck.ToString("dd.MM.yyyy HH:mm:ss")
            : "—";

        /// <summary>
        /// Форматирует длительность в строку HH:MM:SS (часы без ограничения 24)
        /// </summary>
        public static string FormatDuration(TimeSpan duration)
        {
            if (duration < TimeSpan.Zero)
                duration = TimeSpan.Zero;

            return $"{(int)duration.TotalHours:D2}:{duration.Minutes:D2}:{duration.Seconds:D2}";
        }

        /// <summary>
        /// Асинхронная проверка доступности устройства с помощью ping
        /// </summary>
        public async Task CheckAvailability()
        {
            await checkLock.WaitAsync().ConfigureAwait(false);
            try
            {
                bool wasKnown = HasBeenChecked;
                bool wasAvailable = IsAvailable;
                bool isCurrentlyAvailable;

                try
                {
                    if (string.IsNullOrWhiteSpace(Address))
                        throw new ArgumentException("Адрес устройства не задан");

                    isCurrentlyAvailable = await PingOnceAsync().ConfigureAwait(false);

                    // Если устройство было доступно, но не ответило — подтверждаем
                    // результат второй попыткой, чтобы не ловить единичные потери пакетов.
                    if (!isCurrentlyAvailable && wasAvailable)
                    {
                        await Task.Delay(100).ConfigureAwait(false);
                        isCurrentlyAvailable = await PingOnceAsync().ConfigureAwait(false);
                    }
                }
                catch (Exception ex) when (ex is PingException ||
                                           ex is SocketException ||
                                           ex is ArgumentException ||
                                           ex is InvalidOperationException)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка проверки устройства {Address}: {ex.Message}");
                    isCurrentlyAvailable = false;
                }

                ApplyResult(isCurrentlyAvailable, wasKnown, wasAvailable);
            }
            finally
            {
                checkLock.Release();
            }
        }

        private async Task<bool> PingOnceAsync()
        {
            using (var ping = new Ping())
            {
                var reply = await ping.SendPingAsync(Address, 2000).ConfigureAwait(false);
                return reply.Status == IPStatus.Success;
            }
        }

        private void ApplyResult(bool isCurrentlyAvailable, bool wasKnown, bool wasAvailable)
        {
            LastCheck = DateTime.Now;

            if (isCurrentlyAvailable)
            {
                if (wasKnown && !wasAvailable)
                {
                    // ВАЖНО: фиксируем длительность простоя ДО сброса OfflineSince,
                    // иначе в уведомлении о восстановлении всегда будет 00:00:00.
                    LastDowntimeDuration = OfflineSince == DateTime.MinValue
                        ? TimeSpan.Zero
                        : LastCheck - OfflineSince;
                }

                IsAvailable = true;
                OfflineSince = DateTime.MinValue;
            }
            else
            {
                if (!wasKnown || wasAvailable)
                {
                    // Первая проверка или переход из Up в Down.
                    OfflineSince = LastCheck;
                    NotificationSent = false;
                }

                IsAvailable = false;
            }
        }

        /// <summary>
        /// Строковое представление устройства
        /// </summary>
        public override string ToString()
        {
            return $"{Name} ({Address}) - {(IsAvailable ? "Доступно" : "Недоступно")}";
        }
    }
}
