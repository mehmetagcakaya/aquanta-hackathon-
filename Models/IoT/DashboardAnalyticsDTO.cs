using System;

namespace AquantaWeb.Models.IoT
{
    public class DashboardAnalyticsDTO
    {
        // Temel Metrikler
        public double ToplamTuketim { get; set; }
        public string GenelDurum { get; set; } = "Optimum"; // Optimum, Dikkat, Kritik
        public string GenelDurumColor { get; set; } = "text-emerald-400";
        public string TespitEdilenAnomali { get; set; } = "Anomali Yok";
        public string Severity { get; set; } = "Normal";

        // Shannon Entropisi Kartı
        public double ShannonValue { get; set; }
        public string ShannonSubtitle { get; set; } = string.Empty;
        public string ShannonDescription { get; set; } = string.Empty;

        // KL Divergence Kartı
        public double KLValue { get; set; }
        public string KLSubtitle { get; set; } = string.Empty;
        public string KLDescription { get; set; } = string.Empty;

        // Permütasyon Entropisi Kartı
        public double PEValue { get; set; }
        public string PESubtitle { get; set; } = string.Empty;
        public string PEDescription { get; set; } = string.Empty;

        // Z-Score (Nedensellik / Standart Sapma) Kartı
        public double ZScoreValue { get; set; }
        public string ZScoreSubtitle { get; set; } = string.Empty;
        public string ZScoreDescription { get; set; } = string.Empty;

        // Durum Özeti (KPI Alt Metni)
        public string DurumOzet { get; set; } = "Tüketim normal seviyelerde.";

        // Grafik Verileri
        public List<double> HourlyConsumption { get; set; } = new();
        public List<double> BaselineConsumption { get; set; } = new();
    }
}
