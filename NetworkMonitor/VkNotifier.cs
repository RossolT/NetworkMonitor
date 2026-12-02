using System;
using System.Net;
using System.Text;
using System.Windows.Forms;

namespace NetworkMonitor
{
    /// <summary>
    /// Класс для отправки уведомлений через VK API
    /// </summary>
    public class VkNotifier
    {
        private string accessToken;
        private string userId;
        private bool isEnabled;

        /// <summary>
        /// Флаг инициализации нотификатора
        /// </summary>
        public bool IsInitialized => !string.IsNullOrEmpty(accessToken) && !string.IsNullOrEmpty(userId);

        /// <summary>
        /// Флаг включения уведомлений
        /// </summary>
        public bool IsEnabled => isEnabled && IsInitialized;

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
        /// Синхронная отправка уведомления в VK
        /// </summary>
        /// <param name="message">Текст сообщения</param>
        /// <returns>True если отправка успешна, иначе False</returns>
        public bool SendNotificationSync(string message)
        {
            if (!IsEnabled || string.IsNullOrEmpty(message))
                return false;

            try
            {
                using (WebClient client = new WebClient())
                {
                    client.Encoding = Encoding.UTF8;
                    client.Headers[HttpRequestHeader.ContentType] = "application/x-www-form-urlencoded";

                    string postData = $"access_token={accessToken}&user_id={userId}&random_id={new Random().Next()}&message={Uri.EscapeDataString(message)}&v=5.199";

                    string response = client.UploadString("https://api.vk.com/method/messages.send", postData);

                    // Проверяем ответ на наличие ошибок
                    if (!string.IsNullOrEmpty(response) && !response.Contains("\"error\""))
                    {
                        System.Diagnostics.Debug.WriteLine($"VK notification sent successfully: {message}");
                        return true;
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"VK API error: {response}");
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending VK notification: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Асинхронная отправка уведомления в VK
        /// </summary>
        /// <param name="message">Текст сообщения</param>
        /// <returns>True если отправка успешна, иначе False</returns>
        public async System.Threading.Tasks.Task<bool> SendNotification(string message)
        {
            return await System.Threading.Tasks.Task.Run(() => SendNotificationSync(message));
        }

        /// <summary>
        /// Тестирование подключения к VK API
        /// </summary>
        /// <returns>True если тест успешен, иначе False</returns>
        public bool TestConnection()
        {
            if (!IsInitialized)
                return false;

            try
            {
                string testMessage = "🔔 Тестовое сообщение от системы мониторинга сети\n" +
                                   "Если вы видите это сообщение, VK уведомления настроены правильно!";

                return SendNotificationSync(testMessage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при тестировании VK: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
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
    }
}