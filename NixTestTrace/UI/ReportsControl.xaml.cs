using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using NixTestTrace.Data;
using NixTestTrace.Models;

namespace NixTestTrace.UI
{
    public partial class ReportsControl : UserControl
    {
        private List<TestingRecord> _currentData = new List<TestingRecord>();

        public ReportsControl()
        {
            InitializeComponent();
            dpFrom.SelectedDate = DateTime.Today;
            dpTo.SelectedDate = DateTime.Today;
            
            // Defers loading so UI doesn't hang on boot
            this.Loaded += async (s, e) => await LoadDataAsync();
        }

        private async void Load_Click(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private async System.Threading.Tasks.Task LoadDataAsync()
        {
            DateTime? from = dpFrom.SelectedDate;
            DateTime? to = dpTo.SelectedDate;
            string status = (cmbStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "All";

            _currentData = await LocalDbService.GetRecordsAsync(from, to, status);
            dgReport.ItemsSource = _currentData;
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            if (_currentData.Count == 0)
            {
                MessageBox.Show("No data to export.", "Empty", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string fileName = $"TestingReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                string fullPath = Path.Combine(desktopPath, fileName);

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("ID,TestedAt,MacId,DeviceSerialNo,TestingQR,Status,DefectDetails,Operator,StationName");

                foreach (var r in _currentData)
                {
                    sb.AppendLine($"{r.Id},{EscapeCsv(r.TestedAt)},{EscapeCsv(r.MacId)},{EscapeCsv(r.DeviceSerialNo)},{EscapeCsv(r.TestingQR)},{EscapeCsv(r.Status)},{EscapeCsv(r.DefectDetails)},{EscapeCsv(r.Operator)},{EscapeCsv(r.StationName)}");
                }

                File.WriteAllText(fullPath, sb.ToString());
                MessageBox.Show($"Report exported successfully to Desktop:\n{fileName}", "Export Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}", "Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string EscapeCsv(string str)
        {
            if (string.IsNullOrEmpty(str)) return "";
            if (str.Contains(",")) return $"\"{str}\"";
            return str;
        }
    }
}
