using System;
using System.Drawing;
using System.Windows.Forms;

namespace NetworkMonitor
{
    partial class ExportImportForm
    {
        private Button btnExport;
        private Button btnImport;
        private Button btnCancel;
        private Label labelInfo;

        private void InitializeComponent()
        {
            this.btnExport = new Button();
            this.btnImport = new Button();
            this.btnCancel = new Button();
            this.labelInfo = new Label();

            // labelInfo
            this.labelInfo.AutoSize = true;
            this.labelInfo.Location = new Point(20, 20);
            this.labelInfo.Name = "labelInfo";
            this.labelInfo.Size = new Size(350, 13);
            this.labelInfo.TabIndex = 0;
            this.labelInfo.Text = "Экспорт или импорт настроек приложения и списка устройств:";
            this.labelInfo.Font = new Font("Segoe UI", 9f, FontStyle.Regular);

            // btnExport
            this.btnExport.Location = new Point(20, 60);
            this.btnExport.Name = "btnExport";
            this.btnExport.Size = new Size(120, 35);
            this.btnExport.TabIndex = 1;
            this.btnExport.Text = "Экспорт настроек";
            this.btnExport.BackColor = Color.FromArgb(46, 204, 113);
            this.btnExport.ForeColor = Color.White;
            this.btnExport.FlatStyle = FlatStyle.Flat;
            this.btnExport.FlatAppearance.BorderSize = 0;
            this.btnExport.UseVisualStyleBackColor = false;
            this.btnExport.Click += new EventHandler(this.btnExport_Click);

            // btnImport
            this.btnImport.Location = new Point(150, 60);
            this.btnImport.Name = "btnImport";
            this.btnImport.Size = new Size(120, 35);
            this.btnImport.TabIndex = 2;
            this.btnImport.Text = "Импорт настроек";
            this.btnImport.BackColor = Color.FromArgb(52, 152, 219);
            this.btnImport.ForeColor = Color.White;
            this.btnImport.FlatStyle = FlatStyle.Flat;
            this.btnImport.FlatAppearance.BorderSize = 0;
            this.btnImport.UseVisualStyleBackColor = false;
            this.btnImport.Click += new EventHandler(this.btnImport_Click);

            // btnCancel
            this.btnCancel.Location = new Point(280, 60);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new Size(80, 35);
            this.btnCancel.TabIndex = 3;
            this.btnCancel.Text = "Отмена";
            this.btnCancel.BackColor = Color.FromArgb(149, 165, 166);
            this.btnCancel.ForeColor = Color.White;
            this.btnCancel.FlatStyle = FlatStyle.Flat;
            this.btnCancel.FlatAppearance.BorderSize = 0;
            this.btnCancel.UseVisualStyleBackColor = false;
            this.btnCancel.Click += new EventHandler(this.btnCancel_Click);

            // ExportImportForm
            this.ClientSize = new Size(384, 120);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnImport);
            this.Controls.Add(this.btnExport);
            this.Controls.Add(this.labelInfo);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ExportImportForm";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "Экспорт / Импорт настроек";
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}