using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace NetworkMonitor
{
    public partial class MainForm : Form
    {
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private Timer monitoringTimer;
        private List<NetworkDevice> devices;
        private BindingList<NetworkDevice> bindingDevices;
        private TelegramNotifier telegramNotifier;
        private VkNotifier vkNotifier;

        public MainForm()
        {
            EnsureSettingsAreLoaded();
            InitializeComponent();
            InitializeTrayIcon();
            InitializeMonitoring();
            InitializeTelegramNotifier();
            InitializeVkNotifier();
            InitializeDataGridViewEvents();
            LoadWindowSettings();
            // Устанавливаем заголовок с версией
            this.Text = $"Мониторинг сети v{GetApplicationVersion()}";
        }

        /// <summary>
        /// обновление настроек
        /// </summary>
        private void EnsureSettingsAreLoaded()
        {
            try
            {
                // Просто вызываем Upgrade при каждом запуске
                // Это безопасно и не повредит существующим настройкам
                Properties.Settings.Default.Upgrade();
                Properties.Settings.Default.Reload();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки настроек: {ex.Message}");
                // Создаем настройки по умолчанию
                ResetToDefaultSettings();
            }
        }

        private void ResetToDefaultSettings()
        {
            try
            {
                Properties.Settings.Default.Reset();
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка сброса настроек: {ex.Message}");
            }
        }

        /// <summary>
        /// Получаем версию приложения
        /// </summary>
        private string GetApplicationVersion()
        {
            try
            {
                var version = Application.ProductVersion;
                if (!string.IsNullOrEmpty(version))
                {
                    var versionParts = version.Split('.');
                    if (versionParts.Length >= 2)
                    {
                        return $"{versionParts[0]}.{versionParts[1]}";
                    }
                }
                return version ?? "1.0";
            }
            catch
            {
                return "1.0";
            }
        }

        /// <summary>
        /// Инициализация иконки в системном трее
        /// </summary>
        private void InitializeTrayIcon()
        {
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Открыть", null, OnOpen);
            trayMenu.Items.Add("О программе", null, OnAbout);
            trayMenu.Items.Add("Выход", null, OnExit);

            trayIcon = new NotifyIcon();
            trayIcon.Text = "Мониторинг сети";
            trayIcon.Icon = Properties.Resources.mon;
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += OnOpen;
        }

        /// <summary>
        /// Инициализация системы мониторинга
        /// </summary>
        private void InitializeMonitoring()
        {
            devices = new List<NetworkDevice>();
            bindingDevices = new BindingList<NetworkDevice>(devices);
            dataGridViewDevices.DataSource = bindingDevices;

            // Настройка колонок DataGridView
            ConfigureDataGridViewColumns();

            // Таймер для периодической проверки устройств
            monitoringTimer = new Timer();
            monitoringTimer.Interval = 60000; // Проверка каждые 60 секунд
            monitoringTimer.Tick += async (s, e) => await CheckAllDevices();
            monitoringTimer.Start();

            // Загрузка сохраненных устройств
            LoadDevices();
        }

        /// <summary>
        /// Инициализация Telegram нотификатора
        /// </summary>
        private void InitializeTelegramNotifier()
        {
            telegramNotifier = new TelegramNotifier();

            // Загрузка сохраненных настроек Telegram
            var botToken = Properties.Settings.Default.TelegramBotToken;
            var chatId = Properties.Settings.Default.TelegramChatId;
            var enabled = Properties.Settings.Default.TelegramNotificationsEnabled;

            if (!string.IsNullOrEmpty(botToken) && !string.IsNullOrEmpty(chatId))
            {
                telegramNotifier.Initialize(botToken, chatId, enabled);
            }
        }

        /// <summary>
        /// Инициализация VK нотификатора
        /// </summary>
        private void InitializeVkNotifier()
        {
            vkNotifier = new VkNotifier();

            // Загрузка сохраненных настроек VK
            var accessToken = Properties.Settings.Default.VkAccessToken;
            var userId = Properties.Settings.Default.VkUserId;
            var enabled = Properties.Settings.Default.VkNotificationsEnabled;

            if (!string.IsNullOrEmpty(accessToken) && !string.IsNullOrEmpty(userId))
            {
                vkNotifier.Initialize(accessToken, userId, enabled);
            }
        }

        /// <summary>
        /// Настройка колонок DataGridView
        /// </summary>
        private void ConfigureDataGridViewColumns()
        {
            dataGridViewDevices.AutoGenerateColumns = false;
            dataGridViewDevices.Columns.Clear();

            // 1. Колонка названия устройства
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "NameColumn",
                HeaderText = "📱 Название устройства",
                DataPropertyName = "Name",
                ReadOnly = true,
                MinimumWidth = 300,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                    ForeColor = Color.FromArgb(52, 73, 94)
                }
            });

            // 2. Колонка адреса
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "AddressColumn",
                HeaderText = "🌐 Адрес",
                DataPropertyName = "Address",
                ReadOnly = true,
                Width = 120,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = new Font("Consolas", 9f), // Моноширинный для IP/доменов
                    ForeColor = Color.FromArgb(44, 62, 80),
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            });

            // 3. Колонка типа устройства (иконка)
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "IconColumn",
                HeaderText = "🔧 Тип",
                DataPropertyName = "IconName",
                ReadOnly = true,
                Width = 80,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9f)
                }
            });

            // 4. Колонка статуса
            var statusColumn = new DataGridViewTextBoxColumn()
            {
                Name = "StatusColumn",
                HeaderText = "📊 Статус",
                DataPropertyName = "StatusText",
                ReadOnly = true,
                Width = 100
            };
            dataGridViewDevices.Columns.Add(statusColumn);

            // 5. Колонка времени недоступности
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "OfflineTimeColumn",
                HeaderText = "⏰ Недоступно",
                DataPropertyName = "OfflineDurationText",
                ReadOnly = true,
                Width = 120,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9f)
                }
            });

            // 6. Колонка последней проверки
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "LastCheckColumn",
                HeaderText = "🕒 Последняя проверка",
                DataPropertyName = "LastCheckText",
                ReadOnly = true,
                Width = 180,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9f)
                }
            });
        }

        /// <summary>
        /// Проверка доступности всех устройств.
        /// Обёрнута в try/catch, чтобы исключения одной проверки
        /// не блокировали обновление интерфейса.
        /// </summary>
        private async Task CheckAllDevices()
        {
            // 1. Пинг всех устройств
            try
            {
                var checkTasks = devices.Select(device => device.CheckAvailability()).ToArray();
                await Task.WhenAll(checkTasks);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при проверке устройств: {ex.Message}");
            }

            // 2. Обработка изменений статусов и отправка уведомлений
            try
            {
                await ProcessStatusChanges();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обработки статусов: {ex.Message}");
            }

            // 3. ВАЖНО: обновление интерфейса должно выполняться ВСЕГДА,
            // даже если пинг упал с ошибкой — иначе время недоступности
            // "замерзает" на значении из предыдущей удачной перерисовки.
            try
            {
                bindingDevices.ResetBindings();
                UpdateTrayIcon();
                SaveDevices();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления интерфейса: {ex.Message}");
            }
        }

        /// <summary>
        /// Обработка изменений статусов устройств и отправка уведомлений
        /// </summary>
        private async Task ProcessStatusChanges()
        {
            foreach (var device in devices)
            {
                // Если устройство стало недоступным и уведомления еще не отправлялись
                if (!device.IsAvailable && !device.NotificationSent)
                {
                    string message = $"🚨 Устройство {device.Name} ({device.Address}) стало недоступно!\n" +
                                    $"Время: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";

                    bool notificationSent = false;

                    // Отправляем уведомление в Telegram
                    if (telegramNotifier.IsEnabled && telegramNotifier.IsInitialized)
                    {
                        bool sent = await telegramNotifier.SendNotification(message);
                        notificationSent = notificationSent || sent;
                    }

                    // Отправляем уведомление в VK
                    if (vkNotifier.IsEnabled && vkNotifier.IsInitialized)
                    {
                        bool sent = await vkNotifier.SendNotification(message);
                        notificationSent = notificationSent || sent;
                    }

                    device.NotificationSent = notificationSent;
                }
                // Если устройство снова доступно и ранее было отправлено уведомление о недоступности
                else if (device.IsAvailable && device.NotificationSent)
                {
                    // ВАЖНО: используем LastDowntimeDuration, а не OfflineDuration,
                    // потому что OfflineSince уже сброшен в MinValue при переходе в UP.
                    string offlineDuration = NetworkDevice.FormatDuration(device.LastDowntimeDuration);
                    string message = $"✅ Устройство {device.Name} ({device.Address}) снова доступно!\n" +
                                    $"Время недоступности: {offlineDuration}\n" +
                                    $"Восстановлено: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";

                    // Отправляем уведомление в Telegram
                    if (telegramNotifier.IsEnabled && telegramNotifier.IsInitialized)
                    {
                        await telegramNotifier.SendNotification(message);
                    }

                    // Отправляем уведомление в VK
                    if (vkNotifier.IsEnabled && vkNotifier.IsInitialized)
                    {
                        await vkNotifier.SendNotification(message);
                    }

                    // Сбрасываем флаг отправки уведомления
                    device.NotificationSent = false;
                }
            }
        }

        /// <summary>
        /// Обновление иконки в трее в зависимости от статуса устройств
        /// </summary>
        private void UpdateTrayIcon()
        {
            int offlineCount = devices.Count(d => !d.IsAvailable);

            if (offlineCount > 0)
            {
                // Если есть недоступные устройства - красная иконка
                trayIcon.Icon = new Icon(SystemIcons.Error, 40, 40);
                trayIcon.Text = $"Мониторинг сети - {offlineCount} устройств недоступно";
            }
            else
            {
                // Если все устройства доступны - зеленая иконка
                trayIcon.Icon = Properties.Resources.mon;
                trayIcon.Text = "Мониторинг сети - Все устройства доступны";
            }
        }

        /// <summary>
        /// Обработчик открытия окна из трея
        /// </summary>
        private void OnOpen(object sender, EventArgs e)
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.ShowInTaskbar = true;
        }

        /// <summary>
        /// Обработчик открытия о программе
        /// </summary>
        private void OnAbout(object sender, EventArgs e)
        {
            using (var aboutForm = new AboutForm())
            {
                aboutForm.ShowDialog();
            }
        }

        /// <summary>
        /// Обработчик выхода из приложения
        /// </summary>
        private void OnExit(object sender, EventArgs e)
        {
            SaveWindowSettings();
            SaveDevices();
            trayIcon.Visible = false;
            Application.Exit();
        }

        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(value);
            if (value) this.ShowInTaskbar = true;
        }

        /// <summary>
        /// Обработчик закрытия формы - сворачивание в трей вместо закрытия
        /// </summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                this.ShowInTaskbar = false;
                SaveWindowSettings();
                return;
            }
            base.OnFormClosing(e);
        }

        /// <summary>
        /// Обработчик кнопки добавления устройства
        /// </summary>
        private void btnAddDevice_Click(object sender, EventArgs e)
        {
            using (var addForm = new AddDeviceForm())
            {
                if (addForm.ShowDialog() == DialogResult.OK)
                {
                    var device = new NetworkDevice
                    {
                        Name = addForm.DeviceName,
                        Address = addForm.DeviceAddress,
                        IconName = addForm.SelectedIcon
                    };
                    devices.Add(device);
                    bindingDevices.ResetBindings();
                    SaveDevices();
                }
            }
        }

        /// <summary>
        /// Обработчик кнопки удаления устройства
        /// </summary>
        private void btnRemoveDevice_Click(object sender, EventArgs e)
        {
            // Получаем все выделенные строки
            var selectedRows = dataGridViewDevices.SelectedRows
                .Cast<DataGridViewRow>()
                .Where(r => r.Index >= 0 && r.Index < devices.Count)
                .OrderByDescending(r => r.Index) // Удаляем с конца чтобы индексы не сдвигались
                .ToList();

            if (selectedRows.Count == 0)
            {
                MessageBox.Show("Выберите устройство для удаления", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (selectedRows.Count == 1)
            {
                // Одно устройство - запрашиваем подтверждение
                var device = devices[selectedRows[0].Index];
                var result = MessageBox.Show(
                    $"Вы действительно хотите удалить устройство '{device.Name}'?",
                    "Подтверждение удаления",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    devices.Remove(device);
                }
            }
            else
            {
                // Несколько устройств - групповое удаление
                var result = MessageBox.Show(
                    $"Вы действительно хотите удалить {selectedRows.Count} устройств?",
                    "Подтверждение удаления",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    foreach (var row in selectedRows)
                    {
                        devices.RemoveAt(row.Index);
                    }
                }
            }

            bindingDevices.ResetBindings();
            SaveDevices();
        }

        /// <summary>
        /// Форматирование ячеек DataGridView (подсветка недоступных устройств)
        /// </summary>
        private void dataGridViewDevices_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && dataGridViewDevices.Rows[e.RowIndex].DataBoundItem is NetworkDevice device)
            {
                // Подсвечиваем колонку статуса для недоступных устройств
                if (dataGridViewDevices.Columns[e.ColumnIndex].Name == "StatusColumn")
                {
                    if (!device.IsAvailable)
                    {
                        e.CellStyle.BackColor = Color.LightCoral;
                        e.CellStyle.ForeColor = Color.DarkRed;
                        e.CellStyle.Font = new Font(dataGridViewDevices.Font, FontStyle.Bold);
                    }
                    else
                    {
                        e.CellStyle.BackColor = Color.LightGreen;
                        e.CellStyle.ForeColor = Color.DarkGreen;
                    }
                }

                // Подсвечиваем всю строку для недоступных устройств
                if (!device.IsAvailable)
                {
                    dataGridViewDevices.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.MistyRose;
                }
                else
                {
                    dataGridViewDevices.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.White;
                }
            }
        }

        /// <summary>
        /// Сохранение списка устройств в настройки приложения
        /// </summary>
        private void SaveDevices()
        {
            try
            {
                var settings = new List<string>();
                foreach (var device in devices)
                {
                    // Сохраняем все важные свойства устройства
                    settings.Add($"{device.Name}|{device.Address}|{device.IconName}|{device.IsAvailable}|{device.LastCheck}|{device.OfflineSince}|{device.NotificationSent}");
                }
                Properties.Settings.Default.Devices = string.Join(";", settings);
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения устройств: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Загрузка списка устройств из настроек приложения
        /// </summary>
        private void LoadDevices()
        {
            try
            {
                var savedDevices = Properties.Settings.Default.Devices;
                if (!string.IsNullOrEmpty(savedDevices))
                {
                    var deviceStrings = savedDevices.Split(';');
                    foreach (var deviceStr in deviceStrings)
                    {
                        var parts = deviceStr.Split('|');
                        if (parts.Length >= 3)
                        {
                            var device = new NetworkDevice
                            {
                                Name = parts[0],
                                Address = parts[1],
                                IconName = parts[2]
                            };

                            // Восстанавливаем сохраненные свойства
                            if (parts.Length > 3 && bool.TryParse(parts[3], out bool isAvailable))
                                device.IsAvailable = isAvailable;

                            if (parts.Length > 4 && DateTime.TryParse(parts[4], out DateTime lastCheck))
                                device.LastCheck = lastCheck;

                            if (parts.Length > 5 && DateTime.TryParse(parts[5], out DateTime offlineSince))
                                device.OfflineSince = offlineSince;

                            if (parts.Length > 6 && bool.TryParse(parts[6], out bool notificationSent))
                                device.NotificationSent = notificationSent;

                            devices.Add(device);
                        }
                    }
                    bindingDevices.ResetBindings();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки устройств: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Обработчик кнопки принудительной проверки устройств
        /// </summary>
        private async void btnCheckNow_Click(object sender, EventArgs e)
        {
            await CheckAllDevices();
            MessageBox.Show("Проверка завершена", "Информация",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Обработчик кнопки тестирования Telegram уведомлений
        /// </summary>
        private async void btnTestTelegram_Click(object sender, EventArgs e)
        {
            if (telegramNotifier.IsInitialized && telegramNotifier.IsEnabled)
            {
                string testMessage = "🔔 Тестовое сообщение от системы мониторинга сети\n" +
                                   $"Время отправки: {DateTime.Now:dd.MM.yyyy HH:mm:ss}\n" +
                                   "Это сообщение подтверждает, что уведомления работают корректно.";

                bool success = await telegramNotifier.SendNotification(testMessage);

                if (success)
                {
                    MessageBox.Show("Тестовое уведомление Telegram отправлено успешно!", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Не удалось отправить тестовое уведомление Telegram. Проверьте настройки.", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("Telegram уведомления не настроены или отключены.", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// Обработчик кнопки тестирования VK уведомлений
        /// </summary>
        private async void btnTestVk_Click(object sender, EventArgs e)
        {
            if (vkNotifier.IsInitialized && vkNotifier.IsEnabled)
            {
                string testMessage = "🔔 Тестовое сообщение от системы мониторинга сети\n" +
                                   $"Время отправки: {DateTime.Now:dd.MM.yyyy HH:mm:ss}\n" +
                                   "Это сообщение подтверждает, что VK уведомления работают корректно.";

                bool success = await vkNotifier.SendNotification(testMessage);

                if (success)
                {
                    MessageBox.Show("Тестовое уведомление VK отправлено успешно!", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Не удалось отправить тестовое уведомление VK. Проверьте настройки.", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("VK уведомления не настроены или отключены.", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// инициализация методов обработки наведения и клика на строку
        /// </summary>
        private void InitializeDataGridViewEvents()
        {
            // Обработчик двойного клика
            dataGridViewDevices.CellDoubleClick += dataGridViewDevices_CellDoubleClick;

            // Меняем курсор при наведении на колонку адреса
            dataGridViewDevices.CellMouseEnter += dataGridViewDevices_CellMouseEnter;
            dataGridViewDevices.CellMouseLeave += dataGridViewDevices_CellMouseLeave;

            // обработчик нумерации строк
            dataGridViewDevices.RowPostPaint += dataGridViewDevices_RowPostPaint;
        }

        /// <summary>
        /// Обработчик наведения мыши на ячейку - меняем курсор для колонки адреса
        /// </summary>
        private void dataGridViewDevices_CellMouseEnter(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            var column = dataGridViewDevices.Columns[e.ColumnIndex];
            bool shouldShowHandCursor = false;

            // Проверяем условия для отображения курсора "Hand"
            if (column.Name == "AddressColumn")
            {
                shouldShowHandCursor = true;
            }
            else if (column.Name == "IconColumn" && e.RowIndex >= 0 && e.RowIndex < devices.Count)
            {
                var device = devices[e.RowIndex];
                shouldShowHandCursor = device?.IconName == "Switch";
            }

            // Устанавливаем курсор только если нужно и если он еще не установлен
            if (shouldShowHandCursor && dataGridViewDevices.Cursor != Cursors.Hand)
            {
                dataGridViewDevices.Cursor = Cursors.Hand;
            }
        }

        /// <summary>
        /// Обработчик выхода мыши из ячейки - возвращаем стандартный курсор
        /// </summary>
        private void dataGridViewDevices_CellMouseLeave(object sender, DataGridViewCellEventArgs e)
        {
            if (dataGridViewDevices.Cursor == Cursors.Hand)
            {
                dataGridViewDevices.Cursor = Cursors.Default;
            }
        }

        /// <summary>
        /// Обработчик двойного клика по ячейке - открытие адреса в браузере
        /// </summary>
        private void dataGridViewDevices_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Проверяем, что клик не по заголовку и строка валидна
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            // Открываем браузер только при клике в колонке "Адрес"
            var device = devices[e.RowIndex];
            var columnName = dataGridViewDevices.Columns[e.ColumnIndex].Name;

            // Если кликнули на тип устройства и это Switch - открываем панель
            if (columnName == "IconColumn" && device.IconName == "Switch")
            {
                OpenSwitchPanel(device.Name, device.Address);
            }
            // Если кликнули на адрес - открываем в браузере
            else if (columnName == "AddressColumn")
            {
                OpenAddressInBrowser(e.RowIndex);
            }
        }

        /// <summary>
        /// Открывает адрес устройства в браузере по умолчанию
        /// </summary>
        private void OpenAddressInBrowser(int rowIndex)
        {
            if (rowIndex >= 0 && rowIndex < devices.Count)
            {
                var device = devices[rowIndex];

                if (!string.IsNullOrEmpty(device.Address))
                {
                    try
                    {
                        string url = FormatUrl(device.Address);
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = url,
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Не удалось открыть адрес: {ex.Message}", "Ошибка",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                else
                {
                    MessageBox.Show("Адрес устройства не указан", "Информация",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        /// <summary>
        /// Форматирует адрес в корректный URL
        /// </summary>
        private string FormatUrl(string address)
        {
            // Убираем пробелы
            address = address.Trim();

            // Если адрес уже содержит протокол, возвращаем как есть
            if (address.StartsWith("http://") || address.StartsWith("https://"))
                return address;

            // Если это IP-адрес или localhost
            if (System.Text.RegularExpressions.Regex.IsMatch(address, @"^\d+\.\d+\.\d+\.\d+$") ||
                address.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                return $"http://{address}";

            // Если это доменное имя (содержит точки) или localhost
            if (address.Contains(".") || address.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                return $"https://{address}";

            // По умолчанию добавляем https://
            return $"https://{address}";
        }

        // обработчики нажатия кнопок вверх и вниз
        private void btnMoveUp_Click(object sender, EventArgs e)
        {
            MoveSelectedRow(-1);
        }

        private void btnMoveDown_Click(object sender, EventArgs e)
        {
            MoveSelectedRow(1);
        }

        /// <summary>
        /// Перемещает выбранную строку на указанное количество позиций
        /// </summary>
        /// <param name="direction">-1 для перемещения вверх, 1 для перемещения вниз</param>
        private void MoveSelectedRow(int direction)
        {
            if (dataGridViewDevices.CurrentRow == null ||
                dataGridViewDevices.CurrentRow.Index < 0 ||
                devices.Count <= 1)
                return;

            int currentIndex = dataGridViewDevices.CurrentRow.Index;
            int newIndex = currentIndex + direction;

            // Проверяем границы
            if (newIndex < 0 || newIndex >= devices.Count)
                return;

            // Сохраняем выбранное устройство
            var selectedDevice = devices[currentIndex];

            // Удаляем устройство из текущей позиции
            devices.RemoveAt(currentIndex);

            // Вставляем на новую позицию
            devices.Insert(newIndex, selectedDevice);

            // Обновляем привязку данных
            bindingDevices.ResetBindings();

            // Восстанавливаем выделение
            dataGridViewDevices.ClearSelection();
            dataGridViewDevices.Rows[newIndex].Selected = true;
            dataGridViewDevices.CurrentCell = dataGridViewDevices.Rows[newIndex].Cells[0];

            // Сохраняем изменения
            SaveDevices();
        }

        /// <summary>
        /// Обработчик открытия настроек оповещения
        /// </summary>
        private void btnNotificationSettings_Click(object sender, EventArgs e)
        {
            using (var settingsForm = new NotificationSettingsForm(telegramNotifier, vkNotifier))
            {
                settingsForm.ShowDialog();
            }
        }

        /// <summary>
        /// Публичные методы для обновления настроек
        /// </summary>

        public List<NetworkDevice> Devices => devices;
        public TelegramNotifier TelegramNotifier => telegramNotifier;
        public VkNotifier VkNotifier => vkNotifier;

        public void ClearDevices()
        {
            devices.Clear();
        }

        public void AddDevice(NetworkDevice device)
        {
            devices.Add(device);
        }

        public void RefreshDevicesList()
        {
            bindingDevices.ResetBindings();
        }

        public void SaveDevicesP()
        {
            SaveDevices(); // Вызываем существующий метод
        }

        /// <summary>
        /// Обработчик кнопки "Экспорт/Импорт настроек"
        /// </summary>
        private void btnExportImport_Click(object sender, EventArgs e)
        {
            using (var exportImportForm = new ExportImportForm(this))
            {
                exportImportForm.ShowDialog();
            }
        }

        /// <summary>
        /// Отрисовка номеров строк в заголовках
        /// </summary>
        private void dataGridViewDevices_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            // Используем стандартную нумерацию начиная с 1
            string rowNumber = (e.RowIndex + 1).ToString();

            // Настраиваем форматирование текста
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;

                // Рисуем номер строки
                using (Brush brush = new SolidBrush(dataGridViewDevices.RowHeadersDefaultCellStyle.ForeColor))
                {
                    e.Graphics.DrawString(
                        rowNumber,
                        dataGridViewDevices.RowHeadersDefaultCellStyle.Font,
                        brush,
                        new RectangleF(
                            e.RowBounds.Left,
                            e.RowBounds.Top,
                            dataGridViewDevices.RowHeadersWidth,
                            e.RowBounds.Height),
                        format);
                }
            }
        }

        /// <summary>
        /// Открывает панель коммутатора
        /// </summary>
        private void OpenSwitchPanel(string switchName, string switchAddress)
        {
            try
            {
                // Можно передать community string если он отличается от "public"
                string community = "public"; // или получить из настроек

                using (var switchForm = new SwitchPanelForm(switchAddress, switchName, community))
                {
                    switchForm.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка открытия панели коммутатора: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Обработчик кнопки "Сканер сети"
        /// </summary>
        private void BtnNetworkScanner_Click(object sender, EventArgs e)
        {
            using (var scannerForm = new NetworkScannerForm())
            {
                scannerForm.ShowDialog();
            }
        }

        /// <summary>
        /// Сохранение размеров и положения окна
        /// </summary>
        private void SaveWindowSettings()
        {
            try
            {
                // Сохраняем состояние окна (Normal, Minimized, Maximized)
                Properties.Settings.Default.WindowState = (int)this.WindowState;

                // Если окно не максимизировано, сохраняем размер и положение
                if (this.WindowState == FormWindowState.Normal)
                {
                    Properties.Settings.Default.WindowLocation = this.Location;
                    Properties.Settings.Default.WindowSize = this.Size;
                }
                else
                {
                    // Сохраняем восстановленный размер (размер когда окно не максимизировано)
                    Properties.Settings.Default.WindowLocation = this.RestoreBounds.Location;
                    Properties.Settings.Default.WindowSize = this.RestoreBounds.Size;
                }

                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка сохранения настроек окна: {ex.Message}");
            }
        }

        /// <summary>
        /// Восстановление размеров и положения окна
        /// </summary>
        private void LoadWindowSettings()
        {
            try
            {
                // Проверяем, есть ли сохраненные настройки
                if (Properties.Settings.Default.WindowSize != System.Drawing.Size.Empty)
                {
                    // Восстанавливаем размер
                    this.Size = Properties.Settings.Default.WindowSize;

                    // Восстанавливаем положение, проверяя чтобы окно было видно на экране
                    var savedLocation = Properties.Settings.Default.WindowLocation;
                    if (IsLocationOnScreen(savedLocation))
                    {
                        this.Location = savedLocation;
                    }
                    else
                    {
                        // Если сохраненное положение вне экрана, центрируем окно
                        this.StartPosition = FormStartPosition.CenterScreen;
                    }

                    // Восстанавливаем состояние окна
                    if (Properties.Settings.Default.WindowState >= 0 &&
                        Properties.Settings.Default.WindowState <= 2)
                    {
                        this.WindowState = (FormWindowState)Properties.Settings.Default.WindowState;
                    }
                }
                else
                {
                    // Если настроек нет, устанавливаем окно по центру
                    this.StartPosition = FormStartPosition.CenterScreen;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки настроек окна: {ex.Message}");
                // При ошибке устанавливаем окно по центру
                this.StartPosition = FormStartPosition.CenterScreen;
            }
        }

        /// <summary>
        /// Проверяет, находится ли точка на видимой области экрана
        /// </summary>
        private bool IsLocationOnScreen(Point location)
        {
            foreach (Screen screen in Screen.AllScreens)
            {
                if (screen.WorkingArea.Contains(location))
                {
                    return true;
                }
            }
            return false;
        }
    }
}