using System;
using System.Drawing;
using System.Windows.Forms;

namespace NetworkMonitor
{
    partial class NotificationSettingsForm
    {
        private TextBox txtBotToken;
        private TextBox txtChatId;
        private CheckBox chkTelegramEnabled;
        private Button btnTestTelegram;
        private Button btnSave;
        private Button btnCancel;
        private LinkLabel linkLabelTelegramHelp;

        // VK компоненты
        private TextBox txtVkToken;
        private TextBox txtVkUserId;
        private CheckBox chkVkEnabled;
        private Button btnTestVk;
        private LinkLabel linkLabelVkHelp;
        private GroupBox groupBoxTelegram;
        private GroupBox groupBoxVk;
        private GroupBox groupBoxDesktop;
        private CheckBox chkDesktopEnabled;
        private Label labelDesktopHint;
        private Button btnTestDesktop;
        

        private void InitializeComponent()
        {
            this.groupBoxTelegram = new GroupBox();
            this.groupBoxVk = new GroupBox();
            this.groupBoxDesktop = new GroupBox();

            // groupBoxTelegram
            this.groupBoxTelegram.Text = "📨 Telegram уведомления";
            this.groupBoxTelegram.Location = new Point(12, 12);
            this.groupBoxTelegram.Size = new Size(450, 150);
            this.groupBoxTelegram.TabIndex = 0;

            // label для токена бота
            Label labelBotToken = new Label();
            labelBotToken.AutoSize = true;
            labelBotToken.Location = new Point(10, 25);
            labelBotToken.Size = new Size(88, 13);
            labelBotToken.Text = "Токен бота:";
            labelBotToken.TabIndex = 0;
            this.groupBoxTelegram.Controls.Add(labelBotToken);

            // txtBotToken
            this.txtBotToken = new TextBox();
            this.txtBotToken.Location = new Point(110, 22);
            this.txtBotToken.Name = "txtBotToken";
            this.txtBotToken.Size = new Size(330, 20);
            this.txtBotToken.TabIndex = 1;
            this.txtBotToken.UseSystemPasswordChar = true;
            this.groupBoxTelegram.Controls.Add(this.txtBotToken);

            // label для ID чата
            Label labelChatId = new Label();
            labelChatId.AutoSize = true;
            labelChatId.Location = new Point(10, 51);
            labelChatId.Size = new Size(102, 13);
            labelChatId.Text = "ID чата/канала:";
            labelChatId.TabIndex = 2;
            this.groupBoxTelegram.Controls.Add(labelChatId);

            // txtChatId
            this.txtChatId = new TextBox();
            this.txtChatId.Location = new Point(110, 48);
            this.txtChatId.Name = "txtChatId";
            this.txtChatId.Size = new Size(330, 20);
            this.txtChatId.TabIndex = 3;
            this.groupBoxTelegram.Controls.Add(this.txtChatId);

            // chkTelegramEnabled
            this.chkTelegramEnabled = new CheckBox();
            this.chkTelegramEnabled.AutoSize = true;
            this.chkTelegramEnabled.Location = new Point(110, 74);
            this.chkTelegramEnabled.Name = "chkTelegramEnabled";
            this.chkTelegramEnabled.Size = new Size(180, 17);
            this.chkTelegramEnabled.TabIndex = 4;
            this.chkTelegramEnabled.Text = "Включить Telegram уведомления";
            this.chkTelegramEnabled.UseVisualStyleBackColor = true;
            this.groupBoxTelegram.Controls.Add(this.chkTelegramEnabled);

            // linkLabelTelegramHelp
            this.linkLabelTelegramHelp = new LinkLabel();
            this.linkLabelTelegramHelp.AutoSize = true;
            this.linkLabelTelegramHelp.Location = new Point(110, 95);
            this.linkLabelTelegramHelp.Name = "linkLabelTelegramHelp";
            this.linkLabelTelegramHelp.Size = new Size(168, 13);
            this.linkLabelTelegramHelp.TabIndex = 5;
            this.linkLabelTelegramHelp.TabStop = true;
            this.linkLabelTelegramHelp.Text = "Как получить токен и ID чата?";
            this.linkLabelTelegramHelp.LinkClicked += new LinkLabelLinkClickedEventHandler(this.linkLabelTelegramHelp_LinkClicked);
            this.groupBoxTelegram.Controls.Add(this.linkLabelTelegramHelp);

            // btnTestTelegram
            this.btnTestTelegram = new Button();
            this.btnTestTelegram.Location = new Point(110, 114);
            this.btnTestTelegram.Name = "btnTestTelegram";
            this.btnTestTelegram.Size = new Size(160, 30);
            this.btnTestTelegram.TabIndex = 6;
            this.btnTestTelegram.Text = "Тестировать Telegram";
            this.btnTestTelegram.UseVisualStyleBackColor = true;
            this.btnTestTelegram.Click += new EventHandler(this.btnTestTelegram_Click);
            this.groupBoxTelegram.Controls.Add(this.btnTestTelegram);

            // groupBoxVK
            this.groupBoxVk.Text = "📱 VK уведомления";
            this.groupBoxVk.Location = new Point(12, 170);
            this.groupBoxVk.Size = new Size(450, 150);
            this.groupBoxVk.TabIndex = 1;

            // label для VK токена
            Label labelVkToken = new Label();
            labelVkToken.AutoSize = true;
            labelVkToken.Location = new Point(10, 25);
            labelVkToken.Size = new Size(99, 13);
            labelVkToken.Text = "Токен доступа:";
            labelVkToken.TabIndex = 0;
            this.groupBoxVk.Controls.Add(labelVkToken);

            // txtVkToken
            this.txtVkToken = new TextBox();
            this.txtVkToken.Location = new Point(110, 22);
            this.txtVkToken.Name = "txtVkToken";
            this.txtVkToken.Size = new Size(330, 20);
            this.txtVkToken.TabIndex = 1;
            this.txtVkToken.UseSystemPasswordChar = true;
            this.groupBoxVk.Controls.Add(this.txtVkToken);

            // label для VK user id
            Label labelVkUserId = new Label();
            labelVkUserId.AutoSize = true;
            labelVkUserId.Location = new Point(10, 51);
            labelVkUserId.Size = new Size(94, 13);
            labelVkUserId.Text = "ID пользователя:";
            labelVkUserId.TabIndex = 2;
            this.groupBoxVk.Controls.Add(labelVkUserId);

            // txtVkUserId
            this.txtVkUserId = new TextBox();
            this.txtVkUserId.Location = new Point(110, 48);
            this.txtVkUserId.Name = "txtVkUserId";
            this.txtVkUserId.Size = new Size(330, 20);
            this.txtVkUserId.TabIndex = 3;
            this.groupBoxVk.Controls.Add(this.txtVkUserId);

            // chkVkEnabled
            this.chkVkEnabled = new CheckBox();
            this.chkVkEnabled.AutoSize = true;
            this.chkVkEnabled.Location = new Point(110, 74);
            this.chkVkEnabled.Name = "chkVkEnabled";
            this.chkVkEnabled.Size = new Size(175, 17);
            this.chkVkEnabled.TabIndex = 4;
            this.chkVkEnabled.Text = "Включить VK уведомления";
            this.chkVkEnabled.UseVisualStyleBackColor = true;
            this.groupBoxVk.Controls.Add(this.chkVkEnabled);

            // linkLabelVkHelp
            this.linkLabelVkHelp = new LinkLabel();
            this.linkLabelVkHelp.AutoSize = true;
            this.linkLabelVkHelp.Location = new Point(110, 95);
            this.linkLabelVkHelp.Name = "linkLabelVkHelp";
            this.linkLabelVkHelp.Size = new Size(157, 13);
            this.linkLabelVkHelp.TabIndex = 5;
            this.linkLabelVkHelp.TabStop = true;
            this.linkLabelVkHelp.Text = "Как получить токен и ID?";
            this.linkLabelVkHelp.LinkClicked += new LinkLabelLinkClickedEventHandler(this.linkLabelVkHelp_LinkClicked);
            this.groupBoxVk.Controls.Add(this.linkLabelVkHelp);

            // btnTestVk
            this.btnTestVk = new Button();
            this.btnTestVk.Location = new Point(110, 114);
            this.btnTestVk.Name = "btnTestVk";
            this.btnTestVk.Size = new Size(160, 30);
            this.btnTestVk.TabIndex = 6;
            this.btnTestVk.Text = "Тестировать VK";
            this.btnTestVk.UseVisualStyleBackColor = true;
            this.btnTestVk.Click += new EventHandler(this.btnTestVk_Click);
            this.groupBoxVk.Controls.Add(this.btnTestVk);

            // btnSave
            this.btnSave = new Button();
            this.btnSave.Location = new Point(276, 424);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new Size(90, 30);
            this.btnSave.TabIndex = 8;
            this.btnSave.Text = "Сохранить";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new EventHandler(this.btnSave_Click);

            // btnCancel
            this.btnCancel = new Button();
            this.btnCancel.Location = new Point(372, 424);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new Size(90, 30);
            this.btnCancel.TabIndex = 9;
            this.btnCancel.Text = "Отмена";
            this.btnCancel.UseVisualStyleBackColor = true;
            this.btnCancel.Click += new EventHandler(this.btnCancel_Click);

            // groupBoxDesktop
            this.groupBoxDesktop.Text = "Уведомления на этом компьютере";
            this.groupBoxDesktop.Location = new Point(12, 328);
            this.groupBoxDesktop.Size = new Size(450, 84);
            this.groupBoxDesktop.TabIndex = 2;

            // chkDesktopEnabled
            this.chkDesktopEnabled = new CheckBox();
            this.chkDesktopEnabled.AutoSize = true;
            this.chkDesktopEnabled.Location = new Point(10, 22);
            this.chkDesktopEnabled.Name = "chkDesktopEnabled";
            this.chkDesktopEnabled.Size = new Size(280, 17);
            this.chkDesktopEnabled.TabIndex = 0;
            this.chkDesktopEnabled.Text = "Показывать всплывающие уведомления";
            this.chkDesktopEnabled.UseVisualStyleBackColor = true;
            this.groupBoxDesktop.Controls.Add(this.chkDesktopEnabled);

            // labelDesktopHint
            this.labelDesktopHint = new Label();
            this.labelDesktopHint.AutoSize = true;
            this.labelDesktopHint.ForeColor = Color.FromArgb(107, 124, 144);
            this.labelDesktopHint.Location = new Point(30, 46);
            this.labelDesktopHint.Name = "labelDesktopHint";
            this.labelDesktopHint.Size = new Size(252, 13);
            this.labelDesktopHint.TabIndex = 1;
            this.labelDesktopHint.Text = "Появляются у трея при недоступности и восстановлении";
            this.groupBoxDesktop.Controls.Add(this.labelDesktopHint);

            // btnTestDesktop
            this.btnTestDesktop = new Button();
            this.btnTestDesktop.Location = new Point(330, 18);
            this.btnTestDesktop.Name = "btnTestDesktop";
            this.btnTestDesktop.Size = new Size(110, 28);
            this.btnTestDesktop.TabIndex = 2;
            this.btnTestDesktop.Text = "Проверить";
            this.btnTestDesktop.UseVisualStyleBackColor = true;
            this.btnTestDesktop.Click += new EventHandler(this.btnTestDesktop_Click);
            this.groupBoxDesktop.Controls.Add(this.btnTestDesktop);

            // NotificationSettingsForm
            this.AcceptButton = this.btnSave;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new Size(474, 466);
            this.Controls.Add(this.groupBoxTelegram);
            this.Controls.Add(this.groupBoxVk);
            this.Controls.Add(this.groupBoxDesktop);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.btnCancel);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "NotificationSettingsForm";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "Настройки оповещения";

            this.groupBoxTelegram.ResumeLayout(false);
            this.groupBoxTelegram.PerformLayout();
            this.groupBoxVk.ResumeLayout(false);
            this.groupBoxVk.PerformLayout();
            this.groupBoxDesktop.ResumeLayout(false);
            this.groupBoxDesktop.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}