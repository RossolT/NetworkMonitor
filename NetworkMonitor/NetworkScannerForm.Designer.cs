using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace NetworkMonitor
{
    partial class NetworkScannerForm
    {
        private Button btnScan;
        private Button btnAddSelected;
        private Button btnClose;
        private TextBox txtSubnet;
        private DataGridView dataGridViewResults;
        private ProgressBar progressBar;
        private Label lblStatus;
        private Label lblSubnet;

        /// <summary>
        /// Required designer variable.
        /// </summary>
        private IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.lblSubnet = new System.Windows.Forms.Label();
            this.txtSubnet = new System.Windows.Forms.TextBox();
            this.btnScan = new System.Windows.Forms.Button();
            this.progressBar = new System.Windows.Forms.ProgressBar();
            this.lblStatus = new System.Windows.Forms.Label();
            this.dataGridViewResults = new System.Windows.Forms.DataGridView();
            this.btnAddSelected = new System.Windows.Forms.Button();
            this.btnClose = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewResults)).BeginInit();
            this.SuspendLayout();
            // 
            // lblSubnet
            // 
            this.lblSubnet.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblSubnet.Location = new System.Drawing.Point(20, 20);
            this.lblSubnet.Name = "lblSubnet";
            this.lblSubnet.Size = new System.Drawing.Size(180, 20);
            this.lblSubnet.TabIndex = 0;
            this.lblSubnet.Text = "Подсеть для сканирования:";
            // 
            // txtSubnet
            // 
            this.txtSubnet.Location = new System.Drawing.Point(206, 17);
            this.txtSubnet.Name = "txtSubnet";
            this.txtSubnet.Size = new System.Drawing.Size(120, 20);
            this.txtSubnet.TabIndex = 1;
            this.txtSubnet.Text = "192.168.1.";
            // 
            // btnScan
            // 
            this.btnScan.BackColor = System.Drawing.SystemColors.Control;
            this.btnScan.Location = new System.Drawing.Point(332, 12);
            this.btnScan.Name = "btnScan";
            this.btnScan.Size = new System.Drawing.Size(140, 30);
            this.btnScan.TabIndex = 2;
            this.btnScan.Text = "Начать сканирование";
            this.btnScan.UseVisualStyleBackColor = true;
            this.btnScan.Click += new System.EventHandler(this.BtnScan_Click);
            // 
            // progressBar
            // 
            this.progressBar.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.progressBar.Location = new System.Drawing.Point(20, 55);
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new System.Drawing.Size(769, 20);
            this.progressBar.TabIndex = 3;
            this.progressBar.Visible = false;
            // 
            // lblStatus
            // 
            this.lblStatus.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblStatus.ForeColor = System.Drawing.Color.Blue;
            this.lblStatus.Location = new System.Drawing.Point(20, 80);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(400, 20);
            this.lblStatus.TabIndex = 4;
            this.lblStatus.Text = "Готов к сканированию";
            // 
            // dataGridViewResults
            // 
            this.dataGridViewResults.AllowUserToAddRows = false;
            this.dataGridViewResults.AllowUserToDeleteRows = false;
            this.dataGridViewResults.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dataGridViewResults.BackgroundColor = System.Drawing.Color.White;
            this.dataGridViewResults.Location = new System.Drawing.Point(20, 110);
            this.dataGridViewResults.MultiSelect = false;
            this.dataGridViewResults.Name = "dataGridViewResults";
            this.dataGridViewResults.ReadOnly = true;
            this.dataGridViewResults.RowHeadersVisible = false;
            this.dataGridViewResults.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewResults.Size = new System.Drawing.Size(770, 380);
            this.dataGridViewResults.TabIndex = 5;
            this.dataGridViewResults.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DataGridViewResults_CellDoubleClick);
            this.dataGridViewResults.SelectionChanged += new System.EventHandler(this.DataGridViewResults_SelectionChanged);
            // 
            // btnAddSelected
            // 
            this.btnAddSelected.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnAddSelected.BackColor = System.Drawing.SystemColors.Control;
            this.btnAddSelected.Enabled = false;
            this.btnAddSelected.Location = new System.Drawing.Point(20, 506);
            this.btnAddSelected.Name = "btnAddSelected";
            this.btnAddSelected.Size = new System.Drawing.Size(219, 30);
            this.btnAddSelected.TabIndex = 6;
            this.btnAddSelected.Text = "Добавить выбранное устройство";
            this.btnAddSelected.UseVisualStyleBackColor = true;
            this.btnAddSelected.Click += new System.EventHandler(this.BtnAddSelected_Click);
            // 
            // btnClose
            // 
            this.btnClose.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClose.BackColor = System.Drawing.SystemColors.Control;
            this.btnClose.Location = new System.Drawing.Point(689, 506);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(100, 30);
            this.btnClose.TabIndex = 7;
            this.btnClose.Text = "Закрыть";
            this.btnClose.UseVisualStyleBackColor = true;
            this.btnClose.Click += new System.EventHandler(this.btnClose_Click);
            // 
            // NetworkScannerForm
            // 
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(240)))), ((int)(((byte)(240)))));
            this.ClientSize = new System.Drawing.Size(801, 553);
            this.Controls.Add(this.lblSubnet);
            this.Controls.Add(this.txtSubnet);
            this.Controls.Add(this.btnScan);
            this.Controls.Add(this.progressBar);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.dataGridViewResults);
            this.Controls.Add(this.btnAddSelected);
            this.Controls.Add(this.btnClose);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "NetworkScannerForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Сканер сети";
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewResults)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private void ConfigureDataGridView()
        {
            dataGridViewResults.AutoGenerateColumns = false;
            dataGridViewResults.Columns.Clear();

            // Колонка IP-адреса
            dataGridViewResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "IPColumn",
                HeaderText = "IP Адрес",
                DataPropertyName = "IPAddress",
                Width = 120
            });

            // Колонка имени хоста
            dataGridViewResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "HostNameColumn",
                HeaderText = "Имя хоста",
                DataPropertyName = "HostName",
                Width = 150
            });

            // Колонка MAC-адреса
            dataGridViewResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "MacColumn",
                HeaderText = "MAC Адрес",
                DataPropertyName = "MacAddress",
                Width = 120
            });

            // Колонка статуса
            dataGridViewResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "StatusColumn",
                HeaderText = "Статус",
                DataPropertyName = "Status",
                Width = 100
            });

            // Колонка времени ответа
            dataGridViewResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "ResponseTimeColumn",
                HeaderText = "Время ответа (мс)",
                DataPropertyName = "ResponseTime",
                Width = 120
            });

            // Колонка типа устройства
            dataGridViewResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "DeviceTypeColumn",
                HeaderText = "Тип устройства",
                DataPropertyName = "DeviceType",
                Width = 150
            });

            dataGridViewResults.DataSource = bindingResults;
        }

        #endregion
    }
}