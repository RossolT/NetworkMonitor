using System;
using System.Drawing;
using System.Windows.Forms;

namespace NetworkMonitor
{
    partial class AddDeviceForm
    {
        private TextBox txtName;
        private TextBox txtAddress;
        private TextBox txtCommunity;
        private ThemedComboBox comboBoxIcons;
        private Button btnOK;
        private Button btnCancel;
        private Label label1;
        private Label label2;
        private Label label3;
        private Label label4;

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
            this.txtName = new TextBox();
            this.txtAddress = new TextBox();
            this.txtCommunity = new TextBox();
            this.comboBoxIcons = new NetworkMonitor.ThemedComboBox();
            this.btnOK = new Button();
            this.btnCancel = new Button();
            this.label1 = new Label();
            this.label2 = new Label();
            this.label3 = new Label();
            this.label4 = new Label();

            // label1
            this.label1.AutoSize = true;
            this.label1.Location = new Point(12, 15);
            this.label1.Name = "label1";
            this.label1.Size = new Size(120, 13);
            this.label1.TabIndex = 0;
            this.label1.Text = "Название устройства:";

            // txtName
            this.txtName.Location = new Point(138, 12);
            this.txtName.Name = "txtName";
            this.txtName.Size = new Size(200, 20);
            this.txtName.TabIndex = 1;

            // label2
            this.label2.AutoSize = true;
            this.label2.Location = new Point(12, 41);
            this.label2.Name = "label2";
            this.label2.Size = new Size(105, 13);
            this.label2.TabIndex = 2;
            this.label2.Text = "Адрес (IP/домен):";

            // txtAddress
            this.txtAddress.Location = new Point(138, 38);
            this.txtAddress.Name = "txtAddress";
            this.txtAddress.Size = new Size(200, 20);
            this.txtAddress.TabIndex = 3;

            // label3
            this.label3.AutoSize = true;
            this.label3.Location = new Point(12, 67);
            this.label3.Name = "label3";
            this.label3.Size = new Size(38, 13);
            this.label3.TabIndex = 4;
            this.label3.Text = "Иконка:";

            // comboBoxIcons
            this.comboBoxIcons.DropDownStyle = ComboBoxStyle.DropDownList;
            this.comboBoxIcons.FormattingEnabled = true;
            this.comboBoxIcons.Location = new Point(138, 64);
            this.comboBoxIcons.Name = "comboBoxIcons";
            this.comboBoxIcons.Size = new Size(200, 21);
            this.comboBoxIcons.TabIndex = 5;

            // label4
            this.label4.AutoSize = true;
            this.label4.Location = new Point(12, 93);
            this.label4.Name = "label4";
            this.label4.Size = new Size(100, 13);
            this.label4.TabIndex = 6;
            this.label4.Text = "SNMP community:";

            // txtCommunity
            this.txtCommunity.Location = new Point(138, 90);
            this.txtCommunity.Name = "txtCommunity";
            this.txtCommunity.Size = new Size(200, 20);
            this.txtCommunity.TabIndex = 7;
            this.txtCommunity.Text = "public";

            // btnOK
            this.btnOK.Location = new Point(164, 119);
            this.btnOK.Name = "btnOK";
            this.btnOK.Size = new Size(84, 30);
            this.btnOK.TabIndex = 8;
            this.btnOK.Text = "OK";
            this.btnOK.UseVisualStyleBackColor = true;
            this.btnOK.Click += new EventHandler(this.btnOK_Click);

            // btnCancel
            this.btnCancel.Location = new Point(254, 119);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new Size(84, 30);
            this.btnCancel.TabIndex = 9;
            this.btnCancel.Text = "Отмена";
            this.btnCancel.UseVisualStyleBackColor = true;
            this.btnCancel.Click += new EventHandler(this.btnCancel_Click);

            // AddDeviceForm
            this.AcceptButton = this.btnOK;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new Size(350, 161);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.btnOK);
            this.Controls.Add(this.txtCommunity);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.comboBoxIcons);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.txtAddress);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.txtName);
            this.Controls.Add(this.label1);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "AddDeviceForm";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "Добавить устройство";
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}