using UnityEngine;

namespace Merchant.Features.Trading
{
    public sealed class CustomerAppearance : MonoBehaviour
    {
        public SpriteRenderer coat;
        public void Apply(CustomerDefinition definition) { if (coat) coat.color = definition.coatTint; }
    }
}
