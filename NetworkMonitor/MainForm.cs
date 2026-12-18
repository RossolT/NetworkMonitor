using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace NetworkMonitor
{
    public partial class MainForm : Form
    {
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ContextMenuStrip deviceMenu;
        private ToolStripMenuItem pauseMonitoringItem;
        private ToolStripMenuItem themeMenuItem;
        private bool themeHooksAttached;
        private Timer monitoringTimer;
        private List<NetworkDevice> devices;
        private BindingList<NetworkDevice> visibleDevices;
        private TelegramNotifier telegramNotifier;
        private VkNotifier vkNotifier;
        private DeviceFilter currentFilter = DeviceFilter.All;
        private DateTime lastUpdated = DateTime.MinValue;
        private bool isChecking;
        private bool hasUserSelection;
        private Icon normalTrayIcon;
        private Icon errorTrayIcon;
        private static readonly Font BoldStatusFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        private static readonly Font TypeTagFont = new Font("Segoe UI", 8.25f, FontStyle.Regular);
        private static readonly Font ChartPercentFont = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        private static readonly Font OfflineTimeFont = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        private static readonly Font RowMenuFont = new Font("Segoe UI", 14F, FontStyle.Bold);

        public MainForm()
        {
            EnsureSettingsAreLoaded();
            ThemeManager.Initialize(Properties.Settings.Default.DarkTheme);
            InitializeComponent();
            InitializeTrayIcon();
            InitializeMonitoring();
            InitializeTelegramNotifier();
            InitializeVkNotifier();
            InitializeDataGridViewEvents();
            ApplyTheme();
            ThemeManager.ThemeChanged += OnThemeChanged;
            LoadWindowSettings();
            // Устанавливаем заголовок с версией
            this.Text = $"Мониторинг сети v{GetApplicationVersion()}";

            // Первая проверка после появления окна, чтобы не блокировать конструктор.
            this.Shown += async (s, e) =>
            {
                try
                {
                    await CheckAllDevices();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка первичной проверки: {ex.Message}");
                }

                // DataGridView может сам выделить строку при первом показе.
                // Снимаем это выделение, если пользователь ничего не выбирал.
                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (!IsDisposed && !hasUserSelection)
                            ClearGridSelection();
                    }));
                }
            };
        }

        /// <summary>
        /// Оформление главного окна в стиле утверждённого макета.
        /// Вызывается при запуске и при переключении темы.
        /// </summary>
        private void ApplyTheme()
        {
            this.BackColor = ThemeManager.Background;
            this.ForeColor = ThemeManager.Text;
            this.Font = ThemeManager.BaseFont;
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;

            sidePanel.BackColor = ThemeManager.Surface;
            headerPanel.BackColor = ThemeManager.Surface;
            gridPanel.BackColor = ThemeManager.Surface;

            if (!themeHooksAttached)
            {
                themeHooksAttached = true;

                EnableDoubleBuffering(sidePanel);
                sidePanel.Paint += sidePanel_Paint;
                sidePanel.Resize += (s, e) => sidePanel.Invalidate();

                EnableDoubleBuffering(headerPanel);
                headerPanel.Paint += headerPanel_Paint;
                headerPanel.Resize += (s, e) => headerPanel.Invalidate();

                filterBar.SelectedFilterChanged += filterBar_SelectedFilterChanged;

                // Карточка таблицы с такими же скруглёнными углами, как у панели.
                EnableDoubleBuffering(gridPanel);
                gridPanel.Paint += gridPanel_Paint;
                gridPanel.Resize += (s, e) =>
                {
                    ApplyGridPanelRegion();
                    gridPanel.Invalidate();
                };
                dataGridViewDevices.Resize += (s, e) =>
                {
                    ApplyRoundedRegion(dataGridViewDevices, SidePanelRadius - 1);
                    dataGridViewDevices.Invalidate();
                };
            }

            lblBrandName.ForeColor = ThemeManager.Text;
            lblBrandSub.ForeColor = ThemeManager.Faint;
            lblBrandSub.Font = ThemeManager.NavSmallFont;
            lblGroupDevices.ForeColor = ThemeManager.Faint;
            lblGroupDevices.Font = ThemeManager.SmallBoldFont;
            lblGroupService.ForeColor = ThemeManager.Faint;
            lblGroupService.Font = ThemeManager.SmallBoldFont;
            lblUpdated.ForeColor = ThemeManager.Faint;
            lblUpdated.Font = ThemeManager.NavSmallFont;

            ConfigureAddDeviceButton(btnAddDevice);
            ConfigureRemoveDeviceButton(btnRemoveDevice);
            ConfigureArrowButton(btnMoveUp, PanelIcons.ArrowUp, "Вверх");
            ConfigureArrowButton(btnMoveDown, PanelIcons.ArrowDown, "Вниз");
            ConfigureServiceButton(btnNetworkScanner, PanelIcons.Scan);
            ConfigureServiceButton(btnTelegrammSet, PanelIcons.Bell);
            ConfigureServiceButton(btnExportImport, PanelIcons.Swap);
            ConfigureThemeButton(btnTheme);
            ConfigureRefreshButton(btnRefresh);
            ConfigureEventLogButton(btnEventLog);

            ThemeManager.StyleDataGridView(dataGridViewDevices);
            dataGridViewDevices.BorderStyle = BorderStyle.None;
            ApplyGridColumnTheme();
            ApplyGridPanelRegion();

            ThemeManager.ApplyTitleBar(this);

            if (trayMenu != null)
                ThemeManager.ApplyMenu(trayMenu);
            if (themeMenuItem != null)
                themeMenuItem.Checked = ThemeManager.IsDark;

            sidePanel.Invalidate();
            headerPanel.Invalidate();
            gridPanel.Invalidate();
            filterBar.Invalidate();
            dataGridViewDevices.Invalidate();

            UpdateFilterCounts();
            UpdateLastUpdatedLabel();
        }

        /// <summary>
        /// Цвета колонок таблицы устройств для текущей темы.
        /// Шрифты и оформление колонок задаются при их создании.
        /// </summary>
        private void ApplyGridColumnTheme()
        {
            foreach (DataGridViewColumn column in dataGridViewDevices.Columns)
            {
                switch (column.Name)
                {
                    case "NumberColumn":
                        column.DefaultCellStyle.ForeColor = ThemeManager.Faint;
                        break;
                    case "NameColumn":
                        column.DefaultCellStyle.ForeColor = ThemeManager.Text;
                        break;
                    case "AddressColumn":
                        column.DefaultCellStyle.ForeColor = ThemeManager.Muted;
                        break;
                    case "LastCheckColumn":
                        column.DefaultCellStyle.ForeColor = ThemeManager.Faint;
                        break;
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeManager.ApplyTitleBar(this);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (IsDisposed)
                return;

            ApplyTheme();
        }

        /// <summary>
        /// Включает двойную буферизацию у стандартных панелей, чтобы при
        /// изменении размера окна не мелькали фон и скруглённая рамка.
        /// </summary>
        private static void EnableDoubleBuffering(Control control)
        {
            try
            {
                var property = typeof(Control).GetProperty(
                    "DoubleBuffered",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic);
                if (property != null)
                    property.SetValue(control, true, null);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Не удалось включить двойную буферизацию: {ex.Message}");
            }
        }

        /// <summary>
        /// Плоская кнопка боковой панели без рамки.
        /// </summary>
        private static void StyleSideItem(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = ThemeManager.Surface2;
            button.FlatAppearance.MouseDownBackColor = ThemeManager.Surface3;
            button.BackColor = Color.Transparent;
            button.ForeColor = ThemeManager.Text2;
            button.Font = ThemeManager.NavFont;
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
        }

        /// <summary>
        /// Кнопка боковой панели с векторным значком слева от подписи.
        /// Rounded = true включает собственную отрисовку со скруглёнными углами.
        /// </summary>
        private static void ConfigurePanelIconButton(Button button, string iconName, bool rounded = false)
        {
            PanelIconButton iconButton = button as PanelIconButton;
            if (iconButton == null)
                return;

            iconButton.IconName = iconName;
            iconButton.IconSize = 16;
            iconButton.IconLeft = 12;
            iconButton.IconCentered = false;
            iconButton.TextCentered = false;
            iconButton.Rounded = rounded;
            iconButton.CornerRadius = rounded ? 8 : 0;
            iconButton.Font = ThemeManager.NavFont;
            iconButton.Padding = new Padding(34, 0, 0, 0);
        }

        private static void ConfigureAddDeviceButton(PanelIconButton button)
        {
            ThemeManager.StylePrimaryButton(button);
            ConfigurePanelIconButton(button, PanelIcons.Plus, true);
            button.Font = ThemeManager.NavBoldFont;
            button.IconLeft = 13;
            button.Padding = new Padding(37, 0, 0, 0);
            button.FlatAppearance.BorderSize = 0;
        }

        private static void ConfigureRemoveDeviceButton(PanelIconButton button)
        {
            ThemeManager.StyleDangerButton(button);
            ConfigurePanelIconButton(button, PanelIcons.Trash, true);
            button.BackColor = ThemeManager.RedSoft;
            button.FlatAppearance.BorderColor = ThemeManager.RedBorder;
            button.FlatAppearance.MouseOverBackColor = ThemeManager.RedSoftHover;
            button.FlatAppearance.MouseDownBackColor = ThemeManager.RedBorder;
            button.Font = ThemeManager.NavSmallFont;
            button.IconLeft = 13;
            button.Padding = new Padding(36, 0, 0, 0);
        }

        private static void ConfigureServiceButton(PanelIconButton button, string iconName)
        {
            StyleSideItem(button);
            ConfigurePanelIconButton(button, iconName);
            button.IconSize = 18;
            button.IconLeft = 13;
            button.Padding = new Padding(37, 0, 0, 0);
        }

        /// <summary>
        /// Кнопка-стрелка перемещения устройства: значок и подпись.
        /// </summary>
        private static void ConfigureArrowButton(
            PanelIconButton button, string iconName, string text)
        {
            button.Text = text;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = ThemeManager.Line;
            button.FlatAppearance.MouseOverBackColor = ThemeManager.Surface3;
            button.FlatAppearance.MouseDownBackColor = ThemeManager.AccentSoftSubtle;
            button.BackColor = ThemeManager.Surface2;
            button.ForeColor = ThemeManager.Text2;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;
            button.Font = ThemeManager.NavSmallFont;

            button.IconName = iconName;
            button.IconSize = 14;
            button.IconLeft = 12;
            button.IconCentered = false;
            button.TextCentered = false;
            button.Rounded = true;
            button.CornerRadius = 8;
            button.Padding = new Padding(32, 0, 0, 0);
        }

        private static void ConfigureThemeButton(PanelIconButton button)
        {
            if (button == null)
                return;

            ConfigureServiceButton(
                button, ThemeManager.IsDark ? PanelIcons.Sun : PanelIcons.Moon);
            button.Text = ThemeManager.IsDark ? "Светлая тема" : "Тёмная тема";
        }

        private static void ConfigureRefreshButton(PanelIconButton button)
        {
            ThemeManager.StyleSecondaryButton(button);
            ConfigurePanelIconButton(button, PanelIcons.Refresh, true);
            button.IconSize = 14;
            button.IconLeft = 11;
            button.Padding = new Padding(30, 0, 0, 0);
            button.Font = ThemeManager.BoldFont;
            button.ForeColor = ThemeManager.Text2;
            button.FlatAppearance.BorderColor = ThemeManager.LineStrong;
        }

        private static void ConfigureEventLogButton(PanelIconButton button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = ThemeManager.AccentSoftHover;
            button.FlatAppearance.MouseDownBackColor = ThemeManager.AccentSoftPressed;
            button.BackColor = ThemeManager.AccentSoft;
            button.ForeColor = ThemeManager.Accent;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;
            button.Font = ThemeManager.CardTitleFont;
            button.Padding = Padding.Empty;

            button.IconName = null;
            button.IconCentered = false;
            button.TextCentered = true;
            button.Rounded = true;
            button.CornerRadius = 8;
            button.OutsideColor = ThemeManager.Surface2;
        }

        private void sidePanel_Paint(object sender, PaintEventArgs e)
        {
            using (var borderPen = new Pen(ThemeManager.Line))
            {
                e.Graphics.DrawLine(
                    borderPen,
                    sidePanel.Width - 1,
                    0,
                    sidePanel.Width - 1,
                    sidePanel.Height);
            }

            SmoothingMode previous = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            try
            {
                PaintAvailabilityCard(e.Graphics);
            }
            finally
            {
                e.Graphics.SmoothingMode = previous;
            }
        }

        private void headerPanel_Paint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(ThemeManager.Line))
            {
                e.Graphics.DrawLine(
                    pen,
                    0,
                    headerPanel.Height - 1,
                    headerPanel.Width,
                    headerPanel.Height - 1);
            }
        }

        private void gridPanel_Paint(object sender, PaintEventArgs e)
        {
            SmoothingMode previous = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            try
            {
                PaintRoundedCard(e.Graphics, gridPanel, SidePanelRadius);
            }
            finally
            {
                e.Graphics.SmoothingMode = previous;
            }
        }

        /// <summary>
        /// Скруглённая карточка с рамкой. Углы закрашиваются фоном окна
        /// сглаженно: обрезка через Region даёт ступеньки, поэтому панели
        /// не обрезаются, а «закрашивают» внешние углы родительским цветом.
        /// </summary>
        private static void PaintRoundedCard(Graphics graphics, Control card, int radius)
        {
            Rectangle bounds = new Rectangle(0, 0, card.Width, card.Height);

            using (GraphicsPath cardPath = CreateRoundedRectPath(bounds, radius))
            using (var exterior = new GraphicsPath(FillMode.Alternate))
            {
                // Прямоугольник выходит за границы карточки: иначе
                // сглаживание края оставляет светлую кайму в 1 пиксель.
                exterior.AddRectangle(new Rectangle(-1, -1, card.Width + 2, card.Height + 2));
                exterior.AddPath(cardPath, false);

                Color outside = card.Parent != null
                    ? card.Parent.BackColor
                    : ThemeManager.Background;

                using (var brush = new SolidBrush(outside))
                    graphics.FillPath(brush, exterior);
            }

            // Рамка рисуется по целым координатам: так линия остаётся
            // чёткой, без размытия на два пикселя.
            using (GraphicsPath borderPath = CreateRoundedRectPath(
                new Rectangle(0, 0, card.Width - 1, card.Height - 1), radius))
            using (Pen pen = new Pen(ThemeManager.Line) { Alignment = PenAlignment.Inset })
            {
                graphics.DrawPath(pen, borderPath);
            }
        }

        /// <summary>
        /// Скруглённая карточка внутри панели: заливка и тонкая рамка.
        /// </summary>
        private static void PaintRoundedBox(
            Graphics graphics, Rectangle bounds, int radius, Color fill, Color border)
        {
            using (GraphicsPath fillPath = CreateRoundedRectPath(bounds, radius))
            using (var brush = new SolidBrush(fill))
            {
                graphics.FillPath(brush, fillPath);
            }

            Rectangle borderBounds = new Rectangle(
                bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);

            using (GraphicsPath borderPath = CreateRoundedRectPath(borderBounds, radius))
            using (var pen = new Pen(border) { Alignment = PenAlignment.Inset })
            {
                graphics.DrawPath(pen, borderPath);
            }
        }

        private Rectangle GetAvailabilityCardBounds()
        {
            const int sidePadding = 16;
            const int cardHeight = 152;
            const int cardGap = 14;

            int bottom = sidePanel.ClientSize.Height - sidePadding;
            if (btnEventLog != null)
                bottom = btnEventLog.Bottom + cardGap;

            return new Rectangle(
                sidePadding,
                bottom - cardHeight,
                sidePanel.ClientSize.Width - sidePadding * 2,
                cardHeight);
        }

        /// <summary>
        /// Карточка «Доступность сети» с пончиком и легендой.
        /// </summary>
        private void PaintAvailabilityCard(Graphics graphics)
        {
            if (devices == null || btnEventLog == null)
                return;

            Rectangle card = GetAvailabilityCardBounds();
            PaintRoundedBox(graphics, card, 10, ThemeManager.Surface2, ThemeManager.Line);

            int available = 0;
            int offline = 0;

            foreach (var device in devices)
            {
                if (!device.HasBeenChecked)
                    continue;

                if (device.IsAvailable)
                    available++;
                else
                    offline++;
            }

            int total = available + offline;

            TextRenderer.DrawText(
                graphics,
                "Доступность сети",
                ThemeManager.CardTitleFont,
                new Point(card.X + 12, card.Y + 14),
                ThemeManager.Text2,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            const int donutSize = 56;
            const int ringWidth = 6;
            int donutX = card.X + 12;
            int donutY = card.Y + 36;

            var ringBounds = new RectangleF(
                donutX + ringWidth / 2f,
                donutY + ringWidth / 2f,
                donutSize - ringWidth,
                donutSize - ringWidth);

            using (var trackPen = new Pen(ThemeManager.Line, ringWidth))
            {
                graphics.DrawEllipse(trackPen, ringBounds);
            }

            if (total > 0)
            {
                float sweep = 360f * available / total;

                using (var greenPen = new Pen(ThemeManager.Green, ringWidth))
                using (var redPen = new Pen(ThemeManager.Red, ringWidth))
                {
                    if (sweep >= 359.9f)
                    {
                        graphics.DrawEllipse(greenPen, ringBounds);
                    }
                    else
                    {
                        if (sweep > 0.1f)
                            graphics.DrawArc(greenPen, ringBounds, -90f, sweep);

                        if (sweep < 359.9f)
                            graphics.DrawArc(redPen, ringBounds, -90f + sweep, 360f - sweep);
                    }
                }
            }

            string percent = total == 0
                ? "—"
                : $"{(int)Math.Round(available * 100.0 / total)}%";

            Color percentColor = total == 0
                ? ThemeManager.Faint
                : offline == 0
                    ? ThemeManager.Green
                    : available == 0
                        ? ThemeManager.Red
                        : ThemeManager.Text;

            TextRenderer.DrawText(
                graphics,
                percent,
                ChartPercentFont,
                new Rectangle(donutX, donutY, donutSize, donutSize),
                percentColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            int legendX = card.X + 80;
            int legendTop = card.Y + 42;

            DrawLegendRow(graphics, legendX, legendTop, ThemeManager.Green, $"{available} доступно");
            DrawLegendRow(graphics, legendX, legendTop + 21, ThemeManager.Red, $"{offline} недоступно");
        }

        private static void DrawLegendRow(
            Graphics graphics, int x, int y, Color color, string text)
        {
            using (var brush = new SolidBrush(color))
            {
                graphics.FillEllipse(brush, x, y + 5, 7, 7);
            }

            TextRenderer.DrawText(
                graphics,
                text,
                ThemeManager.LegendFont,
                new Point(x + 12, y),
                ThemeManager.Text2,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        private const int SidePanelRadius = 10;

        /// <summary>
        /// Скруглённая область окна. Область задаётся и самому DataGridView:
        /// область родителя не обрезает дочерние окна, поэтому без этого
        /// полосы прокрутки выглядывали из-за скруглённых углов карточки.
        /// </summary>
        private void ApplyGridPanelRegion()
        {
            ApplyRoundedRegion(dataGridViewDevices, SidePanelRadius - 1);
        }

        private static void ApplyRoundedRegion(Control control, int radius)
        {
            if (control == null || control.Width <= 0 || control.Height <= 0)
                return;

            using (GraphicsPath path = CreateRoundedRectPath(
                new Rectangle(0, 0, control.Width, control.Height), radius))
            {
                Region previous = control.Region;
                control.Region = new Region(path);
                if (previous != null)
                    previous.Dispose();
            }
        }

        private static GraphicsPath CreateRoundedRectPath(Rectangle bounds, int radius)
        {
            return CreateRoundedRectPath(
                new RectangleF(bounds.X, bounds.Y, bounds.Width, bounds.Height), radius);
        }

        private static GraphicsPath CreateRoundedRectPath(RectangleF bounds, float radius)
        {
            float diameter = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            GraphicsPath path = new GraphicsPath();

            if (diameter <= 0f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();

            return path;
        }

        /// <summary>
        /// Загрузка настроек. Upgrade() должен вызываться только один раз —
        /// при первом запуске после обновления версии, иначе он может
        /// перетирать текущие настройки пользователя значениями старой версии.
        /// </summary>
        private void EnsureSettingsAreLoaded()
        {
            try
            {
                var settings = Properties.Settings.Default;

                if (settings.UpgradeRequired)
                {
                    settings.Upgrade();
                    settings.UpgradeRequired = false;
                    settings.Save();
                }

                settings.Reload();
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
            pauseMonitoringItem = new ToolStripMenuItem("Пауза мониторинга");
            pauseMonitoringItem.CheckOnClick = true;
            pauseMonitoringItem.Click += OnTogglePause;
            trayMenu.Items.Add(pauseMonitoringItem);

            themeMenuItem = new ToolStripMenuItem("Тёмная тема");
            themeMenuItem.CheckOnClick = true;
            themeMenuItem.Checked = ThemeManager.IsDark;
            themeMenuItem.Click += OnToggleTheme;
            trayMenu.Items.Add(themeMenuItem);

            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("О программе", null, OnAbout);
            trayMenu.Items.Add("Выход", null, OnExit);

            trayIcon = new NotifyIcon();
            trayIcon.Text = "Мониторинг сети";
            normalTrayIcon = Properties.Resources.mon;
            trayIcon.Icon = normalTrayIcon;
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += OnOpen;
            trayIcon.BalloonTipClicked += (s, e) => ShowFromTray();
        }

        /// <summary>
        /// Инициализация системы мониторинга
        /// </summary>
        private void InitializeMonitoring()
        {
            devices = new List<NetworkDevice>();
            visibleDevices = new BindingList<NetworkDevice>();
            dataGridViewDevices.AutoGenerateColumns = false;
            dataGridViewDevices.DataSource = visibleDevices;

            // Настройка колонок DataGridView
            ConfigureDataGridViewColumns();

            // Таймер для периодической проверки устройств
            monitoringTimer = new Timer();
            monitoringTimer.Interval = 60000; // Проверка каждые 60 секунд
            monitoringTimer.Tick += async (s, e) =>
            {
                try
                {
                    await CheckAllDevices();
                }
                catch (Exception ex)
                {
                    // Исключение в async void-обработчике не должно ронять приложение.
                    System.Diagnostics.Debug.WriteLine($"Ошибка таймера мониторинга: {ex.Message}");
                }
            };
            monitoringTimer.Start();

            // Загрузка сохраненных устройств
            EventJournal.EnsureLoaded();
            LoadDevices();
            sidePanel.Invalidate();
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
        /// Настройка колонок DataGridView в соответствии с утверждённым макетом:
        /// номер, название, адрес, тип, статус, последняя проверка и действия.
        /// </summary>
        private void ConfigureDataGridViewColumns()
        {
            dataGridViewDevices.AutoGenerateColumns = false;
            dataGridViewDevices.Columns.Clear();

            // 1. Номер строки. Значение подставляется в CellFormatting.
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "NumberColumn",
                HeaderText = "#",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 40,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Font = ThemeManager.SmallFont,
                    ForeColor = ThemeManager.Faint,
                    Padding = Padding.Empty
                }
            });

            // 2. Название устройства (занимает всё свободное место)
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "NameColumn",
                HeaderText = "НАЗВАНИЕ УСТРОЙСТВА",
                DataPropertyName = "Name",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = 100,
                MinimumWidth = 220,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = ThemeManager.DeviceNameFont,
                    ForeColor = ThemeManager.Text
                }
            });

            // 3. Адрес
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "AddressColumn",
                HeaderText = "АДРЕС",
                DataPropertyName = "Address",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 118,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = ThemeManager.MonoFont,
                    ForeColor = ThemeManager.Muted,
                    Alignment = DataGridViewContentAlignment.MiddleLeft
                }
            });

            // 4. Тип устройства (значок + подпись)
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "IconColumn",
                HeaderText = "ТИП",
                DataPropertyName = "IconName",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 112,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleLeft,
                    Font = ThemeManager.SmallFont
                }
            });

            // 5. Статус (рисуется овальной плашкой в CellPainting)
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "StatusColumn",
                HeaderText = "СТАТУС",
                DataPropertyName = "StatusText",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 136
            });

            // 6. Последняя проверка. Для недоступных устройств здесь
            // показывается длительность простоя, как в макете.
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "LastCheckColumn",
                HeaderText = "ПОСЛЕДНЯЯ ПРОВЕРКА",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 168,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleLeft,
                    Font = ThemeManager.SmallFont,
                    ForeColor = ThemeManager.Faint
                }
            });

            // 7. Действия со строкой (контекстное меню по кнопке «⋮»)
            dataGridViewDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "ActionsColumn",
                HeaderText = string.Empty,
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 40,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Padding = Padding.Empty
                }
            });

            // Список устройств не поддерживает сортировку, поэтому убираем
            // место под значок сортировки — заголовки помещаются целиком.
            foreach (DataGridViewColumn column in dataGridViewDevices.Columns)
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
        }

        private bool MatchesFilter(NetworkDevice device)
        {
            if (device == null)
                return false;

            switch (currentFilter)
            {
                case DeviceFilter.Available:
                    return device.HasBeenChecked && device.IsAvailable;
                case DeviceFilter.Offline:
                    return device.HasBeenChecked && !device.IsAvailable;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Пересобирает видимый список из полного списка устройств.
        /// Если переданное устройство осталось в выборке, выделение
        /// восстанавливается на нём.
        /// </summary>
        private void RefreshVisibleDevices(NetworkDevice selectedDevice)
        {
            if (visibleDevices == null)
                return;

            // Перед пересборкой списка убираем текущую ячейку и сбрасываем
            // позицию CurrencyManager: иначе DataGridView при ResetBindings
            // запрашивает строку по старому индексу и падает с
            // IndexOutOfRangeException, если отфильтрованный список короче.
            ClearGridSelection();

            CurrencyManager manager = BindingContext != null
                ? BindingContext[visibleDevices] as CurrencyManager
                : null;
            if (manager != null && visibleDevices.Count > 0)
                manager.Position = 0;

            visibleDevices.RaiseListChangedEvents = false;
            try
            {
                visibleDevices.Clear();
                foreach (var device in devices)
                {
                    if (MatchesFilter(device))
                        visibleDevices.Add(device);
                }
            }
            finally
            {
                visibleDevices.RaiseListChangedEvents = true;
            }

            visibleDevices.ResetBindings();
            UpdateFilterCounts();
            RestoreGridSelection(selectedDevice);
        }

        /// <summary>
        /// Пересобирает видимый список, сохраняя текущее выделение,
        /// если выбранное устройство осталось видимым.
        /// </summary>
        private void RefreshVisibleDevices()
        {
            NetworkDevice selectedDevice = hasUserSelection
                ? dataGridViewDevices.CurrentRow?.DataBoundItem as NetworkDevice
                : null;

            RefreshVisibleDevices(selectedDevice);
        }

        private void UpdateFilterCounts()
        {
            int available = 0;
            int offline = 0;

            foreach (var device in devices)
            {
                if (!device.HasBeenChecked)
                    continue;

                if (device.IsAvailable)
                    available++;
                else
                    offline++;
            }

            filterBar.AllCount = devices.Count;
            filterBar.AvailableCount = available;
            filterBar.OfflineCount = offline;
        }

        private void UpdateLastUpdatedLabel()
        {
            lblUpdated.Text = lastUpdated == DateTime.MinValue
                ? "Обновлено: —"
                : $"Обновлено: {lastUpdated:HH:mm:ss}";
        }

        /// <summary>
        /// Короткая подпись простоя для колонки «Последняя проверка».
        /// </summary>
        private static string FormatOfflineLabel(NetworkDevice device)
        {
            TimeSpan duration = device.OfflineDuration;

            if (duration.TotalMinutes < 1)
                return $"Простой: {(int)duration.TotalSeconds} сек";

            if (duration.TotalHours < 1)
                return $"Простой: {(int)duration.TotalMinutes} мин";

            if (duration.TotalDays < 1)
                return $"Простой: {(int)duration.TotalHours} ч {duration.Minutes} мин";

            return $"Простой: {(int)duration.TotalDays} д {duration.Hours} ч";
        }

        /// <summary>
        /// Проверка доступности всех устройств.
        /// Защищена от повторного входа: таймер и кнопка "Обновить" не могут
        /// запустить две проверки одновременно.
        /// </summary>
        private async Task CheckAllDevices()
        {
            if (isChecking)
                return;

            isChecking = true;
            try
            {
                // Снимок списка: пользователь может изменить коллекцию,
                // пока выполняются сетевые операции.
                var snapshot = devices.ToList();

                // 1. Пинг всех устройств
                try
                {
                    var checkTasks = snapshot.Select(device => device.CheckAvailability()).ToArray();
                    await Task.WhenAll(checkTasks);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка при проверке устройств: {ex.Message}");
                }

                // 2. Обработка изменений статусов и отправка уведомлений
                try
                {
                    await ProcessStatusChanges(snapshot);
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
                    // Запоминаем выбранное устройство: после пересборки
                    // списка DataGridView иначе сам выделяет первую строку.
                    var selectedDevice = hasUserSelection
                        ? dataGridViewDevices.CurrentRow?.DataBoundItem as NetworkDevice
                        : null;

                    lastUpdated = snapshot
                        .Where(device => device.HasBeenChecked)
                        .Select(device => device.LastCheck)
                        .DefaultIfEmpty(DateTime.Now)
                        .Max();

                    RefreshVisibleDevices(selectedDevice);
                    UpdateLastUpdatedLabel();
                    UpdateTrayIcon();
                    SaveDevices();
                    sidePanel.Invalidate();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка обновления интерфейса: {ex.Message}");
                }
            }
            finally
            {
                isChecking = false;
            }
        }

        /// <summary>
        /// Обработка изменений статусов устройств и отправка уведомлений.
        /// Устройства, статус которых изменился в одном цикле проверки,
        /// группируются в одно сообщение — иначе при падении целого узла
        /// (коммутатора, роутера) приходит отдельное сообщение по каждому
        /// устройству за ним.
        /// </summary>
        private async Task ProcessStatusChanges(IList<NetworkDevice> snapshot)
        {
            var offlineDevices = new List<NetworkDevice>();
            var recoveredDevices = new List<NetworkDevice>();

            foreach (var device in snapshot)
            {
                if (!device.IsAvailable && !device.NotificationSent)
                    offlineDevices.Add(device);
                else if (device.IsAvailable && device.NotificationSent)
                    recoveredDevices.Add(device);
            }

            if (offlineDevices.Count > 0 || recoveredDevices.Count > 0)
                ShowDesktopNotification(offlineDevices, recoveredDevices);

            RecordJournalEvents(offlineDevices, recoveredDevices);

            if (offlineDevices.Count > 0)
            {
                string message = BuildOfflineNotification(offlineDevices);
                bool notificationSent = await SendToEnabledChannels(message);
                bool anyChannelEnabled = IsAnyChannelEnabled();

                // Если ни один канал не включён, не пытаемся отправлять снова каждую минуту.
                if (notificationSent || !anyChannelEnabled)
                {
                    foreach (var device in offlineDevices)
                        device.NotificationSent = true;
                }
            }

            if (recoveredDevices.Count > 0)
            {
                string message = BuildRecoveryNotification(recoveredDevices);
                await SendToEnabledChannels(message);

                // Сбрасываем флаг отправки уведомления
                foreach (var device in recoveredDevices)
                    device.NotificationSent = false;
            }
        }

        /// <summary>
        /// Записывает переходы статуса в журнал событий.
        /// </summary>
        private static void RecordJournalEvents(
            IList<NetworkDevice> offlineDevices,
            IList<NetworkDevice> recoveredDevices)
        {
            DateTime now = DateTime.Now;

            foreach (var device in offlineDevices)
            {
                // Повторные проверки недоступного устройства тоже попадают
                // в offlineDevices, пока не ушло уведомление. В журнал
                // записываем только сам переход Up -> Down.
                if (device.OfflineSince == DateTime.MinValue ||
                    device.OfflineSince != device.LastCheck)
                {
                    continue;
                }

                EventJournal.Add(new NetworkEvent
                {
                    Time = now,
                    Type = NetworkEventType.Offline,
                    DeviceName = device.Name,
                    Address = device.Address
                });
            }

            foreach (var device in recoveredDevices)
            {
                EventJournal.Add(new NetworkEvent
                {
                    Time = now,
                    Type = NetworkEventType.Recovered,
                    DeviceName = device.Name,
                    Address = device.Address,
                    Downtime = device.LastDowntimeDuration
                });
            }
        }

        /// <summary>
        /// Всплывающее уведомление Windows (у трея). Показывается один раз
        /// на цикл проверки, чтобы сразу видеть изменения, не переключаясь
        /// в Telegram или VK.
        /// </summary>
        private void ShowDesktopNotification(
            IList<NetworkDevice> offlineDevices,
            IList<NetworkDevice> recoveredDevices)
        {
            if (!Properties.Settings.Default.DesktopNotificationsEnabled)
                return;

            try
            {
                ToolTipIcon icon = offlineDevices.Count > 0
                    ? ToolTipIcon.Warning
                    : ToolTipIcon.Info;

                ShowDesktopBalloon(
                    BuildDesktopNotificationTitle(offlineDevices.Count, recoveredDevices.Count),
                    BuildDesktopNotificationText(offlineDevices, recoveredDevices),
                    icon);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка показа уведомления: {ex.Message}");
            }
        }

        /// <summary>
        /// Показывает всплывающее уведомление у иконки в трее.
        /// Используется и кнопкой «Проверить» в настройках оповещения.
        /// </summary>
        private void ShowDesktopBalloon(string title, string text, ToolTipIcon icon)
        {
            if (trayIcon == null)
                return;

            // NotifyIcon.BalloonTipTitle ограничен 63 символами,
            // BalloonTipText — 255; при превышении WinForms бросает исключение.
            trayIcon.BalloonTipTitle = Truncate(title, 63);
            trayIcon.BalloonTipText = Truncate(text, 255);
            trayIcon.BalloonTipIcon = icon;
            trayIcon.ShowBalloonTip(10000);
        }

        private static string BuildDesktopNotificationTitle(int offlineCount, int recoveredCount)
        {
            if (offlineCount > 0 && recoveredCount > 0)
                return $"NetworkMonitor: {offlineCount} недоступно, {recoveredCount} доступно";

            if (offlineCount > 0)
            {
                return $"NetworkMonitor: недоступно {offlineCount} " +
                       Plural(offlineCount, "устройство", "устройства", "устройств");
            }

            return $"NetworkMonitor: снова доступно {recoveredCount} " +
                   Plural(recoveredCount, "устройство", "устройства", "устройств");
        }

        private static string BuildDesktopNotificationText(
            IList<NetworkDevice> offlineDevices,
            IList<NetworkDevice> recoveredDevices)
        {
            var lines = new List<string>(2);

            if (offlineDevices.Count > 0)
                lines.Add("Недоступно: " + DescribeDevices(offlineDevices));

            if (recoveredDevices.Count > 0)
                lines.Add("Снова доступно: " + DescribeDevices(recoveredDevices));

            return Truncate(string.Join("\n", lines), 250);
        }

        private static string DescribeDevices(IList<NetworkDevice> devices)
        {
            const int maxNames = 3;
            var names = new List<string>(maxNames);

            for (int i = 0; i < devices.Count && i < maxNames; i++)
                names.Add($"{devices[i].Name} ({devices[i].Address})");

            string list = string.Join(", ", names);
            if (devices.Count > maxNames)
                list += $", ещё {devices.Count - maxNames}";

            return list;
        }

        private static string Plural(int count, string one, string few, string many)
        {
            int mod100 = count % 100;
            int mod10 = count % 10;

            if (mod100 >= 11 && mod100 <= 14)
                return many;

            if (mod10 == 1)
                return one;

            if (mod10 >= 2 && mod10 <= 4)
                return few;

            return many;
        }

        /// <summary>
        /// Обрезает строку до лимита, не разрывая суррогатную пару.
        /// </summary>
        private static string Truncate(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
                return text ?? string.Empty;

            int length = maxLength - 1;

            if (length > 0 && char.IsHighSurrogate(text[length - 1]))
                length--;

            return text.Substring(0, length).TrimEnd() + "…";
        }

        private bool IsAnyChannelEnabled()
        {
            return (telegramNotifier.IsEnabled && telegramNotifier.IsInitialized) ||
                   (vkNotifier.IsEnabled && vkNotifier.IsInitialized);
        }

        /// <summary>
        /// Отправка сообщения во все включённые каналы.
        /// Возвращает true, если хотя бы один канал принял сообщение целиком.
        /// </summary>
        private async Task<bool> SendToEnabledChannels(string message)
        {
            bool anySent = false;

            if (telegramNotifier.IsEnabled && telegramNotifier.IsInitialized)
            {
                if (await SendInParts(message, telegramNotifier.SendNotification))
                    anySent = true;
            }

            if (vkNotifier.IsEnabled && vkNotifier.IsInitialized)
            {
                if (await SendInParts(message, vkNotifier.SendNotification))
                    anySent = true;
            }

            return anySent;
        }

        private static async Task<bool> SendInParts(
            string message,
            Func<string, Task<bool>> send)
        {
            string[] parts = SplitMessage(message);

            for (int i = 0; i < parts.Length; i++)
            {
                // Небольшая пауза между частями: Telegram ограничивает
                // частоту сообщений в один чат.
                if (i > 0)
                    await Task.Delay(500);

                string part = parts.Length > 1
                    ? parts[i] + $"\n\n({i + 1}/{parts.Length})"
                    : parts[i];

                if (!await send(part))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Разбивает длинное сообщение по строкам, чтобы не превысить
        /// ограничение Telegram и VK (4096 символов).
        /// </summary>
        private static string[] SplitMessage(string message, int maxLength = 3400)
        {
            if (message.Length <= maxLength)
                return new[] { message };

            var parts = new List<string>();
            var current = new System.Text.StringBuilder();

            foreach (string line in message.Split('\n'))
            {
                if (current.Length > 0 && current.Length + line.Length + 1 > maxLength)
                {
                    parts.Add(current.ToString());
                    current.Length = 0;
                }

                if (current.Length > 0)
                    current.Append('\n');
                current.Append(line);
            }

            if (current.Length > 0)
                parts.Add(current.ToString());

            return parts.ToArray();
        }

        private static string BuildOfflineNotification(IList<NetworkDevice> devices)
        {
            if (devices.Count == 1)
            {
                NetworkDevice device = devices[0];
                return $"🚨 Устройство {device.Name} ({device.Address}) стало недоступно!\n" +
                       $"Время: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
            }

            var builder = new System.Text.StringBuilder();
            builder.AppendLine($"🚨 Недоступно устройств: {devices.Count}");
            builder.AppendLine();

            foreach (var device in devices)
                builder.AppendLine($"• {device.Name} ({device.Address})");

            builder.AppendLine();
            builder.Append($"Время: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");

            return builder.ToString();
        }

        private static string BuildRecoveryNotification(IList<NetworkDevice> devices)
        {
            if (devices.Count == 1)
            {
                NetworkDevice device = devices[0];
                return $"✅ Устройство {device.Name} ({device.Address}) снова доступно!\n" +
                       $"Время недоступности: {NetworkDevice.FormatDuration(device.LastDowntimeDuration)}\n" +
                       $"Восстановлено: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
            }

            var builder = new System.Text.StringBuilder();
            builder.AppendLine($"✅ Снова доступно устройств: {devices.Count}");
            builder.AppendLine();

            foreach (var device in devices)
            {
                builder.AppendLine(
                    $"• {device.Name} ({device.Address}) — простой " +
                    $"{NetworkDevice.FormatDuration(device.LastDowntimeDuration)}");
            }

            builder.AppendLine();
            builder.Append($"Восстановлено: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");

            return builder.ToString();
        }

        /// <summary>
        /// Обновление иконки в трее в зависимости от статуса устройств
        /// </summary>
        private void UpdateTrayIcon()
        {
            if (pauseMonitoringItem != null && pauseMonitoringItem.Checked)
            {
                SetTrayText("Мониторинг сети - пауза");
                return;
            }

            int offlineCount = devices.Count(d => d.HasBeenChecked && !d.IsAvailable);

            if (offlineCount > 0)
            {
                // Если есть недоступные устройства - красная иконка
                if (errorTrayIcon == null)
                    errorTrayIcon = new Icon(SystemIcons.Error, 16, 16);

                trayIcon.Icon = errorTrayIcon;
                SetTrayText($"Мониторинг сети - {offlineCount} устройств недоступно");
            }
            else
            {
                // Если все устройства доступны - зеленая иконка
                if (normalTrayIcon == null)
                    normalTrayIcon = Properties.Resources.mon;

                trayIcon.Icon = normalTrayIcon;
                SetTrayText("Мониторинг сети - Все устройства доступны");
            }
        }

        /// <summary>
        /// NotifyIcon.Text ограничен 63 символами — более длинный текст
        /// приводит к ArgumentException.
        /// </summary>
        private void SetTrayText(string text)
        {
            if (text == null)
                text = string.Empty;

            trayIcon.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }

        private void OnToggleTheme(object sender, EventArgs e)
        {
            ThemeManager.SetDark(!ThemeManager.IsDark);
        }

        private void btnTheme_Click(object sender, EventArgs e)
        {
            ThemeManager.SetDark(!ThemeManager.IsDark);
        }

        /// <summary>
        /// Пункт трея «Пауза мониторинга»: останавливает автоматические
        /// проверки, ручная кнопка «Обновить статус» продолжает работать.
        /// </summary>
        private void OnTogglePause(object sender, EventArgs e)
        {
            if (pauseMonitoringItem.Checked)
            {
                monitoringTimer?.Stop();
                SetTrayText("Мониторинг сети - пауза");
            }
            else
            {
                monitoringTimer?.Start();
                UpdateTrayIcon();
            }
        }

        /// <summary>
        /// Журнал событий: недоступности и восстановления устройств.
        /// </summary>
        private void ShowEventLog()
        {
            using (var eventLogForm = new EventLogForm())
            {
                eventLogForm.ShowDialog(this);
            }
        }

        /// <summary>
        /// Обработчик открытия окна из трея
        /// </summary>
        private void OnOpen(object sender, EventArgs e)
        {
            ShowFromTray();
        }

        /// <summary>
        /// Показывает главное окно из трея или с панели задач.
        /// Используется при повторном запуске приложения.
        /// </summary>
        public void ShowFromTray()
        {
            Show();

            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;

            ShowInTaskbar = true;
            Activate();
            BringToFront();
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

            try
            {
                monitoringTimer?.Stop();
                monitoringTimer?.Dispose();
                monitoringTimer = null;

                trayIcon.Visible = false;

                // Меню отвязываем, но не освобождаем здесь: OnExit вызывается
                // из пункта «Выход» этого же ContextMenuStrip, и Dispose внутри
                // его обработчика приводит к обращению к уже ликвидированному
                // объекту при закрытии меню. При выходе из процесса меню
                // освободит среда выполнения.
                trayIcon.ContextMenuStrip = null;
                trayIcon.Dispose();
                trayIcon = null;

                deviceMenu?.Dispose();
                deviceMenu = null;

                normalTrayIcon?.Dispose();
                errorTrayIcon?.Dispose();
                normalTrayIcon = null;
                errorTrayIcon = null;

                (telegramNotifier as IDisposable)?.Dispose();
                (vkNotifier as IDisposable)?.Dispose();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при завершении приложения: {ex.Message}");
            }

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

            ThemeManager.ThemeChanged -= OnThemeChanged;
            base.OnFormClosing(e);
        }

        /// <summary>
        /// Обработчик кнопки добавления устройства
        /// </summary>
        private async void btnAddDevice_Click(object sender, EventArgs e)
        {
            using (var addForm = new AddDeviceForm())
            {
                if (addForm.ShowDialog() == DialogResult.OK)
                {
                    var device = new NetworkDevice
                    {
                        Name = addForm.DeviceName,
                        Address = addForm.DeviceAddress,
                        IconName = addForm.SelectedIcon,
                        SnmpCommunity = addForm.SnmpCommunity
                    };

                    devices.Add(device);
                    RefreshVisibleDevices(null);
                    SaveDevices();

                    // Сразу проверяем новое устройство, не дожидаясь таймера.
                    try
                    {
                        await CheckAllDevices();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Ошибка проверки нового устройства: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Обработчик кнопки удаления устройства
        /// </summary>
        private void btnRemoveDevice_Click(object sender, EventArgs e)
        {
            // Берём устройства из DataBoundItem, а не индексы строк:
            // строки в DataGridView могут быть отсортированы/переупорядочены.
            var selectedDevices = dataGridViewDevices.SelectedRows
                .Cast<DataGridViewRow>()
                .Select(r => r.DataBoundItem as NetworkDevice)
                .Where(d => d != null)
                .Distinct()
                .ToList();

            // Если SelectedRows пуст (клик по ячейке), используем текущую строку.
            if (selectedDevices.Count == 0)
            {
                var current = dataGridViewDevices.CurrentRow?.DataBoundItem as NetworkDevice;
                if (current != null)
                    selectedDevices.Add(current);
            }

            if (selectedDevices.Count == 0)
            {
                MessageBox.Show("Выберите устройство для удаления", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (selectedDevices.Count == 1)
            {
                // Одно устройство - запрашиваем подтверждение
                var device = selectedDevices[0];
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
                    $"Вы действительно хотите удалить {selectedDevices.Count} устройств?",
                    "Подтверждение удаления",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    foreach (var device in selectedDevices)
                    {
                        devices.Remove(device);
                    }
                }
            }

            RefreshVisibleDevices(null);
            SaveDevices();
        }

        /// <summary>
        /// Форматирование ячеек DataGridView (подсветка недоступных устройств)
        /// </summary>
        private void dataGridViewDevices_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                e.RowIndex >= dataGridViewDevices.Rows.Count ||
                e.ColumnIndex >= dataGridViewDevices.Columns.Count)
                return;

            if (!(dataGridViewDevices.Rows[e.RowIndex].DataBoundItem is NetworkDevice device))
                return;

            bool isDown = device.HasBeenChecked && !device.IsAvailable;
            string columnName = dataGridViewDevices.Columns[e.ColumnIndex].Name;

            // Подсветка всей строки. Меняем только стиль текущей ячейки,
            // а не DefaultCellStyle строки — иначе DataGridView зацикливается
            // на перерисовке. Статус рисуется отдельной плашкой в CellPainting.
            e.CellStyle.BackColor = isDown ? ThemeManager.RedRow : ThemeManager.Surface;
            e.CellStyle.ForeColor = ThemeManager.Text2;

            if (columnName == "NumberColumn")
            {
                e.Value = (e.RowIndex + 1).ToString();
                e.FormattingApplied = true;
                e.CellStyle.ForeColor = ThemeManager.Faint;
                e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                e.CellStyle.Font = ThemeManager.SmallFont;
                e.CellStyle.Padding = Padding.Empty;
            }
            else if (columnName == "AddressColumn")
            {
                // Жёстко фиксируем моноширинный шрифт для IP-адресов,
                // чтобы он не переопределялся стилями строки/сетки.
                e.CellStyle.Font = ThemeManager.MonoFont;
                e.CellStyle.ForeColor = ThemeManager.Muted;
            }
            else if (columnName == "LastCheckColumn")
            {
                if (isDown)
                {
                    e.Value = FormatOfflineLabel(device);
                    e.CellStyle.ForeColor = ThemeManager.Red;
                    e.CellStyle.Font = OfflineTimeFont;
                }
                else
                {
                    e.Value = device.LastCheckText;
                    e.CellStyle.ForeColor = ThemeManager.Faint;
                    e.CellStyle.Font = ThemeManager.SmallFont;
                }

                e.FormattingApplied = true;
            }
        }

        /// <summary>
        /// Ручная отрисовка ячейки типа (значок + подпись) и статуса
        /// (овальная плашка с точкой, как в утверждённом макете).
        /// </summary>
        private void dataGridViewDevices_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                e.RowIndex >= dataGridViewDevices.Rows.Count ||
                e.ColumnIndex >= dataGridViewDevices.Columns.Count)
                return;

            if (!(dataGridViewDevices.Rows[e.RowIndex].DataBoundItem is NetworkDevice device))
                return;

            string columnName = dataGridViewDevices.Columns[e.ColumnIndex].Name;

            if (columnName == "IconColumn")
            {
                PaintTypeCell(e, device);
            }
            else if (columnName == "StatusColumn")
            {
                PaintStatusCell(e, device);
            }
            else if (columnName == "ActionsColumn")
            {
                PaintActionsCell(e, device);
            }
        }

        private static void PaintActionsCell(
            DataGridViewCellPaintingEventArgs e, NetworkDevice device)
        {
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);

            Color color = (e.State & DataGridViewElementStates.Selected) == DataGridViewElementStates.Selected
                ? ThemeManager.Muted
                : ThemeManager.Faint;

            TextRenderer.DrawText(
                e.Graphics,
                "⋮",
                RowMenuFont,
                e.CellBounds,
                color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            e.Handled = true;
        }

        private void PaintTypeCell(DataGridViewCellPaintingEventArgs e, NetworkDevice device)
        {
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);

            const int iconSize = 16;
            int iconX = e.CellBounds.Left + 7;
            int iconY = e.CellBounds.Top + (e.CellBounds.Height - iconSize) / 2;

            Image icon = DeviceIcons.Get(device.IconName);
            if (icon != null)
                e.Graphics.DrawImage(icon, new Rectangle(iconX, iconY, iconSize, iconSize));

            int textX = iconX + iconSize + 6;
            Rectangle textBounds = new Rectangle(
                textX,
                e.CellBounds.Top,
                Math.Max(0, e.CellBounds.Right - textX - 4),
                e.CellBounds.Height);

            Color textColor = (e.State & DataGridViewElementStates.Selected) == DataGridViewElementStates.Selected
                ? ThemeManager.Text
                : ThemeManager.Muted;

            TextRenderer.DrawText(
                e.Graphics,
                device.IconName,
                TypeTagFont,
                textBounds,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix);

            e.Handled = true;
        }

        private void PaintStatusCell(DataGridViewCellPaintingEventArgs e, NetworkDevice device)
        {
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);

            string label;
            Color background;
            Color foreground;

            if (!device.HasBeenChecked)
            {
                label = "Ожидание";
                background = ThemeManager.GraySoft;
                foreground = ThemeManager.GrayText;
            }
            else if (device.IsAvailable)
            {
                label = "Доступно";
                background = ThemeManager.GreenSoft;
                foreground = ThemeManager.Green;
            }
            else
            {
                label = "Недоступно";
                background = ThemeManager.RedSoft;
                foreground = ThemeManager.Red;
            }

            const int pillHeight = 20;
            const int leftPadding = 8;
            const int dotSize = 6;
            const int dotGap = 5;
            const int rightPadding = 8;

            Size textSize = TextRenderer.MeasureText(label, BoldStatusFont);
            int pillWidth = Math.Min(
                e.CellBounds.Width - 8,
                textSize.Width + leftPadding + dotSize + dotGap + rightPadding);
            int pillX = e.CellBounds.Left + 4;
            int pillY = e.CellBounds.Top + (e.CellBounds.Height - pillHeight) / 2;
            Rectangle pillBounds = new Rectangle(pillX, pillY, pillWidth, pillHeight);

            SmoothingMode previousSmoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            try
            {
                using (GraphicsPath path = CreatePillPath(pillBounds))
                using (SolidBrush backgroundBrush = new SolidBrush(background))
                using (SolidBrush dotBrush = new SolidBrush(foreground))
                {
                    e.Graphics.FillPath(backgroundBrush, path);
                    e.Graphics.FillEllipse(
                        dotBrush,
                        pillX + leftPadding,
                        pillY + (pillHeight - dotSize) / 2,
                        dotSize,
                        dotSize);
                }
            }
            finally
            {
                e.Graphics.SmoothingMode = previousSmoothing;
            }

            int textX = pillX + leftPadding + dotSize + dotGap;
            Rectangle textBounds = new Rectangle(
                textX,
                pillY,
                Math.Max(0, pillWidth - (textX - pillX) - rightPadding),
                pillHeight);

            TextRenderer.DrawText(
                e.Graphics,
                label,
                BoldStatusFont,
                textBounds,
                foreground,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix);

            e.Handled = true;
        }

        /// <summary>
        /// Скруглённая с обеих сторон плашка (радиус = половина высоты).
        /// </summary>
        private static GraphicsPath CreatePillPath(Rectangle bounds)
        {
            int radius = bounds.Height / 2;
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();

            return path;
        }

        /// <summary>
        /// Сохранение списка устройств в настройки приложения
        /// </summary>
        private void SaveDevices()
        {
            try
            {
                Properties.Settings.Default.Devices = DeviceStorage.Serialize(devices);
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                // Не показываем MessageBox из таймера — иначе окно будет
                // всплывать каждую минуту и блокировать работу.
                System.Diagnostics.Debug.WriteLine($"Ошибка сохранения устройств: {ex.Message}");
            }
        }

        /// <summary>
        /// Загрузка списка устройств из настроек приложения
        /// </summary>
        private void LoadDevices()
        {
            try
            {
                var loaded = DeviceStorage.Deserialize(Properties.Settings.Default.Devices);

                foreach (var device in loaded)
                {
                    // Пропускаем пустые и дублирующиеся записи.
                    if (string.IsNullOrWhiteSpace(device.Address))
                        continue;

                    if (devices.Any(d => string.Equals(d.Address, device.Address, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    if (device.OfflineSince != DateTime.MinValue && device.OfflineSince > DateTime.Now)
                        device.OfflineSince = DateTime.MinValue;

                    devices.Add(device);
                }

                RefreshVisibleDevices(null);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки устройств: {ex.Message}");
            }
        }

        /// <summary>
        /// Кнопка «Обновить» в шапке: принудительная проверка всех устройств.
        /// </summary>
        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            if (isChecking)
                return;

            btnRefresh.Enabled = false;
            try
            {
                await CheckAllDevices();
            }
            finally
            {
                if (!IsDisposed)
                    btnRefresh.Enabled = true;
            }
        }

        private void btnEventLog_Click(object sender, EventArgs e)
        {
            ShowEventLog();
        }

        private void filterBar_SelectedFilterChanged(object sender, EventArgs e)
        {
            currentFilter = filterBar.SelectedFilter;
            RefreshVisibleDevices();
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

            // Клик по «⋮» открывает меню действий со строкой.
            dataGridViewDevices.CellClick += dataGridViewDevices_CellClick;

            // Значок типа и овальная плашка статуса рисуются вручную.
            dataGridViewDevices.CellPainting += dataGridViewDevices_CellPainting;

            // Клик по пустому месту таблицы снимает выделение
            dataGridViewDevices.MouseDown += dataGridViewDevices_MouseDown;

            // Запоминаем, что строку выбрал именно пользователь
            dataGridViewDevices.CellMouseDown += dataGridViewDevices_CellMouseDown;

            // Esc тоже снимает выделение
            dataGridViewDevices.KeyDown += dataGridViewDevices_KeyDown;
        }

        /// <summary>
        /// Снимает выделение со всех строк и убирает текущую ячейку.
        /// DataGridView сам выделяет первую строку после привязки данных,
        /// из-за чего в таблице постоянно висела подсвеченная строка.
        /// </summary>
        private void ClearGridSelection()
        {
            if (dataGridViewDevices.IsCurrentCellInEditMode)
                return;

            dataGridViewDevices.ClearSelection();
            if (dataGridViewDevices.CurrentCell != null)
                dataGridViewDevices.CurrentCell = null;

            hasUserSelection = false;
        }

        /// <summary>
        /// Восстанавливает выделение конкретного устройства после
        /// ResetBindings. Если ничего не было выбрано — выделения не будет.
        /// </summary>
        private void RestoreGridSelection(NetworkDevice selectedDevice)
        {
            if (selectedDevice == null)
            {
                ClearGridSelection();
                return;
            }

            DataGridViewRow row = dataGridViewDevices.Rows
                .Cast<DataGridViewRow>()
                .FirstOrDefault(r => ReferenceEquals(r.DataBoundItem, selectedDevice));

            if (row == null)
            {
                ClearGridSelection();
                return;
            }

            dataGridViewDevices.ClearSelection();
            row.Selected = true;
            dataGridViewDevices.CurrentCell = row.Cells[0];
            hasUserSelection = true;
        }

        private void dataGridViewDevices_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            // Клик по реальной строке — пользователь выбрал её сам.
            // Клик по заголовкам не должен менять это состояние.
            if (e.RowIndex >= 0)
                hasUserSelection = true;
        }

        private void dataGridViewDevices_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            // Клик вне строк (пустое место под таблицей) — снимаем выделение.
            if (dataGridViewDevices.HitTest(e.X, e.Y).Type == DataGridViewHitTestType.None)
                ClearGridSelection();
        }

        private void dataGridViewDevices_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                ClearGridSelection();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down ||
                     e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown ||
                     e.KeyCode == Keys.Home || e.KeyCode == Keys.End ||
                     e.KeyCode == Keys.Space)
            {
                hasUserSelection = true;
            }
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
            if (column.Name == "AddressColumn" || column.Name == "ActionsColumn")
            {
                shouldShowHandCursor = true;
            }
            else if (column.Name == "IconColumn")
            {
                var row = dataGridViewDevices.Rows[e.RowIndex];
                var device = row.DataBoundItem as NetworkDevice;
                shouldShowHandCursor = device != null &&
                    string.Equals(device.IconName, "Switch", StringComparison.OrdinalIgnoreCase);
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
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                e.RowIndex >= dataGridViewDevices.Rows.Count)
                return;

            var device = dataGridViewDevices.Rows[e.RowIndex].DataBoundItem as NetworkDevice;
            if (device == null)
                return;

            var columnName = dataGridViewDevices.Columns[e.ColumnIndex].Name;

            // Если кликнули на тип устройства и это Switch - открываем панель
            if (columnName == "IconColumn" && string.Equals(device.IconName, "Switch", StringComparison.OrdinalIgnoreCase))
            {
                // Двойной клик — это действие, а не выбор строки:
                // убираем подсветку, пока открыта панель.
                ClearGridSelection();
                OpenSwitchPanel(device);
            }
            // Если кликнули на адрес - открываем в браузере
            else if (columnName == "AddressColumn")
            {
                ClearGridSelection();
                OpenAddressInBrowser(device);
            }
        }

        /// <summary>
        /// Открывает адрес устройства в браузере по умолчанию
        /// </summary>
        private void OpenAddressInBrowser(NetworkDevice device)
        {
            if (device == null)
                return;

            if (string.IsNullOrEmpty(device.Address))
            {
                MessageBox.Show("Адрес устройства не указан", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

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

        /// <summary>
        /// Форматирует адрес в корректный URL
        /// </summary>
        private string FormatUrl(string address)
        {
            address = (address ?? string.Empty).Trim();

            if (address.Length == 0)
                return address;

            // Если адрес уже содержит протокол, возвращаем как есть
            if (address.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                address.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                address.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase))
                return address;

            // IP-адрес (с необязательным портом) или localhost — обычно HTTP
            if (System.Text.RegularExpressions.Regex.IsMatch(
                    address, @"^\d{1,3}(\.\d{1,3}){3}(:\d+)?$") ||
                address.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                address.StartsWith("localhost:", StringComparison.OrdinalIgnoreCase))
                return $"http://{address}";

            // Имя с портом или доменное имя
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

            var selectedDevice = dataGridViewDevices.CurrentRow.DataBoundItem as NetworkDevice;
            if (selectedDevice == null)
                return;

            int currentIndex = devices.IndexOf(selectedDevice);
            if (currentIndex < 0)
                return;

            int newIndex = currentIndex + direction;

            // Проверяем границы
            if (newIndex < 0 || newIndex >= devices.Count)
                return;

            // Удаляем устройство из текущей позиции
            devices.RemoveAt(currentIndex);

            // Вставляем на новую позицию
            devices.Insert(newIndex, selectedDevice);

            // Обновляем привязку данных и восстанавливаем выделение
            // на перемещённом устройстве (строка могла сместиться).
            RefreshVisibleDevices(selectedDevice);

            // Сохраняем изменения
            SaveDevices();
        }

        /// <summary>
        /// Обработчик открытия настроек оповещения
        /// </summary>
        private void btnNotificationSettings_Click(object sender, EventArgs e)
        {
            using (var settingsForm = new NotificationSettingsForm(
                telegramNotifier, vkNotifier,
                (title, text) => ShowDesktopBalloon(title, text, ToolTipIcon.Info)))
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
            RefreshVisibleDevices(null);
        }

        public void AddDevice(NetworkDevice device)
        {
            if (device == null)
                return;

            devices.Add(device);
            RefreshVisibleDevices(null);
            SaveDevices();
        }

        /// <summary>
        /// Полная замена списка устройств (используется при импорте настроек).
        /// </summary>
        public void ReplaceDevices(IEnumerable<NetworkDevice> newDevices)
        {
            devices.Clear();

            if (newDevices != null)
            {
                foreach (var device in newDevices)
                {
                    if (device != null)
                        devices.Add(device);
                }
            }

            RefreshVisibleDevices(null);
            SaveDevices();
        }

        public void RefreshDevicesList()
        {
            RefreshVisibleDevices(null);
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
        /// Клик по «⋮» открывает контекстное меню с действиями для строки.
        /// </summary>
        private void dataGridViewDevices_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                e.RowIndex >= dataGridViewDevices.Rows.Count ||
                e.ColumnIndex >= dataGridViewDevices.Columns.Count)
                return;

            if (dataGridViewDevices.Columns[e.ColumnIndex].Name != "ActionsColumn")
                return;

            var device = dataGridViewDevices.Rows[e.RowIndex].DataBoundItem as NetworkDevice;
            if (device == null)
                return;

            RestoreGridSelection(device);
            ShowDeviceMenu(device);
        }

        private void ShowDeviceMenu(NetworkDevice device)
        {
            // Меню создаётся один раз на время жизни формы и переиспользуется.
            // Освобождать ContextMenuStrip в его же событии Closed нельзя:
            // WinForms ещё обрабатывает закрытие меню и обращается к
            // ликвидированному объекту (ObjectDisposedException).
            if (deviceMenu == null || deviceMenu.IsDisposed)
            {
                deviceMenu = new ContextMenuStrip
                {
                    ShowImageMargin = false,
                    Font = ThemeManager.BaseFont
                };
            }

            ContextMenuStrip menu = deviceMenu;
            menu.Items.Clear();

            var openAddressItem = new ToolStripMenuItem("Открыть адрес");
            openAddressItem.Enabled = !string.IsNullOrWhiteSpace(device.Address);
            openAddressItem.Click += (s, e) => OpenAddressInBrowser(device);
            menu.Items.Add(openAddressItem);

            if (string.Equals(device.IconName, "Switch", StringComparison.OrdinalIgnoreCase))
            {
                var switchItem = new ToolStripMenuItem("Панель коммутатора");
                switchItem.Click += (s, e) => OpenSwitchPanel(device);
                menu.Items.Add(switchItem);
            }

            menu.Items.Add(new ToolStripSeparator());

            int deviceIndex = devices.IndexOf(device);
            var moveUpItem = new ToolStripMenuItem("Переместить вверх");
            moveUpItem.Enabled = deviceIndex > 0;
            moveUpItem.Click += (s, e) =>
            {
                RestoreGridSelection(device);
                MoveSelectedRow(-1);
            };
            menu.Items.Add(moveUpItem);

            var moveDownItem = new ToolStripMenuItem("Переместить вниз");
            moveDownItem.Enabled = deviceIndex >= 0 && deviceIndex < devices.Count - 1;
            moveDownItem.Click += (s, e) =>
            {
                RestoreGridSelection(device);
                MoveSelectedRow(1);
            };
            menu.Items.Add(moveDownItem);

            menu.Items.Add(new ToolStripSeparator());

            var deleteItem = new ToolStripMenuItem("Удалить устройство");
            deleteItem.Tag = "danger";
            deleteItem.ForeColor = ThemeManager.Red;
            deleteItem.Click += (s, e) =>
            {
                RestoreGridSelection(device);
                btnRemoveDevice_Click(this, EventArgs.Empty);
            };
            menu.Items.Add(deleteItem);

            ThemeManager.ApplyMenu(menu);
            menu.Show(Cursor.Position);
        }

        /// <summary>
        /// Открывает панель коммутатора
        /// </summary>
        private void OpenSwitchPanel(NetworkDevice device)
        {
            try
            {
                if (device == null)
                    return;

                string community = string.IsNullOrEmpty(device.SnmpCommunity) ? "public" : device.SnmpCommunity;

                // Передаём снимок списка устройств: панель сопоставит их
                // с портами по MAC-таблице коммутатора и ARP.
                var monitoredDevices = devices != null
                    ? devices.ToList()
                    : new List<NetworkDevice>();

                using (var switchForm = new SwitchPanelForm(device.Address, device.Name, community, monitoredDevices))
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
            using (var scannerForm = new NetworkScannerForm(this))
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
                // Не сохраняем "свернуто" — иначе следующий запуск откроется свёрнутым.
                var stateToSave = this.WindowState == FormWindowState.Minimized
                    ? FormWindowState.Normal
                    : this.WindowState;

                Properties.Settings.Default.WindowState = (int)stateToSave;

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
                var size = Properties.Settings.Default.WindowSize;

                // Проверяем, есть ли сохраненные настройки
                if (size.Width > 0 && size.Height > 0)
                {
                    this.Size = size;

                    // Восстанавливаем положение, проверяя чтобы окно было видно на экране.
                    // StartPosition = Manual обязателен, иначе Windows игнорирует Location.
                    var savedLocation = Properties.Settings.Default.WindowLocation;
                    if (IsLocationOnScreen(savedLocation))
                    {
                        this.StartPosition = FormStartPosition.Manual;
                        this.Location = savedLocation;
                    }
                    else
                    {
                        this.StartPosition = FormStartPosition.CenterScreen;
                    }

                    // Восстанавливаем состояние окна, но не открываем свёрнутым.
                    int savedState = Properties.Settings.Default.WindowState;
                    if (savedState == (int)FormWindowState.Maximized)
                        this.WindowState = FormWindowState.Maximized;
                    else
                        this.WindowState = FormWindowState.Normal;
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
        /// Применение настроек окна, полученных при импорте.
        /// </summary>
        public void ApplyWindowSettings(int windowState, Point location, Size size)
        {
            if (size.Width > 0 && size.Height > 0)
                this.Size = size;

            if (IsLocationOnScreen(location))
            {
                this.StartPosition = FormStartPosition.Manual;
                this.Location = location;
            }
            else
            {
                this.StartPosition = FormStartPosition.CenterScreen;
            }

            this.WindowState = windowState == (int)FormWindowState.Maximized
                ? FormWindowState.Maximized
                : FormWindowState.Normal;

            SaveWindowSettings();
        }

        /// <summary>
        /// Проверяет, пересекается ли окно с видимой областью хотя бы одного экрана
        /// </summary>
        private bool IsLocationOnScreen(Point location)
        {
            var bounds = new Rectangle(
                location,
                new Size(Math.Max(1, this.Width), Math.Max(1, this.Height)));

            foreach (Screen screen in Screen.AllScreens)
            {
                if (screen.WorkingArea.IntersectsWith(bounds))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
