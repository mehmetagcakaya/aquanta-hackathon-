using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using AquantaWeb.Models.IoT;

namespace AquantaWeb.Services
{
    public class EntropyAnalyzerService
    {
        private readonly ConcurrentDictionary<string, NodeProfile> _nodes = new();
        private readonly Random _random = new();
        private DateTime _lastSimulationTime = DateTime.Now;
        private readonly AnomalyDetectionService _anomalyService;

        public EntropyAnalyzerService(AnomalyDetectionService anomalyService)
        {
            _anomalyService = anomalyService;
            InitializeMockNodes();
        }

        private void InitializeMockNodes()
        {
            var nodes = new List<NodeProfile>
            {
                new NodeProfile { NodeID = "NODE-H1", DisplayName = "Ev 1 (Merkez)", Category = NodeCategory.Household },
                new NodeProfile { NodeID = "NODE-H2", DisplayName = "Ev 2 (Çünür)", Category = NodeCategory.Household },
                new NodeProfile { NodeID = "NODE-B1", DisplayName = "İşyeri (Kafe)", Category = NodeCategory.Business },
                new NodeProfile { NodeID = "NODE-B2", DisplayName = "İşyeri (Fabrika)", Category = NodeCategory.Business },
                new NodeProfile { NodeID = "NODE-A1", DisplayName = "Çiftçi (Gül Tarlası)", Category = NodeCategory.Agriculture, MoistureLevels = new double[24], PressureLevels = new double[24] },
                new NodeProfile { NodeID = "NODE-A2", DisplayName = "Çiftçi (Elma Bahçesi)", Category = NodeCategory.Agriculture, MoistureLevels = new double[24], PressureLevels = new double[24] }
            };

            foreach (var node in nodes)
            {
                // Generate mock 24h baseline distribution curves
                for (int i = 0; i < 24; i++)
                {
                    double baseRate = node.Category switch
                    {
                        NodeCategory.Household => _random.Next(10, 50),
                        NodeCategory.Business => _random.Next(50, 200),
                        NodeCategory.Agriculture => _random.Next(100, 500),
                        _ => 10
                    };
                    
                    // Add some typical daily patterns (e.g., peak at morning and evening)
                    if (node.Category == NodeCategory.Household && (i is >= 7 and <= 9 || i is >= 18 and <= 21))
                        baseRate *= 2;
                    else if (node.Category == NodeCategory.Business && i is >= 8 and <= 18)
                        baseRate *= 1.5;
                    else if (node.Category == NodeCategory.Agriculture && (i is >= 5 and <= 8 || i is >= 19 and <= 22))
                        baseRate *= 2.5;

                    node.BaselineDistribution[i] = baseRate;
                    node.CurrentDistribution[i] = baseRate; // Start same as baseline
                    
                    if (node.Category == NodeCategory.Agriculture)
                    {
                        node.MoistureLevels![i] = _random.Next(30, 80);
                        node.PressureLevels![i] = _random.Next(2, 5);
                    }
                }
                
                node.ActualUsage = 0;
                node.CurrentWaterLevel = 0;
                _nodes.TryAdd(node.NodeID, node);
            }
        }

        public void SimulateRealTimeTick()
        {
            var now = DateTime.Now;
            var currentHour = now.Hour;
            var timeDiff = (now - _lastSimulationTime).TotalSeconds;
            
            // To make simulation visible, we assume 1 second = 1 minute of real time or just update frequently
            if (timeDiff < 1) return; // limit to 1 tick per second max internally if called rapidly
            
            _lastSimulationTime = now;

            foreach (var node in _nodes.Values)
            {
                double hourlyRate = node.BaselineDistribution[currentHour];
                // adding +/- 20% random noise
                double noiseFactor = 1.0 + (_random.NextDouble() * 0.4 - 0.2); 
                double currentRate = hourlyRate * noiseFactor;

                // Flow rate in L/min
                node.CurrentFlowRate = currentRate / 60.0;
                
                // Add to water level (simulating increments)
                // Let's add based on per-tick basis to make it look fast
                node.CurrentWaterLevel += node.CurrentFlowRate * timeDiff; 
                node.ActualUsage = node.CurrentWaterLevel;
                
                // Project end of day forecast
                double projectedRemaining = 0;
                for (int i = currentHour + 1; i < 24; i++)
                {
                    projectedRemaining += node.BaselineDistribution[i];
                }
                node.ProjectedWaterLevel = node.CurrentWaterLevel + projectedRemaining;
            }
        }

