using System;
using System.Collections.Generic;

namespace AquantaWeb.Models.IoT
{
    public class DashboardChartDTO
    {
        public List<string> TimeLabels { get; set; } = new();
        
        // Gerçekleşen veri (Geçmiş ve şu an dolu, gelecek null)
        public List<double?> ActualData { get; set; } = new();
        
        // Tahmin verisi (Geçmiş null, şu an ve gelecek dolu)
        public List<double?> ProjectedData { get; set; } = new();
        
        // Mekan Detayları (UI Kartı için)
        public string AccountName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Location { get; set; } = "Isparta / Merkez";
        public double DailyLimit { get; set; }
        public double TotalConsumption { get; set; }
        
        // Son Aktiviteler Tablosu için
        public List<ActivityDTO> Activities { get; set; } = new();
    }

    public class ActivityDTO
    {
        public string Time { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Icon { get; set; } = "water_drop";
        public double Amount { get; set; }
        public string Status { get; set; } = "Kaydedildi";
    }
}
