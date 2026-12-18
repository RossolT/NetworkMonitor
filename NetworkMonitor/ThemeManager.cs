using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NetworkMonitor
{
    /// <summary>
    /// Единый стиль интерфейса: цвета, шрифты и оформление стандартных
    /// элементов WinForms повторяют утверждённый макет. Поддерживаются
    /// светлая и тёмная темы; выбор сохраняется в настройках приложения.
    /// </summary>
    internal static class ThemeManager
    {
        private sealed class Palette
        {
            public Color Background;
            public Color Surface;
            public Color Surface2;
            public Color Surface3;
            public Color SidePanel;
            public Color Well;
            public Color BrandHeader;
            public Color Line;
            public Color LineStrong;
            public Color GridLine;
            public Color Text;
            public Color Text2;
            public Color Muted;
            public Color HeaderText;
            public Color Faint;
            public Color GrayText;
            public Color Accent;
            public Color AccentHover;
            public Color AccentSoft;
            public Color AccentSoftHover;
            public Color AccentSoftPressed;
            public Color AccentSoftSubtle;
            public Color Primary;
            public Color PrimaryHover;
            public Color PrimaryPressed;
            public Color Green;
            public Color GreenSoft;
            public Color GreenBorder;
            public Color Red;
            public Color RedSoft;
            public Color RedBorder;
            public Color RedRow;
            public Color RedSoftHover;
            public Color Amber;
            public Color GraySoft;

            public Color PortIdleBackground;
            public Color PortIdleBorder;
            public Color PortHighBackground;
            public Color PortHighBorder;
            public Color PortMediumBackground;
            public Color PortMediumBorder;
            public Color PortLowBackground;
            public Color PortLowBorder;
            public Color PortNumberUp;
            public Color PortNumberDown;
            public Color PortStatusUp;
            public Color PortSpeedUp;
            public Color PortSpeedDown;
            public Color PortUsageUp;
            public Color PortUsageDown;
            public Color PortUsageHigh;
        }

        private static readonly Palette LightPalette = new Palette
        {
            Background = Color.FromArgb(243, 244, 246),
            Surface = Color.White,
            Surface2 = Color.FromArgb(249, 250, 251),
            Surface3 = Color.FromArgb(243, 244, 246),
            SidePanel = Color.White,
            Well = Color.FromArgb(237, 241, 245),
            BrandHeader = Color.FromArgb(44, 62, 80),
            Line = Color.FromArgb(229, 231, 235),
            LineStrong = Color.FromArgb(209, 213, 219),
            GridLine = Color.FromArgb(243, 244, 246),
            Text = Color.FromArgb(31, 41, 55),
            Text2 = Color.FromArgb(55, 65, 81),
            Muted = Color.FromArgb(75, 85, 99),
            HeaderText = Color.FromArgb(107, 114, 128),
            Faint = Color.FromArgb(156, 163, 175),
            GrayText = Color.FromArgb(107, 124, 144),
            Accent = Color.FromArgb(37, 99, 235),
            AccentHover = Color.FromArgb(29, 78, 216),
            AccentSoft = Color.FromArgb(239, 246, 255),
            AccentSoftHover = Color.FromArgb(219, 234, 254),
            AccentSoftPressed = Color.FromArgb(191, 219, 254),
            AccentSoftSubtle = Color.FromArgb(226, 236, 250),
            Primary = Color.FromArgb(37, 99, 235),
            PrimaryHover = Color.FromArgb(29, 78, 216),
            PrimaryPressed = Color.FromArgb(30, 64, 175),
            Green = Color.FromArgb(21, 128, 61),
            GreenSoft = Color.FromArgb(240, 253, 244),
            GreenBorder = Color.FromArgb(187, 247, 208),
            Red = Color.FromArgb(185, 28, 28),
            RedSoft = Color.FromArgb(254, 242, 242),
            RedBorder = Color.FromArgb(254, 202, 202),
            RedRow = Color.FromArgb(254, 242, 242),
            RedSoftHover = Color.FromArgb(254, 226, 226),
            Amber = Color.FromArgb(180, 83, 9),
            GraySoft = Color.FromArgb(243, 244, 246),

            PortIdleBackground = Color.White,
            PortIdleBorder = Color.FromArgb(219, 227, 236),
            PortHighBackground = Color.FromArgb(255, 225, 225),
            PortHighBorder = Color.FromArgb(240, 182, 182),
            PortMediumBackground = Color.FromArgb(255, 244, 214),
            PortMediumBorder = Color.FromArgb(238, 214, 154),
            PortLowBackground = Color.FromArgb(220, 247, 230),
            PortLowBorder = Color.FromArgb(183, 230, 201),
            PortNumberUp = Color.FromArgb(37, 50, 68),
            PortNumberDown = Color.FromArgb(156, 163, 175),
            PortStatusUp = Color.FromArgb(34, 197, 94),
            PortSpeedUp = Color.FromArgb(75, 91, 110),
            PortSpeedDown = Color.FromArgb(148, 163, 184),
            PortUsageUp = Color.FromArgb(51, 65, 85),
            PortUsageDown = Color.FromArgb(148, 163, 184),
            PortUsageHigh = Color.FromArgb(180, 35, 35)
        };

        private static readonly Palette DarkPalette = new Palette
        {
            Background = Color.FromArgb(15, 23, 42),
            Surface = Color.FromArgb(30, 41, 59),
            Surface2 = Color.FromArgb(38, 51, 72),
            Surface3 = Color.FromArgb(51, 65, 85),
            SidePanel = Color.FromArgb(30, 41, 59),
            Well = Color.FromArgb(15, 23, 42),
            BrandHeader = Color.FromArgb(15, 23, 42),
            Line = Color.FromArgb(51, 65, 85),
            LineStrong = Color.FromArgb(71, 85, 105),
            GridLine = Color.FromArgb(51, 65, 85),
            Text = Color.FromArgb(241, 245, 249),
            Text2 = Color.FromArgb(203, 213, 225),
            Muted = Color.FromArgb(148, 163, 184),
            HeaderText = Color.FromArgb(148, 163, 184),
            Faint = Color.FromArgb(120, 136, 158),
            GrayText = Color.FromArgb(148, 163, 184),
            Accent = Color.FromArgb(96, 165, 250),
            AccentHover = Color.FromArgb(147, 197, 253),
            AccentSoft = Color.FromArgb(30, 58, 95),
            AccentSoftHover = Color.FromArgb(37, 72, 122),
            AccentSoftPressed = Color.FromArgb(45, 85, 145),
            AccentSoftSubtle = Color.FromArgb(45, 85, 145),
            Primary = Color.FromArgb(37, 99, 235),
            PrimaryHover = Color.FromArgb(59, 130, 246),
            PrimaryPressed = Color.FromArgb(29, 78, 216),
            Green = Color.FromArgb(74, 222, 128),
            GreenSoft = Color.FromArgb(22, 48, 37),
            GreenBorder = Color.FromArgb(40, 98, 66),
            Red = Color.FromArgb(248, 113, 113),
            RedSoft = Color.FromArgb(58, 28, 32),
            RedBorder = Color.FromArgb(120, 52, 58),
            RedRow = Color.FromArgb(45, 28, 35),
            RedSoftHover = Color.FromArgb(78, 35, 40),
            Amber = Color.FromArgb(251, 191, 36),
            GraySoft = Color.FromArgb(51, 65, 85),

            PortIdleBackground = Color.FromArgb(30, 41, 59),
            PortIdleBorder = Color.FromArgb(51, 65, 85),
            PortHighBackground = Color.FromArgb(70, 32, 39),
            PortHighBorder = Color.FromArgb(140, 62, 70),
            PortMediumBackground = Color.FromArgb(68, 54, 26),
            PortMediumBorder = Color.FromArgb(137, 110, 44),
            PortLowBackground = Color.FromArgb(22, 56, 43),
            PortLowBorder = Color.FromArgb(40, 105, 74),
            PortNumberUp = Color.FromArgb(226, 232, 240),
            PortNumberDown = Color.FromArgb(120, 136, 158),
            PortStatusUp = Color.FromArgb(74, 222, 128),
            PortSpeedUp = Color.FromArgb(148, 163, 184),
            PortSpeedDown = Color.FromArgb(120, 136, 158),
            PortUsageUp = Color.FromArgb(203, 213, 225),
            PortUsageDown = Color.FromArgb(120, 136, 158),
            PortUsageHigh = Color.FromArgb(248, 113, 113)
        };

        private static Palette current = LightPalette;

        public static bool IsDark
        {
            get { return ReferenceEquals(current, DarkPalette); }
        }

        /// <summary>
        /// Событие смены темы. Подписчики должны переприменить цвета
        /// к своим элементам (вызывается в UI-потоке).
        /// </summary>
        public static event EventHandler ThemeChanged;

        public static Color Background { get { return current.Background; } }
        public static Color Surface { get { return current.Surface; } }
        public static Color Surface2 { get { return current.Surface2; } }
        public static Color Surface3 { get { return current.Surface3; } }
        public static Color SidePanel { get { return current.SidePanel; } }
        public static Color Well { get { return current.Well; } }
        public static Color BrandHeader { get { return current.BrandHeader; } }
        public static Color Line { get { return current.Line; } }
        public static Color LineStrong { get { return current.LineStrong; } }
        public static Color GridLine { get { return current.GridLine; } }
        public static Color Text { get { return current.Text; } }
        public static Color Text2 { get { return current.Text2; } }
        public static Color Muted { get { return current.Muted; } }
        public static Color HeaderText { get { return current.HeaderText; } }
        public static Color Faint { get { return current.Faint; } }
        public static Color GrayText { get { return current.GrayText; } }
        public static Color Accent { get { return current.Accent; } }
        public static Color AccentHover { get { return current.AccentHover; } }
        public static Color AccentSoft { get { return current.AccentSoft; } }
        public static Color AccentSoftHover { get { return current.AccentSoftHover; } }
        public static Color AccentSoftPressed { get { return current.AccentSoftPressed; } }
        public static Color AccentSoftSubtle { get { return current.AccentSoftSubtle; } }
        public static Color Primary { get { return current.Primary; } }
        public static Color PrimaryHover { get { return current.PrimaryHover; } }
        public static Color PrimaryPressed { get { return current.PrimaryPressed; } }
        public static Color Green { get { return current.Green; } }
        public static Color GreenSoft { get { return current.GreenSoft; } }
        public static Color GreenBorder { get { return current.GreenBorder; } }
        public static Color Red { get { return current.Red; } }
        public static Color RedSoft { get { return current.RedSoft; } }
        public static Color RedBorder { get { return current.RedBorder; } }
        public static Color RedRow { get { return current.RedRow; } }
        public static Color RedSoftHover { get { return current.RedSoftHover; } }
        public static Color Amber { get { return current.Amber; } }
        public static Color GraySoft { get { return current.GraySoft; } }

        public static Color PortIdleBackground { get { return current.PortIdleBackground; } }
        public static Color PortIdleBorder { get { return current.PortIdleBorder; } }
        public static Color PortHighBackground { get { return current.PortHighBackground; } }
        public static Color PortHighBorder { get { return current.PortHighBorder; } }
        public static Color PortMediumBackground { get { return current.PortMediumBackground; } }
        public static Color PortMediumBorder { get { return current.PortMediumBorder; } }
        public static Color PortLowBackground { get { return current.PortLowBackground; } }
        public static Color PortLowBorder { get { return current.PortLowBorder; } }
        public static Color PortNumberUp { get { return current.PortNumberUp; } }
        public static Color PortNumberDown { get { return current.PortNumberDown; } }
        public static Color PortStatusUp { get { return current.PortStatusUp; } }
        public static Color PortSpeedUp { get { return current.PortSpeedUp; } }
        public static Color PortSpeedDown { get { return current.PortSpeedDown; } }
        public static Color PortUsageUp { get { return current.PortUsageUp; } }
        public static Color PortUsageDown { get { return current.PortUsageDown; } }
        public static Color PortUsageHigh { get { return current.PortUsageHigh; } }

        public static readonly Font BaseFont = new Font("Segoe UI", 9F, FontStyle.Regular);
        public static readonly Font BoldFont = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font HeaderFont = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        public static readonly Font SmallFont = new Font("Segoe UI", 8.25F, FontStyle.Regular);
        public static readonly Font SmallBoldFont = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        public static readonly Font MonoFont = CreateMonoFont(8.25F);
        public static readonly Font NavFont = new Font("Segoe UI", 10.5F, FontStyle.Regular);
        public static readonly Font NavBoldFont = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        public static readonly Font NavSmallFont = new Font("Segoe UI", 9F, FontStyle.Regular);
        public static readonly Font FilterFont = new Font("Segoe UI", 9F, FontStyle.Regular);
        public static readonly Font FilterBoldFont = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font DeviceNameFont = new Font("Segoe UI Semibold", 9.75F, FontStyle.Regular);
        public static readonly Font CardTitleFont = new Font("Segoe UI Semibold", 9.75F, FontStyle.Regular);
        public static readonly Font LegendFont = new Font("Segoe UI", 9F, FontStyle.Regular);

        /// <summary>
        /// Начальная установка темы из сохранённых настроек (без события).
        /// </summary>
        public static void Initialize(bool dark)
        {
            current = dark ? DarkPalette : LightPalette;
        }

        /// <summary>
        /// Переключение темы с сохранением выбора и уведомлением подписчиков.
        /// </summary>
        public static void SetDark(bool dark)
        {
            if (IsDark == dark)
                return;

            current = dark ? DarkPalette : LightPalette;

            try
            {
                Properties.Settings.Default.DarkTheme = dark;
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка сохранения темы: {ex.Message}");
            }

            EventHandler handler = ThemeChanged;
            if (handler != null)
                handler(null, EventArgs.Empty);
        }

        /// <summary>
        /// Подбирает цвет текста для текущей темы. Цвета светлой палитры
        /// (например, из Designer-файлов) переводятся в соответствующие
        /// цвета тёмной темы, чтобы надписи оставались читаемыми.
        /// </summary>
        public static Color MapForeground(Color color)
        {
            if (color == Color.White || color == Color.Transparent || color.A < 255)
                return color;

            Color mapped = MapRoleForeground(color);
            if (!mapped.IsEmpty)
                return mapped;

            if (color == SystemColors.ControlText ||
                color == Color.Black ||
                color == Color.FromArgb(64, 64, 64))
            {
                return Text2;
            }

            if (IsDark)
            {
                if (color == Color.FromArgb(96, 96, 96) ||
                    color == Color.FromArgb(107, 124, 144))
                {
                    return Muted;
                }

                if (color == Color.Blue)
                    return Accent;

                // Прочие тёмные серо-синие цвета, заданные в дизайнере,
                // на тёмном фоне заменяем на основной цвет текста.
                float luminance = (0.2126f * color.R + 0.7152f * color.G + 0.0722f * color.B) / 255f;
                int max = Math.Max(color.R, Math.Max(color.G, color.B));
                int min = Math.Min(color.R, Math.Min(color.G, color.B));
                float saturation = max == 0 ? 0f : (max - min) / (float)max;

                if (luminance < 0.5f && saturation < 0.45f)
                    return Text2;
            }

            return color;
        }

        private static Color MapRoleForeground(Color color)
        {
            if (MatchesRole(color, LightPalette.Text, DarkPalette.Text)) return Text;
            if (MatchesRole(color, LightPalette.Text2, DarkPalette.Text2)) return Text2;
            if (MatchesRole(color, LightPalette.Muted, DarkPalette.Muted)) return Muted;
            if (MatchesRole(color, LightPalette.HeaderText, DarkPalette.HeaderText)) return HeaderText;
            if (MatchesRole(color, LightPalette.Faint, DarkPalette.Faint)) return Faint;
            if (MatchesRole(color, LightPalette.GrayText, DarkPalette.GrayText)) return GrayText;
            if (MatchesRole(color, LightPalette.Accent, DarkPalette.Accent)) return Accent;
            if (MatchesRole(color, LightPalette.AccentHover, DarkPalette.AccentHover)) return AccentHover;
            if (MatchesRole(color, LightPalette.Green, DarkPalette.Green)) return Green;
            if (MatchesRole(color, LightPalette.Red, DarkPalette.Red)) return Red;
            if (MatchesRole(color, LightPalette.Amber, DarkPalette.Amber)) return Amber;
            return Color.Empty;
        }

        private static bool MatchesRole(Color color, Color light, Color dark)
        {
            return color == light || color == dark;
        }

        /// <summary>
        /// Оформление диалогового окна и всех вложенных элементов.
        /// </summary>
        public static void ApplyDialog(Form form)
        {
            if (form == null)
                return;

            form.BackColor = Surface;
            form.ForeColor = Text;
            form.Font = BaseFont;
            ApplyChildren(form);

            form.HandleCreated += (s, e) => ApplyTitleBar(form);
            if (form.IsHandleCreated)
                ApplyTitleBar(form);
        }

        private static void ApplyChildren(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                Button button = control as Button;
                if (button != null)
                    StyleSecondaryButton(button);

                TextBox textBox = control as TextBox;
                if (textBox != null)
                    StyleTextBox(textBox);

                ComboBox comboBox = control as ComboBox;
                if (comboBox != null)
                    StyleComboBox(comboBox);

                CheckBox checkBox = control as CheckBox;
                if (checkBox != null)
                {
                    checkBox.BackColor = Color.Transparent;
                    checkBox.ForeColor = Text2;
                    checkBox.Font = BaseFont;
                    checkBox.Cursor = Cursors.Hand;
                }
                else
                {
                    RadioButton radioButton = control as RadioButton;
                    if (radioButton != null)
                    {
                        radioButton.BackColor = Color.Transparent;
                        radioButton.ForeColor = Text2;
                        radioButton.Font = BaseFont;
                        radioButton.Cursor = Cursors.Hand;
                    }
                }

                GroupBox groupBox = control as GroupBox;
                if (groupBox != null)
                {
                    groupBox.ForeColor = Text2;
                    groupBox.BackColor = Surface2;
                    groupBox.Font = BoldFont;
                }

                LinkLabel link = control as LinkLabel;
                if (link != null)
                {
                    link.LinkColor = Accent;
                    link.ActiveLinkColor = AccentHover;
                    link.VisitedLinkColor = Accent;
                    link.Font = BaseFont;
                }

                Label label = control as Label;
                if (label != null &&
                    label.ForeColor != Color.White &&
                    label.ForeColor != Color.Transparent)
                {
                    label.ForeColor = MapForeground(label.ForeColor);
                }

                DataGridView grid = control as DataGridView;
                if (grid != null)
                    StyleDataGridView(grid);

                ProgressBar progress = control as ProgressBar;
                if (progress != null)
                    progress.Style = ProgressBarStyle.Continuous;

                if (control.HasChildren)
                    ApplyChildren(control);
            }
        }

        public static void StyleTextBox(TextBox textBox)
        {
            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.BackColor = Surface;
            textBox.ForeColor = Text;
            textBox.Font = BaseFont;
        }

        public static void StyleComboBox(ComboBox comboBox)
        {
            comboBox.FlatStyle = FlatStyle.Flat;
            comboBox.BackColor = Surface;
            comboBox.ForeColor = Text;
            comboBox.Font = BaseFont;

            // Стандартный ComboBox с DropDownList игнорирует тёмный BackColor,
            // поэтому в тёмной теме список рисуется владельцем.
            if (IsDark)
            {
                comboBox.DrawMode = DrawMode.OwnerDrawFixed;
                comboBox.DrawItem -= ComboBox_DrawItem;
                comboBox.DrawItem += ComboBox_DrawItem;
            }
            else
            {
                comboBox.DrawItem -= ComboBox_DrawItem;
                comboBox.DrawMode = DrawMode.Normal;
            }
        }

        private static void ComboBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;
            if (comboBox == null || e.Index < 0 || e.Index >= comboBox.Items.Count)
                return;

            bool isEdit = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
            bool isSelected = !isEdit && (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color backColor = isSelected ? AccentSoft : Surface;
            Color foreColor = isSelected ? Text : Text2;

            using (var brush = new SolidBrush(backColor))
                e.Graphics.FillRectangle(brush, e.Bounds);

            Rectangle textBounds = new Rectangle(
                e.Bounds.X + 3,
                e.Bounds.Y,
                Math.Max(0, e.Bounds.Width - 6),
                e.Bounds.Height);

            TextRenderer.DrawText(
                e.Graphics,
                comboBox.GetItemText(comboBox.Items[e.Index]),
                comboBox.Font,
                textBounds,
                foreColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            if (!isEdit && (e.State & DrawItemState.Focus) == DrawItemState.Focus)
                e.DrawFocusRectangle();
        }

        public static void StylePrimaryButton(Button button)
        {
            StyleFlatButton(button);
            button.BackColor = Primary;
            button.ForeColor = Color.White;
            button.FlatAppearance.BorderColor = Primary;
            button.FlatAppearance.MouseOverBackColor = PrimaryHover;
            button.FlatAppearance.MouseDownBackColor = PrimaryPressed;
        }

        public static void StyleSecondaryButton(Button button)
        {
            StyleFlatButton(button);
            button.BackColor = Surface;
            button.ForeColor = Text2;
            button.FlatAppearance.BorderColor = LineStrong;
            button.FlatAppearance.MouseOverBackColor = Surface2;
            button.FlatAppearance.MouseDownBackColor = AccentSoft;
        }

        public static void StyleDangerButton(Button button)
        {
            StyleFlatButton(button);
            button.BackColor = Surface;
            button.ForeColor = Red;
            button.FlatAppearance.BorderColor = RedBorder;
            button.FlatAppearance.MouseOverBackColor = RedSoft;
            button.FlatAppearance.MouseDownBackColor = RedSoftHover;
        }

        public static void StyleColoredButton(Button button, Color background, Color hover)
        {
            StyleFlatButton(button);
            button.BackColor = background;
            button.ForeColor = Color.White;
            button.FlatAppearance.BorderColor = background;
            button.FlatAppearance.MouseOverBackColor = hover;
            button.FlatAppearance.MouseDownBackColor = hover;
        }

        private static void StyleFlatButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.UseVisualStyleBackColor = false;
            button.Font = BoldFont;
            button.Cursor = Cursors.Hand;
        }

        /// <summary>
        /// Оформление контекстного меню (меню трея и строки устройства).
        /// В тёмной теме используется собственный рендерер, чтобы меню
        /// не оставалось светлым пятном на тёмном интерфейсе.
        /// </summary>
        public static void ApplyMenu(ContextMenuStrip menu)
        {
            if (menu == null)
                return;

            if (IsDark)
            {
                menu.BackColor = Surface;
                menu.ForeColor = Text;
                menu.Renderer = DarkMenuRendererInstance;
            }
            else
            {
                menu.BackColor = SystemColors.Control;
                menu.ForeColor = SystemColors.ControlText;
                menu.Renderer = null;
            }

            foreach (ToolStripItem item in menu.Items)
            {
                ToolStripMenuItem menuItem = item as ToolStripMenuItem;
                if (menuItem == null)
                    continue;

                if (string.Equals(menuItem.Tag as string, "danger", StringComparison.Ordinal))
                    menuItem.ForeColor = Red;
                else
                    menuItem.ForeColor = IsDark ? Text : SystemColors.ControlText;
            }
        }

        private static readonly ThemeMenuRenderer DarkMenuRendererInstance =
            new ThemeMenuRenderer();

        private sealed class ThemeColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Surface; } }
            public override Color MenuStripGradientBegin { get { return Surface; } }
            public override Color MenuStripGradientEnd { get { return Surface; } }
            public override Color MenuItemSelected { get { return Surface2; } }
            public override Color MenuItemSelectedGradientBegin { get { return Surface2; } }
            public override Color MenuItemSelectedGradientEnd { get { return Surface2; } }
            public override Color MenuItemPressedGradientBegin { get { return Surface2; } }
            public override Color MenuItemPressedGradientMiddle { get { return Surface2; } }
            public override Color MenuItemPressedGradientEnd { get { return Surface2; } }
            public override Color MenuItemBorder { get { return Line; } }
            public override Color MenuBorder { get { return LineStrong; } }
            public override Color ImageMarginGradientBegin { get { return Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Surface; } }
            public override Color ImageMarginGradientEnd { get { return Surface; } }
            public override Color SeparatorDark { get { return Line; } }
            public override Color SeparatorLight { get { return Line; } }
            public override Color ButtonSelectedHighlight { get { return Surface2; } }
            public override Color ButtonSelectedBorder { get { return Line; } }
            public override Color CheckBackground { get { return AccentSoft; } }
            public override Color CheckPressedBackground { get { return AccentSoftPressed; } }
            public override Color CheckSelectedBackground { get { return AccentSoft; } }
            public override Color ToolStripBorder { get { return LineStrong; } }
        }

        private sealed class ThemeMenuRenderer : ToolStripProfessionalRenderer
        {
            public ThemeMenuRenderer() : base(new ThemeColorTable())
            {
                RoundedEdges = false;
            }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (var brush = new SolidBrush(Surface))
                    e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using (var pen = new Pen(LineStrong))
                {
                    e.Graphics.DrawRectangle(
                        pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
                }
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                bool selected = e.Item.Selected ||
                    (e.Item.Pressed && e.Item.Enabled);

                if (!selected)
                    return;

                Color fill = e.Item.Pressed ? Surface3 : Surface2;
                using (var brush = new SolidBrush(fill))
                    e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (!e.Item.Enabled)
                    e.TextColor = Faint;
                else if (e.Item.ForeColor == SystemColors.ControlText ||
                         e.Item.ForeColor == Color.Empty)
                    e.TextColor = Text;

                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using (var pen = new Pen(Line))
                    e.Graphics.DrawLine(pen, 6, y, e.Item.Width - 6, y);
            }
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd, int attribute, ref int value, int size);

        /// <summary>
        /// Тёмная (или светлая) системная строка заголовка окна в Windows 10/11.
        /// На старых версиях Windows вызов безопасно игнорируется.
        /// </summary>
        public static void ApplyTitleBar(Form form)
        {
            if (form == null || !form.IsHandleCreated)
                return;

            try
            {
                int useDark = IsDark ? 1 : 0;
                int attribute = 20; // DWMWA_USE_IMMERSIVE_DARK_MODE
                if (DwmSetWindowAttribute(form.Handle, attribute, ref useDark, sizeof(int)) != 0)
                {
                    attribute = 19; // для Windows 10 1809–1909
                    DwmSetWindowAttribute(form.Handle, attribute, ref useDark, sizeof(int));
                }
            }
            catch (Exception)
            {
                // На Windows без поддержки атрибута оставляем системную строку.
            }
        }

        /// <summary>
        /// Моноширинный шрифт для адресов. Если Consolas в системе нет,
        /// жёстко откатываемся на системный monospace (GenericMonospace),
        /// чтобы IP-адреса всегда были моноширинными.
        /// </summary>
        private static Font CreateMonoFont(float size)
        {
            Font font = new Font("Consolas", size, FontStyle.Regular);
            if (string.Equals(font.Name, "Consolas", StringComparison.OrdinalIgnoreCase))
                return font;

            font.Dispose();
            return new Font(FontFamily.GenericMonospace, size, FontStyle.Regular);
        }

        public static void StyleDataGridView(DataGridView grid)
        {
            if (grid == null)
                return;

            grid.BackgroundColor = Surface;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.EnableHeadersVisualStyles = false;
            grid.GridColor = GridLine;
            grid.Font = BaseFont;

            DataGridViewCellStyle headerStyle = new DataGridViewCellStyle();
            headerStyle.BackColor = Surface2;
            headerStyle.ForeColor = HeaderText;
            headerStyle.Font = HeaderFont;
            headerStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            headerStyle.Padding = new Padding(8, 0, 4, 0);
            headerStyle.SelectionBackColor = Surface2;
            headerStyle.SelectionForeColor = HeaderText;
            grid.ColumnHeadersDefaultCellStyle = headerStyle;
            grid.ColumnHeadersHeight = 34;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            DataGridViewCellStyle cellStyle = new DataGridViewCellStyle();
            cellStyle.BackColor = Surface;
            cellStyle.ForeColor = Text2;
            cellStyle.Font = SmallFont;
            cellStyle.Padding = new Padding(8, 0, 4, 0);
            cellStyle.SelectionBackColor = AccentSoft;
            cellStyle.SelectionForeColor = Text;
            grid.DefaultCellStyle = cellStyle;

            DataGridViewCellStyle rowHeaderStyle = new DataGridViewCellStyle();
            rowHeaderStyle.BackColor = Surface2;
            rowHeaderStyle.ForeColor = Faint;
            rowHeaderStyle.Font = SmallFont;
            rowHeaderStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            rowHeaderStyle.SelectionBackColor = AccentSoft;
            rowHeaderStyle.SelectionForeColor = Accent;
            grid.RowHeadersDefaultCellStyle = rowHeaderStyle;

            grid.RowTemplate.Height = 30;
            TryEnableDoubleBuffering(grid);
        }

        private static void TryEnableDoubleBuffering(DataGridView grid)
        {
            try
            {
                PropertyInfo property = typeof(DataGridView).GetProperty(
                    "DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
                if (property != null)
                    property.SetValue(grid, true, null);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Не удалось включить двойную буферизацию: {ex.Message}");
            }
        }
    }
}
