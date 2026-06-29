using System;
using System.IO;
using Newtonsoft.Json;

namespace NixTestTrace.Core
{
    public class AppSettings
    {
        public string FirebaseUrl { get; set; } = "https://nixtraceability-default-rtdb.firebaseio.com/";
        public string StationName { get; set; } = "Testing Station 1";
        public string CurrentUser { get; set; } = "Operator";
        
        // Scan Validations
        public int MacIdMinLength { get; set; } = 10;
        public string OkDeviceIdentifier { get; set; } = "DVB";
        public string NgDeviceIdentifier { get; set; } = "DXG";
        public int DefectMinLength { get; set; } = 4;
        
        // Admin
        public string AdminPassword { get; set; } = "admin";
    }

    public static class SettingsManager
    {
        public static AppSettings Settings { get; private set; } = new AppSettings();
        
        private static string GetAppDataPath()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NixTestTrace");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return folder;
        }

        private static readonly string ConfigPath = Path.Combine(GetAppDataPath(), "config.json");

        public static void Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var cfg = JsonConvert.DeserializeObject<AppSettings>(json);
                    if (cfg != null) Settings = cfg;
                }
                else
                {
                    Save();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error loading config: " + ex.Message);
            }
        }

        public static void Save()
        {
            try
            {
                string json = JsonConvert.SerializeObject(Settings, Formatting.Indented);
                File.WriteAllText(ConfigPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error saving config: " + ex.Message);
            }
        }
    }
}
