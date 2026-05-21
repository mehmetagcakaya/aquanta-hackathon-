using System;
using System.Collections.Generic;

namespace AquantaWeb.Models.IoT
{
    public class AdvancedAnalysisDTO
    {
        public double TotalConsumption { get; set; }
        public string Trend { get; set; } = string.Empty;
        
        public double ShannonEntropy { get; set; }
        public string ShannonSubtitle { get; set; } = string.Empty;
        public string ShannonDescription { get; set; } = string.Empty;
        
        public double KLDivergence { get; set; }
        public string KLSubtitle { get; set; } = string.Empty;
        public string KLDescription { get; set; } = string.Empty;
        
        public double PermutationEntropy { get; set; }
        public string PESubtitle { get; set; } = string.Empty;
        public string PEDescription { get; set; } = string.Empty;
        
        public string Causality { get; set; } = "Sağlam";
        public string CausalitySubtitle { get; set; } = string.Empty;
        public string CausalityDescription { get; set; } = string.Empty;

        public string Status { get; set; } = "Optimum";
        public string StatusColor { get; set; } = "text-emerald-400";
        public string AnomalyReason { get; set; } = string.Empty;
        
        public List<double> HourlyBars { get; set; } = new();
        public int AnomalyHourIndex { get; set; } = -1;
        
        public string AccountName { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = string.Empty;
    }
}
