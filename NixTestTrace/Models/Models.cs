using System;
using System.Collections.Generic;

namespace NixTestTrace.Models
{
    public class TestingRecord
    {
        public int Id { get; set; }
        public string MacId { get; set; } = "";
        public string DeviceSerialNo { get; set; } = "";
        public string TestingQR { get; set; } = "";
        public string StationName { get; set; } = "Testing";
        public string Operator { get; set; } = "Unknown";
        public string Status { get; set; } = "OK";
        public string DefectDetails { get; set; } = "";
        public string TestedAt { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }

    public class AssemblyInfo
    {
        public string MacId { get; set; } = "";
        public string StationName { get; set; } = "";
        public string Operator { get; set; } = "";
        public string Shift { get; set; } = "";
        public string Batch { get; set; } = "";
        public string Timestamp { get; set; } = "";
        public string Status { get; set; } = "OK";
        // Optional parts dictionary
        public Dictionary<string, string> Parts { get; set; } = new Dictionary<string, string>();
    }
}
