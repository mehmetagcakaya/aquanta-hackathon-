using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using AquantaWeb.Models.IoT;

namespace AquantaWeb.Services
{
    public class WaterConsumptionGeneratorService
    {
        // Gündelik dalgalanmalar ve anomaliler için (seed'siz)
        private readonly Random _randomDaily = new();

        // Account bazlı baseline verileri
        private readonly ConcurrentDictionary<string, AccountState> _accountStates = new();

        public class AccountState
        {
            public List<double> Baseline24H { get; set; } = new(new double[24]);
            public bool HasActiveAnomaly { get; set; }
            public string AnomalyType { get; set; } = string.Empty;
            public int AnomalyStartHour { get; set; } = -1;
        }

        /// <summary>
        /// Retrieves or creates a unique baseline for the given account based on its Role and AccountId.
        /// </summary>
        public AccountState GetOrCreateAccountState(AccountDTO account)
        {
            if (_accountStates.TryGetValue(account.AccountId, out var state))
            {
                return state;
            }

            var newState = new AccountState();
            
            // Hesaba özel benzersizlik (uniqueness) sağlamak için AccountId'yi seed olarak kullanıyoruz.
            // Bu sayede aynı hesaba her zaman aynı baseline üretilir, farklı hesaplara ise birbirinden farklı baseline üretilir.
            var accountRandom = new Random(account.AccountId.GetHashCode());
            
            // Rol değerini normalize ediyoruz (büyük/küçük harf boşluk duyarlılığına karşı)
            string normalizedRole = string.IsNullOrWhiteSpace(account.Role) ? "" : account.Role.Trim();

            for (int h = 0; h < 24; h++)
            {
                double baseRate = 0;

                switch (normalizedRole)
                {
                    case "Vatandaş": // Residential (Ev)
                        // Night (00:00-06:00): 0-5 L
                        if (h >= 0 && h <= 6) baseRate = accountRandom.NextDouble() * 5.0;
                        // Morning Peak (07:00-09:00): 20-50 L
                        else if (h >= 7 && h <= 9) baseRate = accountRandom.Next(20, 51);
                        // Evening Peak (19:00-22:00): 20-50 L
                        else if (h >= 19 && h <= 22) baseRate = accountRandom.Next(20, 51);
                        // Other times: 5-15 L
                        else baseRate = accountRandom.Next(5, 16);
                        break;

                    case "İşletme": // Commercial (İşyeri)
                        // Working hours (08:00-18:00): 100-300 L
                        if (h >= 8 && h <= 18) baseRate = accountRandom.Next(100, 301);
                        // Other times: 5-20 L
                        else baseRate = accountRandom.Next(5, 21);
                        break;

                    case "Çiftçi": // Agricultural (Tarım)
                        // Irrigation spikes (05:00-07:00 or 22:00-00:00): 500-2000 L
                        if ((h >= 5 && h <= 7) || (h >= 22 || h == 0)) baseRate = accountRandom.Next(500, 2001);
                        // Other times: Very low 0-30 L
                        else baseRate = accountRandom.NextDouble() * 30.0;
                        break;

                    default:
                        baseRate = accountRandom.Next(10, 50);
                        break;
                }

                newState.Baseline24H[h] = Math.Round(baseRate, 2);
            }

            _accountStates.TryAdd(account.AccountId, newState);
            return newState;
        }

        /// <summary>
        /// Generates the consumption array for the current day up to the given hour.
        /// Injects characteristic anomalies dynamically.
        /// </summary>
        public (List<double> currentConsumption, AccountState state) GenerateDataForAccount(AccountDTO account, int currentHour)
        {
            var state = GetOrCreateAccountState(account);
            var currentDay = new List<double>(new double[24]);

            // Rol değerini normalize ediyoruz
            string normalizedRole = string.IsNullOrWhiteSpace(account.Role) ? "" : account.Role.Trim();

            // Reset anomaly daily if we just passed midnight
            if (currentHour == 0)
            {
                state.HasActiveAnomaly = false;
                state.AnomalyType = string.Empty;
                state.AnomalyStartHour = -1;
            }

            // 10% chance to trigger an anomaly for the day if one hasn't been triggered yet
            if (!state.HasActiveAnomaly && _randomDaily.NextDouble() < 0.10)
            {
                state.HasActiveAnomaly = true;
                state.AnomalyStartHour = _randomDaily.Next(0, currentHour + 1);
                
                int type = _randomDaily.Next(3);
                state.AnomalyType = type switch
                {
                    0 => "Boru Patlağı",
                    1 => "Kaçak/Vahşi Sulama",
                    2 => "Cihaz Arızası",
                    _ => ""
                };
            }

            double cumulativeLeak = 0;

            for (int h = 0; h < 24; h++)
            {
                if (h > currentHour)
                {
                    currentDay[h] = 0; // Future hours
                    continue;
                }

                double hourlyVal = state.Baseline24H[h];
                
                // Normal characteristic noise (+/- 15%) to make each day slightly different from baseline
                hourlyVal *= 1.0 + (_randomDaily.NextDouble() * 0.3 - 0.15);

                if (state.HasActiveAnomaly && h >= state.AnomalyStartHour)
                {
                    if (state.AnomalyType == "Boru Patlağı")
                    {
                        // Continuously increasing flow (e.g. 50-150L more each hour)
                        cumulativeLeak += _randomDaily.Next(50, 150);
                        hourlyVal += cumulativeLeak;
                    }
                    else if (state.AnomalyType == "Kaçak/Vahşi Sulama")
                    {
                        // Sudden extreme high usage spike regardless of role/time
                        // Scaled slightly by role so it makes sense
                        if (normalizedRole == "Çiftçi") hourlyVal += _randomDaily.Next(1000, 3000);
                        else if (normalizedRole == "İşletme") hourlyVal += _randomDaily.Next(500, 1000);
                        else hourlyVal += _randomDaily.Next(200, 500); // Vatandaş
                    }
                    else if (state.AnomalyType == "Cihaz Arızası")
                    {
                        // Drops to exactly 0 (sensor failure or valve blocked)
                        hourlyVal = 0;
                    }
                }

                currentDay[h] = Math.Max(0, Math.Round(hourlyVal, 2));
            }

            return (currentDay, state);
        }
    }
}
