using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace NetworkMonitor
{
    public partial class ExportImportForm : Form
    {
        private MainForm mainForm;

        public ExportImportForm(MainForm mainForm)
        {
            this.mainForm = mainForm;
            InitializeComponent();
            ThemeManager.ApplyDialog(this);
            ThemeManager.StyleColoredButton(btnExport,
                Color.FromArgb(31, 157, 97), Color.FromArgb(23, 131, 79));
            ThemeManager.StyleColoredButton(btnImport,
                Color.FromArgb(47, 111, 237), ThemeManager.AccentHover);
            ThemeManager.StyleColoredButton(btnCancel,
                Color.FromArgb(138, 153, 171), Color.FromArgb(117, 133, 154));
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            using (var saveDialog = new SaveFileDialog())
            {
                saveDialog.Title = "Экспорт настроек";
                saveDialog.Filter = "XML файлы (*.xml)|*.xml|Все файлы (*.*)|*.*";
                saveDialog.DefaultExt = "xml";
                saveDialog.FileName = $"network_monitor_settings_{DateTime.Now:yyyyMMdd_HHmmss}.xml";

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        ExportSettings(saveDialog.FileName);
                        MessageBox.Show("Настройки успешно экспортированы!", "Экспорт завершен",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при экспорте настроек: {ex.Message}", "Ошибка",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            using (var openDialog = new OpenFileDialog())
            {
                openDialog.Title = "Импорт настроек";
                openDialog.Filter = "XML файлы (*.xml)|*.xml|Все файлы (*.*)|*.*";
                openDialog.DefaultExt = "xml";

                if (openDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var result = MessageBox.Show(
                            "Вы действительно хотите импортировать настройки?\nТекущие настройки будут заменены.",
                            "Подтверждение импорта",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question);

                        if (result == DialogResult.Yes)
                        {
                            ImportSettings(openDialog.FileName);
                            MessageBox.Show("Настройки успешно импортированы!", "Импорт завершен",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            this.DialogResult = DialogResult.OK;
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при импорте настроек: {ex.Message}", "Ошибка",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void ExportSettings(string filePath)
        {
            var holder = new AppSettings
            {
                TelegramBotToken = Properties.Settings.Default.TelegramBotToken ?? "",
                TelegramChatId = Properties.Settings.Default.TelegramChatId ?? "",
                TelegramNotificationsEnabled = Properties.Settings.Default.TelegramNotificationsEnabled,

                VkAccessToken = Properties.Settings.Default.VkAccessToken ?? "",
                VkUserId = Properties.Settings.Default.VkUserId ?? "",
                VkNotificationsEnabled = Properties.Settings.Default.VkNotificationsEnabled,

                WindowState = Properties.Settings.Default.WindowState,
                WindowLocation = Properties.Settings.Default.WindowLocation,
                WindowSize = Properties.Settings.Default.WindowSize
            };

            // Экспортируем устройства
            foreach (var device in mainForm.Devices)
            {
                holder.Devices.Add(holder.ToDeviceSettings(device));
            }

            // Сериализуем в XML
            var serializer = new XmlSerializer(typeof(AppSettings));
            using (var writer = new StreamWriter(filePath))
            {
                serializer.Serialize(writer, holder);
            }
        }

        private void ImportSettings(string filePath)
        {
            AppSettings settings;

            // Десериализуем из XML
            var serializer = new XmlSerializer(typeof(AppSettings));
            using (var reader = new StreamReader(filePath))
            {
                settings = serializer.Deserialize(reader) as AppSettings;
            }

            if (settings == null)
                throw new InvalidDataException("Файл не содержит настроек NetworkMonitor.");

            // Применяем настройки
            Properties.Settings.Default.TelegramBotToken = settings.TelegramBotToken ?? "";
            Properties.Settings.Default.TelegramChatId = settings.TelegramChatId ?? "";
            Properties.Settings.Default.TelegramNotificationsEnabled = settings.TelegramNotificationsEnabled;

            Properties.Settings.Default.VkAccessToken = settings.VkAccessToken ?? "";
            Properties.Settings.Default.VkUserId = settings.VkUserId ?? "";
            Properties.Settings.Default.VkNotificationsEnabled = settings.VkNotificationsEnabled;

            Properties.Settings.Default.WindowState = settings.WindowState;
            Properties.Settings.Default.WindowLocation = settings.WindowLocation;
            Properties.Settings.Default.WindowSize = settings.WindowSize;

            Properties.Settings.Default.Save();

            // Обновляем нотификаторы
            mainForm.TelegramNotifier.UpdateSettings(settings.TelegramBotToken, settings.TelegramChatId);
            mainForm.TelegramNotifier.SetEnabled(settings.TelegramNotificationsEnabled);

            mainForm.VkNotifier.UpdateSettings(settings.VkAccessToken, settings.VkUserId);
            mainForm.VkNotifier.SetEnabled(settings.VkNotificationsEnabled);

            // Импортируем устройства (settings.Devices может быть null в старых файлах)
            var importedDevices = new List<NetworkDevice>();
            if (settings.Devices != null)
            {
                foreach (var deviceSettings in settings.Devices)
                {
                    if (deviceSettings == null)
                        continue;

                    importedDevices.Add(AppSettings.ToNetworkDevice(deviceSettings));
                }
            }

            // Обновляем интерфейс и сохраняем
            mainForm.ReplaceDevices(importedDevices);
            mainForm.ApplyWindowSettings(settings.WindowState, settings.WindowLocation, settings.WindowSize);
        }
    }
}