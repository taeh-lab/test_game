using System;
using System.Collections.Generic;
using StarterKit.Features.Inventory.Grid;

namespace StarterKit.Features.Inventory.Placement
{
    public enum InventoryResult { Ok, Invalid, Missing, Occupied, NoSpace, Pinned, Stale, Rejected, Busy, NoUndo }

    public sealed class GridPlacement
    {
        public string Key { get; }
        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }
        public bool Pinned { get; }
        public bool CanRotate { get; }
        public bool Rotated { get; }
        public GridPlacement(string key, int x, int y, int width, int height, bool pinned = false, bool canRotate = true, bool rotated = false)
        {
            Key = key; X = x; Y = y; Width = width; Height = height;
            Pinned = pinned; CanRotate = canRotate; Rotated = rotated;
        }
        public GridPlacement At(int x, int y, bool rotate = false) => new GridPlacement(Key, x, y,
            rotate ? Height : Width, rotate ? Width : Height, Pinned, CanRotate, rotate ? !Rotated : Rotated);
        public GridPlacement WithPin(bool pinned) => new GridPlacement(Key, X, Y, Width, Height, pinned, CanRotate, Rotated);
    }

    // Plans cannot be authored/mutated by views. They belong to one model and one version.
    public sealed class LayoutPlan
    {
        internal GridInventory Owner { get; }
        internal bool IsSort { get; }
        public long Version { get; }
        public GridLayout Layout { get; }
        public IReadOnlyList<GridPlacement> Placements { get; }
        internal LayoutPlan(GridInventory owner, GridLayout layout, IEnumerable<GridPlacement> placements, long? version = null, bool isSort = false)
        {
            Owner = owner; Version = version ?? owner.Version; Layout = layout;
            IsSort = isSort;
            Placements = new List<GridPlacement>(placements).AsReadOnly();
        }
    }

    public interface IReadOnlyGridInventory
    {
        string Id { get; }
        GridLayout Layout { get; }
        long Version { get; }
        int OccupiedSlots { get; }
        bool CanUndoSort { get; }
        IReadOnlyList<GridPlacement> Placements { get; }
        event Action Changed;
        bool TryGet(string key, out GridPlacement placement);
        bool TryGetAt(int x, int y, out GridPlacement placement);
    }

    public interface IInventoryCommands
    {
        InventoryResult AddAt(string key, int width, int height, int x, int y, bool canRotate = true);
        InventoryResult AddAuto(string key, int width, int height, bool canRotate = true);
        InventoryResult Move(string key, int x, int y, bool rotate = false);
        InventoryResult Remove(string key);
        InventoryResult TogglePin(string key);
        InventoryResult Sort(IComparer<GridPlacement> order = null);
        InventoryResult UndoSort();
        InventoryResult PreviewTransfer(string key, IInventoryCommands target, int x, int y, long sourceVersion, long targetVersion, bool rotate = false);
        InventoryResult Transfer(string key, IInventoryCommands target, int x, int y, long sourceVersion, long targetVersion, bool rotate = false);
    }
}