        public DashboardChartDTO GetDashboardChartData(string nodeId)
        {
            SimulateRealTimeTick();

            if (!_nodes.TryGetValue(nodeId, out var node))
            {
                return new DashboardChartDTO();
            }

            int currentHour = DateTime.Now.Hour;
            var dto = new DashboardChartDTO
            {
                AccountName = node.DisplayName,
                Role = node.Category.ToString(),
                DailyLimit = node.Category switch
                {
                    NodeCategory.Household => 300,
                    NodeCategory.Business => 1500,
                    NodeCategory.Agriculture => 5000,
                    _ => 500
                },
                TotalConsumption = Math.Round(node.CurrentWaterLevel, 2)
            };

            for (int i = 0; i < 24; i++)
            {
                dto.TimeLabels.Add($"{i:D2}:00");

                if (i < currentHour)
                {
                    // Geçmiş: Sadece ActualData dolu
                    dto.ActualData.Add(Math.Round(node.CurrentDistribution.Take(i + 1).Sum(), 2));
                    dto.ProjectedData.Add(null);
                }
                else if (i == currentHour)
                {
                    // Şu an: Her iki dizi de bu noktada birleşir
                    double currentActual = Math.Round(node.CurrentWaterLevel, 2);
                    dto.ActualData.Add(currentActual);
                    dto.ProjectedData.Add(currentActual);
                }
                else
                {
                    // Gelecek: Sadece ProjectedData dolu
                    dto.ActualData.Add(null);
                    dto.ProjectedData.Add(CalculateProjection(node, i));
                }
            }

            // Mock Aktiviteler Üret (Görev 4)
            dto.Activities = GenerateMockActivities(node);

            return dto;
        }

        private List<ActivityDTO> GenerateMockActivities(NodeProfile node)
        {
            var activities = new List<ActivityDTO>();
            var now = DateTime.Now;

            if (node.Category == NodeCategory.Household)
            {
                activities.Add(new ActivityDTO { Time = now.AddHours(-1).ToString("HH:mm"), Category = "Mutfak", Icon = "restaurant", Amount = 15.4, Status = "Kaydedildi" });
                activities.Add(new ActivityDTO { Time = now.AddHours(-3).ToString("HH:mm"), Category = "Duş", Icon = "shower", Amount = 45.0, Status = "Kaydedildi" });
                activities.Add(new ActivityDTO { Time = now.AddHours(-6).ToString("HH:mm"), Category = "Çamaşır", Icon = "local_laundry_service", Amount = 60.2, Status = "Kaydedildi" });
            }
            else if (node.Category == NodeCategory.Business)
            {
                activities.Add(new ActivityDTO { Time = now.AddHours(-1).ToString("HH:mm"), Category = "Üretim Bandı", Icon = "factory", Amount = 120.5, Status = "Kaydedildi" });
                activities.Add(new ActivityDTO { Time = now.AddHours(-4).ToString("HH:mm"), Category = "Soğutma", Icon = "ac_unit", Amount = 85.0, Status = "Kaydedildi" });
                activities.Add(new ActivityDTO { Time = now.AddHours(-8).ToString("HH:mm"), Category = "Temizlik", Icon = "cleaning_services", Amount = 45.3, Status = "Kaydedildi" });
            }
            else // Agriculture
            {
                activities.Add(new ActivityDTO { Time = now.AddHours(-2).ToString("HH:mm"), Category = "Damla Sulama", Icon = "opacity", Amount = 450.0, Status = "Kaydedildi" });
                activities.Add(new ActivityDTO { Time = now.AddHours(-5).ToString("HH:mm"), Category = "Depo Dolumu", Icon = "propane_tank", Amount = 800.0, Status = "Kaydedildi" });
                activities.Add(new ActivityDTO { Time = now.AddHours(-10).ToString("HH:mm"), Category = "Gübreleme", Icon = "agriculture", Amount = 150.2, Status = "Kaydedildi" });
            }

            return activities;
        }

        private double CalculateProjection(NodeProfile node, int hour)
        {
            // Senior Veri Bilimcisi mantığı ile projeksiyon hesapla
            var referenceList = node.BaselineDistribution.ToList();
            return _anomalyService.CalculateProjection(node.CurrentWaterLevel, hour, referenceList, node.Category.ToString());
        }

        public LiveNodeData GetLiveNodeData(string nodeId)
        {
            SimulateRealTimeTick();

            if (!_nodes.TryGetValue(nodeId, out var node))
            {
                return new LiveNodeData { NodeID = "UNKNOWN" }; // Or handle gracefully
            }

            var entropyResult = CalculateEntropy(node);
            var chartData = GetDashboardChartData(nodeId);

            return new LiveNodeData
            {
                NodeID = node.NodeID,
                DisplayName = node.DisplayName,
                Category = node.Category,
                CurrentWaterLevel = Math.Round(node.CurrentWaterLevel, 2),
                ProjectedWaterLevel = Math.Round(node.ProjectedWaterLevel, 2),
                CurrentFlowRate = Math.Round(node.CurrentFlowRate, 2),
                ChartData = chartData,
                EntropyInfo = entropyResult
            };
        }
        
        public IEnumerable<NodeProfile> GetAllNodes() => _nodes.Values;

