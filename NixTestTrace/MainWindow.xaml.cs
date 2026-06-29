using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NixTestTrace.Core;
using NixTestTrace.Data;
using NixTestTrace.UI;

namespace NixTestTrace
{
    public partial class MainWindow : Window
    {
        private ScanControl _scanControl;
        private ReportsControl _reportsControl;
        private SettingsControl _settingsControl;

        public MainWindow()
        {
            InitializeComponent();
            
            // Core Boot
            SettingsManager.Load();
            LocalDbService.Initialize();
            
            lblHeaderStats.Text = $"Station: {SettingsManager.Settings.StationName} | Operator: {SettingsManager.Settings.CurrentUser}";

            // Init Views
            _scanControl = new ScanControl();

            // Default Route
            SwitchView(_scanControl, btnTabScan);
        }

        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            
            if (btn == btnTabScan)
                SwitchView(_scanControl, btnTabScan);
            else if (btn == btnTabReports)
            {
                _reportsControl = new ReportsControl(); // Always reload for fresh data
                SwitchView(_reportsControl, btnTabReports);
            }
            else if (btn == btnTabSettings)
            {
                _settingsControl = new SettingsControl(); // Always reload for fresh state
                SwitchView(_settingsControl, btnTabSettings);
            }
        }

        private void SwitchView(UserControl view, Button activeBtn)
        {
            // Reset colors
            btnTabScan.Background = Brushes.Transparent;
            btnTabScan.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            
            btnTabReports.Background = Brushes.Transparent;
            btnTabReports.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            
            btnTabSettings.Background = Brushes.Transparent;
            btnTabSettings.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));

            // Set Active Color
            activeBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155"));
            activeBtn.Foreground = Brushes.White;

            // Load Content
            MainContent.Content = view;
            
            // Refresh Header safely
            lblHeaderStats.Text = $"Station: {SettingsManager.Settings.StationName} | Operator: {SettingsManager.Settings.CurrentUser}";
        }
    }
}