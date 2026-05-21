using System.Collections.Generic;

namespace AquantaWeb.Models.IoT
{
    public class RegionalAnalysisDTO
    {
        public int ToplamCihaz { get; set; }
        public double BolgeToplamTuketim { get; set; }
        public double OrtShannon { get; set; }
        public double OrtKLSapmasi { get; set; }
        public double OrtPermutasyon { get; set; }
        public string BolgeDurumu { get; set; } = "Optimum";
        public string ShannonAciklama { get; set; } = string.Empty;
        public string KLAciklama { get; set; } = string.Empty;

        public List<ScatterSeriesDTO> ScatterChartData { get; set; } = new();
        public List<NeighborSummaryDTO> KomsuListesi { get; set; } = new();
    }

    public class NeighborSummaryDTO
    {
        public string AdSoyad { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public double ToplamTuketim { get; set; }
        public string Durum { get; set; } = "Normal";
    }

    public class ScatterSeriesDTO
    {
        public string Name { get; set; } = string.Empty;
        public List<List<double>> Data { get; set; } = new(); // [[hour, value], ...]
    }
}
