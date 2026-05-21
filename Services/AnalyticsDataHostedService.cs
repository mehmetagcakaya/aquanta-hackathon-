using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AquantaWeb.Models.IoT;
using Google.Cloud.Firestore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AquantaWeb.Services
{
    public class AnalyticsDataHostedService : BackgroundService
    {
        private readonly ILogger<AnalyticsDataHostedService> _logger;
        private readonly WaterConsumptionGeneratorService _generatorService;
        private readonly AnomalyDetectionService _anomalyService;
        private FirestoreDb? _firestoreDb;

        public AnalyticsDataHostedService(
            ILogger<AnalyticsDataHostedService> logger,
            WaterConsumptionGeneratorService generatorService,
            AnomalyDetectionService anomalyService)
        {
            _logger = logger;
            _generatorService = generatorService;
            _anomalyService = anomalyService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("AnalyticsDataHostedService started.");

            try
            {
                string projectId = "aquanta-88a8b"; // Firebase Project ID
                _firestoreDb = FirestoreDb.Create(projectId);
                _logger.LogInformation("Firestore DB connection established successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Could not initialize FirestoreDb. Background service will stop processing.");
                return; // Stop if DB fails, as we strictly rely on real users now
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation("Starting analytics processing tick...");
                    await ProcessAndSaveAnalyticsAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred executing analytics processing.");
                }

                // Her 15 dakikada bir çalıştır
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
        }

        private async Task<List<AccountDTO>> GetRealUsersAsync()
        {
            var accounts = new List<AccountDTO>();

            if (_firestoreDb == null) return accounts;

            try
            {
                // Firebase Auth ile entegre gerçek 'users' koleksiyonunu sorguluyoruz.
                var snapshot = await _firestoreDb.Collection("users").GetSnapshotAsync();
                
                foreach (var doc in snapshot.Documents)
                {
                    if (doc.Exists)
                    {
                        var account = doc.ConvertTo<AccountDTO>();
                        accounts.Add(account);
                    }
                }
                
                _logger.LogInformation($"Successfully fetched {accounts.Count} real users from Firestore.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read 'users' collection from Firestore.");
            }

            return accounts;
        }

        private async Task ProcessAndSaveAnalyticsAsync()
        {
            var accounts = await GetRealUsersAsync();
            
            if (accounts.Count == 0)
            {
                _logger.LogWarning("No real users found in 'users' collection. Skipping analytics generation.");
                return;
            }

            int currentHour = DateTime.Now.Hour;
            string dateStr = DateTime.Now.ToString("yyyy-MM-dd");

            // Zaman etiketlerini oluştur (00:00, 01:00 vs.)
            var timeLabels = new List<string>();
            for (int i = 0; i < 24; i++) timeLabels.Add($"{i:D2}:00");

            foreach (var account in accounts)
            {
                string normalizedRole = string.IsNullOrWhiteSpace(account.Role) ? "" : account.Role.Trim();

                // İş kuralı: Rol boşsa veya Türkçe beklenen değerler (Vatandaş, İşletme, Çiftçi) değilse işlemi atla ve logla
                if (string.IsNullOrWhiteSpace(normalizedRole) || 
                   (normalizedRole != "Vatandaş" && normalizedRole != "İşletme" && normalizedRole != "Çiftçi"))
                {
                    _logger.LogWarning($"User {account.AccountId} ({account.AccountName ?? "No Name"}) skipped: Bilinmeyen Rol ('{account.Role}').");
                    continue; // Patlamaması için geçiyoruz
                }

                try
                {
                    // Hesaba özel (AccountId seed alınarak) benzersiz veriyi üret
                    var (currentDay24H, state) = _generatorService.GenerateDataForAccount(account, currentHour);

                    var validCurrentData = currentDay24H.Take(currentHour + 1).ToList();
                    var validBaselineData = state.Baseline24H.Take(currentHour + 1).ToList();

                    // Merkezi Analiz Servisini kullan (DTO'yu zenginleştirir ve mantık hatalarını çözer)
                    var analysis = _anomalyService.GetDashboardAnalytics(validCurrentData, validBaselineData);

                    // Native Firestore DTO
                    var dto = new AnalyticsResponseDTO
                    {
                        AccountId = account.AccountId,
                        DateString = dateStr,
                        AccountName = account.AccountName ?? "Bilinmeyen Kullanıcı",
                        Role = account.Role,
                        LastUpdated = DateTime.UtcNow,
                        TotalConsumption = analysis.ToplamTuketim,
                        AverageConsumption = validCurrentData.Any() ? Math.Round(validCurrentData.Average(), 2) : 0,
                        ShannonEntropy = analysis.ShannonValue,
                        KLDivergence = analysis.KLValue,
                        PermutationEntropy = analysis.PEValue,
                        ZScore = analysis.ZScoreValue,
                        IsAnomalyDetected = analysis.GenelDurum == "Kritik" || analysis.GenelDurum == "Dikkat",
                        AnomalyReason = analysis.TespitEdilenAnomali,
                        Severity = analysis.GenelDurum, // Artık Optimum, Dikkat veya Kritik döner
                        HourlyConsumption = currentDay24H,
                        BaselineConsumption = state.Baseline24H,
                        TimeLabels = timeLabels
                    };

                    // Firestore'a kaydet (Native Document, MergeAll kullanarak O(1) Fetch formatı)
                    if (_firestoreDb != null)
                    {
                        string docId = $"{account.AccountId}_{dateStr}";
                        var docRef = _firestoreDb.Collection("DailyAnalytics").Document(docId);
                        
                        await docRef.SetAsync(dto, SetOptions.MergeAll);
                        
                        // İstenen başarılı işlem log formatı
                        _logger.LogInformation($"{account.AccountName ?? "Bilinmeyen"} ({account.Role}) için veri üretildi ve '{docId}' kaydedildi.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Failed to generate/save analytics for user {account.AccountId}.");
                }
            }
        }
    }
}