        private EntropyResult CalculateEntropy(NodeProfile node)
        {
            var p = Normalize(node.CurrentDistribution);
            var q = Normalize(node.BaselineDistribution);

            double shannon = CalculateShannonEntropy(p);
            double klDiv = CalculateKlDivergence(p, q);
            double crossEntropy = CalculateCrossEntropy(p, q);
            double conditional = 0;

            if (node.Category == NodeCategory.Agriculture && node.MoistureLevels != null)
            {
                conditional = CalculateConditionalEntropy(node.CurrentDistribution, node.MoistureLevels);
            }

            bool anomaly = klDiv > 0.3;
            
            // Permutation Entropy
            double pe = CalculatePermutationEntropy(node.CurrentDistribution);
            
            // Granger Causality
            bool causalityBroken = CheckGrangerCausality(node.CurrentDistribution, out string errorHour);
            
            if (causalityBroken) anomaly = true;

            string xaiText = "Tüketim düzenli. Herhangi bir nedensellik veya motif bozulması tespit edilmedi.";
            if (causalityBroken)
            {
                xaiText = $"Beklenen akış modeli ile gerçekleşen arasındaki bağ saat {errorHour}'te koptu. Boru patlağı veya anormal kullanım riski.";
            }
            else if (pe > 2.0)
            {
                xaiText = "Su debinizde aşırı dalgalı bir desen (vahşi/düzensiz akış) tespit edildi.";
                anomaly = true;
            }
            else if (pe == 0 && klDiv > 0.2)
            {
                xaiText = "Sabit ve değişmeyen bir akış var. Olası su sızıntısı.";
            }

            return new EntropyResult
            {
                NodeID = node.NodeID,
                ShannonEntropy = Math.Round(shannon, 4),
                KlDivergence = Math.Round(klDiv, 4),
                CrossEntropy = Math.Round(crossEntropy, 4),
                ConditionalEntropy = Math.Round(conditional, 4),
                PermutasyonSkoru = Math.Round(pe, 4),
                NedensellikDurumu = causalityBroken,
                XaiAciklamaMetni = xaiText,
                HataSaati = errorHour,
                IsAnomalyDetected = anomaly,
                StatusMessage = anomaly ? "Anormal Su Tüketimi Tespit Edildi!" : "Tüketim Normal Seviyede",
                SeverityLevel = anomaly ? "Kritik" : "Normal"
            };
        }

        private double[] Normalize(double[] dist)
        {
            double sum = dist.Sum();
            if (sum == 0) return dist.Select(x => 0.0).ToArray();
            return dist.Select(x => x / sum).ToArray();
        }

        private double CalculateShannonEntropy(double[] p)
        {
            return -p.Where(x => x > 0).Sum(x => x * Math.Log2(x));
        }

        private double CalculateKlDivergence(double[] p, double[] q)
        {
            double div = 0;
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] > 0 && q[i] > 0)
                {
                    div += p[i] * Math.Log2(p[i] / q[i]);
                }
            }
            return div;
        }

        private double CalculateCrossEntropy(double[] p, double[] q)
        {
            double ce = 0;
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] > 0 && q[i] > 0)
                {
                    ce -= p[i] * Math.Log2(q[i]);
                }
            }
            return ce;
        }

        private double CalculateConditionalEntropy(double[] flow, double[] moisture)
        {
            var mProb = Normalize(moisture);
            double hm = CalculateShannonEntropy(mProb);
            
            var joint = new double[flow.Length];
            for (int i = 0; i < flow.Length; i++) joint[i] = flow[i] * moisture[i];
            var jointProb = Normalize(joint);
            double hfm = CalculateShannonEntropy(jointProb);
            
            return Math.Max(0, hfm - hm);
        }

        private double CalculatePermutationEntropy(double[] series)
        {
            if (series.Length < 3) return 0;
            
            // Embedding dimension m=3
            var motifCounts = new Dictionary<string, int>();
            int totalMotifs = series.Length - 2;

            for (int i = 0; i < series.Length - 2; i++)
            {
                double[] window = { series[i], series[i + 1], series[i + 2] };
                
                // Rank the window to find the motif pattern (e.g. 0-1-2, 1-0-2, etc.)
                var sortedIndices = window
                    .Select((val, idx) => new { Value = val, Index = idx })
                    .OrderBy(x => x.Value)
                    .Select(x => x.Index)
                    .ToArray();
                
                string pattern = string.Join("-", sortedIndices);
                if (motifCounts.ContainsKey(pattern)) motifCounts[pattern]++;
                else motifCounts[pattern] = 1;
            }

            double pe = 0;
            foreach (var count in motifCounts.Values)
            {
                double p = (double)count / totalMotifs;
                pe -= p * Math.Log2(p);
            }

            return pe;
        }

        private bool CheckGrangerCausality(double[] series, out string hataSaati)
        {
            hataSaati = string.Empty;
            if (series.Length < 3) return false;

            // Simple AR(2) logic for mock detection
            // We assume series[t] ~ 0.6 * series[t-1] + 0.3 * series[t-2]
            double threshold = 50.0; // Arbitrary threshold for anomaly
            
            for (int i = 2; i < series.Length; i++)
            {
                if (series[i] == 0 && series[i-1] == 0) continue; // Skip zero sequences
                
                double expected = 0.6 * series[i - 1] + 0.3 * series[i - 2];
                double residual = Math.Abs(series[i] - expected);

                if (residual > threshold && series[i] > 100) // Also require minimum volume to trigger anomaly
                {
                    hataSaati = $"{i:D2}:00";
                    return true;
                }
            }

            return false;
        }
    }
}
