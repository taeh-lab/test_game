using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StarterKit.Features.Inventory.Grid
{
    /// <summary>
    /// Optional coordinate mapping. Knows usable cells, but no occupancy or item definitions.
    /// A caller passes the resulting slot IDs to any SlotInventory; neither assembly references the other.
    /// </summary>
    public sealed class GridLayout
    {
        readonly HashSet<int> blocked;
        public int Columns { get; }
        public int Rows { get; }
        public ReadOnlyCollection<int> SlotIds { get; }

        public GridLayout(int columns, int rows, IEnumerable<int> blockedSlots = null)
        {
            if (columns < 1 || rows < 1 || (long)columns * rows > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(columns), "Grid dimensions must be positive and fit an Int32 cell count.");
            Columns = columns;
            Rows = rows;
            int count = columns * rows;
            blocked = new HashSet<int>();
            if (blockedSlots != null)
                foreach (int slot in blockedSlots)
                    if (slot < 0 || slot >= count || !blocked.Add(slot))
                        throw new ArgumentException("Blocked slots must be distinct and inside the grid.", nameof(blockedSlots));
            var usable = new List<int>();
            for (int slot = 0; slot < count; slot++) if (!blocked.Contains(slot)) usable.Add(slot);
            SlotIds = usable.AsReadOnly();
        }

        public bool TryGetSlot(int x, int y, out int slot)
        {
            slot = -1;
            if (x < 0 || y < 0 || x >= Columns || y >= Rows) return false;
            int candidate = y * Columns + x;
            if (blocked.Contains(candidate)) return false;
            slot = candidate;
            return true;
        }

        public bool TryGetCoordinates(int slot, out int x, out int y)
        {
            x = y = -1;
            if (slot < 0 || slot >= (long)Columns * Rows || blocked.Contains(slot)) return false;
            x = slot % Columns;
            y = slot / Columns;
            return true;
        }

        public bool TryGetRectangle(int x, int y, int width, int height, out int[] slots)
        {
            slots = Array.Empty<int>();
            // Subtraction avoids overflow even for untrusted coordinates/footprints.
            if (x < 0 || y < 0 || width < 1 || height < 1 || x >= Columns || y >= Rows || width > Columns - x || height > Rows - y)
                return false;
            var cells = new int[width * height];
            int n = 0;
            for (int row = y; row < y + height; row++)
                for (int col = x; col < x + width; col++)
                {
                    if (!TryGetSlot(col, row, out int slot)) return false;
                    cells[n++] = slot;
                }
            slots = cells;
            return true;
        }
    }
}
