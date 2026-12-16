using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace NetworkMonitor
{
    public partial class AddDeviceForm : Form
    {
        private IContainer components = null;
        public string DeviceName { get; private set; }
        public string DeviceAddress { get; private set; }
        public string SelectedIcon { get; private set; }
        public string SnmpCommunity { get; private set; } = "public";

        private static readonly string[] availableIcons = { "Computer", "Router", "Server", "Printer", "Switch", "Telephone" };

        public AddDeviceForm()
        {
            InitializeComponent();
            ThemeManager.ApplyDialog(this);
            ThemeManager.StylePrimaryButton(btnOK);
            ThemeManager.StyleSecondaryButton(btnCancel);
            LoadIcons();
        }

        private void LoadIcons()
        {
            comboBoxIcons.Items.AddRange(availableIcons);
            comboBoxIcons.SelectedIndex = 0;
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название устройства");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                MessageBox.Show("Введите адрес устройства");
                return;
            }

            DeviceName = txtName.Text.Trim();
            DeviceAddress = txtAddress.Text.Trim();
            SelectedIcon = comboBoxIcons.SelectedItem.ToString();
            SnmpCommunity = string.IsNullOrWhiteSpace(txtCommunity.Text) ? "public" : txtCommunity.Text.Trim();

            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        public void SetDeviceInfo(string name, string address, string icon)
        {
            // Установите значения в соответствующие контролы формы
            if (txtName != null)
                txtName.Text = name;

            if (txtAddress != null)
                txtAddress.Text = address;

            if (comboBoxIcons != null)
            {
                // Найдите и выберите соответствующий элемент в комбобоксе
                for (int i = 0; i < comboBoxIcons.Items.Count; i++)
                {
                    if (comboBoxIcons.Items[i].ToString() == icon)
                    {
                        comboBoxIcons.SelectedIndex = i;
                        break;
                    }
                }
            }
        }
    }
}