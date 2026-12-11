using UnityEngine;
using Merchant.Features.Trading;

namespace Merchant.Features.DayCycle
{
    [CreateAssetMenu(menuName = "Merchant/Day Cycle/Run Settings", fileName = "DailyRunSettings")]
    public sealed class DailyRunSettings : ScriptableObject
    {
        [Min(0)] public int startingGold = 100;
        [Min(0)] public int dailyLivingCost = 15;
        [Range(1, 32)] public int maxOwnedItems = 6;
        public TradeScenario[] dayTemplates;
        public bool repeatLastDay = true;
        public string ConfigurationError()
        {
            if (startingGold < 0 || dailyLivingCost < 0) return "Gold and living cost must be nonnegative.";
            if (maxOwnedItems < 1 || maxOwnedItems > 32) return "Max Owned Items must be 1..32.";
            if (dayTemplates == null || dayTemplates.Length == 0) return "At least one day template is required.";
            foreach (var day in dayTemplates) {
                if (!day) return "Day template is missing.";
                var error = day.ConfigurationError(); if (error != null) return day.name + ": " + error;
            }
            return null;
        }
    }
}
