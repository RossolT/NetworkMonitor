using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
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
        private List<int> portNumbers;
        private int totalPorts;
        private Dictionary<int, PortTrafficData> portTrafficHistory;
        private DateTime lastUpdateTime;
        private readonly SemaphoreSlim refreshLock = new SemaphoreSlim(1, 1);
        private CancellationTokenSource cts = new CancellationTokenSource();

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

        /// <summary>
        /// Плитка порта со скруглёнными углами и цветной рамкой.
        /// </summary>
        private class PortTile : Panel
        {
            private const int CornerRadius = 7;

            public Color BorderColor { get; set; }

            public PortTile()
            {
                BorderColor = Color.FromArgb(215, 225, 236);
                SetStyle(ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint |
                         ControlStyles.ResizeRedraw, true);
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                ApplyRoundedRegion();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using (GraphicsPath path = CreateRoundedPath(
                    new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius))
                using (Pen pen = new Pen(BorderColor))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }

            private void ApplyRoundedRegion()
            {
                if (Width <= 0 || Height <= 0)
                    return;

                using (GraphicsPath path = CreateRoundedPath(
                    new Rectangle(0, 0, Width, Height), CornerRadius))
                {
                    Region oldRegion = Region;
                    Region = new Region(path);
                    if (oldRegion != null)
                        oldRegion.Dispose();
                }
            }

            private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
            {
                int diameter = radius * 2;
                GraphicsPath path = new GraphicsPath();

                path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
                path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();

                return path;
            }
        }

        public SwitchPanelForm(string switchAddress, string switchName = "", string community = "public")
        {
            this.switchAddress = switchAddress;
            this.switchName = string.IsNullOrEmpty(switchName) ? switchAddress : switchName;
            this.communityString = community;
            this.ports = new List<SwitchPort>();
            this.portNumbers = new List<int>();
            this.totalPorts = 0;
            this.portTrafficHistory = new Dictionary<int, PortTrafficData>();
            this.lastUpdateTime = DateTime.Now;

            InitializeComponent();
            ThemeManager.StyleSecondaryButton(btnRefresh);
            ThemeManager.StyleSecondaryButton(btnClose);
            UpdateTitleLabels();

            // Инициализацию выполняем после появления формы, а не в конструкторе:
            // так окно успевает создаться, а исключения не теряются в async void.
            this.Shown += async (s, e) =>
            {
                try
                {
                    await InitializeSwitchPanelAsync();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка инициализации панели: {ex.Message}");
                }
            };
        }

        private void UpdateTitleLabels()
        {
            lblTitle.Text = $"Коммутатор: {switchName}";
            lblAddress.Text = $"Адрес: {switchAddress}";
            if (totalPorts > 0)
                lblAddress.Text += $" | Портов: {totalPorts}";
        }

        private async Task InitializeSwitchPanelAsync()
        {
            try
            {
                ShowLoadingMessage("Получение информации о коммутаторе...");

                // Получаем реальное имя коммутатора
                var realName = await SNMPHelper.GetSystemNameAsync(switchAddress, communityString);
                if (!string.IsNullOrEmpty(realName) && realName != switchAddress)
                {
                    switchName = realName;
                    this.Text = $"Панель коммутатора: {switchName}";
                }

                // Реальные номера интерфейсов (ifIndex), а не 1..N:
                // ifIndex может быть непоследовательным и включать VLAN/loopback.
                var descriptionsTask = SNMPHelper.GetPortDescriptionsAsync(switchAddress, communityString);
                var typesTask = SNMPHelper.GetPortTypesAsync(switchAddress, communityString);
                await Task.WhenAll(descriptionsTask, typesTask);

                var descriptions = descriptionsTask.Result;
                var types = typesTask.Result;

                // Оставляем только физические Ethernet-интерфейсы (ifType = 6).
                // Коммутаторы дополнительно отдают VLAN-интерфейсы и интерфейс
                // управления с большими ifIndex (например, 1024 и 5121) —
                // это не порты, и в панели они не нужны.
                var physicalPorts = descriptions.Keys
                    .Where(n => !types.ContainsKey(n) || types[n] == 6)
                    .OrderBy(n => n)
                    .Take(48)
                    .ToList();

                if (physicalPorts.Count == 0)
                    physicalPorts = descriptions.Keys.OrderBy(n => n).Take(48).ToList();

                portNumbers = physicalPorts;

                if (portNumbers.Count == 0)
                {
                    int portCount = await SNMPHelper.GetPortCountAsync(switchAddress, communityString);
                    portNumbers = Enumerable.Range(1, Math.Max(1, portCount)).ToList();
                }

                totalPorts = portNumbers.Count;
                UpdateTitleLabels();
                CreatePorts();

                // Первоначальное обновление с получением начальных счетчиков
                await RefreshPortsStatus(true);

                SafeStartTimer();
            }
            catch (Exception ex)
            {
                if (IsDisposed)
                    return;

                lblStatus.Text = "Статус: нет данных SNMP";
                lblStatus.ForeColor = ThemeManager.Red;

                // НЕ подменяем реальные данные случайной эмуляцией.
                // Создаём пустые плитки, чтобы окно не выглядело сломанным.
                if (ports.Count == 0)
                {
                    portNumbers = Enumerable.Range(1, 24).ToList();
                    totalPorts = portNumbers.Count;
                    UpdateTitleLabels();
                    CreatePorts();
                    InitializeTrafficHistory();
                    UpdatePortsDisplay();
                }

                // Таймер не запускаем: иначе при недоступном коммутаторе
                // SNMP-запросы с таймаутом будут идти каждые 5 секунд.
                // Пользователь может обновить данные вручную кнопкой.
                MessageBox.Show(
                    $"Не удалось получить данные по SNMP: {ex.Message}\n\n" +
                    "Панель покажет последние известные значения. Проверьте доступность " +
                    "коммутатора, community string и настройки SNMP.",
                    "Предупреждение", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            footerSeparator.Visible = false;
            btnRefresh.Visible = false;
            btnClose.Visible = false;

            var lblLoading = new Label();
            lblLoading.Text = message;
            lblLoading.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblLoading.ForeColor = ThemeManager.Text2;
            lblLoading.Location = new Point(28, 160);
            lblLoading.Size = new Size(Math.Max(1, ClientSize.Width - 56), 30);
            lblLoading.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            lblLoading.TextAlign = ContentAlignment.MiddleCenter;
            lblLoading.Name = "lblLoading";
            this.Controls.Add(lblLoading);

            var progressBar = new ProgressBar();
            progressBar.Location = new Point(28, 200);
            progressBar.Size = new Size(Math.Max(1, ClientSize.Width - 56), 10);
            progressBar.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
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
            footerSeparator.Visible = true;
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

            const int padding = 12;
            const int gap = 6;

            var numbers = portNumbers != null && portNumbers.Count > 0
                ? portNumbers
                : Enumerable.Range(1, Math.Max(1, totalPorts)).ToList();

            int columns = Math.Max(1, (numbers.Count + 1) / 2);
            int availableWidth = portsContainer.ClientSize.Width - padding * 2
                - (columns - 1) * gap;
            int portSize = Math.Max(45, Math.Min(58, availableWidth / columns));

            int totalWidth = columns * portSize + (columns - 1) * gap;
            int totalHeight = portSize * 2 + gap;
            int startX = Math.Max(padding,
                (portsContainer.ClientSize.Width - totalWidth) / 2);
            int startY = Math.Max(padding,
                (portsContainer.ClientSize.Height - totalHeight) / 2);

            for (int i = 0; i < numbers.Count; i++)
            {
                int portNumber = numbers[i];
                int pairNumber = i / 2;
                int positionInPair = i % 2;

                int x = startX + (pairNumber * (portSize + gap));
                int y = startY + (positionInPair * (portSize + gap));

                CreatePortControl(portNumber, x, y, portSize);
            }

            HideLoadingMessage();
        }

        private void CreatePortControl(int portNumber, int x, int y, int size)
        {
            var portPanel = new PortTile();
            portPanel.Location = new Point(x, y);
            portPanel.Size = new Size(size, size);
            portPanel.BackColor = Color.White;
            portPanel.BorderColor = Color.FromArgb(219, 227, 236);
            portPanel.Tag = portNumber;
            portPanel.Cursor = Cursors.Hand;

            // Номер порта (центрированный)
            var lblPortNumber = new Label();
            lblPortNumber.Name = "lblPortNumber";
            lblPortNumber.Text = portNumber.ToString();
            lblPortNumber.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblPortNumber.ForeColor = ThemeManager.Faint;
            lblPortNumber.BackColor = Color.Transparent;
            lblPortNumber.Location = new Point(0, 5);
            lblPortNumber.Size = new Size(size, 13);
            lblPortNumber.TextAlign = ContentAlignment.MiddleCenter;
            portPanel.Controls.Add(lblPortNumber);

            // Индикатор статуса (круглый)
            var statusIndicator = new Panel();
            statusIndicator.Name = "statusIndicator";
            statusIndicator.Location = new Point(size - 14, 7);
            statusIndicator.Size = new Size(8, 8);
            statusIndicator.BackColor = ThemeManager.Red;
            statusIndicator.Tag = portNumber;
            using (GraphicsPath dotPath = new GraphicsPath())
            {
                dotPath.AddEllipse(0, 0, statusIndicator.Width, statusIndicator.Height);
                statusIndicator.Region = new Region(dotPath);
            }
            portPanel.Controls.Add(statusIndicator);

            // Скорость (уменьшенный шрифт)
            var lblSpeed = new Label();
            lblSpeed.Name = "lblSpeed";
            lblSpeed.Text = "Down";
            lblSpeed.Font = new Font("Segoe UI", 6.5f);
            lblSpeed.ForeColor = Color.FromArgb(148, 163, 184);
            lblSpeed.BackColor = Color.Transparent;
            lblSpeed.Location = new Point(2, size - 29);
            lblSpeed.Size = new Size(size - 4, 11);
            lblSpeed.TextAlign = ContentAlignment.MiddleCenter;
            lblSpeed.Tag = portNumber;
            portPanel.Controls.Add(lblSpeed);

            // Загрузка порта (уменьшенный шрифт)
            var lblUsage = new Label();
            lblUsage.Name = "lblUsage";
            lblUsage.Text = "0 %";
            lblUsage.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            lblUsage.ForeColor = Color.FromArgb(148, 163, 184);
            lblUsage.BackColor = Color.Transparent;
            lblUsage.Location = new Point(2, size - 17);
            lblUsage.Size = new Size(size - 4, 13);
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
            // Не допускаем наложения обновлений: одно SNMP-обновление может
            // занимать дольше, чем интервал таймера.
            if (!await refreshLock.WaitAsync(0))
                return;

            try
            {
                lblStatus.Text = "Статус: Обновление...";
                lblStatus.ForeColor = ThemeManager.Amber;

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

                if (IsDisposed)
                    return;

                UpdatePortsDisplay();

                lblStatus.Text = $"Статус: Данные обновлены ({DateTime.Now:HH:mm:ss})";
                lblStatus.ForeColor = ThemeManager.Accent;
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    lblStatus.Text = $"Статус: Ошибка обновления ({DateTime.Now:HH:mm:ss})";
                    lblStatus.ForeColor = ThemeManager.Red;
                }

                // НЕ подменяем реальные данные эмуляцией. Оставляем последние
                // известные значения и явно показываем ошибку.
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления: {ex.Message}");
            }
            finally
            {
                refreshLock.Release();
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

                var descriptions = await descriptionsTask;
                var statuses = await statusesTask;
                var speeds = await speedsTask;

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

                    bool hasCounterData = inOctets.ContainsKey(port.PortNumber) ||
                                          outOctets.ContainsKey(port.PortNumber);

                    if (port.IsUp && hasCounterData)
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
                                    // Учитываем переполнение 32-битных счётчиков,
                                    // чтобы не терять интервал при wrap-around.
                                    long inDelta = ComputeCounterDelta(history.LastInOctets, currentInOctets);
                                    if (inDelta >= 0)
                                    {
                                        double inBits = inDelta * 8;
                                        history.InUsagePercent = Math.Min(100, (inBits / maxPossibleBits) * 100);
                                    }
                                    else
                                    {
                                        // Счетчик сбросился, игнорируем этот интервал
                                        history.InUsagePercent = 0;
                                    }

                                    long outDelta = ComputeCounterDelta(history.LastOutOctets, currentOutOctets);
                                    if (outDelta >= 0)
                                    {
                                        double outBits = outDelta * 8;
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
                // Не эмулируем трафик: показываем ошибку в статусе,
                // последние значения остаются как есть.
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления загрузки: {ex.Message}");
            }
        }

        /// <summary>
        /// Разница счётчиков с учётом переполнения 32-битного счётчика.
        /// Возвращает -1, если счётчик сбросился (устройство перезагрузилось).
        /// </summary>
        private static long ComputeCounterDelta(long previous, long current)
        {
            if (current >= previous)
                return current - previous;

            // Переполнение 32-битного Counter32: значение было около 2^32,
            // стало около нуля.
            if (previous <= uint.MaxValue && current < 0x10000000L)
                return (uint.MaxValue - previous) + current + 1;

            return -1;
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

                        // Цвет фона и рамки в зависимости от загрузки
                        Color background;
                        Color border;
                        if (!port.IsUp)
                        {
                            background = Color.White;
                            border = Color.FromArgb(219, 227, 236);
                        }
                        else if (totalUsage > 80)
                        {
                            background = Color.FromArgb(255, 225, 225);
                            border = Color.FromArgb(240, 182, 182);
                        }
                        else if (totalUsage > 50)
                        {
                            background = Color.FromArgb(255, 244, 214);
                            border = Color.FromArgb(238, 214, 154);
                        }
                        else
                        {
                            background = Color.FromArgb(220, 247, 230);
                            border = Color.FromArgb(183, 230, 201);
                        }

                        portPanel.BackColor = background;
                        PortTile tile = portPanel as PortTile;
                        if (tile != null)
                        {
                            tile.BorderColor = border;
                            tile.Invalidate();
                        }

                        // Номер порта
                        var lblPortNumber = portPanel.Controls.Find("lblPortNumber", false)
                            .OfType<Label>().FirstOrDefault();
                        if (lblPortNumber != null)
                            lblPortNumber.ForeColor = port.IsUp
                                ? Color.FromArgb(37, 50, 68)
                                : ThemeManager.Faint;

                        // Обновляем индикатор статуса
                        var statusIndicator = portPanel.Controls.Find("statusIndicator", false)
                            .OfType<Panel>().FirstOrDefault();
                        if (statusIndicator != null)
                            statusIndicator.BackColor = port.IsUp
                                ? Color.FromArgb(34, 197, 94)
                                : ThemeManager.Red;

                        // Обновляем скорость
                        var lblSpeed = portPanel.Controls.Find("lblSpeed", false)
                            .OfType<Label>().FirstOrDefault();
                        if (lblSpeed != null)
                        {
                            lblSpeed.Text = port.IsUp ? $"{port.SpeedMbps} M" : "Down";
                            lblSpeed.ForeColor = port.IsUp
                                ? Color.FromArgb(75, 91, 110)
                                : Color.FromArgb(148, 163, 184);
                        }

                        // Обновляем загрузку
                        var lblUsage = portPanel.Controls.Find("lblUsage", false)
                            .OfType<Label>().FirstOrDefault();
                        if (lblUsage != null)
                        {
                            lblUsage.Text = port.IsUp ? $"{totalUsage:F1} %" : "0 %";
                            lblUsage.ForeColor = !port.IsUp
                                ? Color.FromArgb(148, 163, 184)
                                : totalUsage > 80
                                    ? Color.FromArgb(180, 35, 35)
                                    : Color.FromArgb(51, 65, 85);
                        }
                    }
                }
            }
        }

        private async void RefreshTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                await RefreshPortsStatus();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка таймера обновления: {ex.Message}");
            }
        }

        private async void BtnRefresh_Click(object sender, EventArgs e)
        {
            try
            {
                await RefreshPortsStatus();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления: {ex.Message}");
            }
        }

        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void SwitchPanelForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                if (refreshTimer != null)
                {
                    refreshTimer.Stop();
                    refreshTimer.Dispose();
                    refreshTimer = null;
                }

                cts.Cancel();
                cts.Dispose();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при закрытии панели: {ex.Message}");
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