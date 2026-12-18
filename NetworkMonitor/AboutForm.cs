using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace NetworkMonitor
{
    public partial class AboutForm : Form
    {
        public AboutForm()
        {
            InitializeComponent();
            ThemeManager.ApplyDialog(this);
            ThemeManager.StyleSecondaryButton(btnClose);
            panelHeader.BackColor = ThemeManager.BrandHeader;
            panelFooter.BackColor = ThemeManager.Surface3;
            InitializeAppInfo();
        }

        private void InitializeAppInfo()
        {
            // Получаем информацию о сборке
            var assembly = Assembly.GetExecutingAssembly();
            var versionInfo = FileVersionInfo.GetVersionInfo(assembly.Location);

            lblProductName.Text = versionInfo.ProductName ?? "Network Monitor";
            lblVersion.Text = $"Версия: {GetApplicationVersion()}";
            lblCompany.Text = versionInfo.CompanyName ?? "Не указано";
            lblCopyright.Text = versionInfo.LegalCopyright ?? "Не указано";
            lblDescription.Text = versionInfo.Comments ?? "Мониторинг сети и устройств";

            // Устанавливаем иконку приложения
            this.Icon = Properties.Resources.mon;
        }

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

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void linkLabelWebsite_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                Process.Start("https://e-sr.ru");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть сайт: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void linkLabelEmail_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                Process.Start("mailto:andreyt@e-sr.ru");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть почтовый клиент: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}