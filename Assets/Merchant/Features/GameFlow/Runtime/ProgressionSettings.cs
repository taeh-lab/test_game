using UnityEngine;

namespace Merchant.Features.GameFlow
{
    [CreateAssetMenu(menuName="Merchant/Game Flow/Progression", fileName="Progression")]
    public sealed class ProgressionSettings : ScriptableObject
    {
        [Min(0)] public int minimumRunReward = 1, pointsPerPaidDay = 1;
        [Min(1)] public int starterPerkCost = 1;
        [Min(0)] public int starterGoldBonus = 20;
        public bool IsValid => minimumRunReward >= 0 && pointsPerPaidDay >= 0 && starterPerkCost > 0 && starterGoldBonus >= 0;
    }
}
