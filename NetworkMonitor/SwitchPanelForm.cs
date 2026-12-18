using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net;
using System.Text;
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

        // Сопоставление портов с устройствами из списка мониторинга:
        // MAC-таблица коммутатора (FDB) + ARP (IP -> MAC).
        private const int UplinkMacThreshold = 8;
        private readonly IList<NetworkDevice> monitoredDevices;
        private readonly Dictionary<int, List<DevicePortBinding>> portDevices =
            new Dictionary<int, List<DevicePortBinding>>();
        private readonly Dictionary<int, int> portMacCounts = new Dictionary<int, int>();
        private readonly Dictionary<string, string> deviceMacCache =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private bool mappingBusy;
        private bool macTableAvailable;
        private int mappedDeviceCount;
        private int mappingDeviceTotal;
        private DateTime lastMappingUpdate = DateTime.MinValue;

        private class DevicePortBinding
        {
            public NetworkDevice Device { get; set; }
            public string MacAddress { get; set; }
            public int VlanId { get; set; }
        }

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
                BorderColor = ThemeManager.PortIdleBorder;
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

        public SwitchPanelForm(string switchAddress, string switchName = "", string community = "public",
            IList<NetworkDevice> monitoredDevices = null)
        {
            this.switchAddress = switchAddress;
            this.switchName = string.IsNullOrEmpty(switchName) ? switchAddress : switchName;
            this.communityString = community;
            this.monitoredDevices = monitoredDevices ?? new List<NetworkDevice>();
            this.ports = new List<SwitchPort>();
            this.portNumbers = new List<int>();
            this.totalPorts = 0;
            this.portTrafficHistory = new Dictionary<int, PortTrafficData>();
            this.lastUpdateTime = DateTime.Now;

            InitializeComponent();
            ThemeManager.ApplyDialog(this);
            ApplyThemeColors();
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

        private void ApplyThemeColors()
        {
            if (!ThemeManager.IsDark)
            {
                // Светлая тема сохраняет исходные цвета Designer-файла.
                this.BackColor = Color.FromArgb(244, 247, 251);
                lblTitle.ForeColor = Color.FromArgb(44, 62, 80);
                lblAddress.ForeColor = Color.FromArgb(52, 73, 94);
                lblMapping.ForeColor = Color.FromArgb(100, 116, 139);
                lblPortInfo.ForeColor = Color.FromArgb(75, 85, 99);
                lblStatus.ForeColor = Color.FromArgb(47, 111, 237);
                portsContainer.BackColor = Color.FromArgb(237, 241, 245);
                footerSeparator.BackColor = Color.FromArgb(226, 232, 240);
                return;
            }

            this.BackColor = ThemeManager.Background;
            lblTitle.ForeColor = ThemeManager.Text;
            lblAddress.ForeColor = ThemeManager.Text2;
            lblMapping.ForeColor = ThemeManager.Muted;
            lblPortInfo.ForeColor = ThemeManager.Text2;
            lblStatus.ForeColor = ThemeManager.Accent;
            portsContainer.BackColor = ThemeManager.Well;
            footerSeparator.BackColor = ThemeManager.Line;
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
            lblMapping.Visible = false;
            lblPortInfo.Visible = false;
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
            lblMapping.Visible = true;
            lblPortInfo.Visible = true;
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

            int portHeight = GetPortTileHeight(portSize);
            int totalWidth = columns * portSize + (columns - 1) * gap;
            int totalHeight = portHeight * 2 + gap;
            int startX = Math.Max(padding,
                (portsContainer.ClientSize.Width - totalWidth) / 2);
            int startY = Math.Max(6,
                (portsContainer.ClientSize.Height - totalHeight) / 2);

            for (int i = 0; i < numbers.Count; i++)
            {
                int portNumber = numbers[i];
                int pairNumber = i / 2;
                int positionInPair = i % 2;

                int x = startX + (pairNumber * (portSize + gap));
                int y = startY + (positionInPair * (portHeight + gap));

                CreatePortControl(portNumber, x, y, portSize);
            }

            HideLoadingMessage();
        }

        private static int GetPortTileHeight(int size)
        {
            // Плитки шириной от 52 px показывают имя устройства в две строки.
            return size >= 52 ? size + 16 : size + 10;
        }

        private void CreatePortControl(int portNumber, int x, int y, int size)
        {
            int height = GetPortTileHeight(size);

            var portPanel = new PortTile();
            portPanel.Location = new Point(x, y);
            portPanel.Size = new Size(size, height);
            portPanel.BackColor = ThemeManager.PortIdleBackground;
            portPanel.BorderColor = ThemeManager.PortIdleBorder;
            portPanel.Tag = portNumber;
            portPanel.Cursor = Cursors.Hand;

            // Номер порта (центрированный)
            var lblPortNumber = new Label();
            lblPortNumber.Name = "lblPortNumber";
            lblPortNumber.Text = portNumber.ToString();
            lblPortNumber.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblPortNumber.ForeColor = ThemeManager.PortNumberDown;
            lblPortNumber.BackColor = Color.Transparent;
            lblPortNumber.Location = new Point(0, 3);
            lblPortNumber.Size = new Size(size, 13);
            lblPortNumber.TextAlign = ContentAlignment.MiddleCenter;
            portPanel.Controls.Add(lblPortNumber);

            // Индикатор статуса (круглый)
            var statusIndicator = new Panel();
            statusIndicator.Name = "statusIndicator";
            statusIndicator.Location = new Point(size - 14, 5);
            statusIndicator.Size = new Size(8, 8);
            statusIndicator.BackColor = ThemeManager.Red;
            statusIndicator.Tag = portNumber;
            using (GraphicsPath dotPath = new GraphicsPath())
            {
                dotPath.AddEllipse(0, 0, statusIndicator.Width, statusIndicator.Height);
                statusIndicator.Region = new Region(dotPath);
            }
            portPanel.Controls.Add(statusIndicator);

            // Устройство, подключённое к порту (определяется по MAC-таблице).
            // При маленьких плитках места нет — остаётся только подсказка.
            Label lblDevice = null;
            if (size >= 52)
            {
                lblDevice = new Label();
                lblDevice.Name = "lblDevice";
                lblDevice.Text = string.Empty;
                lblDevice.Font = new Font("Segoe UI", 6f, FontStyle.Bold);
                lblDevice.ForeColor = ThemeManager.Accent;
                lblDevice.BackColor = Color.Transparent;
                lblDevice.Location = new Point(1, 16);
                lblDevice.Size = new Size(size - 2, 22);
                lblDevice.TextAlign = ContentAlignment.MiddleCenter;
                lblDevice.AutoEllipsis = false;
                lblDevice.UseMnemonic = false;
                lblDevice.Visible = false;
                lblDevice.Tag = portNumber;
                portPanel.Controls.Add(lblDevice);
            }

            // Скорость (уменьшенный шрифт)
            var lblSpeed = new Label();
            lblSpeed.Name = "lblSpeed";
            lblSpeed.Text = "Down";
            lblSpeed.Font = new Font("Segoe UI", 6.5f);
            lblSpeed.ForeColor = ThemeManager.PortSpeedDown;
            lblSpeed.BackColor = Color.Transparent;
            lblSpeed.Location = new Point(2, height - 27);
            lblSpeed.Size = new Size(size - 4, 11);
            lblSpeed.TextAlign = ContentAlignment.MiddleCenter;
            lblSpeed.Tag = portNumber;
            portPanel.Controls.Add(lblSpeed);

            // Загрузка порта (уменьшенный шрифт)
            var lblUsage = new Label();
            lblUsage.Name = "lblUsage";
            lblUsage.Text = "0 %";
            lblUsage.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            lblUsage.ForeColor = ThemeManager.PortUsageDown;
            lblUsage.BackColor = Color.Transparent;
            lblUsage.Location = new Point(2, height - 15);
            lblUsage.Size = new Size(size - 4, 13);
            lblUsage.TextAlign = ContentAlignment.MiddleCenter;
            lblUsage.Tag = portNumber;
            portPanel.Controls.Add(lblUsage);

            // Двойной клик для информации
            portPanel.MouseDoubleClick += PortPanel_MouseDoubleClick;

            // Одиночный клик — полная строка с устройствами под таблицей портов
            portPanel.MouseClick += PortControl_MouseClick;

            // Для дочерних элементов отключаем обработку событий мыши
            lblPortNumber.MouseDoubleClick += PortPanel_MouseDoubleClick;
            statusIndicator.MouseDoubleClick += PortPanel_MouseDoubleClick;
            lblSpeed.MouseDoubleClick += PortPanel_MouseDoubleClick;
            lblUsage.MouseDoubleClick += PortPanel_MouseDoubleClick;
            if (lblDevice != null)
                lblDevice.MouseDoubleClick += PortPanel_MouseDoubleClick;

            lblPortNumber.MouseClick += PortControl_MouseClick;
            statusIndicator.MouseClick += PortControl_MouseClick;
            lblSpeed.MouseClick += PortControl_MouseClick;
            lblUsage.MouseClick += PortControl_MouseClick;
            if (lblDevice != null)
                lblDevice.MouseClick += PortControl_MouseClick;

            portsContainer.Controls.Add(portPanel);
            ApplyPortTooltip(portPanel, $"Порт {portNumber}");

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
                    await RefreshDeviceMappingAsync(true);
                }
                else
                {
                    // Последующие обновления с расчетом загрузки
                    await GetRealPortsData();
                    await UpdatePortUsage();
                    await RefreshDeviceMappingAsync(false);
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

        /// <summary>
        /// Сопоставляет устройства из списка мониторинга с портами коммутатора:
        /// берёт MAC-таблицу коммутатора (FDB), определяет MAC каждого устройства
        /// через ARP и строит карту "порт -> устройства".
        /// </summary>
        private async Task RefreshDeviceMappingAsync(bool force)
        {
            if (monitoredDevices.Count == 0)
            {
                UpdateMappingLabel();
                return;
            }

            if (mappingBusy)
                return;

            // MAC-таблица меняется медленно: нет смысла обходить её каждые 5 секунд.
            if (!force && (DateTime.Now - lastMappingUpdate).TotalSeconds < 60)
                return;

            mappingBusy = true;
            UpdateMappingLabel();

            try
            {
                if (force)
                    deviceMacCache.Clear();

                var macTableTask = SNMPHelper.GetMacTableAsync(switchAddress, communityString);
                var arpTableTask = SNMPHelper.GetIpMacTableAsync(switchAddress, communityString);

                var macTable = await macTableTask;
                macTableAvailable = macTable.Available;

                Dictionary<string, string> switchArp;
                try
                {
                    switchArp = await arpTableTask;
                }
                catch
                {
                    switchArp = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }

                var macToEntry = new Dictionary<string, MacTableEntry>(StringComparer.OrdinalIgnoreCase);
                var macCounts = new Dictionary<int, int>();

                foreach (var entry in macTable.Entries)
                {
                    if (!macToEntry.ContainsKey(entry.MacAddress))
                        macToEntry[entry.MacAddress] = entry;

                    macCounts.TryGetValue(entry.IfIndex, out int count);
                    macCounts[entry.IfIndex] = count + 1;
                }

                var targets = monitoredDevices
                    .Where(d => d != null && !string.IsNullOrWhiteSpace(d.Address))
                    .Where(d => !string.Equals(d.Address, switchAddress, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                mappingDeviceTotal = targets.Count;

                // ARP-запросы выполняем параллельно, чтобы панель не подвисала
                // на устройствах, которые не отвечают.
                var resolveTasks = targets.Select(device => Task.Run(() =>
                {
                    if (deviceMacCache.TryGetValue(device.Address, out string cached) &&
                        !string.IsNullOrEmpty(cached))
                    {
                        return new KeyValuePair<NetworkDevice, string>(device, cached);
                    }

                    string mac = ResolveDeviceMac(device.Address, switchArp);
                    return new KeyValuePair<NetworkDevice, string>(device, mac);
                })).ToArray();

                var resolved = await Task.WhenAll(resolveTasks);

                var bindings = new Dictionary<int, List<DevicePortBinding>>();
                int mapped = 0;

                foreach (var pair in resolved)
                {
                    var device = pair.Key;
                    string mac = pair.Value;

                    if (string.IsNullOrEmpty(mac))
                        continue;

                    deviceMacCache[device.Address] = mac;

                    if (!macToEntry.TryGetValue(mac, out MacTableEntry macEntry))
                        continue;

                    if (!bindings.TryGetValue(macEntry.IfIndex, out List<DevicePortBinding> list))
                    {
                        list = new List<DevicePortBinding>();
                        bindings[macEntry.IfIndex] = list;
                    }

                    if (list.Any(b => string.Equals(b.Device.Address, device.Address,
                            StringComparison.OrdinalIgnoreCase)))
                        continue;

                    list.Add(new DevicePortBinding
                    {
                        Device = device,
                        MacAddress = mac,
                        VlanId = macEntry.VlanId
                    });
                    mapped++;
                }

                portDevices.Clear();
                foreach (var pair in bindings)
                    portDevices[pair.Key] = pair.Value;

                portMacCounts.Clear();
                foreach (var pair in macCounts)
                    portMacCounts[pair.Key] = pair.Value;

                mappedDeviceCount = mapped;
                lastMappingUpdate = DateTime.Now;
            }
            catch (Exception ex)
            {
                macTableAvailable = false;
                System.Diagnostics.Debug.WriteLine($"Ошибка определения устройств на портах: {ex.Message}");
            }
            finally
            {
                mappingBusy = false;
                UpdateMappingLabel();
            }
        }

        private static string ResolveDeviceMac(string address, Dictionary<string, string> switchArp)
        {
            IPAddress ip = MacAddressResolver.ResolveIPv4(address);
            if (ip == null)
                return null;

            if (switchArp != null &&
                switchArp.TryGetValue(ip.ToString(), out string switchMac) &&
                !string.IsNullOrEmpty(switchMac))
            {
                return switchMac;
            }

            return MacAddressResolver.Resolve(ip);
        }

        private void UpdateMappingLabel()
        {
            if (lblMapping == null)
                return;

            if (monitoredDevices.Count == 0)
            {
                lblMapping.Text = string.Empty;
                return;
            }

            if (mappingBusy)
            {
                lblMapping.Text = "Устройства: определение…";
                lblMapping.ForeColor = ThemeManager.Faint;
                return;
            }

            if (!macTableAvailable)
            {
                lblMapping.Text = "Устройства: MAC-таблица недоступна";
                lblMapping.ForeColor = ThemeManager.Amber;
                return;
            }

            lblMapping.Text = $"Определено на портах: {mappedDeviceCount} из {mappingDeviceTotal}";
            lblMapping.ForeColor = mappedDeviceCount > 0 ? ThemeManager.Accent : ThemeManager.Faint;
        }

        private string BuildPortDeviceShortText(int portNumber, SwitchPort port)
        {
            if (!port.IsUp)
                return string.Empty;

            if (!portDevices.TryGetValue(portNumber, out List<DevicePortBinding> list) || list.Count == 0)
                return string.Empty;

            int macCount = portMacCounts.TryGetValue(portNumber, out int count) ? count : 0;
            if (macCount > UplinkMacThreshold)
                return "Магистраль";

            if (list.Count == 1)
                return list[0].Device.Name;

            return $"{list[0].Device.Name} +{list.Count - 1}";
        }

        private string BuildPortTooltip(int portNumber, SwitchPort port)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"Порт {port.PortNumber}: {port.PortName}");
            builder.AppendLine($"Статус: {port.StatusText}, {port.SpeedText}");
            builder.Append(BuildPortDevicesDetails(portNumber));
            return builder.ToString();
        }

        private string BuildPortDevicesDetails(int portNumber)
        {
            if (!portDevices.TryGetValue(portNumber, out List<DevicePortBinding> list) || list.Count == 0)
                return "Устройства на порту: не определены";

            int macCount = portMacCounts.TryGetValue(portNumber, out int count) ? count : 0;
            var builder = new StringBuilder();

            if (macCount > UplinkMacThreshold)
            {
                builder.AppendLine($"Магистраль: изучено {macCount} MAC-адресов");
                builder.AppendLine("(устройства могут быть подключены через другой коммутатор)");
            }

            builder.AppendLine("Устройства на порту:");
            foreach (var binding in list)
            {
                string vlan = binding.VlanId > 0 ? $", VLAN {binding.VlanId}" : string.Empty;
                builder.AppendLine(
                    $"  • {binding.Device.Name} ({binding.Device.Address}) — {binding.MacAddress}{vlan}");
            }

            return builder.ToString().TrimEnd();
        }

        private void ApplyPortTooltip(Panel portPanel, string text)
        {
            if (portToolTip == null || portPanel == null)
                return;

            portToolTip.SetToolTip(portPanel, text);
            foreach (Control child in portPanel.Controls)
                portToolTip.SetToolTip(child, text);
        }

        /// <summary>
        /// Переносит имя устройства на две строки по ширине плитки,
        /// чтобы длинные названия не превращались в «Сервер Pr...».
        /// </summary>
        private static string WrapDeviceName(string name, Font font, int maxWidth)
        {
            if (string.IsNullOrEmpty(name) || maxWidth <= 0)
                return name ?? string.Empty;

            if (TextRenderer.MeasureText(name, font).Width <= maxWidth)
                return name;

            string[] words = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 1)
            {
                for (int i = words.Length - 1; i >= 1; i--)
                {
                    string line1 = string.Join(" ", words, 0, i);
                    if (TextRenderer.MeasureText(line1, font).Width > maxWidth)
                        continue;

                    string line2 = string.Join(" ", words, i, words.Length - i);
                    return line1 + "\n" + Ellipsize(line2, font, maxWidth);
                }
            }

            // Одно длинное слово: переносим по символам.
            int cut = name.Length;
            while (cut > 1 && TextRenderer.MeasureText(name.Substring(0, cut), font).Width > maxWidth)
                cut--;

            string first = name.Substring(0, cut);
            string rest = name.Substring(cut).TrimStart();
            return rest.Length == 0
                ? first
                : first + "\n" + Ellipsize(rest, font, maxWidth);
        }

        private static string Ellipsize(string text, Font font, int maxWidth)
        {
            if (string.IsNullOrEmpty(text) || TextRenderer.MeasureText(text, font).Width <= maxWidth)
                return text;

            string trimmed = text;
            while (trimmed.Length > 0 &&
                   TextRenderer.MeasureText(trimmed + "…", font).Width > maxWidth)
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }

            return trimmed + "…";
        }

        /// <summary>
        /// Полная строка о порте и подключённых к нему устройствах
        /// для области под таблицей портов.
        /// </summary>
        private string BuildPortInfoLine(int portNumber, SwitchPort port)
        {
            var builder = new StringBuilder();
            builder.Append($"Порт {port.PortNumber} · {port.PortName} · {port.StatusText}");
            if (port.IsUp)
                builder.Append($", {port.SpeedText}");

            if (portDevices.TryGetValue(portNumber, out List<DevicePortBinding> list) && list.Count > 0)
            {
                int macCount = portMacCounts.TryGetValue(portNumber, out int count) ? count : 0;
                if (macCount > UplinkMacThreshold)
                    builder.Append($" · магистраль ({macCount} MAC)");

                builder.Append(" · ");
                builder.Append(string.Join("; ",
                    list.Select(b => $"{b.Device.Name} ({b.Device.Address})")));
            }
            else
            {
                builder.Append(" · устройства не определены");
            }

            return builder.ToString();
        }

        private void PortControl_MouseClick(object sender, MouseEventArgs e)
        {
            Control control = sender as Control;
            Panel portPanel = control as Panel ?? control.Parent as Panel;

            if (portPanel == null || !(portPanel.Tag is int portNumber))
                return;

            var port = ports.FirstOrDefault(p => p.PortNumber == portNumber);
            if (port == null || lblPortInfo == null)
                return;

            lblPortInfo.Text = BuildPortInfoLine(portNumber, port);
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
                            background = ThemeManager.PortIdleBackground;
                            border = ThemeManager.PortIdleBorder;
                        }
                        else if (totalUsage > 80)
                        {
                            background = ThemeManager.PortHighBackground;
                            border = ThemeManager.PortHighBorder;
                        }
                        else if (totalUsage > 50)
                        {
                            background = ThemeManager.PortMediumBackground;
                            border = ThemeManager.PortMediumBorder;
                        }
                        else
                        {
                            background = ThemeManager.PortLowBackground;
                            border = ThemeManager.PortLowBorder;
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
                                ? ThemeManager.PortNumberUp
                                : ThemeManager.PortNumberDown;

                        // Обновляем индикатор статуса
                        var statusIndicator = portPanel.Controls.Find("statusIndicator", false)
                            .OfType<Panel>().FirstOrDefault();
                        if (statusIndicator != null)
                            statusIndicator.BackColor = port.IsUp
                                ? ThemeManager.PortStatusUp
                                : ThemeManager.Red;

                        // Обновляем скорость
                        var lblSpeed = portPanel.Controls.Find("lblSpeed", false)
                            .OfType<Label>().FirstOrDefault();
                        if (lblSpeed != null)
                        {
                            lblSpeed.Text = port.IsUp ? $"{port.SpeedMbps} M" : "Down";
                            lblSpeed.ForeColor = port.IsUp
                                ? ThemeManager.PortSpeedUp
                                : ThemeManager.PortSpeedDown;
                        }

                        // Обновляем загрузку
                        var lblUsage = portPanel.Controls.Find("lblUsage", false)
                            .OfType<Label>().FirstOrDefault();
                        if (lblUsage != null)
                        {
                            lblUsage.Text = port.IsUp ? $"{totalUsage:F1} %" : "0 %";
                            lblUsage.ForeColor = !port.IsUp
                                ? ThemeManager.PortUsageDown
                                : totalUsage > 80
                                    ? ThemeManager.PortUsageHigh
                                    : ThemeManager.PortUsageUp;
                        }

                        // Устройство на порту (имя видно на плитке, полный
                        // список — в подсказке и в окне по двойному клику).
                        var lblDevice = portPanel.Controls.Find("lblDevice", false)
                            .OfType<Label>().FirstOrDefault();
                        if (lblDevice != null)
                        {
                            string deviceText = BuildPortDeviceShortText(portNumber, port);
                            lblDevice.Text = WrapDeviceName(deviceText, lblDevice.Font, lblDevice.Width);
                            lblDevice.Visible = !string.IsNullOrEmpty(deviceText);
                        }

                        ApplyPortTooltip(portPanel, BuildPortTooltip(portNumber, port));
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

                // Ручное обновление заново определяет устройства на портах
                // (сбрасывает кэш ARP).
                await RefreshDeviceMappingAsync(true);
                UpdatePortsDisplay();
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
                                   $"Счетчик исходящего трафика: {outOctets} octets\n\n" +
                                   BuildPortDevicesDetails(portNumber);

                    MessageBox.Show(message, $"Информация о порте {portNumber}",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
    }
}