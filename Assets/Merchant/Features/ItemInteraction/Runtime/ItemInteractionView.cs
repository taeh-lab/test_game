using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.ItemInteraction
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class ItemInteractionView : MonoBehaviour
    {
        public string instanceId, definitionId, displayName;
        [TextArea] public string description;
        public Image icon;
        public Text label;
        public RectTransform Rect => (RectTransform)transform;
        public void Configure(string instance, string definition, string title, string details, Sprite sprite)
        {
            instanceId = instance; definitionId = definition; displayName = title; description = details;
            if (icon) icon.sprite = sprite;
            if (label) label.text = title;
        }
    }
}
