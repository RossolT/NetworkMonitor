using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NetworkMonitor
{
    // Основная форма сканера сети
    public partial class NetworkScannerForm : Form
    {
        // Список для хранения результатов сканирования (только онлайн-устройства)
        private readonly List<NetworkScanResult> scanResults;

        // BindingList для привязки данных к DataGridView (автоматическое обновление UI)
        private readonly BindingList<NetworkScanResult> bindingResults;

        // Флаг, отслеживающий выполняется ли сканирование в данный момент
        private bool isScanning = false;

        // Главная форма — нужна, чтобы реально добавлять найденные устройства в мониторинг
        private readonly MainForm mainForm;

        private CancellationTokenSource scanCts;

        public NetworkScannerForm() : this(null)
        {
        }

        public NetworkScannerForm(MainForm mainForm)
        {
            this.mainForm = mainForm;

            // Инициализация коллекций
            scanResults = new List<NetworkScanResult>();
            bindingResults = new BindingList<NetworkScanResult>(scanResults);

            // Инициализация компонентов формы (созданных в дизайнере)
            InitializeComponent();

            // Настройка DataGridView для отображения результатов
            ConfigureDataGridView();

            ThemeManager.ApplyDialog(this);
            ThemeManager.StylePrimaryButton(btnScan);
            ThemeManager.StyleSecondaryButton(btnAddSelected);
            ThemeManager.StyleSecondaryButton(btnClose);
            lblStatus.ForeColor = ThemeManager.Accent;

            // Отменяем сканирование при закрытии формы.
            this.FormClosing += NetworkScannerForm_FormClosing;
        }

        // Обработчик события нажатия кнопки "Сканировать"
        private async void BtnScan_Click(object sender, EventArgs e)
        {
            // Если сканирование уже выполняется, выходим из метода
            if (isScanning) return;

            string subnet;
            if (!TryNormalizeSubnet(txtSubnet.Text, out subnet))
            {
                MessageBox.Show("Введите первые три октета подсети, например 192.168.1.\n" +
                                "Каждый октет должен быть числом от 0 до 255.",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await StartNetworkScan(subnet);
        }

        /// <summary>
        /// Приводит ввод к виду "192.168.1." и проверяет корректность октетов.
        /// </summary>
        private static bool TryNormalizeSubnet(string input, out string subnet)
        {
            subnet = null;

            if (string.IsNullOrWhiteSpace(input))
                return false;

            input = input.Trim();
            if (!input.EndsWith(".", StringComparison.Ordinal))
                input += ".";

            var parts = input.TrimEnd('.').Split('.');
            if (parts.Length != 3)
                return false;

            foreach (var part in parts)
            {
                if (!int.TryParse(part, out int value) || value < 0 || value > 255)
                    return false;
            }

            subnet = string.Join(".", parts) + ".";
            return true;
        }

        // Основной метод сканирования сети
        private async Task StartNetworkScan(string subnet)
        {
            isScanning = true;
            btnScan.Enabled = false;
            btnScan.Text = "Сканирование...";
            progressBar.Visible = true;
            progressBar.Value = 0;

            // Очищаем предыдущие результаты
            scanResults.Clear();
            bindingResults.ResetBindings();

            scanCts?.Cancel();
            scanCts?.Dispose();
            scanCts = new CancellationTokenSource();
            var token = scanCts.Token;

            try
            {
                // Сканируем .1–.254 (без адреса сети .0 и broadcast .255)
                var tasks = new List<Task>();
                const int totalIps = 254;
                int completed = 0;

                for (int i = 1; i <= totalIps; i++)
                {
                    if (token.IsCancellationRequested)
                        break;

                    string ip = $"{subnet}{i}";
                    var result = new NetworkScanResult(ip);

                    var task = Task.Run(async () =>
                    {
                        await ScanIPAddress(result, token).ConfigureAwait(false);

                        int done = Interlocked.Increment(ref completed);
                        UpdateProgress(done, totalIps);

                        // Добавляем в основную таблицу только если устройство онлайн
                        if (result.IsOnline && !token.IsCancellationRequested)
                        {
                            SafeBeginInvoke(() =>
                            {
                                if (IsDisposed) return;
                                scanResults.Add(result);
                                bindingResults.ResetBindings();
                            });
                        }
                    }, token);

                    tasks.Add(task);

                    // Ограничиваем количество одновременных задач
                    if (tasks.Count >= 50)
                    {
                        await Task.WhenAll(tasks);
                        tasks.Clear();
                    }
                }

                // Ждем завершения оставшихся задач
                if (tasks.Count > 0)
                {
                    await Task.WhenAll(tasks);
                }

                if (!token.IsCancellationRequested && !IsDisposed)
                {
                    lblStatus.Text = $"Сканирование завершено. Найдено устройств: {scanResults.Count}";
                    lblStatus.ForeColor = ThemeManager.Green;
                }
            }
            catch (OperationCanceledException)
            {
                // Форма закрыта — ничего не делаем.
            }
            catch (Exception ex)
            {
                if (!IsDisposed && lblStatus != null && !lblStatus.IsDisposed)
                {
                    lblStatus.Text = $"Ошибка сканирования: {ex.Message}";
                    lblStatus.ForeColor = ThemeManager.Red;
                }
            }
            finally
            {
                isScanning = false;

                if (!IsDisposed)
                {
                    btnScan.Enabled = true;
                    btnScan.Text = "Начать сканирование";
                    progressBar.Visible = false;
                }
            }
        }

        // Метод сканирования одного IP-адреса
        private async Task ScanIPAddress(NetworkScanResult result, CancellationToken token)
        {
            try
            {
                if (token.IsCancellationRequested)
                    return;

                // Используем Ping для проверки доступности устройства
                using (var ping = new Ping())
                {
                    // Отправляем ping-запрос с таймаутом 1 секунда
                    var reply = await ping.SendPingAsync(result.IPAddress, 1000).ConfigureAwait(false);

                    // Если устройство ответило на ping
                    if (reply.Status == IPStatus.Success)
                    {
                        result.IsOnline = true;
                        result.ResponseTime = reply.RoundtripTime; // Время ответа в мс
                        result.Status = "Доступен";

                        // Пытаемся получить имя хоста (DNS-имя)
                        try
                        {
                            var hostEntry = await Task<IPHostEntry>.Factory.FromAsync(
                                Dns.BeginGetHostEntry, Dns.EndGetHostEntry, result.IPAddress, null)
                                .ConfigureAwait(false);

                            if (!string.IsNullOrEmpty(hostEntry.HostName) && hostEntry.HostName != result.IPAddress)
                            {
                                result.HostName = hostEntry.HostName;
                            }
                            else
                            {
                                result.HostName = "Не определено";
                            }
                        }
                        catch
                        {
                            result.HostName = "Не определено";
                        }

                        // Получаем MAC-адрес
                        result.MacAddress = await GetMacAddress(result.IPAddress, token).ConfigureAwait(false);

                        // Определяем тип устройства на основе доступной информации
                        result.DeviceType = DetermineDeviceType(
                            result.IPAddress, result.HostName, result.MacAddress, result.ResponseTime);
                    }
                    else
                    {
                        result.Status = "Недоступен";
                        result.HostName = "Не определено";
                        result.MacAddress = "Не требуется";
                        result.DeviceType = "Неизвестно";
                    }
                }
            }
            catch
            {
                // Обработка любых ошибок при сканировании IP
                result.Status = "Ошибка";
                result.HostName = "Не определено";
                result.MacAddress = "Не требуется";
                result.DeviceType = "Неизвестно";
            }
        }

        // Метод для получения MAC-адреса устройства
        private Task<string> GetMacAddress(string ipAddress, CancellationToken token)
        {
            return Task.Run(() =>
            {
                try
                {
                    if (token.IsCancellationRequested)
                        return "Не требуется";

                    // Устройство уже ответило на ping в ScanIPAddress,
                    // повторная проверка здесь не нужна.
                    using (var process = new System.Diagnostics.Process())
                    {
                        process.StartInfo.FileName = "arp";
                        process.StartInfo.Arguments = $"-a {ipAddress}";
                        process.StartInfo.UseShellExecute = false;
                        process.StartInfo.RedirectStandardOutput = true;
                        process.StartInfo.CreateNoWindow = true;
                        process.Start();

                        string output = process.StandardOutput.ReadToEnd();

                        if (!process.WaitForExit(3000))
                        {
                            try { process.Kill(); } catch { }
                            return "Не доступен";
                        }

                        string[] lines = output.Split('\n');
                        foreach (string line in lines)
                        {
                            if (line.Contains(ipAddress))
                            {
                                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                                foreach (string part in parts)
                                {
                                    if (part.Length == 17 && (part.Contains("-") || part.Contains(":")))
                                        return part.ToUpperInvariant();
                                }
                            }
                        }
                    }

                    return "Не доступен";
                }
                catch
                {
                    return "Ошибка получения";
                }
            }, token);
        }

        // Метод для определения типа устройства на основе доступной информации
        private string DetermineDeviceType(string ipAddress, string hostName, string macAddress, long responseTime)
        {
            // Если имя хоста определено, пробуем определить тип устройства по ключевым словам в имени
            if (!string.IsNullOrEmpty(hostName) && hostName != "Не определено")
            {
                string hostNameLower = hostName.ToLowerInvariant();

                if (hostNameLower.Contains("router") || hostNameLower.Contains("gateway"))
                    return "Маршрутизатор";
                else if (hostNameLower.Contains("switch") || hostNameLower.Contains("sw"))
                    return "Коммутатор";
                else if (hostNameLower.Contains("ap") || hostNameLower.Contains("accesspoint") || hostNameLower.Contains("access-point"))
                    return "Точка доступа";
                else if (hostNameLower.Contains("server"))
                    return "Сервер";
                else if (hostNameLower.Contains("printer") || hostNameLower.Contains("print"))
                    return "Принтер";
                else if (hostNameLower.Contains("camera") || hostNameLower.Contains("ipcam"))
                    return "Камера";
                else if (hostNameLower.Contains("phone") || hostNameLower.Contains("voip"))
                    return "Телефон";
                else if (hostNameLower.Contains("nas") || hostNameLower.Contains("storage"))
                    return "Сетевое хранилище";
                else if (hostNameLower.Contains("pc") || hostNameLower.Contains("desktop") || hostNameLower.Contains("workstation"))
                    return "Компьютер";
                else if (hostNameLower.Contains("laptop") || hostNameLower.Contains("notebook"))
                    return "Ноутбук";
            }

            // Альтернативные способы определения типа устройства, если по имени хоста не определили
            if (responseTime < 1)
                return "Сетевое оборудование";
            else if (responseTime < 10)
                return "Компьютер/Сервер";
            else if (responseTime < 100)
                return "Периферия";
            else
                return "Медленное устройство";
        }

        // Метод для обновления прогресса сканирования в UI
        private void UpdateProgress(int completed, int total)
        {
            SafeBeginInvoke(() =>
            {
                if (IsDisposed || progressBar.IsDisposed)
                    return;

                int progress = total <= 0 ? 0 : (int)((double)completed / total * 100);
                progress = Math.Max(0, Math.Min(100, progress));

                progressBar.Value = progress;
                lblStatus.Text = $"Сканирование... {Math.Min(completed, total)}/{total} ({progress}%)";
            });
        }

        /// <summary>
        /// Безопасный вызов в UI-потоке: не падает, если форма уже закрыта.
        /// </summary>
        private void SafeBeginInvoke(Action action)
        {
            if (action == null || IsDisposed || !IsHandleCreated)
                return;

            try
            {
                if (InvokeRequired)
                    BeginInvoke(action);
                else
                    action();
            }
            catch (ObjectDisposedException)
            {
                // Форма закрылась между проверкой и вызовом — это нормально.
            }
            catch (InvalidOperationException)
            {
                // Handle ещё не создан/уже уничтожен.
            }
        }

        // Обработчик двойного щелчка по строке в DataGridView
        private void DataGridViewResults_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Проверяем, что щелкнули по допустимой строке (не по заголовку)
            if (e.RowIndex < 0 || e.RowIndex >= dataGridViewResults.Rows.Count)
                return;

            var selectedDevice = dataGridViewResults.Rows[e.RowIndex].DataBoundItem as NetworkScanResult;
            if (selectedDevice == null)
                return;

            // Проверяем, что устройство онлайн
            if (selectedDevice.IsOnline)
            {
                ShowAddDeviceDialog(selectedDevice);
            }
            else
            {
                MessageBox.Show("Устройство недоступно и не может быть добавлено", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // Обработчик изменения выделения в DataGridView
        private void DataGridViewResults_SelectionChanged(object sender, EventArgs e)
        {
            // Активируем кнопку "Добавить выбранное" только если есть выделенные строки
            btnAddSelected.Enabled = dataGridViewResults.SelectedRows.Count > 0;
        }

        // Обработчик кнопки "Добавить выбранное устройство"
        private void BtnAddSelected_Click(object sender, EventArgs e)
        {
            if (dataGridViewResults.SelectedRows.Count > 0)
            {
                var selectedRow = dataGridViewResults.SelectedRows[0];
                var selectedDevice = selectedRow.DataBoundItem as NetworkScanResult;

                if (selectedDevice == null)
                    return;

                // Проверяем, что устройство онлайн
                if (selectedDevice.IsOnline)
                {
                    ShowAddDeviceDialog(selectedDevice);
                }
                else
                {
                    MessageBox.Show("Устройство недоступно и не может быть добавлено", "Информация",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                MessageBox.Show("Выберите устройство из списка", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // Метод для отображения диалога добавления устройства
        private void ShowAddDeviceDialog(NetworkScanResult device)
        {
            // Создаем форму добавления устройства
            using (var addForm = new AddDeviceForm())
            {
                // Определяем имя устройства: предпочтительно hostname, иначе IP-адрес
                string deviceName = !string.IsNullOrEmpty(device.HostName) && device.HostName != "Не определено"
                    ? device.HostName
                    : device.IPAddress;

                // Получаем иконку в зависимости от типа устройства
                string selectedIcon = GetIconFromDeviceType(device.DeviceType);

                addForm.SetDeviceInfo(deviceName, device.IPAddress, selectedIcon);

                // Показываем диалог и обрабатываем результат
                if (addForm.ShowDialog() == DialogResult.OK)
                {
                    if (mainForm == null)
                    {
                        MessageBox.Show("Не удалось добавить устройство: главная форма недоступна.",
                            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    var newDevice = new NetworkDevice
                    {
                        Name = addForm.DeviceName,
                        Address = addForm.DeviceAddress,
                        IconName = addForm.SelectedIcon,
                        SnmpCommunity = addForm.SnmpCommunity
                    };

                    // Реально добавляем устройство в мониторинг.
                    mainForm.AddDevice(newDevice);

                    MessageBox.Show($"Устройство '{newDevice.Name}' добавлено для мониторинга!", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        // Метод для получения имени иконки по типу устройства.
        // Имена должны совпадать с availableIcons в AddDeviceForm.
        private string GetIconFromDeviceType(string deviceType)
        {
            if (deviceType == "Коммутатор") return "Switch";
            if (deviceType == "Маршрутизатор") return "Router";
            if (deviceType == "Сервер" || deviceType == "Компьютер/Сервер") return "Server";
            if (deviceType == "Принтер") return "Printer";
            if (deviceType == "Телефон") return "Telephone";

            // Иконка по умолчанию
            return "Computer";
        }

        private void NetworkScannerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                scanCts?.Cancel();
                scanCts?.Dispose();
                scanCts = null;
            }
            catch
            {
                // Игнорируем ошибки отмены.
            }
        }

        // Обработчик кнопки закрытия формы
        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
