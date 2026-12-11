using UnityEngine;

namespace Merchant.Features.Trading
{
    [CreateAssetMenu(menuName = "Merchant/Trading/Customer", fileName = "Customer")]
    public sealed class CustomerDefinition : ScriptableObject
    {
        public string customerId, displayName;
        public VisitKind role = VisitKind.Seller;
        public GameObject visualPrefab;
        public Color coatTint = Color.white;
        [Tooltip("Buyer only. Empty accepts any owned product.")]
        public TradeProductDefinition acceptedProduct;
    }
}
