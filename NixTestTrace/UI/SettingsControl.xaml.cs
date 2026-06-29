using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NixTestTrace.Core;

namespace NixTestTrace.UI
{
    public partial class SettingsControl : UserControl
    {
        public SettingsControl()
        {
            InitializeComponent();
            LoadData();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            txtAuth.Focus();
        }

        private void LoadData()
        {
            var s = SettingsManager.Settings;
            txtOperator.Text = s.CurrentUser;
            txtStation.Text = s.StationName;
            txtFirebase.Text = s.FirebaseUrl;
            txtAdminPwd.Text = s.AdminPassword;
            txtMacLen.Text = s.MacIdMinLength.ToString();
            txtOkStr.Text = s.OkDeviceIdentifier;
            txtNgStr.Text = s.NgDeviceIdentifier;
            txtDefectLen.Text = s.DefectMinLength.ToString();
        }

        private void txtAuth_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Unlock();
        }

        private void Unlock_Click(object sender, RoutedEventArgs e) => Unlock();

        private void Unlock()
        {
            if (txtAuth.Password == SettingsManager.Settings.AdminPassword)
            {
                pnlAuth.Visibility = Visibility.Collapsed;
                pnlSettings.Visibility = Visibility.Visible;
            }
            else
            {
                MessageBox.Show("Incorrect Admin Password!", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Error);
                txtAuth.Clear();
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var s = SettingsManager.Settings;
            
            s.CurrentUser = txtOperator.Text.Trim();
            s.StationName = txtStation.Text.Trim();
            s.FirebaseUrl = txtFirebase.Text.Trim();
            if (!string.IsNullOrWhiteSpace(txtAdminPwd.Text)) s.AdminPassword = txtAdminPwd.Text.Trim();
            
            if (int.TryParse(txtMacLen.Text, out int mlen)) s.MacIdMinLength = mlen;
            s.OkDeviceIdentifier = txtOkStr.Text.Trim();
            s.NgDeviceIdentifier = txtNgStr.Text.Trim();
            if (int.TryParse(txtDefectLen.Text, out int dlen)) s.DefectMinLength = dlen;

            SettingsManager.Save();
            
            MessageBox.Show("Configuration updated successfully.\nPlease restart the application to apply all changes completely if modifying Station logic.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            
            // Lock again for safety
            pnlSettings.Visibility = Visibility.Collapsed;
            pnlAuth.Visibility = Visibility.Visible;
            txtAuth.Clear();
        }
    }
}
