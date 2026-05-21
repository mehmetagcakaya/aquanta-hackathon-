using System;
using System.Collections.Generic;
using System.Linq;
using AquantaWeb.Models.IoT;

namespace AquantaWeb.Services
{
    public class AnomalyDetectionService
    {
        public DashboardAnalyticsDTO GetDashboardAnalytics(List<double> currentData, List<double> referenceData)
        {
            var dto = new DashboardAnalyticsDTO();

            if (currentData == null || currentData.Count == 0 || referenceData == null || referenceData.Count == 0)
            {
                dto.GenelDurum = "Veri Yok";
                return dto;
            }

            // 1. Temel Hesaplamalar
            dto.ToplamTuketim = Math.Round(currentData.Sum(), 2);
            dto.ShannonValue = Math.Round(CalculateShannonEntropy(currentData), 4);
            dto.KLValue = Math.Round(CalculateKLDivergence(currentData, referenceData), 4);
            dto.PEValue = Math.Round(CalculatePermutationEntropy(currentData), 4);
            dto.ZScoreValue = Math.Round(CalculateMaxZScore(currentData, referenceData), 2);

            // 2. Alt Başlıklar ve Açıklamalar (Backend'den Dinamik Metin Oluşturma)
            
            // Shannon
            if (dto.ShannonValue < 1.5) { dto.ShannonSubtitle = "Çok Düzenli"; dto.ShannonDescription = $"Shannon Entropi değeri {dto.ShannonValue} olarak hesaplanmıştır. Tüketim çok stabil ve tahmin edilebilir."; }
            else if (dto.ShannonValue < 3.0) { dto.ShannonSubtitle = "Yüksek Düzenlilik"; dto.ShannonDescription = $"Shannon Entropi değeri {dto.ShannonValue}. Tüketim alışkanlıkları belirli bir patern izliyor."; }
            else { dto.ShannonSubtitle = "Düşük Patern"; dto.ShannonDescription = $"Shannon Entropi değeri {dto.ShannonValue}. Tüketim öngörülemez ve kaotik bir yapı sergiliyor."; }

            // KL Divergence
            if (dto.KLValue < 0.1) { dto.KLSubtitle = "Mükemmel Uyum"; dto.KLDescription = "Tüketim profiliniz geçmiş ortalamanızla (referans) tam uyumlu seyrediyor."; }
            else if (dto.KLValue < 0.4) { dto.KLSubtitle = "Normale Yakın"; dto.KLDescription = $"KL Sapması {dto.KLValue}. Referans modelinden hafif ama kabul edilebilir bir sapma var."; }
            else { dto.KLSubtitle = "Yüksek Sapma"; dto.KLDescription = $"KL Sapması {dto.KLValue}. Mevcut tüketim karakteristiğiniz profil ortalamanızdan ciddi oranda uzaklaştı."; }

            // Permütasyon
            if (dto.PEValue < 1.0) { dto.PESubtitle = "Sabit Akış"; dto.PEDescription = "Sıfıra yakın permütasyon skoru tespit edildi. Çok sabit bir akış var, sızıntı olabilir."; }
            else { dto.PESubtitle = "Dinamik Akış"; dto.PEDescription = "Su debinizde doğal dalgalanmalar mevcut, akış dinamik görünüyor."; }

            // Z-Score
            if (dto.ZScoreValue < 1.5) { dto.ZScoreSubtitle = "Sağlam"; dto.ZScoreDescription = "Tüketim değerleri istatistiksel güven aralığı içerisinde (Z-Score düşük)."; }
            else if (dto.ZScoreValue < 2.5) { dto.ZScoreSubtitle = "Şüpheli"; dto.ZScoreDescription = $"Z-Score {dto.ZScoreValue}. Beklenen ortalamadan belirgin bir uzaklaşma saptandı."; }
            else { dto.ZScoreSubtitle = "Arıza Riski"; dto.ZScoreDescription = $"Kritik Z-Score: {dto.ZScoreValue}. Çok yüksek bir debi artışı var, acil kontrol gerekebilir."; }

            // 3. Genel Durum Belirleme (Threshold Logic)
            if (dto.ZScoreValue > 2.5 || dto.KLValue > 0.5)
            {
                dto.GenelDurum = "Kritik";
                dto.GenelDurumColor = "text-red-400";
                dto.Severity = "Kritik";
                dto.DurumOzet = "Sistemde ciddi anomali saptandı!";
            }
            else if (dto.ZScoreValue > 1.5 || dto.KLValue > 0.3)
            {
                dto.GenelDurum = "Dikkat";
                dto.GenelDurumColor = "text-orange-400";
                dto.Severity = "Orta";
                dto.DurumOzet = "Tüketim sınır değerlere yaklaşıyor.";
            }
            else
            {
                dto.GenelDurum = "Optimum";
                dto.GenelDurumColor = "text-emerald-400";
                dto.Severity = "Normal";
                dto.DurumOzet = "Tüketim normal seviyelerde.";
            }

            // 4. Spesifik Anomali Tespiti
            dto.TespitEdilenAnomali = DetectSpecificAnomaly(currentData, dto.ZScoreValue);

            return dto;
        }

