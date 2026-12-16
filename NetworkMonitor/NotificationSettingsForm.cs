using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NetworkMonitor
{
    public partial class NotificationSettingsForm : Form
    {
        private TelegramNotifier telegramNotifier;
        private VkNotifier vkNotifier;
        private readonly Action<string, string> previewDesktopNotification;

        public NotificationSettingsForm(TelegramNotifier telegramNotifier, VkNotifier vkNotifier)
            : this(telegramNotifier, vkNotifier, null)
        {
        }

        public NotificationSettingsForm(
            TelegramNotifier telegramNotifier,
            VkNotifier vkNotifier,
            Action<string, string> previewDesktopNotification)
        {
            this.telegramNotifier = telegramNotifier;
            this.vkNotifier = vkNotifier;
            this.previewDesktopNotification = previewDesktopNotification;
            InitializeComponent();
            ThemeManager.ApplyDialog(this);
            ThemeManager.StylePrimaryButton(btnSave);
            ThemeManager.StyleSecondaryButton(btnCancel);
            ThemeManager.StyleSecondaryButton(btnTestTelegram);
            ThemeManager.StyleSecondaryButton(btnTestVk);
            ThemeManager.StyleSecondaryButton(btnTestDesktop);
            LoadCurrentSettings();

            chkDesktopEnabled.CheckedChanged += (s, e) =>
                btnTestDesktop.Enabled = chkDesktopEnabled.Checked;
            btnTestDesktop.Enabled = chkDesktopEnabled.Checked;
        }

        /// <summary>
        /// Загрузка текущих настроек в форму
        /// </summary>
        private void LoadCurrentSettings()
        {
            // Telegram настройки
            this.txtBotToken.Text = Properties.Settings.Default.TelegramBotToken ?? "";
            this.txtChatId.Text = Properties.Settings.Default.TelegramChatId ?? "";
            chkTelegramEnabled.Checked = Properties.Settings.Default.TelegramNotificationsEnabled;

            // VK настройки
            this.txtVkToken.Text = Properties.Settings.Default.VkAccessToken ?? "";
            this.txtVkUserId.Text = Properties.Settings.Default.VkUserId ?? "";
            chkVkEnabled.Checked = Properties.Settings.Default.VkNotificationsEnabled;

            // Уведомления на этом компьютере
            chkDesktopEnabled.Checked = Properties.Settings.Default.DesktopNotificationsEnabled;
        }

        /// <summary>
        /// Проверка всплывающего уведомления Windows
        /// </summary>
        private void btnTestDesktop_Click(object sender, EventArgs e)
        {
            if (previewDesktopNotification == null)
                return;

            previewDesktopNotification(
                "NetworkMonitor — проверка уведомлений",
                "Так будет выглядеть сообщение о недоступности и восстановлении устройств.");
        }

        /// <summary>
        /// Обработчик тестирования Telegram настроек
        /// </summary>
        private async void btnTestTelegram_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBotToken.Text) || string.IsNullOrWhiteSpace(txtChatId.Text))
            {
                MessageBox.Show("Заполните токен бота и ID чата Telegram", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnTestTelegram.Enabled = false;
            btnTestTelegram.Text = "Тестирование...";

            try
            {
                using (var testNotifier = new TelegramNotifier())
                {
                    testNotifier.Initialize(txtBotToken.Text, txtChatId.Text, true);

                    bool success = await testNotifier.TestConnection();

                    if (success)
                    {
                        MessageBox.Show("Тестовое уведомление Telegram отправлено успешно!", "Успех",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("Не удалось отправить тестовое уведомление в Telegram. Проверьте токен и ID чата.", "Ошибка",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            finally
            {
                btnTestTelegram.Enabled = true;
                btnTestTelegram.Text = "Тестировать Telegram";
            }
        }

        /// <summary>
        /// Обработчик тестирования VK настроек
        /// </summary>
        private async void btnTestVk_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtVkToken.Text) || string.IsNullOrWhiteSpace(txtVkUserId.Text))
            {
                MessageBox.Show("Заполните токен доступа и ID пользователя VK", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnTestVk.Enabled = false;
            btnTestVk.Text = "Тестирование...";

            try
            {
                using (var testNotifier = new VkNotifier())
                {
                    testNotifier.Initialize(txtVkToken.Text, txtVkUserId.Text, true);

                    bool success = await testNotifier.TestConnection();

                    if (success)
                    {
                        MessageBox.Show("Тестовое уведомление VK отправлено успешно!", "Успех",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("Не удалось отправить тестовое уведомление в VK. Проверьте токен и ID пользователя.", "Ошибка",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            finally
            {
                btnTestVk.Enabled = true;
                btnTestVk.Text = "Тестировать VK";
            }
        }

        /// <summary>
        /// Обработчик сохранения настроек
        /// </summary>
        private void btnSave_Click(object sender, EventArgs e)
        {
            if (chkTelegramEnabled.Checked &&
                (string.IsNullOrWhiteSpace(txtBotToken.Text) || string.IsNullOrWhiteSpace(txtChatId.Text)))
            {
                MessageBox.Show("Для включения Telegram уведомлений заполните токен бота и ID чата.",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (chkVkEnabled.Checked &&
                (string.IsNullOrWhiteSpace(txtVkToken.Text) || string.IsNullOrWhiteSpace(txtVkUserId.Text)))
            {
                MessageBox.Show("Для включения VK уведомлений заполните токен доступа и ID пользователя.",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Сохраняем Telegram настройки
            telegramNotifier.UpdateSettings(txtBotToken.Text, txtChatId.Text);
            telegramNotifier.SetEnabled(chkTelegramEnabled.Checked);

            // Сохраняем VK настройки
            vkNotifier.UpdateSettings(txtVkToken.Text, txtVkUserId.Text);
            vkNotifier.SetEnabled(chkVkEnabled.Checked);

            // Уведомления на этом компьютере
            Properties.Settings.Default.DesktopNotificationsEnabled = chkDesktopEnabled.Checked;
            Properties.Settings.Default.Save();

            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>
        /// Обработчик отмены
        /// </summary>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        /// <summary>
        /// Обработчик ссылки помощи для Telegram
        /// </summary>
        private void linkLabelTelegramHelp_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            string helpMessage =
                "Как настроить Telegram уведомления:\n\n" +
                "1. Создайте бота через @BotFather:\n" +
                "   - Отправьте команду /newbot\n" +
                "   - Получите токен вида: 1234567890:ABCdefGHIjklMNOpqrsTUVwxyz\n\n" +
                "2. Получите ID чата:\n" +
                "   - Добавьте бота в чат/канал\n" +
                "   - Для личных сообщений: напишите боту любое сообщение\n" +
                "   - ID чата обычно представляет собой число (например: 123456789)\n\n" +
                "3. Вставьте полученные данные в поля выше и нажмите 'Тестировать Telegram'";

            MessageBox.Show(helpMessage, "Помощь по настройке Telegram",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Обработчик ссылки помощи для VK
        /// </summary>
        private void linkLabelVkHelp_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            string helpMessage =
                "Как настроить VK уведомления:\n\n" +
                "1. Получите токен доступа:\n" +
                "   - Перейдите на https://vkhost.github.io/\n" +
                "   - Выберите 'Сообщения' (messages)\n" +
                "   - Разрешите отправку сообщений\n" +
                "   - Скопируйте полученный токен\n\n" +
                "2. Получите ID пользователя:\n" +
                "   - Откройте свой профиль VK\n" +
                "   - Скопируйте цифровой ID из адресной строки\n" +
                "   - Или используйте сервисы определения ID\n\n" +
                "3. Вставьте полученные данные в поля выше и нажмите 'Тестировать VK'";

            MessageBox.Show(helpMessage, "Помощь по настройке VK",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}