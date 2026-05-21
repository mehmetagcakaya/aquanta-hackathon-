using System;
using System.Collections.Generic;

namespace AquantaWeb.Models.IoT
{
    public class DashboardResponseDTO
    {
        public string AdSoyad { get; set; } = string.Empty;
        public string Konum { get; set; } = "Isparta / Merkez";
        public double GunlukLimit { get; set; }
        public string Rol { get; set; } = string.Empty;

        public double MevcutToplamTuketim { get; set; }
        public double GunSonuBeklentisi { get; set; }
        public double KLSapmasi { get; set; }
        public double Permutasyon { get; set; }
        public string SistemDurumu { get; set; } = "Optimum";
        public string YZAnalizOzeti { get; set; } = string.Empty;

        public ChartDataDTO ChartData { get; set; } = new();
        public List<ActivityItemDTO> SonAktiviteler { get; set; } = new();

        // Gamification / Tasarruf Verileri
        public double GunlukLiderlikKatkisiLitre { get; set; }
        public double AylikTasarrufLitre { get; set; }
        public double GecenAyaGoreArtisYuzde { get; set; }
        public int AylikTasarrufHedefiYuzdesi { get; set; }
    }

    public class ActivityItemDTO
    {
        public string TarihSaat { get; set; } = string.Empty;
        public string Kategori { get; set; } = string.Empty;
        public double Tuketim { get; set; }
        public string Durum { get; set; } = "Kaydedildi";
        public string Icon { get; set; } = "water_drop";
    }

    public class ChartDataDTO
    {
        public List<double?> Actual { get; set; } = new();
        public List<double?> Projected { get; set; } = new();
        public List<string> Labels { get; set; } = new();
    }
}
