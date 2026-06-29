using System;
using System.Collections.ObjectModel;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NixTestTrace.Core;
using NixTestTrace.Models;
using NixTestTrace.Services;
using NixTestTrace.Data;

namespace NixTestTrace.UI
{
    public partial class ScanControl : UserControl
    {
        private enum ScanState { WaitingForMac, WaitingForSerial, WaitingForTestingQr, WaitingForDefectDetails }
        private ScanState _currentState = ScanState.WaitingForMac;
        
        private string _pendingMacId = "";
        private string _pendingSerial = "";
        private string _pendingStatus = "OK";
        
        private ObservableCollection<TestingRecord> _recentLogs = new ObservableCollection<TestingRecord>();
        private FirebaseService _firebase;

        public ScanControl()
        {
            InitializeComponent();
            _firebase = new FirebaseService();
            dgLogs.ItemsSource = _recentLogs;
            
            this.Loaded += (s, e) => { txtScan.Focus(); };
            ResetState();
        }

        private async void txtScan_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;

            string input = txtScan.Text.Trim();
            if (string.IsNullOrEmpty(input)) return;

            txtScan.IsEnabled = false;
            
            try
            {
                switch (_currentState)
                {
                    case ScanState.WaitingForMac:
                        await HandleMacScan(input);
                        break;
                    case ScanState.WaitingForSerial:
                        await HandleSerialScan(input);
                        break;
                    case ScanState.WaitingForTestingQr:
                        await HandleTestingQrScan(input);
                        break;
                    case ScanState.WaitingForDefectDetails:
                        await HandleDefectDetailsScan(input);
                        break;
                }
            }
            finally
            {
                txtScan.Clear();
                txtScan.IsEnabled = true;
                txtScan.Focus();
            }
        }

        private Task HandleMacScan(string macId)
        {
            if (macId.Length < SettingsManager.Settings.MacIdMinLength)
            {
                PlayErrorSound();
                ShowStatus($"❌ Invalid MAC ID! Minimum length must be {SettingsManager.Settings.MacIdMinLength} characters.", Brushes.Tomato);
                return Task.CompletedTask;
            }

            PlaySuccessSound();
            _pendingMacId = macId;
            ShowStatus($"✅ MAC ID Captured. Ready for Serial No QR.", Brushes.LightGreen);
            
            SetState(ScanState.WaitingForSerial);
            return Task.CompletedTask;
        }

        private async Task HandleSerialScan(string serial)
        {
            string okId = SettingsManager.Settings.OkDeviceIdentifier;
            string ngId = SettingsManager.Settings.NgDeviceIdentifier;
            
            bool isOk = serial.Contains(okId, StringComparison.OrdinalIgnoreCase);
            bool isNg = serial.Contains(ngId, StringComparison.OrdinalIgnoreCase);

            if (!isOk && !isNg)
            {
                PlayErrorSound();
                ShowStatus($"❌ Invalid Serial Number format! Must contain '{okId}' (OK) or '{ngId}' (NG).", Brushes.Tomato);
                return;
            }
            
            // Extract the 11-char master serial for Firebase validation
            string masterSerial = serial.Length >= 11 ? serial.Substring(serial.Length - 11) : serial;
            
            ShowStatus("Validating Serial Number with Firebase...", Brushes.LightBlue);
            var (success, error, info) = await _firebase.ValidateMacAsync(masterSerial);
            
            if (!success)
            {
                PlayErrorSound();
                ShowStatus($"❌ Validation Failed: {error}", Brushes.Tomato);
                return;
            }

            if (isOk)
            {
                PlaySuccessSound();
                _pendingSerial = serial;
                _pendingStatus = "OK";
                ShowStatus($"✅ Assembly OK (by {info?.Operator}) & Serial '{serial}' OK. Ready for Testing QR.", Brushes.LightGreen);
                SetState(ScanState.WaitingForTestingQr);
            }
            else if (serial.Contains(ngId, StringComparison.OrdinalIgnoreCase))
            {
                PlayErrorSound(); // Alert operator it's an NG
                _pendingSerial = serial;
                _pendingStatus = "NG";
                ShowStatus($"⚠️ NG Device Serial '{serial}' captured. Please enter Defect Details.", Brushes.Orange);
                SetState(ScanState.WaitingForDefectDetails);
            }
            else
            {
                PlayErrorSound();
                ShowStatus($"❌ Invalid Serial Number format! Must contain '{okId}' (OK) or '{ngId}' (NG).", Brushes.Tomato);
            }
        }

        private async Task HandleTestingQrScan(string testingQr)
        {
            if (testingQr.Length < 3)
            {
                PlayErrorSound();
                ShowStatus("❌ Invalid Testing QR.", Brushes.Tomato);
                return;
            }

            await CompleteTestingProcess(testingQr, "");
        }

