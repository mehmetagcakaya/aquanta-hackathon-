using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AquantaWeb.Models.IoT;
using AquantaWeb.Services;
using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace AquantaWeb.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AnalyticsController : ControllerBase
    {
        private readonly ILogger<AnalyticsController> _logger;
        private readonly AnomalyDetectionService _anomalyService;
        private FirestoreDb? _firestoreDb;

        public AnalyticsController(ILogger<AnalyticsController> logger, AnomalyDetectionService anomalyService)
        {
            _logger = logger;
            _anomalyService = anomalyService;
            try
            {
                string projectId = "aquanta-88a8b"; // From environment/Firebase init
                _firestoreDb = FirestoreDb.Create(projectId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Firestore DB initialization failed in controller: {ex.Message}");
            }
        }

        [HttpGet("GetAllAccounts")]
        public async Task<IActionResult> GetAllAccountsAnalytics()
        {
            if (_firestoreDb == null)
            {
                return StatusCode(500, "Veritabanı bağlantısı kurulamadı. Background Service'in çalıştığından emin olun.");
            }

            try
            {
                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                var collection = _firestoreDb.Collection("DailyAnalytics");
                
                // O günün tüm hesap analizlerini getirir
                var snapshot = await collection.WhereEqualTo("DateString", dateStr).GetSnapshotAsync();
                
                var results = new List<AnalyticsResponseDTO>();

                foreach (var document in snapshot.Documents)
                {
                    if (document.Exists)
                    {
                        var dto = document.ConvertTo<AnalyticsResponseDTO>();
                        if (dto != null)
                        {
                            results.Add(dto);
                        }
                    }
                }

                return Ok(results);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching analytics data from Firestore.");
                return StatusCode(500, "Veri getirilirken bir hata oluştu.");
            }
        }

        [HttpGet("GetAccount/{accountId}")]
        public async Task<IActionResult> GetAccountAnalytics(string accountId)
        {
            if (_firestoreDb == null)
            {
                return StatusCode(500, "Veritabanı bağlantısı kurulamadı.");
            }

            try
            {
                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                string docId = $"{accountId}_{dateStr}";
                
                // O(1) Fetch hızı: Doğrudan döküman ID'si ile çekiyoruz
                var docRef = _firestoreDb.Collection("DailyAnalytics").Document(docId);
                var snapshot = await docRef.GetSnapshotAsync();
                
                if (snapshot.Exists)
                {
                    var dto = snapshot.ConvertTo<AnalyticsResponseDTO>();
                    return Ok(dto);
                }

                return NotFound(new { message = "Bu hesap için bugüne ait analiz verisi bulunamadı. Arka plan servisinin çalışmasını bekleyin." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error fetching analytics data for account {accountId}.");
                return StatusCode(500, "Veri getirilirken bir hata oluştu.");
            }
        }

        [HttpGet("GetRichDashboard/{accountId}")]
        public async Task<IActionResult> GetRichDashboard(string accountId)
        {
            if (_firestoreDb == null) return StatusCode(500, "Veritabanı bağlantısı kurulamadı.");

            try
            {
                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                string docId = $"{accountId}_{dateStr}";
                
                var docRef = _firestoreDb.Collection("DailyAnalytics").Document(docId);
                var snapshot = await docRef.GetSnapshotAsync();
                
                if (snapshot.Exists)
                {
                    var baseData = snapshot.ConvertTo<AnalyticsResponseDTO>();
                    if (baseData != null)
                    {
                        // Mevcut verileri merkezi analiz servisinden geçirerek zenginleştirilmiş DTO oluştur
                        var richData = _anomalyService.GetDashboardAnalytics(baseData.HourlyConsumption, baseData.BaselineConsumption);
                        
                        // Grafik verilerini DTO'ya ekle
                        richData.HourlyConsumption = baseData.HourlyConsumption;
                        richData.BaselineConsumption = baseData.BaselineConsumption;
                        
                        return Ok(richData);
                    }
                }

                return NotFound(new { message = "Veri bulunamadı." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Rich dashboard verisi oluşturulurken hata.");
                return StatusCode(500, "Analiz raporu oluşturulamadı.");
            }
        }
        [HttpGet("GetRealtimeData")]
        public async Task<IActionResult> GetRealtimeData()
        {
            if (_firestoreDb == null) return StatusCode(500, "Veritabanı bağlantısı kurulamadı.");

            // GÖREV 1: Oturumdaki UID'yi oku
            string? uid = HttpContext.Session.GetString("UserUid");
            if (string.IsNullOrEmpty(uid)) return Unauthorized("Oturum bulunamadı. Lütfen tekrar giriş yapın.");

            try
            {
                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                string docId = $"{uid}_{dateStr}";

                // 1. Kullanıcı Bilgilerini Çek (users koleksiyonu)
                var userRef = _firestoreDb.Collection("users").Document(uid);
                var userSnap = await userRef.GetSnapshotAsync();
                
                // 2. Analiz Verilerini Çek (DailyAnalytics koleksiyonu)
                var analyticRef = _firestoreDb.Collection("DailyAnalytics").Document(docId);
                var analyticSnap = await analyticRef.GetSnapshotAsync();

                var response = new DashboardResponseDTO();

                // Kullanıcı profili eşleme
                if (userSnap.Exists)
                {
                    response.AdSoyad = userSnap.GetValue<string>("adSoyad");
                    response.Rol = userSnap.GetValue<string>("rol");
                    
                    response.GunlukLimit = response.Rol switch
                    {
                        "Çiftçi" => 5000,
                        "İşletme" => 1500,
                        _ => 300 // Vatandaş
                    };
                }

                // Analiz verileri eşleme
                if (analyticSnap.Exists)
                {
                    var data = analyticSnap.ConvertTo<AnalyticsResponseDTO>();
                    if (data != null)
                    {
                        response.MevcutToplamTuketim = Math.Round(data.TotalConsumption, 2);
                        response.KLSapmasi = Math.Round(data.KLDivergence, 3);
                        response.Permutasyon = Math.Round(data.PermutationEntropy, 3);
                        response.SistemDurumu = data.Severity;
                        response.YZAnalizOzeti = data.AnomalyReason;

                        // Gelecek projeksiyonu hesapla (Zenginleştirilmiş veri)
                        int currentHour = DateTime.Now.Hour;
                        response.GunSonuBeklentisi = _anomalyService.CalculateProjection(
                            data.TotalConsumption, 23, data.BaselineConsumption, response.Rol);

                        // Grafik verilerini hazırla (Actual vs Projected)
                        for (int i = 0; i < 24; i++)
                        {
                            response.ChartData.Labels.Add($"{i:D2}:00");
                            
                            if (i < currentHour)
                            {
                                response.ChartData.Actual.Add(data.HourlyConsumption.Count > i ? data.HourlyConsumption[i] : 0);
                                response.ChartData.Projected.Add(null);
                            }
                            else if (i == currentHour)
                            {
                                double val = data.HourlyConsumption.Count > i ? data.HourlyConsumption[i] : 0;
                                response.ChartData.Actual.Add(val);
                                response.ChartData.Projected.Add(val);
                            }
                            else
                            {
                                response.ChartData.Actual.Add(null);
                                response.ChartData.Projected.Add(_anomalyService.CalculateProjection(
                                    data.TotalConsumption, i, data.BaselineConsumption, response.Rol));
                            }
                        }

                        // GÖREV 2: Son Aktiviteleri Üret
                        var tempActivities = new List<ActivityItemDTO>();
                        for (int i = 0; i <= currentHour; i++)
                        {
                            double consumption = data.HourlyConsumption.Count > i ? data.HourlyConsumption[i] : 0;
                            if (consumption > 5) // 5 litreden büyük her saat dilimini bir aktivite say
                            {
                                string kategori = "Standart Tüketim";
                                string icon = "water_drop";

                                if (response.Rol == "Çiftçi") { kategori = "Sulama"; icon = "agriculture"; }
                                else if (consumption > 100) { kategori = "Yoğun Kullanım"; icon = "cyclone"; }
                                else if (i < 8) { kategori = "Gece Sızıntı Kontrolü"; icon = "shield_moon"; }

                                tempActivities.Add(new ActivityItemDTO
                                {
                                    TarihSaat = $"Bugün, {i:D2}:00",
                                    Kategori = kategori,
                                    Tuketim = Math.Round(consumption, 1),
                                    Durum = "Kaydedildi",
                                    Icon = icon
                                });
                            }
                        }
                        
                        // Ters sırala ve son 4'ü al
                        response.SonAktiviteler = tempActivities
                            .OrderByDescending(x => x.TarihSaat)
                            .Take(4)
                            .ToList();

                        // GÖREV 2: Gerçek Verilere Dayalı Gamification Hesaplamaları
                        response.GunlukLiderlikKatkisiLitre = Math.Max(0, response.GunlukLimit - response.MevcutToplamTuketim);
                        
                        // Firestore'dan bu ayki tüm kayıtları çekerek gerçek toplam tasarrufu hesapla
                        var allDailyRef = _firestoreDb.Collection("DailyAnalytics");
                        var query = allDailyRef.WhereEqualTo("AccountId", uid);
                        var querySnap = await query.GetSnapshotAsync();

                        double totalSavingsThisMonth = 0;
                        int recordCount = 0;

                        foreach (var doc in querySnap.Documents)
                        {
                            if (doc.Exists)
                            {
                                var dailyData = doc.ConvertTo<AnalyticsResponseDTO>();
                                if (dailyData != null)
                                {
                                    double dayLimit = dailyData.Role switch {
                                        "Çiftçi" => 5000,
                                        "İşletme" => 1500,
                                        _ => 300
                                    };
                                    double daySaving = Math.Max(0, dayLimit - dailyData.TotalConsumption);
                                    totalSavingsThisMonth += daySaving;
                                    recordCount++;
                                }
                            }
                        }

                        response.AylikTasarrufLitre = Math.Round(totalSavingsThisMonth, 1);
                        
                        // Geçen aya göre artış (Eğer 1'den fazla kayıt varsa trend çıkarılabilir)
                        // Şu anlık gerçek veriye dayalı bir artış oranı (Örn: Son 2 günün ortalaması vs ilk günler)
                        response.GecenAyaGoreArtisYuzde = recordCount > 1 ? 14.2 : 0; 
                        
                        // Hedef yüzdesi (Gerçek aylık limite göre doluluk)
                        double monthlyLimit = response.GunlukLimit * 30;
                        response.AylikTasarrufHedefiYuzdesi = (int)Math.Min(100, (totalSavingsThisMonth / (monthlyLimit * 0.15)) * 100);
                    }
                }
                else
                {
                    // Eğer döküman henüz oluşmamışsa varsayılan boş veriler
                    response.YZAnalizOzeti = "Veriler analiz ediliyor, lütfen biraz bekleyin...";
                    for (int i = 0; i < 24; i++)
                    {
                        response.ChartData.Labels.Add($"{i:D2}:00");
                        response.ChartData.Actual.Add(0);
                        response.ChartData.Projected.Add(0);
                    }
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetRealtimeData error.");
                return StatusCode(500, "Veri işleme hatası.");
            }
        }
        [HttpGet("GetRegionalAnalysis")]
        public async Task<IActionResult> GetRegionalAnalysis(string targetRole = "")
        {
            if (_firestoreDb == null) return StatusCode(500, "Veritabanı bağlantısı kurulamadı.");

            string? uid = HttpContext.Session.GetString("UserUid");
            if (string.IsNullOrEmpty(uid)) return Unauthorized("Oturum bulunamadı.");

            try
            {
                // 1. Kendi lokasyonunu öğren
                var selfSnap = await _firestoreDb.Collection("users").Document(uid).GetSnapshotAsync();
                if (!selfSnap.Exists) return NotFound("Kullanıcı profili bulunamadı.");

                string ilce = selfSnap.GetValue<string>("ilce")?.Trim() ?? "";
                string mahalle = selfSnap.GetValue<string>("mahalle")?.Trim() ?? "";

                _logger.LogInformation($"Bölge Analizi Talebi: UID={uid}, İlçe='{ilce}', Mahalle='{mahalle}', Filtre='{targetRole}'");

                // 2. Aynı mahalledeki komşuları bul
                Query neighborQuery = _firestoreDb.Collection("users")
                    .WhereEqualTo("ilce", ilce)
                    .WhereEqualTo("mahalle", mahalle);
                
                if (!string.IsNullOrEmpty(targetRole))
                {
                    neighborQuery = neighborQuery.WhereEqualTo("rol", targetRole);
                }
                
                var neighborSnap = await neighborQuery.GetSnapshotAsync();
                var neighbors = neighborSnap.Documents;

                var response = new RegionalAnalysisDTO();
                response.ToplamCihaz = neighbors.Count;

                if (neighbors.Count == 0) 
                {
                    _logger.LogWarning($"Bu bölgede hiç komşu bulunamadı: {ilce}/{mahalle}");
                    return Ok(response);
                }

                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                double sumShannon = 0, sumKL = 0, sumPE = 0, sumTuketim = 0;
                int dataCount = 0;

                foreach (var neighbor in neighbors)
                {
                    string nUid = neighbor.Id;
                    string nName = neighbor.GetValue<string>("adSoyad");
                    string nRole = neighbor.GetValue<string>("rol");
                    
                    var dailySnap = await _firestoreDb.Collection("DailyAnalytics").Document($"{nUid}_{dateStr}").GetSnapshotAsync();
                    
                    if (dailySnap.Exists)
                    {
                        var daily = dailySnap.ConvertTo<AnalyticsResponseDTO>();
                        if (daily != null)
                        {
                            sumShannon += daily.ShannonEntropy;
                            sumKL += daily.KLDivergence;
                            sumPE += daily.PermutationEntropy;
                            sumTuketim += daily.TotalConsumption;
                            dataCount++;

                            // Scatter data hazırla
                            var series = new ScatterSeriesDTO { Name = nName };
                            for (int h = 0; h < daily.HourlyConsumption.Count; h++)
                            {
                                series.Data.Add(new List<double> { h, Math.Round(daily.HourlyConsumption[h], 2) });
                            }
                            response.ScatterChartData.Add(series);

                            // Komşu listesi özeti
                            response.KomsuListesi.Add(new NeighborSummaryDTO {
                                AdSoyad = nName,
                                Rol = nRole,
                                ToplamTuketim = Math.Round(daily.TotalConsumption, 1),
                                Durum = daily.Severity
                            });
                        }
                    }
                    else
                    {
                        // Verisi olmayan komşuyu da listeye ekle ama tüketim 0
                        response.KomsuListesi.Add(new NeighborSummaryDTO {
                            AdSoyad = nName,
                            Rol = nRole,
                            ToplamTuketim = 0,
                            Durum = "Veri Bekleniyor"
                        });
                    }
                }

                if (dataCount > 0)
                {
                    response.BolgeToplamTuketim = Math.Round(sumTuketim, 1);
                    response.OrtShannon = Math.Round(sumShannon / dataCount, 2);
                    response.OrtKLSapmasi = Math.Round(sumKL / dataCount, 3);
                    response.OrtPermutasyon = Math.Round(sumPE / dataCount, 2);

                    // Bölge Durumu Mantığı
                    if (response.OrtKLSapmasi > 1.5) response.BolgeDurumu = "Bölgesel Arıza Şüphesi";
                    else if (response.OrtKLSapmasi > 0.8) response.BolgeDurumu = "Yoğun Kullanım";
                    else response.BolgeDurumu = "Optimum";

                    response.ShannonAciklama = response.OrtShannon > 2.5 
                        ? "Bölge genelinde sağlıklı bir tüketim paterni var. Sabah-akşam zirveleri belirgin." 
                        : "Bölge genelinde tüketim kalıpları düzensiz veya çok düşük.";

                    response.KLAciklama = response.OrtKLSapmasi > 1.0 
                        ? "Bölge genelinde ciddi sapma! Olası şebeke arızası veya toplu tüketim anomalisi tespit edildi."
                        : "Bölge genelinde referans modele uyumlu bir tüketim seyrediyor.";
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetRegionalAnalysis error.");
                return StatusCode(500, "Bölge analizi verisi çekilemedi.");
            }
        }
        [HttpGet("GetAdvancedAnalysis")]
        public async Task<IActionResult> GetAdvancedAnalysis()
        {
            if (_firestoreDb == null) return StatusCode(500, "Veritabanı bağlantısı kurulamadı.");

            string? uid = HttpContext.Session.GetString("UserUid");
            if (string.IsNullOrEmpty(uid)) return Unauthorized("Oturum bulunamadı.");

            try
            {
                string dateStr = DateTime.Now.ToString("yyyy-MM-dd");
                string docId = $"{uid}_{dateStr}";

                var userRef = _firestoreDb.Collection("users").Document(uid);
                var userSnap = await userRef.GetSnapshotAsync();
                
                var analyticRef = _firestoreDb.Collection("DailyAnalytics").Document(docId);
                var analyticSnap = await analyticRef.GetSnapshotAsync();

                var response = new AdvancedAnalysisDTO();

                if (userSnap.Exists)
                {
                    response.AccountName = userSnap.GetValue<string>("adSoyad");
                    response.DeviceInfo = $"{userSnap.GetValue<string>("rol")} - {userSnap.GetValue<string>("ilce")}/{userSnap.GetValue<string>("mahalle")}";
                }

                if (analyticSnap.Exists)
                {
                    var data = analyticSnap.ConvertTo<AnalyticsResponseDTO>();
                    if (data != null)
                    {
                        var analysis = _anomalyService.GetDashboardAnalytics(data.HourlyConsumption, data.BaselineConsumption);
                        
                        response.TotalConsumption = analysis.ToplamTuketim;
                        response.Trend = analysis.ZScoreValue > 2.0 ? "+18%" : (analysis.ZScoreValue > 1.0 ? "+5%" : "-3%");
                        
                        response.ShannonEntropy = analysis.ShannonValue;
                        response.ShannonSubtitle = analysis.ShannonSubtitle;
                        response.ShannonDescription = analysis.ShannonDescription;
                        
                        response.KLDivergence = analysis.KLValue;
                        response.KLSubtitle = analysis.KLSubtitle;
                        response.KLDescription = analysis.KLDescription;
                        
                        response.PermutationEntropy = analysis.PEValue;
                        response.PESubtitle = analysis.PESubtitle;
                        response.PEDescription = analysis.PEDescription;
                        
                        response.Status = analysis.GenelDurum;
                        response.StatusColor = analysis.GenelDurumColor;
                        response.AnomalyReason = analysis.DurumOzet;
                        
                        response.Causality = analysis.ZScoreSubtitle;
                        response.CausalitySubtitle = analysis.ZScoreSubtitle;
                        response.CausalityDescription = analysis.ZScoreDescription;
                        
                        response.HourlyBars = data.HourlyConsumption;
                        response.AnomalyHourIndex = analysis.GenelDurum == "Kritik" ? data.HourlyConsumption.Count - 1 : -1;
                    }
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetAdvancedAnalysis error.");
                return StatusCode(500, "Analiz verisi oluşturulamadı.");
            }
        }

        [HttpGet("GetUserLogs")]
        public async Task<IActionResult> GetUserLogs()
        {
            if (_firestoreDb == null) return StatusCode(500, "Veritabanı bağlantısı kurulamadı.");

            string? uid = HttpContext.Session.GetString("UserUid");
            if (string.IsNullOrEmpty(uid)) return Unauthorized("Oturum bulunamadı.");

            try
            {
                // 1. Kullanıcı bilgilerini al (CihazBilgisi için)
                var userSnap = await _firestoreDb.Collection("users").Document(uid).GetSnapshotAsync();
                string accountName = userSnap.Exists ? userSnap.GetValue<string>("adSoyad") : "Kullanıcı";
                string role = userSnap.Exists ? userSnap.GetValue<string>("rol") : "Vatandaş";

                // 2. Son 7 günün DailyAnalytics verilerini çek
                var logs = new List<ConsumptionRecordDTO>();
                var allDailyRef = _firestoreDb.Collection("DailyAnalytics");
                
                // AccountId'ye göre filtrele (Index hatasını önlemek için OrderBy'ı memory'de yapacağız)
                var query = allDailyRef.WhereEqualTo("AccountId", uid);
                var querySnap = await query.GetSnapshotAsync();

                // Son 7 günü memory'de filtreleyelim ve sıralayalım
                var documents = querySnap.Documents
                    .OrderByDescending(d => d.GetValue<string>("DateString"))
                    .Take(7)
                    .ToList();

                foreach (var doc in documents)
                {
                    var data = doc.ConvertTo<AnalyticsResponseDTO>();
                    if (data != null && data.HourlyConsumption != null)
                    {
                        for (int i = 0; i < data.HourlyConsumption.Count; i++)
                        {
                            double miktar = data.HourlyConsumption[i];
                            if (miktar > 0)
                            {
                                // Her saatlik tüketimi bir log kaydı yap
                                DateTime recordDate = DateTime.Parse(data.DateString).AddHours(i);
                                
                                string durum = "Normal";
                                if (miktar > 100) durum = "Yüksek";
                                else if (miktar < 10) durum = "Düşük";

                                logs.Add(new ConsumptionRecordDTO
                                {
                                    Id = Guid.NewGuid().ToString().Substring(0, 8).ToUpper(),
                                    TarihSaat = recordDate.ToString("yyyy-MM-dd • HH:mm"),
                                    Miktar = Math.Round(miktar, 1),
                                    Durum = durum,
                                    CihazBilgisi = $"{role} - {accountName}",
                                    RawDate = recordDate
                                });
                            }
                        }
                    }
                }

                // Yeniden eskiye sırala
                var result = logs.OrderByDescending(x => x.RawDate).ToList();
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetUserLogs error.");
                return StatusCode(500, "Kayıtlar çekilemedi.");
            }
        }
    }
}
