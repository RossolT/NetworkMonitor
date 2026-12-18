using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NetworkMonitor
{
    /// <summary>
    /// Окно журнала событий: недоступности и восстановления устройств.
    /// Открывается из боковой панели главного окна.
    /// </summary>
    public class EventLogForm : Form
    {
        private DataGridView grid;
        private ComboBox cmbFilter;
        private Button btnRefresh;
        private Button btnClear;
        private Button btnClose;
        private Label lblSummary;

        public EventLogForm()
        {
            InitializeUi();
            ThemeManager.ApplyDialog(this);
            ThemeManager.StyleDangerButton(btnClear);
            LoadEvents();
        }

        private void InitializeUi()
        {
            this.Text = "Журнал событий";
            this.ClientSize = new Size(760, 444);
            this.MinimumSize = new Size(680, 360);
            this.StartPosition = FormStartPosition.CenterParent;
            this.ShowInTaskbar = false;
            this.KeyPreview = true;

            cmbFilter = new ThemedComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(12, 12),
                Size = new Size(180, 26),
                TabIndex = 0
            };
            cmbFilter.Items.AddRange(new object[]
            {
                "Все события",
                "Недоступности",
                "Восстановления"
            });
            cmbFilter.SelectedIndex = 0;
            cmbFilter.SelectedIndexChanged += (s, e) => LoadEvents();

            btnRefresh = new Button
            {
                Text = "Обновить",
                Location = new Point(470, 12),
                Size = new Size(84, 28),
                TabIndex = 1
            };
            btnRefresh.Click += (s, e) => LoadEvents();

            btnClear = new Button
            {
                Text = "Очистить",
                Location = new Point(562, 12),
                Size = new Size(94, 28),
                TabIndex = 2
            };
            btnClear.Click += btnClear_Click;

            btnClose = new Button
            {
                Text = "Закрыть",
                Location = new Point(664, 12),
                Size = new Size(84, 28),
                TabIndex = 3,
                DialogResult = DialogResult.OK
            };

            grid = new DataGridView
            {
                Location = new Point(12, 52),
                Size = new Size(736, 356),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
                ColumnHeadersHeight = 34,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(237, 241, 246),
                MultiSelect = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                RowTemplate = { Height = 28 },
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                TabIndex = 4
            };

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "TimeColumn",
                HeaderText = "🕒 Время",
                DataPropertyName = "TimeText",
                FillWeight = 145,
                MinimumWidth = 130,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "DeviceColumn",
                HeaderText = "📱 Устройство",
                DataPropertyName = "DeviceText",
                FillWeight = 360,
                MinimumWidth = 220,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "TypeColumn",
                HeaderText = "📊 Событие",
                DataPropertyName = "TypeText",
                FillWeight = 130,
                MinimumWidth = 120,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "DowntimeColumn",
                HeaderText = "⏰ Простой",
                DataPropertyName = "DowntimeText",
                FillWeight = 100,
                MinimumWidth = 90,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            });
            grid.CellFormatting += grid_CellFormatting;

            lblSummary = new Label
            {
                Text = string.Empty,
                Location = new Point(12, 416),
                Size = new Size(736, 18),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = ThemeManager.Faint,
                Font = ThemeManager.SmallFont,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            this.Controls.Add(cmbFilter);
            this.Controls.Add(btnRefresh);
            this.Controls.Add(btnClear);
            this.Controls.Add(btnClose);
            this.Controls.Add(grid);
            this.Controls.Add(lblSummary);

            this.AcceptButton = btnRefresh;
            this.CancelButton = btnClose;

            ThemeManager.StyleSecondaryButton(btnRefresh);
            ThemeManager.StyleSecondaryButton(btnClose);
        }

        private void LoadEvents()
        {
            NetworkEventType? filter = null;

            if (cmbFilter.SelectedIndex == 1)
                filter = NetworkEventType.Offline;
            else if (cmbFilter.SelectedIndex == 2)
                filter = NetworkEventType.Recovered;

            List<NetworkEvent> items = EventJournal.Events
                .Where(item => !filter.HasValue || item.Type == filter.Value)
                .OrderByDescending(item => item.Time)
                .ToList();

            grid.DataSource = null;
            grid.DataSource = items;
            grid.ClearSelection();

            lblSummary.Text = items.Count == 0
                ? "Событий пока нет — недоступности и восстановления появятся здесь автоматически"
                : $"Показано событий: {items.Count}";
        }

        private void grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].Name != "TypeColumn")
                return;

            var item = grid.Rows[e.RowIndex].DataBoundItem as NetworkEvent;
            if (item == null)
                return;

            e.CellStyle.ForeColor = item.Type == NetworkEventType.Recovered
                ? ThemeManager.Green
                : ThemeManager.Red;
            e.CellStyle.Font = ThemeManager.BoldFont;
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(
                    "Очистить весь журнал событий?",
                    "Журнал событий",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            EventJournal.Clear();
            LoadEvents();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);

            // Пока окно открыто, мониторинг продолжает работать —
            // обновляем список при возвращении в окно.
            LoadEvents();
        }
    }
}
