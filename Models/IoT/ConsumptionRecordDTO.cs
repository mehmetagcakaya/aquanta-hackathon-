using System;

namespace AquantaWeb.Models.IoT
{
    public class ConsumptionRecordDTO
    {
        public string Id { get; set; } = string.Empty;
        public string TarihSaat { get; set; } = string.Empty;
        public double Miktar { get; set; }
        public string Durum { get; set; } = "Normal";
        public string CihazBilgisi { get; set; } = string.Empty;
        public DateTime RawDate { get; set; } // Sıralama için
    }
}
