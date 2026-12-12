using System;
using System.Collections.Generic;
using System.Linq;
using StarterKit.Features.Inventory.Domain;
using StarterKit.Features.Inventory.Grid;

namespace StarterKit.Features.Inventory.Placement
{
    // One stable model owns both geometry and its private slot occupancy index.
    // A command validates a complete candidate before swapping either reference.
    public sealed class GridInventory : IReadOnlyGridInventory, IInventoryCommands
    {
        SlotInventory occupancy;
        IReadOnlyList<GridPlacement> placements;
        readonly Func<string, bool> accepts;
        bool publishing;
        GridLayout undoLayout;
        IReadOnlyList<GridPlacement> undoPlacements;
        long undoVersion = -1;
        public string Id { get; }
        public GridLayout Layout { get; private set; }
        public long Version { get; private set; }
        public int OccupiedSlots => occupancy.OccupiedSlotCount;
        public bool CanUndoSort => undoVersion == Version && undoPlacements != null;
        public IReadOnlyList<GridPlacement> Placements => placements;
        public event Action Changed;
        public event Action<Exception> ObserverFailed;

        public GridInventory(string id, int columns, int rows, Func<string, bool> accepts = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Inventory ID required.", nameof(id));
            Id = id; Layout = new GridLayout(columns, rows); this.accepts = accepts ?? (_ => true);
            occupancy = new SlotInventory(Layout.SlotIds); placements = Array.AsReadOnly(Array.Empty<GridPlacement>());
        }

        // Independent candidate with the same revisions and sort undo. No observer is copied.
        public GridInventory Fork()
        {
            if (publishing) throw new InvalidOperationException("Cannot fork during publication.");
            var copy = new GridInventory(Id, Layout.Columns, Layout.Rows, accepts);
            var result = Validate(Layout, placements, out var index);
            if (result != InventoryResult.Ok) throw new InvalidOperationException("Invalid source inventory.");
            copy.Layout = Layout; copy.placements = placements; copy.occupancy = index; copy.Version = Version;
            copy.undoLayout = undoLayout; copy.undoPlacements = undoPlacements; copy.undoVersion = undoVersion;
            return copy;
        }
        public bool TryGet(string key, out GridPlacement placement)
        {
            placement = key == null ? null : placements.FirstOrDefault(p => p.Key == key);
            return placement != null;
        }
        public bool TryGetAt(int x, int y, out GridPlacement placement)
        {
            placement = null;
            return Layout.TryGetSlot(x, y, out int slot) && occupancy.TryGetOccupant(slot, out var key) && TryGet(key, out placement);
        }

