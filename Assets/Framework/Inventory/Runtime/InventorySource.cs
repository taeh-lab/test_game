using StarterKit.Features.Inventory.Placement;
using UnityEngine;

namespace StarterKit.Features.Inventory.UI
{
    // Model lifetime belongs to a source, never to a window or widget.
    public sealed class InventorySource : MonoBehaviour
    {
        public string inventoryId = "inventory";
        [Min(1)] public int columns = 5;
        [Min(1)] public int rows = 5;
        GridInventory model;
        public GridInventory Model => model ?? (model = new GridInventory(inventoryId, columns, rows));
        public IReadOnlyGridInventory View => Model;
        public IInventoryCommands Commands => Model;
        void OnValidate()
        {
            if (!Application.isPlaying && model != null
                && (model.Id != inventoryId || model.Layout.Columns != columns || model.Layout.Rows != rows)) model = null;
        }
    }

    public readonly struct InventoryVisual
    {
        public readonly string Label;
        public readonly Sprite Icon;
        public readonly Color Color;
        public InventoryVisual(string label, Sprite icon, Color color) { Label = label; Icon = icon; Color = color; }
    }
    public interface IInventoryVisualResolver { InventoryVisual Resolve(string reservationKey); }
    public interface IInventoryDefinitionBinding
    {
        void BindKey(string reservationKey, string definitionId, Color tint);
        void UnbindKey(string reservationKey);
    }
}
