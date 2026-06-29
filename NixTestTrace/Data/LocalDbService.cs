using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using NixTestTrace.Models;

namespace NixTestTrace.Data
{
    public class LocalDbService
    {
        private static string GetAppDataPath()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NixTestTrace");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return folder;
        }

        private static readonly string DbPath = Path.Combine(GetAppDataPath(), "NixTestTrace.db");
        private static string ConnectionString => $"Data Source={DbPath};Version=3;";

        public static void Initialize()
        {
            if (!File.Exists(DbPath))
            {
                SQLiteConnection.CreateFile(DbPath);
            }

            using var conn = new SQLiteConnection(ConnectionString);
            conn.Open();

            string createTableSql = @"
                CREATE TABLE IF NOT EXISTS TestingRecords (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    MacId TEXT NOT NULL,
                    DeviceSerialNo TEXT,
                    TestingQR TEXT,
                    Status TEXT,
                    DefectDetails TEXT,
                    StationName TEXT,
                    Operator TEXT,
                    TestedAt TEXT
                );
            ";

            conn.Execute(createTableSql);
        }

        public static async Task<bool> InsertRecordAsync(TestingRecord record)
        {
            try
            {
                using var conn = new SQLiteConnection(ConnectionString);
                await conn.OpenAsync();

                string sql = @"
                    INSERT INTO TestingRecords 
                    (MacId, DeviceSerialNo, TestingQR, Status, DefectDetails, StationName, Operator, TestedAt) 
                    VALUES 
                    (@MacId, @DeviceSerialNo, @TestingQR, @Status, @DefectDetails, @StationName, @Operator, @TestedAt)";

                int rows = await conn.ExecuteAsync(sql, record);
                return rows > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error inserting local record: {ex.Message}");
                return false;
            }
        }

        public static async Task<List<TestingRecord>> GetRecordsAsync(DateTime? fromDate = null, DateTime? toDate = null, string statusFilter = "All")
        {
            using var conn = new SQLiteConnection(ConnectionString);
            await conn.OpenAsync();

            string sql = "SELECT * FROM TestingRecords WHERE 1=1";
            var parameters = new DynamicParameters();

            if (fromDate.HasValue)
            {
                sql += " AND date(TestedAt) >= date(@FromDate)";
                parameters.Add("FromDate", fromDate.Value.ToString("yyyy-MM-dd"));
            }

            if (toDate.HasValue)
            {
                sql += " AND date(TestedAt) <= date(@ToDate)";
                parameters.Add("ToDate", toDate.Value.ToString("yyyy-MM-dd"));
            }

            if (statusFilter != "All")
            {
                sql += " AND Status = @Status";
                parameters.Add("Status", statusFilter);
            }

            sql += " ORDER BY Id DESC";

            var result = await conn.QueryAsync<TestingRecord>(sql, parameters);
            return result.ToList();
        }
    }
}
