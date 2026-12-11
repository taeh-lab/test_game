using UnityEngine;

namespace Merchant.Features.Trading
{
    [CreateAssetMenu(menuName = "Merchant/Trading/Product", fileName = "TradeProduct")]
    public sealed class TradeProductDefinition : ScriptableObject
    {
        public string definitionId, displayName;
        [TextArea] public string description;
        public Sprite icon;
        [Min(0)] public int purchasePrice = 30, salePrice = 45;
    }
}
