using System;
using System.Collections.Generic;
using Google.Cloud.Firestore;

namespace AquantaWeb.Models.IoT
{
    // 'users' koleksiyonundaki gerçek kullanıcıları temsil eder
    [FirestoreData]
    public class AccountDTO
    {
        // Firestore'daki 'uid' alanı ile eşleşir
        [FirestoreProperty("uid")]
        public string AccountId { get; set; } = string.Empty;

        // Firestore'daki 'adSoyad' alanı ile eşleşir
        [FirestoreProperty("adSoyad")]
        public string AccountName { get; set; } = string.Empty;

        // Firestore'daki 'rol' (küçük harf) alanı ile eşleşir
        [FirestoreProperty("rol")]
        public string Role { get; set; } = string.Empty;
        
        [FirestoreProperty("IsActive")]
        public bool IsActive { get; set; } = true;
    }

    // Hem API'den DTO olarak dönülecek hem de Firestore "DailyAnalytics" koleksiyonuna yazılacak model
    [FirestoreData]
    public class AnalyticsResponseDTO
    {
        [FirestoreProperty]
        public string AccountId { get; set; } = string.Empty;
        
        [FirestoreProperty]
        public string DateString { get; set; } = string.Empty;

        [FirestoreProperty]
        public string AccountName { get; set; } = string.Empty;

        [FirestoreProperty]
        public string Role { get; set; } = string.Empty; 

        [FirestoreProperty]
        public DateTime LastUpdated { get; set; }

        [FirestoreProperty]
        public double TotalConsumption { get; set; }

        [FirestoreProperty]
        public double AverageConsumption { get; set; }
        
        [FirestoreProperty]
        public double ShannonEntropy { get; set; }

        [FirestoreProperty]
        public double KLDivergence { get; set; }

        [FirestoreProperty]
        public double PermutationEntropy { get; set; }

        [FirestoreProperty]
        public double ZScore { get; set; }
        
        [FirestoreProperty]
        public bool IsAnomalyDetected { get; set; }

        [FirestoreProperty]
        public string AnomalyReason { get; set; } = string.Empty;

        [FirestoreProperty]
        public string Severity { get; set; } = "Normal";

        [FirestoreProperty]
        public List<double> HourlyConsumption { get; set; } = new();

        [FirestoreProperty]
        public List<double> BaselineConsumption { get; set; } = new();

        [FirestoreProperty]
        public List<string> TimeLabels { get; set; } = new();
    }
}