        static InventoryResult Validate(GridLayout layout, IEnumerable<GridPlacement> values, out SlotInventory candidate)
        {
            candidate = new SlotInventory(layout.SlotIds);
            foreach (var p in values)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.Key) || !layout.TryGetRectangle(p.X, p.Y, p.Width, p.Height, out var cells)) return InventoryResult.Invalid;
                var result = candidate.Reserve(p.Key, cells);
                if (result != SlotResult.Success) return result == SlotResult.SlotOccupied ? InventoryResult.Occupied : InventoryResult.Invalid;
            }
            return InventoryResult.Ok;
        }

        void Apply(GridLayout layout, IReadOnlyList<GridPlacement> values, SlotInventory candidate)
        {
            Layout = layout; placements = values; occupancy = candidate; Version++;
            undoVersion = -1; undoLayout = null; undoPlacements = null;
        }
        void Publish()
        {
            if (Changed == null) return;
            foreach (Action listener in Changed.GetInvocationList())
                try { listener(); }
                catch (Exception e) { try { ObserverFailed?.Invoke(e); } catch { /* Observers cannot roll back a committed command. */ } }
        }
        void Notify()
        {
            publishing = true;
            try { Publish(); } finally { publishing = false; }
        }
        static bool Same(IReadOnlyList<GridPlacement> a, IReadOnlyList<GridPlacement> b)
        {
            if (a.Count != b.Count) return false;
            var other = b.ToDictionary(p => p.Key, StringComparer.Ordinal);
            return a.All(p => other.TryGetValue(p.Key, out var q) && p.X == q.X && p.Y == q.Y && p.Width == q.Width
                && p.Height == q.Height && p.Pinned == q.Pinned && p.CanRotate == q.CanRotate && p.Rotated == q.Rotated);
        }

        public InventoryResult Commit(LayoutPlan plan)
        {
            if (publishing) return InventoryResult.Busy;
            if (plan == null || !ReferenceEquals(plan.Owner, this)) return InventoryResult.Invalid;
            if (plan.Version != Version) return InventoryResult.Stale;
            var result = Validate(plan.Layout, plan.Placements, out var candidate);
            if (result != InventoryResult.Ok) return result;
            if (Layout.Columns == plan.Layout.Columns && Layout.Rows == plan.Layout.Rows && Same(placements, plan.Placements)) return InventoryResult.Ok;
            var previous = placements; var previousLayout = Layout;
            Apply(plan.Layout, plan.Placements, candidate);
            if (plan.IsSort) { undoPlacements = previous; undoLayout = previousLayout; undoVersion = Version; }
            Notify(); return InventoryResult.Ok;
        }

        public InventoryResult AddAt(string key, int width, int height, int x, int y, bool canRotate = true)
        {
            if (publishing) return InventoryResult.Busy;
            if (string.IsNullOrWhiteSpace(key) || TryGet(key, out _) || width < 1 || height < 1) return InventoryResult.Invalid;
            if (!accepts(key)) return InventoryResult.Rejected;
            return Commit(new LayoutPlan(this, Layout, placements.Concat(new[] { new GridPlacement(key, x, y, width, height, false, canRotate) })));
        }
        static bool FindSpace(GridLayout layout, SlotInventory occupied, GridPlacement shape, out GridPlacement found)
        {
            found = null;
            for (int y = 0; y <= layout.Rows - shape.Height; y++)
                for (int x = 0; x <= layout.Columns - shape.Width; x++)
                    if (layout.TryGetRectangle(x, y, shape.Width, shape.Height, out var cells) && occupied.CheckReserve(shape.Key, cells) == SlotResult.Success)
                    { found = shape.At(x, y); return true; }
            return false;
        }
        public InventoryResult AddAuto(string key, int width, int height, bool canRotate = true)
        {
            if (publishing) return InventoryResult.Busy;
            if (string.IsNullOrWhiteSpace(key) || width < 1 || height < 1 || TryGet(key, out _)) return InventoryResult.Invalid;
            if (!accepts(key)) return InventoryResult.Rejected;
            if (!FindSpace(Layout, occupancy, new GridPlacement(key, 0, 0, width, height, false, canRotate), out var p)) return InventoryResult.NoSpace;
            return AddAt(key, width, height, p.X, p.Y, canRotate);
        }

        public InventoryResult PlanMove(string key, int x, int y, out LayoutPlan plan, bool rotate = false)
        {
            plan = null;
            if (publishing) return InventoryResult.Busy;
            if (!TryGet(key, out var original)) return InventoryResult.Missing;
            if (original.Pinned) return InventoryResult.Pinned;
            if (rotate && !original.CanRotate) return InventoryResult.Rejected;
            var next = placements.Select(p => p.Key == key ? p.At(x, y, rotate) : p).ToArray();
            var result = Validate(Layout, next, out _);
            if (result == InventoryResult.Ok) plan = new LayoutPlan(this, Layout, next);
            return result;
        }
        public InventoryResult Move(string key, int x, int y, bool rotate = false)
        {
            var result = PlanMove(key, x, y, out var plan, rotate);
            return result == InventoryResult.Ok ? Commit(plan) : result;
        }
        public InventoryResult Remove(string key)
        {
            if (!TryGet(key, out _)) return InventoryResult.Missing;
            return Commit(new LayoutPlan(this, Layout, placements.Where(p => p.Key != key)));
        }
        public InventoryResult TogglePin(string key)
        {
            if (!TryGet(key, out var current)) return InventoryResult.Missing;
            return Commit(new LayoutPlan(this, Layout, placements.Select(p => p.Key == key ? p.WithPin(!current.Pinned) : p)));
        }

        public InventoryResult PlanSort(out LayoutPlan plan, IComparer<GridPlacement> order = null)
        {
            plan = null;
            if (publishing) return InventoryResult.Busy;
            long baseline = Version;
            var work = new SlotInventory(Layout.SlotIds);
            var next = new List<GridPlacement>();
            foreach (var p in placements.Where(p => p.Pinned))
            { Layout.TryGetRectangle(p.X, p.Y, p.Width, p.Height, out var cells); work.Reserve(p.Key, cells); next.Add(p); }
            var sorted = placements.Where(p => !p.Pinned).ToList();
            sorted.Sort((a, b) =>
            {
                int comparison = order == null ? ((long)b.Width * b.Height).CompareTo((long)a.Width * a.Height) : order.Compare(a, b);
                return comparison != 0 ? comparison : StringComparer.Ordinal.Compare(a.Key, b.Key);
            });
            foreach (var p in sorted)
            {
                if (!FindSpace(Layout, work, p, out var found)) return InventoryResult.NoSpace;
                Layout.TryGetRectangle(found.X, found.Y, found.Width, found.Height, out var cells);
                work.Reserve(found.Key, cells); next.Add(found);
            }
            plan = new LayoutPlan(this, Layout, next, baseline, true); return InventoryResult.Ok;
        }
        public InventoryResult Sort(IComparer<GridPlacement> order = null)
        {
            var result = PlanSort(out var plan, order);
            if (result != InventoryResult.Ok) return result;
            return Commit(plan);
        }
        public InventoryResult UndoSort()
        {
            if (publishing) return InventoryResult.Busy;
            if (undoVersion != Version || undoPlacements == null) return InventoryResult.NoUndo;
            return Commit(new LayoutPlan(this, undoLayout, undoPlacements));
        }
        public InventoryResult Resize(int columns, int rows)
        {
            GridLayout next;
            try { next = new GridLayout(columns, rows); } catch (ArgumentException) { return InventoryResult.Invalid; }
            // Preserve coordinates, refuse a shrink that cannot hold existing placements.
            return Commit(new LayoutPlan(this, next, placements));
        }

        public InventoryResult Restore(int columns, int rows, IEnumerable<GridPlacement> restored, long expectedVersion)
        {
            if (publishing) return InventoryResult.Busy;
            if (expectedVersion != Version) return InventoryResult.Stale;
            if (restored == null) return InventoryResult.Invalid;
            GridLayout next;
            try { next = new GridLayout(columns, rows); } catch (ArgumentException) { return InventoryResult.Invalid; }
            var values = restored.ToArray();
            if (values.Any(p => p == null || string.IsNullOrWhiteSpace(p.Key))) return InventoryResult.Invalid;
            if (values.Any(p => !accepts(p.Key))) return InventoryResult.Rejected;
            return Commit(new LayoutPlan(this, next, values, expectedVersion));
        }

        InventoryResult PrepareTransfer(string key, IInventoryCommands destination, int x, int y, long sourceVersion, long targetVersion,
            bool rotate, out GridInventory target, out LayoutPlan sourcePlan, out LayoutPlan targetPlan)
        {
            target = destination as GridInventory; sourcePlan = targetPlan = null;
            if (target == null) return InventoryResult.Invalid;
            if (publishing || target.publishing) return InventoryResult.Busy;
            if (Version != sourceVersion || target.Version != targetVersion) return InventoryResult.Stale;
            if (ReferenceEquals(this, target)) return PlanMove(key, x, y, out sourcePlan, rotate);
            if (!TryGet(key, out var p)) return InventoryResult.Missing;
            if (p.Pinned) return InventoryResult.Pinned;
            if (rotate && !p.CanRotate) return InventoryResult.Rejected;
            if (target.TryGet(key, out _)) return InventoryResult.Invalid;
            if (!target.accepts(key)) return InventoryResult.Rejected;
            if (Version != sourceVersion || target.Version != targetVersion) return InventoryResult.Stale;
            sourcePlan = new LayoutPlan(this, Layout, placements.Where(q => q.Key != key));
            targetPlan = new LayoutPlan(target, target.Layout, target.placements.Concat(new[] { p.At(x, y, rotate) }));
            return Validate(target.Layout, targetPlan.Placements, out _);
        }
        public InventoryResult PreviewTransfer(string key, IInventoryCommands target, int x, int y, long sourceVersion, long targetVersion, bool rotate = false)
            => PrepareTransfer(key, target, x, y, sourceVersion, targetVersion, rotate, out _, out _, out _);

        public InventoryResult Transfer(string key, IInventoryCommands destination, int x, int y, long sourceVersion, long targetVersion, bool rotate = false)
        {
            var result = PrepareTransfer(key, destination, x, y, sourceVersion, targetVersion, rotate, out var target, out var sourcePlan, out var targetPlan);
            if (result != InventoryResult.Ok) return result;
            if (ReferenceEquals(this, target)) return Commit(sourcePlan);
            result = Validate(sourcePlan.Layout, sourcePlan.Placements, out var sourceState);
            if (result != InventoryResult.Ok) return result;
            result = Validate(targetPlan.Layout, targetPlan.Placements, out var targetState);
            if (result != InventoryResult.Ok) return result;
            // Commit both before any subscriber runs. Reentrant commands are rejected during publication.
            Apply(sourcePlan.Layout, sourcePlan.Placements, sourceState);
            target.Apply(targetPlan.Layout, targetPlan.Placements, targetState);
            publishing = target.publishing = true;
            try { Publish(); target.Publish(); } finally { publishing = target.publishing = false; }
            return InventoryResult.Ok;
        }
    }
}
