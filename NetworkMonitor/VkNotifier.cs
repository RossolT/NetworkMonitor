using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace NetworkMonitor
{
    /// <summary>
    /// Класс для отправки уведомлений через VK API
    /// </summary>
    public class VkNotifier : IDisposable
    {
        private readonly HttpClient httpClient;
        private string accessToken;
        private string userId;
        private bool isEnabled;

        // random_id должен быть уникальным для каждого сообщения.
        // Random по времени даёт коллизии при быстрых отправках, поэтому
        // используем атомарный счётчик. VK ожидает int (до 2^31-1).
        private static int randomIdSeed = new Random().Next(1, int.MaxValue);

        /// <summary>
        /// Флаг инициализации нотификатора
        /// </summary>
        public bool IsInitialized => !string.IsNullOrEmpty(accessToken) && !string.IsNullOrEmpty(userId);

        /// <summary>
        /// Флаг включения уведомлений
        /// </summary>
        public bool IsEnabled => isEnabled && IsInitialized;

        public VkNotifier()
        {
            httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(15);
        }

        /// <summary>
        /// Инициализация нотификатора с настройками
        /// </summary>
        /// <param name="token">Токен доступа VK</param>
        /// <param name="user">ID пользователя VK</param>
        /// <param name="enabled">Включены ли уведомления</param>
        public void Initialize(string token, string user, bool enabled = true)
        {
            accessToken = token?.Trim();
            userId = user?.Trim();
            isEnabled = enabled;
        }

        /// <summary>
        /// Асинхронная отправка уведомления в VK
        /// </summary>
        /// <param name="message">Текст сообщения</param>
        /// <returns>True если отправка успешна, иначе False</returns>
        public async Task<bool> SendNotification(string message)
        {
            if (!IsEnabled || string.IsNullOrEmpty(message))
                return false;

            try
            {
                long randomId = Interlocked.Increment(ref randomIdSeed) & int.MaxValue;
                if (randomId == 0)
                    randomId = 1;

                using (var content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("access_token", accessToken),
                    new KeyValuePair<string, string>("user_id", userId),
                    new KeyValuePair<string, string>("random_id", randomId.ToString()),
                    new KeyValuePair<string, string>("message", message),
                    new KeyValuePair<string, string>("v", "5.199")
                }))
                using (var response = await httpClient.PostAsync(
                    "https://api.vk.com/method/messages.send", content).ConfigureAwait(false))
                {
                    string responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                    if (response.IsSuccessStatusCode &&
                        !string.IsNullOrEmpty(responseText) &&
                        !responseText.Contains("\"error\""))
                    {
                        System.Diagnostics.Debug.WriteLine("VK notification sent successfully");
                        return true;
                    }

                    System.Diagnostics.Debug.WriteLine($"VK API error: {response.StatusCode} - {responseText}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending VK notification: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Синхронная обёртка над асинхронной отправкой (оставлена для совместимости).
        /// </summary>
        public bool SendNotificationSync(string message)
        {
            return SendNotification(message).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Тестирование подключения к VK API
        /// </summary>
        /// <returns>True если тест успешен, иначе False</returns>
        public async Task<bool> TestConnection()
        {
            if (!IsInitialized)
                return false;

            try
            {
                string testMessage = "🔔 Тестовое сообщение от системы мониторинга сети\n" +
                                   "Если вы видите это сообщение, VK уведомления настроены правильно!";

                return await SendNotification(testMessage).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при тестировании VK: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Включение или отключение уведомлений
        /// </summary>
        /// <param name="enabled">True - включить, False - отключить</param>
        public void SetEnabled(bool enabled)
        {
            isEnabled = enabled;

            // Сохраняем настройку
            Properties.Settings.Default.VkNotificationsEnabled = enabled;
            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Обновление настроек
        /// </summary>
        /// <param name="newToken">Новый токен доступа</param>
        /// <param name="newUserId">Новый ID пользователя</param>
        public void UpdateSettings(string newToken, string newUserId)
        {
            accessToken = newToken?.Trim();
            userId = newUserId?.Trim();

            // Сохраняем настройки
            Properties.Settings.Default.VkAccessToken = accessToken;
            Properties.Settings.Default.VkUserId = userId;
            Properties.Settings.Default.Save();
        }

        public void Dispose()
        {
            httpClient?.Dispose();
        }
    }
}
