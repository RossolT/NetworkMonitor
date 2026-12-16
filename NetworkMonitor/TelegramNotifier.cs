using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NetworkMonitor
{
    /// <summary>
    /// Класс для отправки уведомлений через Telegram Bot API
    /// </summary>
    public class TelegramNotifier : IDisposable
    {
        private readonly HttpClient httpClient;
        private string botToken;
        private string chatId;
        private bool isEnabled;

        /// <summary>
        /// Флаг инициализации нотификатора
        /// </summary>
        public bool IsInitialized => !string.IsNullOrEmpty(botToken) && !string.IsNullOrEmpty(chatId);

        /// <summary>
        /// Флаг включения уведомлений
        /// </summary>
        public bool IsEnabled => isEnabled && IsInitialized;

        /// <summary>
        /// Конструктор по умолчанию
        /// </summary>
        public TelegramNotifier()
        {
            httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(10); // Таймаут 10 секунд
        }

        /// <summary>
        /// Инициализация нотификатора с настройками
        /// </summary>
        /// <param name="token">Токен Telegram бота</param>
        /// <param name="chat">ID чата для уведомлений</param>
        /// <param name="enabled">Включены ли уведомления</param>
        public void Initialize(string token, string chat, bool enabled = true)
        {
            botToken = token?.Trim();
            chatId = chat?.Trim();
            isEnabled = enabled;
        }

        /// <summary>
        /// Асинхронная отправка уведомления в Telegram
        /// </summary>
        /// <param name="message">Текст сообщения</param>
        /// <returns>True если отправка успешна, иначе False</returns>
        public async Task<bool> SendNotification(string message)
        {
            // Проверяем что нотификатор правильно инициализирован и включен
            if (!IsEnabled || string.IsNullOrEmpty(message))
                return false;

            try
            {
                // FormUrlEncodedContent сам кодирует параметры, а HTML-разметка
                // экранируется, чтобы имена устройств с '<', '>' и '&'
                // не ломали parse_mode=HTML.
                string htmlSafeMessage = WebUtility.HtmlEncode(message);
                string url = $"https://api.telegram.org/bot{botToken}/sendMessage";

                using (var content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("chat_id", chatId),
                    new KeyValuePair<string, string>("text", htmlSafeMessage),
                    new KeyValuePair<string, string>("parse_mode", "HTML")
                }))
                using (var response = await httpClient.PostAsync(url, content).ConfigureAwait(false))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        System.Diagnostics.Debug.WriteLine("Telegram notification sent successfully");
                        return true;
                    }

                    string errorContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    System.Diagnostics.Debug.WriteLine($"Telegram API error: {response.StatusCode} - {errorContent}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending Telegram notification: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Тестирование подключения к Telegram API
        /// </summary>
        /// <returns>True если тест успешен, иначе False</returns>
        public async Task<bool> TestConnection()
        {
            if (!IsInitialized)
                return false;

            try
            {
                string testMessage = "🔔 Тестовое сообщение от системы мониторинга сети\n" +
                                   "Если вы видите это сообщение, уведомления настроены правильно!";

                return await SendNotification(testMessage).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при тестировании Telegram: {ex.Message}");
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
            Properties.Settings.Default.TelegramNotificationsEnabled = enabled;
            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Обновление настроек бота
        /// </summary>
        /// <param name="newToken">Новый токен бота</param>
        /// <param name="newChatId">Новый ID чата</param>
        public void UpdateSettings(string newToken, string newChatId)
        {
            botToken = newToken?.Trim();
            chatId = newChatId?.Trim();

            // Сохраняем настройки
            Properties.Settings.Default.TelegramBotToken = botToken;
            Properties.Settings.Default.TelegramChatId = chatId;
            Properties.Settings.Default.Save();
        }

        public void Dispose()
        {
            httpClient?.Dispose();
        }
    }
}
