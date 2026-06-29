using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NixTestTrace.Core;
using NixTestTrace.Models;

namespace NixTestTrace.Services
{
    public class FirebaseService
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        private string BaseUrl => SettingsManager.Settings.FirebaseUrl.TrimEnd('/');

        public bool IsOnline { get; private set; } = true;

        public async Task<(bool success, string error, AssemblyInfo? info)> ValidateMacAsync(string macId)
        {
            try
            {
                string sanitizedMac = SanitizeKey(macId);
                
                // We'll determine the correct MAC format that exists on Firebase
                string assemblyUrl = $"{BaseUrl}/EndToEndTraceability/{sanitizedMac}/AssemblyApp.json";
                var assemblyResponse = await _http.GetAsync(assemblyUrl);

                if (assemblyResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    // Fallback 1: No colons or dashes
                    string strippedMac = sanitizedMac.Replace(":", "").Replace("-", "");
                    assemblyUrl = $"{BaseUrl}/EndToEndTraceability/{strippedMac}/AssemblyApp.json";
                    assemblyResponse = await _http.GetAsync(assemblyUrl);

                    if (assemblyResponse.IsSuccessStatusCode && await assemblyResponse.Content.ReadAsStringAsync() != "null")
                    {
                        sanitizedMac = strippedMac;
                    }
                    else
                    {
                        // Fallback 2: Colons replaced with underscores
                        string underscoreMac = sanitizedMac.Replace(":", "_").Replace("-", "_");
                        assemblyUrl = $"{BaseUrl}/EndToEndTraceability/{underscoreMac}/AssemblyApp.json";
                        assemblyResponse = await _http.GetAsync(assemblyUrl);
                        if (assemblyResponse.IsSuccessStatusCode && await assemblyResponse.Content.ReadAsStringAsync() != "null")
                        {
                            sanitizedMac = underscoreMac;
                        }
                    }
                }

                if (!assemblyResponse.IsSuccessStatusCode)
                    return (false, $"Validation Failed: Firebase HTTP error {(int)assemblyResponse.StatusCode}", null);

                string assemblyJson = await assemblyResponse.Content.ReadAsStringAsync();

                if (assemblyJson == "null" || string.IsNullOrWhiteSpace(assemblyJson))
                    return (false, "Assembly record NOT FOUND — unit not assembled yet", null);

                // Now that we have the verified MAC format, check if it's already tested
                string testingUrl = $"{BaseUrl}/EndToEndTraceability/{sanitizedMac}/TestingApp.json";
                var testingResponse = await _http.GetAsync(testingUrl);
                if (testingResponse.IsSuccessStatusCode)
                {
                    string testingJson = await testingResponse.Content.ReadAsStringAsync();
                    if (testingJson != "null" && !string.IsNullOrWhiteSpace(testingJson))
                    {
                        return (false, "Already Tested", null);
                    }
                }

                JObject root = JObject.Parse(assemblyJson);

                string assemblyStatus = "OK";
                if (root["Status"] != null) assemblyStatus = root["Status"].ToString();
                else if (root["status"] != null) assemblyStatus = root["status"].ToString();

                if (!assemblyStatus.Equals("OK", StringComparison.OrdinalIgnoreCase))
                    return (false, $"Assembly status is '{assemblyStatus}' — not OK", null);

                var info = new AssemblyInfo
                {
                    MacId = macId,
                    StationName = root["StationName"]?.ToString() ?? "",
                    Operator = root["Operator"]?.ToString() ?? "",
                    Shift = root["Shift"]?.ToString() ?? "",
                    Batch = root["Batch"]?.ToString() ?? "",
                    Timestamp = root["Timestamp"]?.ToString() ?? ""
                };

                IsOnline = true;
                return (true, "", info);
            }
            catch (Exception ex)
            {
                IsOnline = false;
                return (false, $"Offline / {ex.Message}", null);
            }
        }

        public async Task<bool> SaveTestingRecordAsync(TestingRecord record)
        {
            try
            {
                string masterSerial = record.DeviceSerialNo.Length >= 11 ? record.DeviceSerialNo.Substring(record.DeviceSerialNo.Length - 11) : record.DeviceSerialNo;
                string url = $"{BaseUrl}/EndToEndTraceability/{SanitizeKey(masterSerial)}/TestingApp.json";
                string json = JsonConvert.SerializeObject(record);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _http.PutAsync(url, content);
                
                if (response.IsSuccessStatusCode)
                {
                    _ = IncrementDailyMetricAsync("Tested");
                    if (record.Status.Equals("NG", StringComparison.OrdinalIgnoreCase))
                    {
                        _ = IncrementDailyMetricAsync("Defects");
                    }
                    else
                    {
                        _ = IncrementDailyMetricAsync("TestedOk");
                    }
                }

                IsOnline = true;
                return response.IsSuccessStatusCode;
            }
            catch
            {
                IsOnline = false;
                return false;
            }
        }

        public async Task IncrementDailyMetricAsync(string metricType)
        {
            try
            {
                string baseUrl = BaseUrl;
                if (string.IsNullOrEmpty(baseUrl)) return;
                baseUrl += "/";

                string monthStr = DateTime.Now.ToString("yyyy-MM");
                string dayStr = DateTime.Now.ToString("yyyy-MM-dd");

                await IncrementSingleMetricAsync($"{baseUrl}Metrics/AllTime/Total{metricType}.json");
                await IncrementSingleMetricAsync($"{baseUrl}Metrics/{monthStr}/Month{metricType}.json");
                await IncrementSingleMetricAsync($"{baseUrl}Metrics/{dayStr}/Today{metricType}.json");
            }
            catch { }
        }

        private async Task IncrementSingleMetricAsync(string url)
        {
            try
            {
                int currentVal = 0;
                var getRes = await _http.GetAsync(url);
                if (getRes.IsSuccessStatusCode)
                {
                    string content = await getRes.Content.ReadAsStringAsync();
                    if (!string.IsNullOrWhiteSpace(content) && content != "null")
                    {
                        int.TryParse(content, out currentVal);
                    }
                }
                currentVal++;
                var putContent = new StringContent(currentVal.ToString(), Encoding.UTF8, "application/json");
                await _http.PutAsync(url, putContent);
            }
            catch { }
        }

        private static string SanitizeKey(string key) =>
            key.Replace("#", "_").Replace("$", "_").Replace("[", "_").Replace("]", "_").Replace("/", "_");
    }
}
