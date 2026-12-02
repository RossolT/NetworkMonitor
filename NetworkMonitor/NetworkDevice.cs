using System;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace NetworkMonitor
{
    /// <summary>
    /// Класс, представляющий сетевое устройство для мониторинга
    /// </summary>
    public class NetworkDevice
    {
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
        /// Флаг доступности устройства
        /// </summary>
        public bool IsAvailable { get; set; } = true;

        /// <summary>
        /// Время последней проверки устройства
        /// </summary>
        public DateTime LastCheck { get; set; } = DateTime.Now;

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
        /// Продолжительность текущей недоступности (растёт динамически, пока устройство offline)
        /// </summary>
        public TimeSpan OfflineDuration => !IsAvailable ? DateTime.Now - OfflineSince : TimeSpan.Zero;

        /// <summary>
        /// Текстовое представление статуса устройства
        /// </summary>
        public string StatusText => IsAvailable ? "✅ Доступно" : "❌ Недоступно";

        /// <summary>
        /// Текстовое представление времени недоступности
        /// </summary>
        public string OfflineDurationText => !IsAvailable
            ? FormatDuration(OfflineDuration)
            : "—";

        /// <summary>
        /// Текстовое представление времени последней проверки
        /// </summary>
        public string LastCheckText => LastCheck.ToString("dd.MM.yyyy HH:mm:ss");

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
            try
            {
                using (var ping = new Ping())
                {
                    // Отправляем ping запрос с таймаутом 2 секунды
                    var reply = await ping.SendPingAsync(Address, 2000);

                    // Сохраняем предыдущий статус для сравнения
                    bool wasAvailable = IsAvailable;

                    // Определяем доступность по статусу ответа
                    bool isCurrentlyAvailable = reply.Status == IPStatus.Success;

                    // Если устройство стало недоступным (изменило статус с доступного на недоступный)
                    if (!isCurrentlyAvailable && wasAvailable)
                    {
                        // Делаем дополнительную проверку через 100 мс для подтверждения
                        await Task.Delay(100);
                        var secondReply = await ping.SendPingAsync(Address, 2000);

                        // Если во второй проверке устройство доступно - игнорируем первую неудачную попытку
                        if (secondReply.Status == IPStatus.Success)
                        {
                            isCurrentlyAvailable = true;
                        }
                    }

                    // Устанавливаем финальный статус доступности
                    IsAvailable = isCurrentlyAvailable;

                    // Обновляем время последней проверки
                    LastCheck = DateTime.Now;

                    // Обрабатываем изменение статуса только после подтверждения
                    if (!IsAvailable && wasAvailable)
                    {
                        // Запоминаем время когда устройство стало недоступным
                        OfflineSince = DateTime.Now;
                        // Сбрасываем флаг отправки уведомления (будет отправлено новое)
                        NotificationSent = false;
                    }
                    // Если устройство снова доступно (изменило статус с недоступного на доступный)
                    else if (IsAvailable && !wasAvailable)
                    {
                        // ВАЖНО: фиксируем длительность простоя ДО сброса OfflineSince,
                        // иначе в уведомлении о восстановлении всегда будет 00:00:00
                        LastDowntimeDuration = OfflineSince == DateTime.MinValue
                            ? TimeSpan.Zero
                            : DateTime.Now - OfflineSince;

                        // Сбрасываем время недоступности
                        OfflineSince = DateTime.MinValue;
                    }
                }
            }
            catch (Exception ex) when (ex is PingException || ex is System.Net.Sockets.SocketException)
            {
                // Обрабатываем ошибки ping (устройство считается недоступным)
                bool wasAvailable = IsAvailable;

                // Для ошибок также делаем дополнительную проверку
                if (wasAvailable)
                {
                    await Task.Delay(100);
                    try
                    {
                        using (var ping = new Ping())
                        {
                            var secondReply = await ping.SendPingAsync(Address, 2000);
                            if (secondReply.Status == IPStatus.Success)
                            {
                                // Вторая проверка успешна - устройство доступно
                                IsAvailable = true;
                                LastCheck = DateTime.Now;
                                return;
                            }
                        }
                    }
                    catch
                    {
                        // Игнорируем ошибки при повторной проверке
                    }
                }

                IsAvailable = false;
                LastCheck = DateTime.Now;

                if (wasAvailable)
                {
                    OfflineSince = DateTime.Now;
                    NotificationSent = false;
                }
            }
            catch (Exception ex)
            {
                // ВАЖНО: не пробрасываем исключение, чтобы не сломать Task.WhenAll
                // в MainForm.CheckAllDevices(). Помечаем устройство как недоступное.
                System.Diagnostics.Debug.WriteLine($"Ошибка проверки устройства {Address}: {ex.Message}");

                bool wasAvailable = IsAvailable;
                IsAvailable = false;
                LastCheck = DateTime.Now;

                if (wasAvailable)
                {
                    OfflineSince = DateTime.Now;
                    NotificationSent = false;
                }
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