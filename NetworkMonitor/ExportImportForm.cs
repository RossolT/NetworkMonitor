using System;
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
            var settings = new AppSettings
            {
                TelegramBotToken = Properties.Settings.Default.TelegramBotToken ?? "",
                TelegramChatId = Properties.Settings.Default.TelegramChatId ?? "",
                TelegramNotificationsEnabled = Properties.Settings.Default.TelegramNotificationsEnabled
            };

            // Экспортируем устройства
            foreach (var device in mainForm.Devices)
            {
                settings.Devices.Add(new DeviceSettings
                {
                    Name = device.Name,
                    Address = device.Address,
                    IconName = device.IconName,
                    IsAvailable = device.IsAvailable,
                    LastCheck = device.LastCheck,
                    OfflineSince = device.OfflineSince,
                    NotificationSent = device.NotificationSent
                });
            }

            // Сериализуем в XML
            var serializer = new XmlSerializer(typeof(AppSettings));
            using (var writer = new StreamWriter(filePath))
            {
                serializer.Serialize(writer, settings);
            }
        }

        private void ImportSettings(string filePath)
        {
            AppSettings settings;

            // Десериализуем из XML
            var serializer = new XmlSerializer(typeof(AppSettings));
            using (var reader = new StreamReader(filePath))
            {
                settings = (AppSettings)serializer.Deserialize(reader);
            }

            // Применяем настройки
            Properties.Settings.Default.TelegramBotToken = settings.TelegramBotToken;
            Properties.Settings.Default.TelegramChatId = settings.TelegramChatId;
            Properties.Settings.Default.TelegramNotificationsEnabled = settings.TelegramNotificationsEnabled;
            Properties.Settings.Default.Save();

            // Обновляем Telegram notifier
            mainForm.TelegramNotifier.UpdateSettings(settings.TelegramBotToken, settings.TelegramChatId);
            mainForm.TelegramNotifier.SetEnabled(settings.TelegramNotificationsEnabled);

            // Импортируем устройства
            mainForm.ClearDevices();
            foreach (var deviceSettings in settings.Devices)
            {
                var device = new NetworkDevice
                {
                    Name = deviceSettings.Name,
                    Address = deviceSettings.Address,
                    IconName = deviceSettings.IconName,
                    IsAvailable = deviceSettings.IsAvailable,
                    LastCheck = deviceSettings.LastCheck,
                    OfflineSince = deviceSettings.OfflineSince,
                    NotificationSent = deviceSettings.NotificationSent
                };
                mainForm.AddDevice(device);
            }

            // Обновляем интерфейс и сохраняем
            mainForm.RefreshDevicesList();
            mainForm.SaveDevicesP();
        }
    }
}