        private async Task HandleDefectDetailsScan(string defectDetails)
        {
            if (defectDetails.Length < SettingsManager.Settings.DefectMinLength)
            {
                PlayErrorSound();
                ShowStatus($"❌ Defect details cannot be less than {SettingsManager.Settings.DefectMinLength} characters.", Brushes.Tomato);
                return;
            }

            await CompleteTestingProcess("", defectDetails);
        }

        private async Task CompleteTestingProcess(string testingQr, string defectDetails)
        {
            ShowStatus("Saving Testing Record to Database & Firebase...", Brushes.LightBlue);

            var record = new TestingRecord
            {
                MacId = _pendingMacId,
                DeviceSerialNo = _pendingSerial,
                TestingQR = testingQr,
                DefectDetails = defectDetails,
                Status = _pendingStatus,
                Operator = SettingsManager.Settings.CurrentUser,
                StationName = SettingsManager.Settings.StationName
            };

            // Save to Local SQLite First
            bool localSaved = await LocalDbService.InsertRecordAsync(record);

            // Sync to Firebase
            bool fbSaved = await _firebase.SaveTestingRecordAsync(record);

            if (fbSaved && localSaved)
            {
                PlaySuccessSound();
                ShowStatus($"✅ SUCCESS! Testing record saved for MAC: {_pendingMacId}", Brushes.LimeGreen);
                
                _recentLogs.Insert(0, record);
                if (_recentLogs.Count > 50) _recentLogs.RemoveAt(50); // Keep last 50
                
                ResetState();
            }
            else
            {
                PlayErrorSound();
                ShowStatus($"❌ Saved Local = {localSaved}, Saved Firebase = {fbSaved}. Check Connection.", Brushes.Tomato);
                ResetState(); // Reset anyway so they can keep working offline potentially
            }
        }

        private void SetState(ScanState newState)
        {
            _currentState = newState;
            
            bdStep1.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            lblStep1.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            lblStep1.FontWeight = FontWeights.Normal;

            bdStep2.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            lblStep2.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            lblStep2.FontWeight = FontWeights.Normal;

            bdStep3.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            lblStep3.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            lblStep3.FontWeight = FontWeights.Normal;

            var highlightBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155"));
            
            switch (newState)
            {
                case ScanState.WaitingForMac:
                    bdStep1.Background = highlightBg;
                    lblStep1.Foreground = Brushes.White;
                    lblStep1.FontWeight = FontWeights.Bold;
                    lblPrompt.Text = "▶ Step 1: Scan Assembly MAC ID:";
                    lblPrompt.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#38BDF8"));
                    break;
                case ScanState.WaitingForSerial:
                    bdStep2.Background = highlightBg;
                    lblStep2.Foreground = Brushes.White;
                    lblStep2.FontWeight = FontWeights.Bold;
                    lblPrompt.Text = "▶ Step 2: Scan Device Serial No QR:";
                    lblPrompt.Foreground = Brushes.Orange;
                    break;
                case ScanState.WaitingForTestingQr:
                    bdStep3.Background = highlightBg;
                    lblStep3.Foreground = Brushes.White;
                    lblStep3.FontWeight = FontWeights.Bold;
                    lblStep3.Text = "Step 3: Scan Testing Qr";
                    lblPrompt.Text = "▶ Step 3: Scan Testing QR:";
                    lblPrompt.Foreground = Brushes.Yellow;
                    break;
                case ScanState.WaitingForDefectDetails:
                    bdStep3.Background = highlightBg;
                    lblStep3.Foreground = Brushes.White;
                    lblStep3.FontWeight = FontWeights.Bold;
                    lblStep3.Text = "Step 3: Enter Defect Details (NG)";
                    lblPrompt.Text = "▶ Step 3: Enter Defect Details for NG Device:";
                    lblPrompt.Foreground = Brushes.OrangeRed;
                    break;
            }
        }

        private void ShowStatus(string message, Brush color)
        {
            lblStatus.Text = message;
            lblStatus.Foreground = color;
        }

        private void ResetState()
        {
            _pendingMacId = "";
            _pendingSerial = "";
            _pendingStatus = "OK";
            lblStep3.Text = "Step 3: Scan Testing Qr / Defect Details";
            SetState(ScanState.WaitingForMac);
            txtScan.Focus();
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            ShowStatus("Scan reset manually.", Brushes.LightGray);
            ResetState();
        }

        private void PlaySuccessSound()
        {
            try { SystemSounds.Beep.Play(); } catch { }
        }

        private void PlayErrorSound()
        {
            try { SystemSounds.Hand.Play(); } catch { }
        }
    }
}
