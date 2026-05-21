using System.Text.Json.Serialization;

namespace AquantaWeb.Models.IoT
{
    public enum NodeCategory
    {
        Household,
        Business,
        Agriculture
    }

    public class NodeProfile
    {
        public string NodeID { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public NodeCategory Category { get; set; }
        public double[] BaselineDistribution { get; set; } = new double[24];
        public double[] CurrentDistribution { get; set; } = new double[24];
        public double PredictedBaseline { get; set; }
        public double ActualUsage { get; set; }
        public double CurrentWaterLevel { get; set; }
        public double ProjectedWaterLevel { get; set; }
        public double CurrentFlowRate { get; set; }

        // Agriculture specific
        public double[]? MoistureLevels { get; set; }
        public double[]? PressureLevels { get; set; }
    }

    public class EntropyResult
    {
        public string NodeID { get; set; } = string.Empty;
        public double ShannonEntropy { get; set; }
        public double KlDivergence { get; set; }
        public double CrossEntropy { get; set; }
        public double ConditionalEntropy { get; set; }
        public double PermutasyonSkoru { get; set; }
        public bool NedensellikDurumu { get; set; }
        public string XaiAciklamaMetni { get; set; } = string.Empty;
        public string HataSaati { get; set; } = string.Empty;
        public bool IsAnomalyDetected { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string SeverityLevel { get; set; } = string.Empty;
    }

    public class RealTimeChartData
    {
        public string[] TimeLabels { get; set; } = Array.Empty<string>();
        public double[] AccumulatedUsage { get; set; } = Array.Empty<double>();
        public double[] ForecastProjection { get; set; } = Array.Empty<double>();
    }

    public class LiveNodeData
    {
        public string NodeID { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public NodeCategory Category { get; set; }
        public double CurrentWaterLevel { get; set; }
        public double ProjectedWaterLevel { get; set; }
        public double CurrentFlowRate { get; set; }
        public DashboardChartDTO ChartData { get; set; } = new();
        public EntropyResult EntropyInfo { get; set; } = new();
    }
}