        private string DetectSpecificAnomaly(List<double> data, double zScore)
        {
            if (data.Count < 3) return "Anomali Yok";

            var last3 = data.TakeLast(3).ToList();
            
            // Boru Patlağı: Son 3 saat sürekli artan yüksek debi
            if (last3[2] > last3[1] && last3[1] > last3[0] && zScore > 2.0)
                return "Boru Patlağı Şüphesi";

            // Kaçak Sulama: Gece yarısı (00-04) yüksek debi
            int currentHour = data.Count - 1;
            if (currentHour >= 0 && currentHour <= 5 && data.Last() > 100)
                return "Kaçak/Vahşi Sulama";

            // Cihaz Arızası: Verinin aniden 0'a düşmesi (Daha önce 0 değilken)
            if (data.Last() == 0 && data.Count > 1 && data[^2] > 5)
                return "Cihaz Arızası";

            return zScore > 2.5 ? "Bilinmeyen Anomali" : "Anomali Yok";
        }

        public double CalculateShannonEntropy(List<double> data)
        {
            if (data == null || data.Count == 0) return 0;
            double sum = data.Sum();
            if (sum == 0) return 0;
            var probabilities = data.Select(x => x / sum).Where(p => p > 0);
            return -probabilities.Sum(p => p * Math.Log2(p));
        }

        public double CalculateKLDivergence(List<double> current, List<double> reference)
        {
            if (current == null || reference == null || current.Count == 0) return 0;
            
            // Oranlama için partial day kontrolü
            int count = current.Count;
            var partialRef = reference.Take(count).ToList();
            
            double sumCurrent = current.Sum();
            double sumRef = partialRef.Sum();
            if (sumCurrent == 0 || sumRef == 0) return 0;

            double[] p = current.Select(x => x / sumCurrent).ToArray();
            double[] q = partialRef.Select(x => x / sumRef).ToArray();

            double divergence = 0;
            for (int i = 0; i < p.Length; i++)
            {
                double pi = Math.Max(p[i], 1e-10);
                double qi = Math.Max(q[i], 1e-10);
                divergence += pi * Math.Log2(pi / qi);
            }
            return Math.Max(0, divergence);
        }

        public double CalculatePermutationEntropy(List<double> data, int dimension = 3)
        {
            if (data == null || data.Count < dimension) return 0;
            var motifCounts = new Dictionary<string, int>();
            int totalMotifs = data.Count - dimension + 1;

            for (int i = 0; i < totalMotifs; i++)
            {
                var window = data.Skip(i).Take(dimension).ToList();
                var sortedIndices = window.Select((val, idx) => new { Value = val, Index = idx })
                    .OrderBy(x => x.Value).Select(x => x.Index).ToArray();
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

        public double CalculateMaxZScore(List<double> current, List<double> reference)
        {
            if (reference == null || reference.Count < 2) return 0;
            double mean = reference.Average();
            double sumOfSquaresOfDifferences = reference.Select(val => (val - mean) * (val - mean)).Sum();
            double stdDev = Math.Sqrt(sumOfSquaresOfDifferences / reference.Count);
            if (stdDev == 0) stdDev = 1e-5;

            double maxZ = 0;
            foreach (var val in current)
            {
                double z = Math.Abs((val - mean) / stdDev);
                if (z > maxZ) maxZ = z;
            }
            return maxZ;
        }

        /// <summary>
        /// GÖREV 2: Gelecek saatler için tüketim projeksiyonu hesaplar.
        /// Mevcut birikimli tüketime, kalan saatlerin referans ağırlıklı trendini ekler.
        /// </summary>
        public double CalculateProjection(double currentCumulative, int targetHour, List<double> referenceData, string role)
        {
            int currentHour = DateTime.Now.Hour;
            if (targetHour <= currentHour) return currentCumulative;

            // Kalan saatler için baz tüketimi hesapla
            double remainingRefSum = 0;
            for (int i = currentHour + 1; i <= targetHour; i++)
            {
                if (i < referenceData.Count)
                    remainingRefSum += referenceData[i];
            }

            // Rol bazlı trend katsayısı (İşletme mesai sonunda düşer, Vatandaş akşam artar vb.)
            double trendMultiplier = 1.0;
            if (role == "Vatandaş" && targetHour >= 18) trendMultiplier = 1.2; // Akşam artışı
            if (role == "İşletme" && targetHour >= 18) trendMultiplier = 0.6; // Mesai bitişi
            if (role == "Çiftçi") trendMultiplier = 1.1; // Sulama belirsizliği

            return Math.Round(currentCumulative + (remainingRefSum * trendMultiplier), 2);
        }
    }
}
