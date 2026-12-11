using Merchant.Rules;
using UnityEngine;

namespace Merchant.Features.ItemInteraction
{
    // Kept in Assembly-CSharp: the old ItemRules pack has no asmdef.
    [RequireComponent(typeof(ItemInteractionView))]
    public sealed class LegacyItemBinding : MonoBehaviour
    {
        public ItemDefinition definition;
        public ItemState itemState = new ItemState();
        [TextArea] public string description;
        void Awake()
        {
            if (!definition || itemState == null || itemState.definitionId != definition.id) {
                Debug.LogError("Legacy item definition/state mapping is invalid", this); return;
            }
            GetComponent<ItemInteractionView>().Configure(itemState.instanceId, itemState.definitionId,
                definition.displayName, description, definition.icon);
        }
    }
}
