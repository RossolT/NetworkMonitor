using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace NetworkMonitor
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private DataGridView dataGridViewDevices;
        private Panel gridPanel;
        private Panel sidePanel;
        private Panel headerPanel;
        private DeviceFilterBar filterBar;
        private PictureBox picBrand;
        private Label lblBrandName;
        private Label lblBrandSub;
        private Label lblGroupDevices;
        private Label lblGroupService;
        private Label lblUpdated;
        private PanelIconButton btnAddDevice;
        private PanelIconButton btnRemoveDevice;
        private PanelIconButton btnMoveUp;
        private PanelIconButton btnMoveDown;
        private PanelIconButton btnNetworkScanner;
        private PanelIconButton btnExportImport;
        private PanelIconButton btnTelegrammSet;
        private PanelIconButton btnRefresh;
        private PanelIconButton btnEventLog;
        private PanelIconButton btnTheme;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.dataGridViewDevices = new System.Windows.Forms.DataGridView();
            this.gridPanel = new System.Windows.Forms.Panel();
            this.sidePanel = new System.Windows.Forms.Panel();
            this.btnTheme = new NetworkMonitor.PanelIconButton();
            this.btnEventLog = new NetworkMonitor.PanelIconButton();
            this.btnTelegrammSet = new NetworkMonitor.PanelIconButton();
            this.btnExportImport = new NetworkMonitor.PanelIconButton();
            this.btnNetworkScanner = new NetworkMonitor.PanelIconButton();
            this.lblGroupService = new System.Windows.Forms.Label();
            this.btnRemoveDevice = new NetworkMonitor.PanelIconButton();
            this.btnMoveDown = new NetworkMonitor.PanelIconButton();
            this.btnMoveUp = new NetworkMonitor.PanelIconButton();
            this.btnAddDevice = new NetworkMonitor.PanelIconButton();
            this.lblGroupDevices = new System.Windows.Forms.Label();
            this.lblBrandSub = new System.Windows.Forms.Label();
            this.lblBrandName = new System.Windows.Forms.Label();
            this.picBrand = new System.Windows.Forms.PictureBox();
            this.headerPanel = new System.Windows.Forms.Panel();
            this.btnRefresh = new NetworkMonitor.PanelIconButton();
            this.lblUpdated = new System.Windows.Forms.Label();
            this.filterBar = new NetworkMonitor.DeviceFilterBar();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewDevices)).BeginInit();
            this.gridPanel.SuspendLayout();
            this.sidePanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picBrand)).BeginInit();
            this.headerPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // dataGridViewDevices
            // 
            this.dataGridViewDevices.AllowUserToAddRows = false;
            this.dataGridViewDevices.AllowUserToDeleteRows = false;
            this.dataGridViewDevices.AllowUserToResizeRows = false;
            this.dataGridViewDevices.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dataGridViewDevices.AutoGenerateColumns = false;
            this.dataGridViewDevices.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dataGridViewDevices.BackgroundColor = System.Drawing.Color.White;
            this.dataGridViewDevices.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dataGridViewDevices.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dataGridViewDevices.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
            this.dataGridViewDevices.ColumnHeadersHeight = 34;
            this.dataGridViewDevices.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dataGridViewDevices.EnableHeadersVisualStyles = false;
            this.dataGridViewDevices.GridColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.dataGridViewDevices.Location = new System.Drawing.Point(1, 1);
            this.dataGridViewDevices.Name = "dataGridViewDevices";
            this.dataGridViewDevices.ReadOnly = true;
            this.dataGridViewDevices.RowHeadersVisible = false;
            this.dataGridViewDevices.RowTemplate.Height = 30;
            this.dataGridViewDevices.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.dataGridViewDevices.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dataGridViewDevices.Size = new System.Drawing.Size(910, 550);
            this.dataGridViewDevices.TabIndex = 0;
            this.dataGridViewDevices.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dataGridViewDevices_CellFormatting);
            // 
            // gridPanel
            // 
            this.gridPanel.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gridPanel.BackColor = System.Drawing.Color.White;
            this.gridPanel.Controls.Add(this.dataGridViewDevices);
            this.gridPanel.Location = new System.Drawing.Point(272, 72);
            this.gridPanel.Name = "gridPanel";
            this.gridPanel.Size = new System.Drawing.Size(912, 552);
            this.gridPanel.TabIndex = 0;
            // 
            // sidePanel
            // 
            this.sidePanel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.sidePanel.BackColor = System.Drawing.Color.White;
            this.sidePanel.Controls.Add(this.btnTheme);
            this.sidePanel.Controls.Add(this.btnEventLog);
            this.sidePanel.Controls.Add(this.btnTelegrammSet);
            this.sidePanel.Controls.Add(this.btnExportImport);
            this.sidePanel.Controls.Add(this.btnNetworkScanner);
            this.sidePanel.Controls.Add(this.lblGroupService);
            this.sidePanel.Controls.Add(this.btnRemoveDevice);
            this.sidePanel.Controls.Add(this.btnMoveDown);
            this.sidePanel.Controls.Add(this.btnMoveUp);
            this.sidePanel.Controls.Add(this.btnAddDevice);
            this.sidePanel.Controls.Add(this.lblGroupDevices);
            this.sidePanel.Controls.Add(this.lblBrandSub);
            this.sidePanel.Controls.Add(this.lblBrandName);
            this.sidePanel.Controls.Add(this.picBrand);
            this.sidePanel.Location = new System.Drawing.Point(0, 0);
            this.sidePanel.Name = "sidePanel";
            this.sidePanel.Size = new System.Drawing.Size(256, 640);
            this.sidePanel.TabIndex = 1;
            //
            // btnTheme
            //
            this.btnTheme.BackColor = System.Drawing.Color.Transparent;
            this.btnTheme.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnTheme.FlatAppearance.BorderSize = 0;
            this.btnTheme.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.btnTheme.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(250)))), ((int)(((byte)(251)))));
            this.btnTheme.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnTheme.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnTheme.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(65)))), ((int)(((byte)(81)))));
            this.btnTheme.Location = new System.Drawing.Point(16, 346);
            this.btnTheme.Name = "btnTheme";
            this.btnTheme.Padding = new System.Windows.Forms.Padding(34, 0, 0, 0);
            this.btnTheme.Size = new System.Drawing.Size(224, 34);
            this.btnTheme.TabIndex = 12;
            this.btnTheme.Text = "Тёмная тема";
            this.btnTheme.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnTheme.UseVisualStyleBackColor = false;
            this.btnTheme.Click += new System.EventHandler(this.btnTheme_Click);
            //
            // btnEventLog
            // 
            this.btnEventLog.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnEventLog.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(246)))), ((int)(((byte)(255)))));
            this.btnEventLog.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnEventLog.FlatAppearance.BorderSize = 0;
            this.btnEventLog.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(191)))), ((int)(((byte)(219)))), ((int)(((byte)(254)))));
            this.btnEventLog.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(219)))), ((int)(((byte)(234)))), ((int)(((byte)(254)))));
            this.btnEventLog.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEventLog.Font = new System.Drawing.Font("Segoe UI Semibold", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnEventLog.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(99)))), ((int)(((byte)(235)))));
            this.btnEventLog.Location = new System.Drawing.Point(28, 580);
            this.btnEventLog.Name = "btnEventLog";
            this.btnEventLog.Size = new System.Drawing.Size(200, 30);
            this.btnEventLog.TabIndex = 13;
            this.btnEventLog.Text = "Журнал событий →";
            this.btnEventLog.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnEventLog.UseVisualStyleBackColor = false;
            this.btnEventLog.Click += new System.EventHandler(this.btnEventLog_Click);
            // 
            // btnTelegrammSet
            // 
            this.btnTelegrammSet.BackColor = System.Drawing.Color.Transparent;
            this.btnTelegrammSet.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnTelegrammSet.FlatAppearance.BorderSize = 0;
            this.btnTelegrammSet.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.btnTelegrammSet.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(250)))), ((int)(((byte)(251)))));
            this.btnTelegrammSet.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnTelegrammSet.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnTelegrammSet.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(65)))), ((int)(((byte)(81)))));
            this.btnTelegrammSet.Location = new System.Drawing.Point(16, 270);
            this.btnTelegrammSet.Name = "btnTelegrammSet";
            this.btnTelegrammSet.Padding = new System.Windows.Forms.Padding(34, 0, 0, 0);
            this.btnTelegrammSet.Size = new System.Drawing.Size(224, 34);
            this.btnTelegrammSet.TabIndex = 10;
            this.btnTelegrammSet.Text = "Настройки оповещения";
            this.btnTelegrammSet.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnTelegrammSet.UseVisualStyleBackColor = false;
            this.btnTelegrammSet.Click += new System.EventHandler(this.btnNotificationSettings_Click);
            // 
            // btnExportImport
            // 
            this.btnExportImport.BackColor = System.Drawing.Color.Transparent;
            this.btnExportImport.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnExportImport.FlatAppearance.BorderSize = 0;
            this.btnExportImport.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.btnExportImport.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(250)))), ((int)(((byte)(251)))));
            this.btnExportImport.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnExportImport.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnExportImport.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(65)))), ((int)(((byte)(81)))));
            this.btnExportImport.Location = new System.Drawing.Point(16, 308);
            this.btnExportImport.Name = "btnExportImport";
            this.btnExportImport.Padding = new System.Windows.Forms.Padding(34, 0, 0, 0);
            this.btnExportImport.Size = new System.Drawing.Size(224, 34);
            this.btnExportImport.TabIndex = 11;
            this.btnExportImport.Text = "Экспорт / Импорт";
            this.btnExportImport.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnExportImport.UseVisualStyleBackColor = false;
            this.btnExportImport.Click += new System.EventHandler(this.btnExportImport_Click);
            // 
            // btnNetworkScanner
            // 
            this.btnNetworkScanner.BackColor = System.Drawing.Color.Transparent;
            this.btnNetworkScanner.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnNetworkScanner.FlatAppearance.BorderSize = 0;
            this.btnNetworkScanner.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.btnNetworkScanner.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(250)))), ((int)(((byte)(251)))));
            this.btnNetworkScanner.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNetworkScanner.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnNetworkScanner.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(65)))), ((int)(((byte)(81)))));
            this.btnNetworkScanner.Location = new System.Drawing.Point(16, 232);
            this.btnNetworkScanner.Name = "btnNetworkScanner";
            this.btnNetworkScanner.Padding = new System.Windows.Forms.Padding(34, 0, 0, 0);
            this.btnNetworkScanner.Size = new System.Drawing.Size(224, 34);
            this.btnNetworkScanner.TabIndex = 9;
            this.btnNetworkScanner.Text = "Сканер сети";
            this.btnNetworkScanner.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnNetworkScanner.UseVisualStyleBackColor = false;
            this.btnNetworkScanner.Click += new System.EventHandler(this.BtnNetworkScanner_Click);
            // 
            // lblGroupService
            // 
            this.lblGroupService.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lblGroupService.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(156)))), ((int)(((byte)(163)))), ((int)(((byte)(175)))));
            this.lblGroupService.Location = new System.Drawing.Point(16, 214);
            this.lblGroupService.Name = "lblGroupService";
            this.lblGroupService.Size = new System.Drawing.Size(224, 14);
            this.lblGroupService.TabIndex = 8;
            this.lblGroupService.Text = "СЕРВИС";
            // 
            // btnRemoveDevice
            // 
            this.btnRemoveDevice.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(254)))), ((int)(((byte)(242)))), ((int)(((byte)(242)))));
            this.btnRemoveDevice.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRemoveDevice.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(254)))), ((int)(((byte)(202)))), ((int)(((byte)(202)))));
            this.btnRemoveDevice.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(254)))), ((int)(((byte)(202)))), ((int)(((byte)(202)))));
            this.btnRemoveDevice.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(254)))), ((int)(((byte)(226)))), ((int)(((byte)(226)))));
            this.btnRemoveDevice.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRemoveDevice.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnRemoveDevice.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(185)))), ((int)(((byte)(28)))), ((int)(((byte)(28)))));
            this.btnRemoveDevice.Location = new System.Drawing.Point(16, 164);
            this.btnRemoveDevice.Name = "btnRemoveDevice";
            this.btnRemoveDevice.Padding = new System.Windows.Forms.Padding(34, 0, 0, 0);
            this.btnRemoveDevice.Size = new System.Drawing.Size(224, 34);
            this.btnRemoveDevice.TabIndex = 7;
            this.btnRemoveDevice.Text = "Удалить устройство";
            this.btnRemoveDevice.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnRemoveDevice.UseVisualStyleBackColor = false;
            this.btnRemoveDevice.Click += new System.EventHandler(this.btnRemoveDevice_Click);
            // 
            // btnMoveDown
            // 
            this.btnMoveDown.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(250)))), ((int)(((byte)(251)))));
            this.btnMoveDown.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnMoveDown.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(229)))), ((int)(((byte)(231)))), ((int)(((byte)(235)))));
            this.btnMoveDown.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(226)))), ((int)(((byte)(236)))), ((int)(((byte)(250)))));
            this.btnMoveDown.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.btnMoveDown.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnMoveDown.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnMoveDown.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(65)))), ((int)(((byte)(81)))));
            this.btnMoveDown.Location = new System.Drawing.Point(132, 128);
            this.btnMoveDown.Name = "btnMoveDown";
            this.btnMoveDown.Padding = new System.Windows.Forms.Padding(32, 0, 0, 0);
            this.btnMoveDown.Size = new System.Drawing.Size(108, 30);
            this.btnMoveDown.TabIndex = 6;
            this.btnMoveDown.Text = "Вниз";
            this.btnMoveDown.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnMoveDown.UseVisualStyleBackColor = false;
            this.btnMoveDown.Click += new System.EventHandler(this.btnMoveDown_Click);
            // 
            // btnMoveUp
            // 
            this.btnMoveUp.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(250)))), ((int)(((byte)(251)))));
            this.btnMoveUp.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnMoveUp.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(229)))), ((int)(((byte)(231)))), ((int)(((byte)(235)))));
            this.btnMoveUp.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(226)))), ((int)(((byte)(236)))), ((int)(((byte)(250)))));
            this.btnMoveUp.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.btnMoveUp.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnMoveUp.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnMoveUp.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(65)))), ((int)(((byte)(81)))));
            this.btnMoveUp.Location = new System.Drawing.Point(16, 128);
            this.btnMoveUp.Name = "btnMoveUp";
            this.btnMoveUp.Padding = new System.Windows.Forms.Padding(32, 0, 0, 0);
            this.btnMoveUp.Size = new System.Drawing.Size(108, 30);
            this.btnMoveUp.TabIndex = 5;
            this.btnMoveUp.Text = "Вверх";
            this.btnMoveUp.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnMoveUp.UseVisualStyleBackColor = false;
            this.btnMoveUp.Click += new System.EventHandler(this.btnMoveUp_Click);
            // 
            // btnAddDevice
            // 
            this.btnAddDevice.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(99)))), ((int)(((byte)(235)))));
            this.btnAddDevice.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAddDevice.FlatAppearance.BorderSize = 0;
            this.btnAddDevice.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(64)))), ((int)(((byte)(175)))));
            this.btnAddDevice.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(29)))), ((int)(((byte)(78)))), ((int)(((byte)(216)))));
            this.btnAddDevice.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAddDevice.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnAddDevice.ForeColor = System.Drawing.Color.White;
            this.btnAddDevice.Location = new System.Drawing.Point(16, 86);
            this.btnAddDevice.Name = "btnAddDevice";
            this.btnAddDevice.Padding = new System.Windows.Forms.Padding(34, 0, 0, 0);
            this.btnAddDevice.Size = new System.Drawing.Size(224, 36);
            this.btnAddDevice.TabIndex = 4;
            this.btnAddDevice.Text = "Добавить устройство";
            this.btnAddDevice.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnAddDevice.UseVisualStyleBackColor = false;
            this.btnAddDevice.Click += new System.EventHandler(this.btnAddDevice_Click);
            // 
            // lblGroupDevices
            // 
            this.lblGroupDevices.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lblGroupDevices.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(156)))), ((int)(((byte)(163)))), ((int)(((byte)(175)))));
            this.lblGroupDevices.Location = new System.Drawing.Point(16, 68);
            this.lblGroupDevices.Name = "lblGroupDevices";
            this.lblGroupDevices.Size = new System.Drawing.Size(224, 14);
            this.lblGroupDevices.TabIndex = 3;
            this.lblGroupDevices.Text = "УСТРОЙСТВА";
            // 
            // lblBrandSub
            // 
            this.lblBrandSub.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lblBrandSub.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(156)))), ((int)(((byte)(163)))), ((int)(((byte)(175)))));
            this.lblBrandSub.Location = new System.Drawing.Point(60, 38);
            this.lblBrandSub.Name = "lblBrandSub";
            this.lblBrandSub.Size = new System.Drawing.Size(180, 15);
            this.lblBrandSub.TabIndex = 2;
            this.lblBrandSub.Text = "Мониторинг сети";
            // 
            // lblBrandName
            // 
            this.lblBrandName.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lblBrandName.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(41)))), ((int)(((byte)(55)))));
            this.lblBrandName.Location = new System.Drawing.Point(60, 16);
            this.lblBrandName.Name = "lblBrandName";
            this.lblBrandName.Size = new System.Drawing.Size(180, 20);
            this.lblBrandName.TabIndex = 1;
            this.lblBrandName.Text = "NetworkMonitor";
            // 
            // picBrand
            // 
            this.picBrand.BackColor = System.Drawing.Color.Transparent;
            this.picBrand.Image = global::NetworkMonitor.Properties.Resources.monImage;
            this.picBrand.Location = new System.Drawing.Point(16, 16);
            this.picBrand.Name = "picBrand";
            this.picBrand.Size = new System.Drawing.Size(36, 36);
            this.picBrand.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picBrand.TabIndex = 0;
            this.picBrand.TabStop = false;
            // 
            // headerPanel
            // 
            this.headerPanel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.headerPanel.BackColor = System.Drawing.Color.White;
            this.headerPanel.Controls.Add(this.btnRefresh);
            this.headerPanel.Controls.Add(this.lblUpdated);
            this.headerPanel.Controls.Add(this.filterBar);
            this.headerPanel.Location = new System.Drawing.Point(256, 0);
            this.headerPanel.Name = "headerPanel";
            this.headerPanel.Size = new System.Drawing.Size(944, 56);
            this.headerPanel.TabIndex = 2;
            // 
            // btnRefresh
            // 
            this.btnRefresh.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRefresh.BackColor = System.Drawing.Color.White;
            this.btnRefresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRefresh.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(209)))), ((int)(((byte)(213)))), ((int)(((byte)(219)))));
            this.btnRefresh.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(246)))), ((int)(((byte)(255)))));
            this.btnRefresh.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(250)))), ((int)(((byte)(251)))));
            this.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefresh.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnRefresh.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(55)))), ((int)(((byte)(65)))), ((int)(((byte)(81)))));
            this.btnRefresh.Location = new System.Drawing.Point(820, 12);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Padding = new System.Windows.Forms.Padding(30, 0, 0, 0);
            this.btnRefresh.Size = new System.Drawing.Size(108, 32);
            this.btnRefresh.TabIndex = 2;
            this.btnRefresh.Text = "Обновить";
            this.btnRefresh.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnRefresh.UseVisualStyleBackColor = false;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // lblUpdated
            // 
            this.lblUpdated.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblUpdated.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lblUpdated.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(156)))), ((int)(((byte)(163)))), ((int)(((byte)(175)))));
            this.lblUpdated.Location = new System.Drawing.Point(646, 18);
            this.lblUpdated.Name = "lblUpdated";
            this.lblUpdated.Size = new System.Drawing.Size(156, 20);
            this.lblUpdated.TabIndex = 1;
            this.lblUpdated.Text = "Обновлено: —";
            this.lblUpdated.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // filterBar
            // 
            this.filterBar.BackColor = System.Drawing.Color.Transparent;
            this.filterBar.Location = new System.Drawing.Point(16, 12);
            this.filterBar.Name = "filterBar";
            this.filterBar.Size = new System.Drawing.Size(306, 32);
            this.filterBar.TabIndex = 0;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.ClientSize = new System.Drawing.Size(1200, 640);
            this.Controls.Add(this.gridPanel);
            this.Controls.Add(this.headerPanel);
            this.Controls.Add(this.sidePanel);
            this.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(41)))), ((int)(((byte)(55)))));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MinimumSize = new System.Drawing.Size(1200, 580);
            this.Name = "MainForm";
            this.Text = "Мониторинг сети";
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewDevices)).EndInit();
            this.gridPanel.ResumeLayout(false);
            this.sidePanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.picBrand)).EndInit();
            this.headerPanel.ResumeLayout(false);
            this.ResumeLayout(false);

        }
    }
}
