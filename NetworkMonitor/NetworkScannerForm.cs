using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace NetworkMonitor
{
    // Основная форма сканера сети
    public partial class NetworkScannerForm : Form
    {
        // Список для хранения результатов сканирования
        private List<NetworkScanResult> scanResults;

        // BindingList для привязки данных к DataGridView (автоматическое обновление UI)
        private BindingList<NetworkScanResult> bindingResults;

        // Флаг, отслеживающий выполняется ли сканирование в данный момент
        private bool isScanning = false;

        // Конструктор формы
        public NetworkScannerForm()
        {
            // Инициализация коллекций
            scanResults = new List<NetworkScanResult>();
            bindingResults = new BindingList<NetworkScanResult>(scanResults);

            // Инициализация компонентов формы (созданных в дизайнере)
            InitializeComponent();

            // Настройка DataGridView для отображения результатов
            ConfigureDataGridView();
        }

        // Обработчик события нажатия кнопки "Сканировать"
        private async void BtnScan_Click(object sender, EventArgs e)
        {
            // Если сканирование уже выполняется, выходим из метода
            if (isScanning) return;

            // Получаем и очищаем введенную подсеть
            string subnet = txtSubnet.Text.Trim();

            // Проверяем, что подсеть не пустая
            if (string.IsNullOrEmpty(subnet))
            {
                MessageBox.Show("Введите подсеть для сканирования", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Запускаем асинхронное сканирование сети
            await StartNetworkScan(subnet);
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

            // Временный список для хранения ВСЕХ результатов сканирования
            var allResults = new List<NetworkScanResult>();

            try
            {
                // Сканируем диапазон адресов
                var tasks = new List<Task>();
                int totalIps = 255;
                int completed = 0;

                for (int i = 1; i <= 255; i++)
                {
                    string ip = $"{subnet}{i}";
                    var result = new NetworkScanResult(ip);

                    // Добавляем во временный список
                    allResults.Add(result);

                    var task = Task.Run(async () =>
                    {
                        await ScanIPAddress(result);

                        completed++;
                        UpdateProgress(completed, totalIps);

                        // ОБНОВЛЕНИЕ: Добавляем в основную таблицу только если устройство онлайн
                        if (result.IsOnline)
                        {
                            // Используем Invoke для потокобезопасного доступа к UI
                            if (this.InvokeRequired)
                            {
                                this.Invoke(new Action(() =>
                                {
                                    scanResults.Add(result);
                                    bindingResults.ResetBindings();
                                }));
                            }
                            else
                            {
                                scanResults.Add(result);
                                bindingResults.ResetBindings();
                            }
                        }
                    });
                    tasks.Add(task);

                    // Ограничиваем количество одновременных задач
                    if (tasks.Count >= 50)
                    {
                        await Task.WhenAll(tasks);
                        tasks.Clear();
                        // Обновляем привязку после каждой пачки задач
                        bindingResults.ResetBindings();
                    }
                }

                // Ждем завершения оставшихся задач
                if (tasks.Count > 0)
                {
                    await Task.WhenAll(tasks);
                    bindingResults.ResetBindings();
                }

                lblStatus.Text = $"Сканирование завершено. Найдено устройств: {scanResults.Count}";
                lblStatus.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Ошибка сканирования: {ex.Message}";
                lblStatus.ForeColor = Color.Red;
            }
            finally
            {
                isScanning = false;
                btnScan.Enabled = true;
                btnScan.Text = "Начать сканирование";
                progressBar.Visible = false;
            }
        }

        // Метод сканирования одного IP-адреса
        private async Task ScanIPAddress(NetworkScanResult result)
        {
            try
            {
                // Используем Ping для проверки доступности устройства
                using (var ping = new Ping())
                {
                    // Отправляем ping-запрос с таймаутом 1 секунда
                    var reply = await ping.SendPingAsync(result.IPAddress, 1000);

                    // Если устройство ответило на ping
                    if (reply.Status == IPStatus.Success)
                    {
                        result.IsOnline = true;
                        result.ResponseTime = reply.RoundtripTime; // Время ответа в мс
                        result.Status = "Доступен";

                        // Пытаемся получить имя хоста (DNS-имя)
                        //bool hostNameResolved = false;
                        try
                        {
                            // Асинхронное получение информации о хосте
                            var hostEntry = await Task<IPHostEntry>.Factory.FromAsync(
                                Dns.BeginGetHostEntry, Dns.EndGetHostEntry, result.IPAddress, null);

                            // Проверяем, что имя хоста получено и не равно IP-адресу
                            if (!string.IsNullOrEmpty(hostEntry.HostName) && hostEntry.HostName != result.IPAddress)
                            {
                                result.HostName = hostEntry.HostName;
                                //hostNameResolved = true;
                            }
                            else
                            {
                                result.HostName = "Не определено";
                            }
                        }
                        catch
                        {
                            // Если не удалось разрешить имя хоста
                            result.HostName = "Не определено";
                        }

                        // Получаем MAC-адрес                        
                       
                        result.MacAddress = await GetMacAddress(result.IPAddress);                       

                        // Определяем тип устройства на основе доступной информации
                        result.DeviceType = DetermineDeviceType(result.IPAddress, result.HostName, result.MacAddress, result.ResponseTime);
                    }
                    else
                    {
                        // Если устройство не ответило на ping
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
        private Task<string> GetMacAddress(string ipAddress)
        {
            return Task.Run(() =>
            {
                try
                {
                    using (var ping = new Ping())
                    {
                        PingReply reply = ping.Send(ipAddress, 2000);
                        if (reply?.Status != IPStatus.Success)
                            return "Не доступен";
                    }

                    System.Diagnostics.Process process = new System.Diagnostics.Process();
                    process.StartInfo.FileName = "arp";
                    process.StartInfo.Arguments = $"-a {ipAddress}";
                    process.StartInfo.UseShellExecute = false;
                    process.StartInfo.RedirectStandardOutput = true;
                    process.StartInfo.CreateNoWindow = true;
                    process.Start();

                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    string[] lines = output.Split('\n');
                    foreach (string line in lines)
                    {
                        if (line.Contains(ipAddress))
                        {
                            string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                            foreach (string part in parts)
                            {
                                if (part.Length == 17 && (part.Contains("-") || part.Contains(":")))
                                    return part.ToUpper();
                            }
                        }
                    }

                    return "Не доступен";
                }
                catch
                {
                    return "Ошибка получения";
                }
            });
        }

        // Метод для определения типа устройства на основе доступной информации
        private string DetermineDeviceType(string ipAddress, string hostName, string macAddress, long responseTime)
        {
            // Если имя хоста определено, пробуем определить тип устройства по ключевым словам в имени
            if (!string.IsNullOrEmpty(hostName) && hostName != "Не определено")
            {
                string hostNameLower = hostName.ToLower(); // Приводим к нижнему регистру для сравнения

                // Проверяем наличие ключевых слов в имени хоста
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

            // 1. По времени ответа (Ping) - сетевое оборудование обычно отвечает быстрее
            if (responseTime < 1)
                return "Сетевое оборудование"; // Очень быстрый ответ - вероятно сетевое устройство
            else if (responseTime < 10)
                return "Компьютер/Сервер"; // Быстрый ответ
            else if (responseTime < 100)
                return "Периферия"; // Средний ответ
            else
                return "Медленное устройство"; // Медленный ответ
        }

        // Метод для обновления прогресса сканирования в UI
        private void UpdateProgress(int completed, int total)
        {
            // Проверяем, нужно ли вызывать метод в UI-потоке
            if (this.InvokeRequired)
            {
                // Если вызываем из другого потока, используем Invoke для безопасного доступа к UI
                this.Invoke(new Action<int, int>(UpdateProgress), completed, total);
                return;
            }

            // Вычисляем процент выполнения
            int progress = (int)((double)completed / total * 100);

            // Обновляем элементы управления
            progressBar.Value = progress;
            lblStatus.Text = $"Сканирование... {completed}/{total} ({progress}%)";
        }

        // Обработчик двойного щелчка по строке в DataGridView
        private void DataGridViewResults_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Проверяем, что щелкнули по допустимой строке (не по заголовку)
            if (e.RowIndex >= 0 && e.RowIndex < scanResults.Count)
            {
                var selectedDevice = scanResults[e.RowIndex];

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

                // Проверяем, что индекс строки корректен
                if (selectedRow.Index < scanResults.Count)
                {
                    var selectedDevice = scanResults[selectedRow.Index];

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

                // Используем публичный метод для установки значений в форме
                addForm.SetDeviceInfo(deviceName, device.IPAddress, selectedIcon);

                // Показываем диалог и обрабатываем результат
                if (addForm.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("Устройство добавлено для мониторинга!", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        // Метод для получения имени иконки по типу устройства
        private string GetIconFromDeviceType(string deviceType)
        {
            // Сопоставляем типы устройств с именами иконок
            if (deviceType == "Коммутатор") return "Switch";
            if (deviceType == "Маршрутизатор") return "Маршрутизатор";
            if (deviceType == "Точка доступа") return "Точка доступа";
            if (deviceType == "Сервер") return "Сервер";
            if (deviceType == "Принтер") return "Принтер";
            if (deviceType == "Камера") return "Камера";
            if (deviceType == "Телефон") return "Телефон";

            // Иконка по умолчанию
            return "Компьютер";
        }

        // Вспомогательный метод для установки значений в форме через reflection
        // (скорее всего устаревший, так как теперь используется публичный метод SetDeviceInfo)
        private void SetFormValue(AddDeviceForm form, string fieldName, string value)
        {
            var field = typeof(AddDeviceForm).GetField(fieldName,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(form, value);
            }
        }

        // Обработчик кнопки закрытия формы
        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}