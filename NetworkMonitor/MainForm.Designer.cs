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
        private Button btnAddDevice;
        private Button btnRemoveDevice;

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
            this.btnAddDevice = new System.Windows.Forms.Button();
            this.btnRemoveDevice = new System.Windows.Forms.Button();
            this.btnCheckNow = new System.Windows.Forms.Button();
            this.btnMoveUp = new System.Windows.Forms.Button();
            this.btnMoveDown = new System.Windows.Forms.Button();
            this.btnTelegrammSet = new System.Windows.Forms.Button();
            this.btnExportImport = new System.Windows.Forms.Button();
            this.btnNetworkScanner = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewDevices)).BeginInit();
            this.SuspendLayout();
            // 
            // dataGridViewDevices
            // 
            this.dataGridViewDevices.AllowUserToAddRows = false;
            this.dataGridViewDevices.AllowUserToDeleteRows = false;
            this.dataGridViewDevices.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dataGridViewDevices.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dataGridViewDevices.BackgroundColor = System.Drawing.SystemColors.ControlLight;
            this.dataGridViewDevices.Location = new System.Drawing.Point(12, 12);
            this.dataGridViewDevices.Name = "dataGridViewDevices";
            this.dataGridViewDevices.ReadOnly = true;
            this.dataGridViewDevices.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.dataGridViewDevices.Size = new System.Drawing.Size(930, 509);
            this.dataGridViewDevices.TabIndex = 0;
            this.dataGridViewDevices.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dataGridViewDevices_CellFormatting);
            // 
            // btnAddDevice
            // 
            this.btnAddDevice.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnAddDevice.Location = new System.Drawing.Point(12, 527);
            this.btnAddDevice.Name = "btnAddDevice";
            this.btnAddDevice.Size = new System.Drawing.Size(140, 30);
            this.btnAddDevice.TabIndex = 1;
            this.btnAddDevice.Text = "Добавить устройство";
            this.btnAddDevice.UseVisualStyleBackColor = true;
            this.btnAddDevice.Click += new System.EventHandler(this.btnAddDevice_Click);
            // 
            // btnRemoveDevice
            // 
            this.btnRemoveDevice.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnRemoveDevice.Location = new System.Drawing.Point(158, 527);
            this.btnRemoveDevice.Name = "btnRemoveDevice";
            this.btnRemoveDevice.Size = new System.Drawing.Size(140, 30);
            this.btnRemoveDevice.TabIndex = 2;
            this.btnRemoveDevice.Text = "Удалить устройство";
            this.btnRemoveDevice.UseVisualStyleBackColor = true;
            this.btnRemoveDevice.Click += new System.EventHandler(this.btnRemoveDevice_Click);
            // 
            // btnCheckNow
            // 
            this.btnCheckNow.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnCheckNow.Location = new System.Drawing.Point(802, 527);
            this.btnCheckNow.Name = "btnCheckNow";
            this.btnCheckNow.Size = new System.Drawing.Size(140, 30);
            this.btnCheckNow.TabIndex = 3;
            this.btnCheckNow.Text = "Обновить статус";
            this.btnCheckNow.UseVisualStyleBackColor = true;
            this.btnCheckNow.Click += new System.EventHandler(this.btnCheckNow_Click);
            // 
            // btnMoveUp
            // 
            this.btnMoveUp.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnMoveUp.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnMoveUp.Location = new System.Drawing.Point(304, 527);
            this.btnMoveUp.Name = "btnMoveUp";
            this.btnMoveUp.Size = new System.Drawing.Size(30, 30);
            this.btnMoveUp.TabIndex = 4;
            this.btnMoveUp.Text = "↑";
            this.btnMoveUp.UseVisualStyleBackColor = true;
            this.btnMoveUp.Click += new System.EventHandler(this.btnMoveUp_Click);
            // 
            // btnMoveDown
            // 
            this.btnMoveDown.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnMoveDown.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnMoveDown.Location = new System.Drawing.Point(340, 527);
            this.btnMoveDown.Name = "btnMoveDown";
            this.btnMoveDown.Size = new System.Drawing.Size(30, 30);
            this.btnMoveDown.TabIndex = 5;
            this.btnMoveDown.Text = "↓";
            this.btnMoveDown.UseVisualStyleBackColor = true;
            this.btnMoveDown.Click += new System.EventHandler(this.btnMoveDown_Click);
            // 
            // btnTelegrammSet
            // 
            this.btnTelegrammSet.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnTelegrammSet.Location = new System.Drawing.Point(656, 527);
            this.btnTelegrammSet.Name = "btnTelegrammSet";
            this.btnTelegrammSet.Size = new System.Drawing.Size(140, 30);
            this.btnTelegrammSet.TabIndex = 6;
            this.btnTelegrammSet.Text = "Настройки оповешения";
            this.btnTelegrammSet.UseVisualStyleBackColor = true;
            this.btnTelegrammSet.Click += new System.EventHandler(this.btnNotificationSettings_Click);
            // 
            // btnExportImport
            // 
            this.btnExportImport.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnExportImport.Location = new System.Drawing.Point(510, 527);
            this.btnExportImport.Name = "btnExportImport";
            this.btnExportImport.Size = new System.Drawing.Size(140, 30);
            this.btnExportImport.TabIndex = 7;
            this.btnExportImport.Text = "Экспорт/Импорт";
            this.btnExportImport.UseVisualStyleBackColor = true;
            this.btnExportImport.Click += new System.EventHandler(this.btnExportImport_Click);
            // 
            // btnNetworkScanner
            // 
            this.btnNetworkScanner.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnNetworkScanner.Location = new System.Drawing.Point(364, 527);
            this.btnNetworkScanner.Name = "btnNetworkScanner";
            this.btnNetworkScanner.Size = new System.Drawing.Size(140, 30);
            this.btnNetworkScanner.TabIndex = 8;
            this.btnNetworkScanner.Text = "Сканер сети";
            this.btnNetworkScanner.UseVisualStyleBackColor = true;
            this.btnNetworkScanner.Click += new System.EventHandler(this.BtnNetworkScanner_Click);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(954, 563);
            this.Controls.Add(this.btnNetworkScanner);
            this.Controls.Add(this.btnExportImport);
            this.Controls.Add(this.btnTelegrammSet);
            this.Controls.Add(this.btnMoveDown);
            this.Controls.Add(this.btnMoveUp);
            this.Controls.Add(this.btnCheckNow);
            this.Controls.Add(this.btnRemoveDevice);
            this.Controls.Add(this.btnAddDevice);
            this.Controls.Add(this.dataGridViewDevices);
            this.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.ForeColor = System.Drawing.SystemColors.WindowText;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "MainForm";
            this.Text = "Мониторинг сети";
            ((System.ComponentModel.ISupportInitialize)(this.dataGridViewDevices)).EndInit();
            this.ResumeLayout(false);

        }

        private Button btnCheckNow;
        private Button btnMoveUp;
        private Button btnMoveDown;
        private Button btnTelegrammSet;
        private Button btnExportImport;
        private Button btnNetworkScanner;
    }
}

