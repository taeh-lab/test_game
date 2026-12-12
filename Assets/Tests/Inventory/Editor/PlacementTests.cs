using System;
using System.Collections.Generic;
using System.Linq;
using StarterKit.Features.Inventory.Placement;
using NUnit.Framework;

namespace StarterKit.Features.Inventory.Tests
{
    public sealed class PlacementTests
    {
        static string Snapshot(GridInventory model) => string.Join(";", model.Placements.OrderBy(p => p.Key).Select(p => p.Key + ":" + p.X + "," + p.Y + "," + p.Width + "," + p.Height + "," + p.Pinned));

        [Test] public void FailedAddAndMoveKeepGeometryOccupancyAndVersion()
        {
            var model = new GridInventory("test", 5, 5);
            Assert.That(model.AddAt("a", 2, 2, 0, 0), Is.EqualTo(InventoryResult.Ok));
            string before = Snapshot(model); long version = model.Version;
            Assert.That(model.AddAt("b", 2, 2, 1, 1), Is.EqualTo(InventoryResult.Occupied));
            Assert.That(model.Move("a", 4, 4), Is.EqualTo(InventoryResult.Invalid));
            Assert.That(Snapshot(model), Is.EqualTo(before)); Assert.That(model.Version, Is.EqualTo(version));
            Assert.That(model.OccupiedSlots, Is.EqualTo(4));
        }
        [Test] public void PlanningIsReadOnlyAndStaleOrForeignPlansAreRejected()
        {
            var model = new GridInventory("a", 5, 5); var other = new GridInventory("b", 5, 5);
            model.AddAt("key", 2, 1, 0, 0);
            Assert.That(model.PlanMove("key", 2, 2, out var plan), Is.EqualTo(InventoryResult.Ok));
            Assert.That(model.TryGetAt(0, 0, out _), Is.True);
            Assert.That(other.Commit(plan), Is.EqualTo(InventoryResult.Invalid));
            model.AddAuto("later", 1, 1);
            Assert.That(model.Commit(plan), Is.EqualTo(InventoryResult.Stale));
            Assert.That(model.TryGetAt(0, 0, out _), Is.True);
        }
        [Test] public void AutoPlacementFindsSpaceAndRefusesFullGrid()
        {
            var model = new GridInventory("test", 3, 2);
            model.AddAt("a", 2, 2, 0, 0);
            Assert.That(model.AddAuto("b", 1, 2), Is.EqualTo(InventoryResult.Ok));
            Assert.That(model.TryGetAt(2, 0, out var b), Is.True); Assert.That(b.Key, Is.EqualTo("b"));
            Assert.That(model.AddAuto("c", 1, 1), Is.EqualTo(InventoryResult.NoSpace));
        }
        [Test] public void SortKeepsPinnedPlacementAndUsesDeterministicTieBreaker()
        {
            var model = new GridInventory("test", 5, 5);
            model.AddAt("pin", 1, 1, 4, 4); model.TogglePin("pin");
            model.AddAt("z", 1, 1, 3, 3); model.AddAt("a", 1, 1, 2, 3);
            int notifications = 0; model.Changed += () => notifications++;
            Assert.That(model.Sort(), Is.EqualTo(InventoryResult.Ok));
            Assert.That(model.TryGetAt(4, 4, out var pin), Is.True); Assert.That(pin.Key, Is.EqualTo("pin"));
            Assert.That(model.TryGetAt(0, 0, out var first), Is.True); Assert.That(first.Key, Is.EqualTo("a"));
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(model.CanUndoSort, Is.True);
            string before = Snapshot(model); long version = model.Version;
            model.Sort(); Assert.That(Snapshot(model), Is.EqualTo(before)); Assert.That(model.Version, Is.EqualTo(version));
        }
        [Test] public void FailedPackingNeverPartiallyMovesAnything()
        {
            var model = new GridInventory("test", 4, 4);
            model.AddAt("big", 3, 2, 0, 0); model.AddAt("tall", 1, 4, 3, 0);
            model.AddAt("small-a", 2, 1, 0, 2); model.AddAt("small-b", 2, 1, 0, 3);
            string before = Snapshot(model); long version = model.Version;
            var smallFirst = Comparer<GridPlacement>.Create((a, b) => (a.Width * a.Height).CompareTo(b.Width * b.Height));
            Assert.That(model.Sort(smallFirst), Is.EqualTo(InventoryResult.NoSpace));
            Assert.That(Snapshot(model), Is.EqualTo(before)); Assert.That(model.Version, Is.EqualTo(version));
        }
        [Test] public void UndoRestoresLastSortAndOtherChangesInvalidateIt()
        {
            var model = new GridInventory("test", 5, 5);
            model.AddAt("a", 2, 1, 2, 4); string before = Snapshot(model);
            model.Sort(); Assert.That(model.UndoSort(), Is.EqualTo(InventoryResult.Ok));
            Assert.That(Snapshot(model), Is.EqualTo(before));
            model.Sort(); model.AddAuto("new", 1, 1);
            Assert.That(model.UndoSort(), Is.EqualTo(InventoryResult.NoUndo));
        }
        [Test] public void RotationAndPinPoliciesStayOutsideSlotOccupancy()
        {
            var model = new GridInventory("test", 5, 5);
            model.AddAt("a", 2, 1, 0, 0); model.Move("a", 0, 0, true);
            model.TryGet("a", out var p); Assert.That(p.Height, Is.EqualTo(2)); Assert.That(p.Rotated, Is.True);
            model.TogglePin("a"); Assert.That(model.Move("a", 2, 2), Is.EqualTo(InventoryResult.Pinned));
            model.TogglePin("a"); model.AddAt("fixed-orientation", 1, 2, 3, 0, false);
            Assert.That(model.Move("fixed-orientation", 3, 0, true), Is.EqualTo(InventoryResult.Rejected));
        }
        [Test] public void TransferPublishesOnlyAfterBothModelsAreConsistent()
        {
            var a = new GridInventory("a", 5, 5); var b = new GridInventory("b", 8, 4);
            a.AddAt("entry", 2, 2, 0, 0);
            int notices = 0; InventoryResult reentrant = InventoryResult.Ok;
            a.Changed += () => { Assert.That(a.TryGet("entry", out _), Is.False); Assert.That(b.TryGet("entry", out _), Is.True); notices++; reentrant = b.AddAuto("nested", 1, 1); };
            b.Changed += () => notices++;
            Assert.That(a.Transfer("entry", b, 6, 2, a.Version, b.Version), Is.EqualTo(InventoryResult.Ok));
            Assert.That(notices, Is.EqualTo(2)); Assert.That(reentrant, Is.EqualTo(InventoryResult.Busy));
            Assert.That(a.OccupiedSlots, Is.Zero); Assert.That(b.OccupiedSlots, Is.EqualTo(4));
        }
        [Test] public void FailedTransferAndStaleDragKeepBothModels()
        {
            var a = new GridInventory("a", 5, 5); var b = new GridInventory("b", 3, 3);
            a.AddAt("entry", 2, 2, 0, 0); b.AddAt("blocker", 2, 2, 0, 0);
            string beforeA = Snapshot(a), beforeB = Snapshot(b); long va = a.Version, vb = b.Version;
            Assert.That(a.PreviewTransfer("entry", b, 0, 0, va, vb), Is.EqualTo(InventoryResult.Occupied));
            Assert.That(a.Transfer("entry", b, 0, 0, va, vb), Is.EqualTo(InventoryResult.Occupied));
            Assert.That(Snapshot(a), Is.EqualTo(beforeA)); Assert.That(Snapshot(b), Is.EqualTo(beforeB));
            Assert.That(a.Transfer("entry", b, 2, 2, va - 1, vb), Is.EqualTo(InventoryResult.Stale));
        }
        [Test] public void SourceAndDestinationRestrictionsAreExplicit()
        {
            var a = new GridInventory("a", 5, 5); var b = new GridInventory("b", 5, 5, key => key.StartsWith("allowed"));
            a.AddAuto("rejected", 1, 1);
            Assert.That(a.Transfer("rejected", b, 0, 0, a.Version, b.Version), Is.EqualTo(InventoryResult.Rejected));
            Assert.That(a.TryGet("rejected", out _), Is.True);
            Assert.That(b.AddAuto("rejected", 1, 1), Is.EqualTo(InventoryResult.Rejected));
        }
        [Test] public void ResizeAndRestoreValidateEntireStateBeforeReplacement()
        {
            var model = new GridInventory("test", 5, 5); model.AddAt("a", 2, 2, 3, 3);
            string before = Snapshot(model); long version = model.Version;
            Assert.That(model.Resize(4, 4), Is.EqualTo(InventoryResult.Invalid));
            Assert.That(model.Layout.Columns, Is.EqualTo(5)); Assert.That(Snapshot(model), Is.EqualTo(before));
            Assert.That(model.Restore(8, 4, new[] { new GridPlacement("a", 7, 0, 2, 1) }, version), Is.EqualTo(InventoryResult.Invalid));
            Assert.That(model.Restore(8, 4, new[] { new GridPlacement("a", 6, 2, 2, 2) }, version), Is.EqualTo(InventoryResult.Ok));
            Assert.That(model.Layout.Columns, Is.EqualTo(8)); Assert.That(model.OccupiedSlots, Is.EqualTo(4));
        }
        [Test] public void ObserverFailuresDoNotRollbackAndDoNotSkipOtherViews()
        {
            var model = new GridInventory("test", 5, 5); int failed = 0, refreshed = 0;
            model.ObserverFailed += _ => failed++;
            model.Changed += () => throw new InvalidOperationException("renderer failure");
            model.Changed += () => refreshed++;
            Assert.That(model.AddAuto("a", 1, 1), Is.EqualTo(InventoryResult.Ok));
            Assert.That(model.OccupiedSlots, Is.EqualTo(1)); Assert.That(failed, Is.EqualTo(1)); Assert.That(refreshed, Is.EqualTo(1));
        }
        [Test] public void ExternalSortKeysDoNotAddItemDependenciesToTheModel()
        {
            var labels = new Dictionary<string, string> { { "id-1", "Zebra" }, { "id-2", "Apple" } };
            var model = new GridInventory("test", 5, 5); model.AddAt("id-1", 1, 1, 0, 0); model.AddAt("id-2", 1, 1, 1, 0);
            model.Sort(Comparer<GridPlacement>.Create((a, b) => StringComparer.Ordinal.Compare(labels[a.Key], labels[b.Key])));
            model.TryGetAt(0, 0, out var first); Assert.That(first.Key, Is.EqualTo("id-2"));
        }
        [Test] public void ChangesDuringExternalPlanningCannotBeOverwrittenByTheOldPlan()
        {
            var model = new GridInventory("test", 5, 5); model.AddAt("a", 1, 1, 2, 2); model.AddAt("b", 1, 1, 3, 3);
            bool injected = false;
            var comparer = Comparer<GridPlacement>.Create((a, b) =>
            {
                if (!injected) { injected = true; model.AddAuto("late", 1, 1); }
                return StringComparer.Ordinal.Compare(a.Key, b.Key);
            });
            Assert.That(model.Sort(comparer), Is.EqualTo(InventoryResult.Stale));
            Assert.That(model.TryGet("late", out _), Is.True);
            Assert.That(model.TryGetAt(2, 2, out var original), Is.True); Assert.That(original.Key, Is.EqualTo("a"));
        }
    }
}
