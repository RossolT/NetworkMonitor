using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace NetworkMonitor
{
    /// <summary>
    /// Единый стиль интерфейса: цвета, шрифты и оформление стандартных
    /// элементов WinForms повторяют утверждённый макет.
    /// </summary>
    internal static class ThemeManager
    {
        public static readonly Color Background = Color.FromArgb(243, 244, 246);
        public static readonly Color Surface = Color.White;
        public static readonly Color Surface2 = Color.FromArgb(249, 250, 251);
        public static readonly Color Surface3 = Color.FromArgb(243, 244, 246);
        public static readonly Color SidePanel = Color.White;
        public static readonly Color Line = Color.FromArgb(229, 231, 235);
        public static readonly Color LineStrong = Color.FromArgb(209, 213, 219);
        public static readonly Color Text = Color.FromArgb(31, 41, 55);
        public static readonly Color Text2 = Color.FromArgb(55, 65, 81);
        public static readonly Color Muted = Color.FromArgb(75, 85, 99);
        public static readonly Color HeaderText = Color.FromArgb(107, 114, 128);
        public static readonly Color Faint = Color.FromArgb(156, 163, 175);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        public static readonly Color AccentSoft = Color.FromArgb(239, 246, 255);
        public static readonly Color Green = Color.FromArgb(21, 128, 61);
        public static readonly Color GreenSoft = Color.FromArgb(240, 253, 244);
        public static readonly Color GreenBorder = Color.FromArgb(187, 247, 208);
        public static readonly Color Red = Color.FromArgb(185, 28, 28);
        public static readonly Color RedSoft = Color.FromArgb(254, 242, 242);
        public static readonly Color RedBorder = Color.FromArgb(254, 202, 202);
        public static readonly Color RedRow = Color.FromArgb(254, 242, 242);
        public static readonly Color Amber = Color.FromArgb(180, 83, 9);
        public static readonly Color GraySoft = Color.FromArgb(243, 244, 246);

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
                    if (label.ForeColor == SystemColors.ControlText ||
                        label.ForeColor == Color.Black ||
                        label.ForeColor == Color.FromArgb(64, 64, 64))
                    {
                        label.ForeColor = Text2;
                    }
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
        }

        public static void StylePrimaryButton(Button button)
        {
            StyleFlatButton(button);
            button.BackColor = Accent;
            button.ForeColor = Color.White;
            button.FlatAppearance.BorderColor = Accent;
            button.FlatAppearance.MouseOverBackColor = AccentHover;
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 64, 175);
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
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(254, 226, 226);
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
            grid.GridColor = Color.FromArgb(243, 244, 246);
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
