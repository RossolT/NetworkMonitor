using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NetworkMonitor
{
    public partial class SwitchPanelForm : Form
    {
        private string switchAddress;
        private string switchName;
        private string communityString;
        private List<SwitchPort> ports;
        private int totalPorts;
        private Dictionary<int, PortTrafficData> portTrafficHistory;
        private DateTime lastUpdateTime;

        // Класс для хранения истории трафика порта
        private class PortTrafficData
        {
            public DateTime LastUpdate { get; set; }
            public long LastInOctets { get; set; }
            public long LastOutOctets { get; set; }
            public double InUsagePercent { get; set; }
            public double OutUsagePercent { get; set; }
            public bool IsFirstUpdate { get; set; } = true;
        }

        public SwitchPanelForm(string switchAddress, string switchName = "", string community = "public")
        {
            this.switchAddress = switchAddress;
            this.switchName = string.IsNullOrEmpty(switchName) ? switchAddress : switchName;
            this.communityString = community;
            this.ports = new List<SwitchPort>();
            this.totalPorts = 0;
            this.portTrafficHistory = new Dictionary<int, PortTrafficData>();
            this.lastUpdateTime = DateTime.Now;

            InitializeComponent();
            InitializeFormSettings();
            _ = InitializeSwitchPanelAsync();
        }

        private void InitializeFormSettings()
        {
            this.Text = $"Панель коммутатора: {switchName}";
            UpdateTitleLabels();
        }

        private void UpdateTitleLabels()
        {
            lblTitle.Text = $"Коммутатор: {switchName}";
            lblAddress.Text = $"Адрес: {switchAddress}";
        }

        private async Task InitializeSwitchPanelAsync()
        {
            try
            {
                ShowLoadingMessage("Получение информации о коммутаторе...");

                // Получаем реальное количество портов
                totalPorts = await SNMPHelper.GetPortCountAsync(switchAddress, communityString);

                // Получаем реальное имя коммутатора
                var realName = await SNMPHelper.GetSystemNameAsync(switchAddress, communityString);
                if (!string.IsNullOrEmpty(realName) && realName != switchAddress)
                {
                    switchName = realName;
                    this.Text = $"Панель коммутатора: {switchName}";
                    UpdateTitleLabels();
                }

                CreatePorts();

                // Первоначальное обновление с получением начальных счетчиков
                await RefreshPortsStatus(true);

                // Безопасный запуск таймера
                SafeStartTimer();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации: {ex.Message}\nИспользуется режим эмуляции.", "Предупреждение",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);

                // Режим эмуляции
                totalPorts = 24;
                UpdateTitleLabels();
                CreatePorts();
                await RefreshPortsStatus(true);

                // Безопасный запуск таймера в режиме эмуляции
                SafeStartTimer();
            }
        }

        private void ShowLoadingMessage(string message)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<string>(ShowLoadingMessage), message);
                return;
            }

            // Скрываем основные элементы
            lblTitle.Visible = false;
            lblAddress.Visible = false;
            lblStatus.Visible = false;
            portsContainer.Visible = false;
            btnRefresh.Visible = false;
            btnClose.Visible = false;

            var lblLoading = new Label();
            lblLoading.Text = message;
            lblLoading.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblLoading.ForeColor = Color.FromArgb(44, 62, 80);
            lblLoading.Location = new Point(50, 50);
            lblLoading.Size = new Size(400, 30);
            lblLoading.TextAlign = ContentAlignment.MiddleLeft;
            lblLoading.Name = "lblLoading";
            this.Controls.Add(lblLoading);

            var progressBar = new ProgressBar();
            progressBar.Location = new Point(50, 90);
            progressBar.Size = new Size(400, 20);
            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.Name = "progressBar";
            this.Controls.Add(progressBar);

            this.Refresh();
        }

        private void HideLoadingMessage()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(HideLoadingMessage));
                return;
            }

            // Убираем элементы загрузки
            var loadingLabel = this.Controls.Find("lblLoading", false).FirstOrDefault();
            var progressBar = this.Controls.Find("progressBar", false).FirstOrDefault();

            if (loadingLabel != null)
            {
                this.Controls.Remove(loadingLabel);
                loadingLabel.Dispose();
            }

            if (progressBar != null)
            {
                this.Controls.Remove(progressBar);
                progressBar.Dispose();
            }

            // Показываем основные элементы
            lblTitle.Visible = true;
            lblAddress.Visible = true;
            lblStatus.Visible = true;
            portsContainer.Visible = true;
            btnRefresh.Visible = true;
            btnClose.Visible = true;
        }

        private void CreatePorts()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(CreatePorts));
                return;
            }

            ports.Clear();
            portsContainer.Controls.Clear();

            int portSize = 45;
            int horizontalSpacing = 5;
            int verticalSpacing = 5;
            int startX = 10;
            int startY = 10;

            for (int i = 0; i < totalPorts; i++)
            {
                int portNumber = i + 1;
                int pairNumber = (portNumber - 1) / 2;
                int positionInPair = (portNumber - 1) % 2;

                int x = startX + (pairNumber * (portSize + horizontalSpacing));
                int y = startY + (positionInPair * (portSize + verticalSpacing));

                CreatePortControl(portNumber, x, y, portSize);
            }

            HideLoadingMessage();
        }

        private void CreatePortControl(int portNumber, int x, int y, int size)
        {
            var portPanel = new Panel();
            portPanel.Location = new Point(x, y);
            portPanel.Size = new Size(size, size);
            portPanel.BackColor = Color.White;
            portPanel.BorderStyle = BorderStyle.FixedSingle;
            portPanel.Tag = portNumber;
            portPanel.Cursor = Cursors.Hand;

            // Номер порта (центрированный)
            var lblPortNumber = new Label();
            lblPortNumber.Text = portNumber.ToString();
            lblPortNumber.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            lblPortNumber.ForeColor = Color.Black;
            lblPortNumber.Location = new Point(0, 2);
            lblPortNumber.Size = new Size(size, 12);
            lblPortNumber.TextAlign = ContentAlignment.MiddleCenter;
            portPanel.Controls.Add(lblPortNumber);

            // Индикатор статуса (уменьшенный)
            var statusIndicator = new Panel();
            statusIndicator.Location = new Point(size - 12, 2);
            statusIndicator.Size = new Size(8, 8);
            statusIndicator.BackColor = Color.LimeGreen;
            statusIndicator.BorderStyle = BorderStyle.FixedSingle;
            statusIndicator.Tag = portNumber;
            portPanel.Controls.Add(statusIndicator);

            // Скорость (уменьшенный шрифт)
            var lblSpeed = new Label();
            lblSpeed.Text = "Down";
            lblSpeed.Font = new Font("Segoe UI", 6f);
            lblSpeed.ForeColor = Color.Gray;
            lblSpeed.Location = new Point(2, 15);
            lblSpeed.Size = new Size(size - 4, 10);
            lblSpeed.TextAlign = ContentAlignment.MiddleCenter;
            lblSpeed.Tag = portNumber;
            portPanel.Controls.Add(lblSpeed);

            // Загрузка порта (уменьшенный шрифт)
            var lblUsage = new Label();
            lblUsage.Text = "0 %";
            lblUsage.Font = new Font("Segoe UI", 7f);
            lblUsage.ForeColor = Color.Black;
            lblUsage.Location = new Point(2, 26);
            lblUsage.Size = new Size(size - 4, 15);
            lblUsage.TextAlign = ContentAlignment.MiddleCenter;
            lblUsage.Tag = portNumber;
            portPanel.Controls.Add(lblUsage);

            // Двойной клик для информации
            portPanel.MouseDoubleClick += PortPanel_MouseDoubleClick;

            // Для дочерних элементов отключаем обработку событий мыши
            lblPortNumber.MouseDoubleClick += PortPanel_MouseDoubleClick;
            statusIndicator.MouseDoubleClick += PortPanel_MouseDoubleClick;
            lblSpeed.MouseDoubleClick += PortPanel_MouseDoubleClick;
            lblUsage.MouseDoubleClick += PortPanel_MouseDoubleClick;

            portsContainer.Controls.Add(portPanel);

            // Добавляем в коллекцию портов
            ports.Add(new SwitchPort
            {
                PortNumber = portNumber,
                PortName = $"Port {portNumber}",
                IsUp = false,
                SpeedMbps = 0
            });
        }

        private void InitializeTrafficHistory()
        {
            portTrafficHistory.Clear();
            foreach (var port in ports)
            {
                portTrafficHistory[port.PortNumber] = new PortTrafficData
                {
                    LastUpdate = DateTime.Now,
                    LastInOctets = 0,
                    LastOutOctets = 0,
                    InUsagePercent = 0,
                    OutUsagePercent = 0,
                    IsFirstUpdate = true
                };
            }
            lastUpdateTime = DateTime.Now;
        }

        private void SafeStartTimer()
        {
            try
            {
                if (refreshTimer != null && !refreshTimer.Enabled)
                {
                    refreshTimer.Interval = 5000; // 5 секунд для накопления трафика
                    refreshTimer.Start();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка запуска таймера: {ex.Message}");
            }
        }

        private async Task RefreshPortsStatus(bool isInitial = false)
        {
            try
            {
                lblStatus.Text = "Статус: Обновление...";
                lblStatus.ForeColor = Color.Blue;

                if (isInitial)
                {
                    // Первоначальное получение данных
                    await GetRealPortsData();
                    InitializeTrafficHistory();
                }
                else
                {
                    // Последующие обновления с расчетом загрузки
                    await GetRealPortsData();
                    await UpdatePortUsage();
                }

                UpdatePortsDisplay();

                lblStatus.Text = $"Статус: Данные обновлены ({DateTime.Now:HH:mm:ss})";
                lblStatus.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Статус: Ошибка обновления ({DateTime.Now:HH:mm:ss})";
                lblStatus.ForeColor = Color.Red;

                // Режим эмуляции при ошибке
                if (isInitial)
                {
                    await SimulatePortsData();
                    InitializeTrafficHistory();
                }
                else
                {
                    await SimulatePortsData();
                    await UpdatePortUsage();
                }
                UpdatePortsDisplay();

                System.Diagnostics.Debug.WriteLine($"Ошибка обновления: {ex.Message}");
            }
        }

        private async Task GetRealPortsData()
        {
            try
            {
                // Получаем данные параллельно для ускорения
                var descriptionsTask = SNMPHelper.GetPortDescriptionsAsync(switchAddress, communityString);
                var statusesTask = SNMPHelper.GetPortStatusesAsync(switchAddress, communityString);
                var speedsTask = SNMPHelper.GetPortSpeedsAsync(switchAddress, communityString);

                await Task.WhenAll(descriptionsTask, statusesTask, speedsTask);

                var descriptions = descriptionsTask.Result;
                var statuses = statusesTask.Result;
                var speeds = speedsTask.Result;

                foreach (var port in ports)
                {
                    // Обновляем описание порта
                    if (descriptions.TryGetValue(port.PortNumber, out string description))
                    {
                        port.PortName = description;
                    }

                    // Обновляем статус порта
                    if (statuses.TryGetValue(port.PortNumber, out bool isUp))
                    {
                        port.IsUp = isUp;
                    }

                    // Обновляем скорость порта
                    if (speeds.TryGetValue(port.PortNumber, out int speed))
                    {
                        port.SpeedMbps = speed;
                    }
                    else
                    {
                        port.SpeedMbps = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка получения SNMP данных: {ex.Message}");
            }
        }

        private async Task UpdatePortUsage()
        {
            try
            {
                var currentTime = DateTime.Now;

                // Получаем текущие счетчики трафика
                var inOctets = await SNMPHelper.GetPortInOctetsAsync(switchAddress, communityString);
                var outOctets = await SNMPHelper.GetPortOutOctetsAsync(switchAddress, communityString);

                foreach (var port in ports)
                {
                    if (!portTrafficHistory.ContainsKey(port.PortNumber))
                    {
                        portTrafficHistory[port.PortNumber] = new PortTrafficData
                        {
                            IsFirstUpdate = true
                        };
                    }

                    var history = portTrafficHistory[port.PortNumber];

                    // Получаем текущие значения счетчиков
                    long currentInOctets = 0;
                    long currentOutOctets = 0;

                    inOctets.TryGetValue(port.PortNumber, out currentInOctets);
                    outOctets.TryGetValue(port.PortNumber, out currentOutOctets);

                    if (port.IsUp && currentInOctets > 0 && currentOutOctets > 0)
                    {
                        if (!history.IsFirstUpdate && history.LastUpdate > DateTime.MinValue)
                        {
                            var timeDiff = (currentTime - history.LastUpdate).TotalSeconds;

                            if (timeDiff > 0 && port.SpeedMbps > 0)
                            {
                                // Рассчитываем загрузку только если есть предыдущие данные и прошло достаточно времени
                                double maxPossibleBits = port.SpeedMbps * 1000000 * timeDiff; // Максимально возможный трафик за период

                                if (maxPossibleBits > 0)
                                {
                                    // Проверяем, что счетчики не сбросились
                                    if (currentInOctets >= history.LastInOctets)
                                    {
                                        double inBits = (currentInOctets - history.LastInOctets) * 8;
                                        history.InUsagePercent = Math.Min(100, (inBits / maxPossibleBits) * 100);
                                    }
                                    else
                                    {
                                        // Счетчик сбросился, игнорируем этот интервал
                                        history.InUsagePercent = 0;
                                    }

                                    if (currentOutOctets >= history.LastOutOctets)
                                    {
                                        double outBits = (currentOutOctets - history.LastOutOctets) * 8;
                                        history.OutUsagePercent = Math.Min(100, (outBits / maxPossibleBits) * 100);
                                    }
                                    else
                                    {
                                        // Счетчик сбросился, игнорируем этот интервал
                                        history.OutUsagePercent = 0;
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Первое обновление - просто сохраняем данные без расчета
                            history.InUsagePercent = 0;
                            history.OutUsagePercent = 0;
                            history.IsFirstUpdate = false;
                        }

                        // Обновляем историю
                        history.LastInOctets = currentInOctets;
                        history.LastOutOctets = currentOutOctets;
                        history.LastUpdate = currentTime;
                    }
                    else
                    {
                        // Сбрасываем статистику для отключенных портов или при ошибках
                        history.InUsagePercent = 0;
                        history.OutUsagePercent = 0;
                        history.IsFirstUpdate = true;
                    }
                }

                lastUpdateTime = currentTime;
            }
            catch (Exception ex)
            {
                // В случае ошибки используем эмуляцию
                await SimulatePortUsage();
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления загрузки: {ex.Message}");
            }
        }

        private Task SimulatePortUsage()
        {
            return Task.Run(() =>
            {
                Random rnd = new Random();
                var currentTime = DateTime.Now;

                foreach (var port in ports)
                {
                    if (!portTrafficHistory.ContainsKey(port.PortNumber))
                    {
                        portTrafficHistory[port.PortNumber] = new PortTrafficData();
                    }

                    var history = portTrafficHistory[port.PortNumber];

                    if (port.IsUp)
                    {
                        // Эмуляция реалистичной загрузки
                        if (!history.IsFirstUpdate)
                        {
                            // Реалистичные значения загрузки: 0-45%
                            history.InUsagePercent = rnd.NextDouble() * 45;
                            history.OutUsagePercent = rnd.NextDouble() * 45;
                        }
                        else
                        {
                            history.InUsagePercent = 0;
                            history.OutUsagePercent = 0;
                            history.IsFirstUpdate = false;
                        }

                        // Эмуляция роста счетчиков
                        history.LastInOctets += (long)(history.InUsagePercent * 100000);
                        history.LastOutOctets += (long)(history.OutUsagePercent * 50000);
                    }
                    else
                    {
                        history.InUsagePercent = 0;
                        history.OutUsagePercent = 0;
                    }

                    history.LastUpdate = currentTime;
                }

                lastUpdateTime = currentTime;
            });
        }

        private Task SimulatePortsData()
        {
            return Task.Run(() =>
            {
                Random rnd = new Random();

                foreach (var port in ports)
                {
                    port.IsUp = rnd.Next(0, 100) > 30;

                    if (port.IsUp)
                    {
                        int[] speeds = { 100, 1000 };
                        port.SpeedMbps = speeds[rnd.Next(0, speeds.Length)];
                    }
                    else
                    {
                        port.SpeedMbps = 0;
                    }
                }
            });
        }

        private void UpdatePortsDisplay()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(UpdatePortsDisplay));
                return;
            }

            if (portsContainer == null) return;

            foreach (Control control in portsContainer.Controls)
            {
                if (control is Panel portPanel && portPanel.Tag is int portNumber)
                {
                    var port = ports.FirstOrDefault(p => p.PortNumber == portNumber);
                    if (port != null)
                    {
                        // Получаем данные о загрузке
                        double inUsage = 0;
                        double outUsage = 0;
                        double totalUsage = 0;

                        if (portTrafficHistory.TryGetValue(portNumber, out var trafficData))
                        {
                            inUsage = trafficData.InUsagePercent;
                            outUsage = trafficData.OutUsagePercent;
                            totalUsage = Math.Max(inUsage, outUsage);
                        }

                        // Цвет фона в зависимости от загрузки
                        if (!port.IsUp)
                        {
                            portPanel.BackColor = Color.White;
                        }
                        else if (totalUsage > 80)
                        {
                            portPanel.BackColor = Color.FromArgb(255, 200, 200); // Красный при высокой загрузке
                        }
                        else if (totalUsage > 50)
                        {
                            portPanel.BackColor = Color.FromArgb(255, 255, 200); // Желтый при средней загрузке
                        }
                        else
                        {
                            portPanel.BackColor = Color.FromArgb(180, 251, 180); // Зеленый при низкой загрузке
                        }

                        // Обновляем индикатор статуса
                        var statusIndicator = portPanel.Controls.OfType<Panel>().First();
                        statusIndicator.BackColor = port.IsUp ? Color.LimeGreen : Color.Red;

                        // Обновляем скорость
                        var lblSpeed = portPanel.Controls.OfType<Label>()
                            .First(l => l.Tag != null && l.Tag.Equals(portNumber) && l.Font.Size == 6f);
                        lblSpeed.Text = port.IsUp ? $"{port.SpeedMbps} M" : "Down";
                        lblSpeed.ForeColor = port.IsUp ? Color.Black : Color.Gray;

                        // Обновляем загрузку
                        var lblUsage = portPanel.Controls.OfType<Label>()
                            .First(l => l.Tag != null && l.Tag.Equals(portNumber) && l.Font.Size == 7f);
                        lblUsage.Text = port.IsUp ? $"{totalUsage:F1} %" : "0 %";
                        lblUsage.ForeColor = port.IsUp ?
                            (totalUsage > 80 ? Color.Red :
                             totalUsage > 50 ? Color.Orange : Color.Black)
                            : Color.Gray;
                    }
                }
            }
        }

        private async void RefreshTimer_Tick(object sender, EventArgs e)
        {
            await RefreshPortsStatus();
        }

        private async void BtnRefresh_Click(object sender, EventArgs e)
        {
            await RefreshPortsStatus();
        }

        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void SwitchPanelForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
                refreshTimer.Dispose();
            }
        }

        private void PortPanel_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            Control control = sender as Control;
            Panel portPanel = control as Panel ?? control.Parent as Panel;

            if (portPanel != null && portPanel.Tag is int portNumber)
            {
                var port = ports.FirstOrDefault(p => p.PortNumber == portNumber);
                if (port != null)
                {
                    // Получаем данные о загрузке
                    double inUsage = 0;
                    double outUsage = 0;
                    long inOctets = 0;
                    long outOctets = 0;

                    if (portTrafficHistory.TryGetValue(portNumber, out var trafficData))
                    {
                        inUsage = trafficData.InUsagePercent;
                        outUsage = trafficData.OutUsagePercent;
                        inOctets = trafficData.LastInOctets;
                        outOctets = trafficData.LastOutOctets;
                    }

                    string message = $"Порт: {port.PortNumber}\n" +
                                   $"Название: {port.PortName}\n" +
                                   $"Статус: {(port.IsUp ? "Up" : "Down")}\n" +
                                   $"Скорость: {port.SpeedMbps} Mbps\n" +
                                   $"Загрузка входящая: {inUsage:F2}%\n" +
                                   $"Загрузка исходящая: {outUsage:F2}%\n" +
                                   $"Общая загрузка: {Math.Max(inUsage, outUsage):F2}%\n" +
                                   $"Счетчик входящего трафика: {inOctets} octets\n" +
                                   $"Счетчик исходящего трафика: {outOctets} octets";

                    MessageBox.Show(message, $"Информация о порте {portNumber}",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
    }
}