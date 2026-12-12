using System;
using System.Collections.Generic;
using System.Linq;
using StarterKit.Features.Inventory.Domain;
using StarterKit.Features.Inventory.Grid;
using NUnit.Framework;

namespace StarterKit.Features.Inventory.Tests
{
    public sealed class InventoryTests
    {
        [Test] public void RendererReceivesOnlyTheReadOnlyContract()
        {
            var inventory = new SlotInventory(3);
            IReadOnlySlotInventory view = inventory;
            inventory.Reserve("opaque-reservation", new[] { 1 });
            Assert.That(view.OccupiedSlotCount, Is.EqualTo(1));
            Assert.That(view.Version, Is.EqualTo(1));
            Assert.That(typeof(IReadOnlySlotInventory).GetMethods().Any(m => m.Name == "Reserve" || m.Name == "Move" || m.Name == "Release" || m.Name == "TransferTo"), Is.False);
        }

        [Test] public void ArbitrarySlotIdsRequireNoGridOrItems()
        {
            var inventory = new SlotInventory(new[] { 90, 4, 12 });
            Assert.That(inventory.Reserve("allocation-a", new[] { 4, 90 }), Is.EqualTo(SlotResult.Success));
            Assert.That(inventory.OccupiedSlotCount, Is.EqualTo(2));
            Assert.That(inventory.FreeSlotCount, Is.EqualTo(1));
            Assert.That(inventory.TryGetOccupant(90, out var key), Is.True);
            Assert.That(key, Is.EqualTo("allocation-a"));
            Assert.That(inventory.ContainsSlot(0), Is.False);
        }

        [Test] public void EmptyInventoryAndInvalidTopologyAreExplicit()
        {
            Assert.That(new SlotInventory(0).FreeSlotCount, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotInventory(-1));
            Assert.Throws<ArgumentException>(() => new SlotInventory(new[] { 1, 1 }));
            Assert.Throws<ArgumentException>(() => new SlotInventory(new[] { -1 }));
        }

        [Test] public void ReservationFailureDoesNotPartiallyOccupySlots()
        {
            var inventory = new SlotInventory(4);
            inventory.Reserve("a", new[] { 2 });
            Assert.That(inventory.Reserve("b", new[] { 0, 2 }), Is.EqualTo(SlotResult.SlotOccupied));
            Assert.That(inventory.Reserve("b", new[] { 0, 9 }), Is.EqualTo(SlotResult.UnknownSlot));
            Assert.That(inventory.Reserve("b", new[] { 0, 0 }), Is.EqualTo(SlotResult.InvalidSlots));
            Assert.That(inventory.Reserve("b", Array.Empty<int>()), Is.EqualTo(SlotResult.InvalidSlots));
            Assert.That(inventory.Reserve("b", null), Is.EqualTo(SlotResult.InvalidSlots));
            Assert.That(inventory.Version, Is.EqualTo(1));
            Assert.That(inventory.IsOccupied(0), Is.False);
            Assert.That(inventory.ReservationCount, Is.EqualTo(1));
        }

        [Test] public void KeysAreOpaqueAndUniqueOnlyWithinOneInventory()
        {
            var a = new SlotInventory(2); var b = new SlotInventory(2);
            Assert.That(a.Reserve(" ", new[] { 0 }), Is.EqualTo(SlotResult.InvalidKey));
            Assert.That(a.Reserve("same-key", new[] { 0 }), Is.EqualTo(SlotResult.Success));
            Assert.That(a.Reserve("same-key", new[] { 1 }), Is.EqualTo(SlotResult.AlreadyReserved));
            Assert.That(b.Reserve("same-key", new[] { 1 }), Is.EqualTo(SlotResult.Success));
        }

        [Test] public void PreviewNeverChangesOccupancyOrVersion()
        {
            var inventory = new SlotInventory(4);
            Assert.That(inventory.CheckReserve("a", new[] { 0, 1 }), Is.EqualTo(SlotResult.Success));
            Assert.That(inventory.Version, Is.Zero);
            inventory.Reserve("a", new[] { 0, 1 });
            Assert.That(inventory.CheckMove("a", new[] { 1, 2 }), Is.EqualTo(SlotResult.Success));
            Assert.That(inventory.IsOccupied(0), Is.True);
            Assert.That(inventory.IsOccupied(2), Is.False);
            Assert.That(inventory.Version, Is.EqualTo(1));
        }

        [Test] public void MovingAcrossOwnCellsIsAllowedAndFailureKeepsOldPlacement()
        {
            var inventory = new SlotInventory(5);
            inventory.Reserve("a", new[] { 0, 1 }); inventory.Reserve("b", new[] { 4 });
            Assert.That(inventory.Move("a", new[] { 1, 2 }), Is.EqualTo(SlotResult.Success));
            long version = inventory.Version;
            Assert.That(inventory.Move("a", new[] { 2, 4 }), Is.EqualTo(SlotResult.SlotOccupied));
            Assert.That(inventory.TryGetReservation("a", out var reservation), Is.True);
            Assert.That(reservation.Slots, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(inventory.Move("a", new[] { 2, 1 }), Is.EqualTo(SlotResult.Success));
            Assert.That(inventory.Version, Is.EqualTo(version));
        }

        [Test] public void ReleaseRemovesAllCellsAndUnknownReleaseIsHarmless()
        {
            var inventory = new SlotInventory(3);
            inventory.Reserve("a", new[] { 0, 2 });
            Assert.That(inventory.Release("a"), Is.EqualTo(SlotResult.Success));
            Assert.That(inventory.FreeSlotCount, Is.EqualTo(3));
            Assert.That(inventory.Release("a"), Is.EqualTo(SlotResult.UnknownReservation));
            Assert.That(inventory.Version, Is.EqualTo(2));
        }

        [Test] public void FailedTransferPreservesBothInventories()
        {
            var source = new SlotInventory(3); var target = new SlotInventory(2);
            source.Reserve("a", new[] { 0, 1 }); target.Reserve("b", new[] { 1 });
            Assert.That(source.TransferTo(target, "a", new[] { 0, 1 }), Is.EqualTo(SlotResult.SlotOccupied));
            Assert.That(source.TransferTo(target, "a", new[] { 0, 3 }), Is.EqualTo(SlotResult.UnknownSlot));
            Assert.That(source.TransferTo(null, "a", new[] { 0 }), Is.EqualTo(SlotResult.InvalidTarget));
            Assert.That(source.OccupiedSlotCount, Is.EqualTo(2));
            Assert.That(target.OccupiedSlotCount, Is.EqualTo(1));
            Assert.That(target.IsOccupied(0), Is.False);
            Assert.That(source.Version, Is.EqualTo(1)); Assert.That(target.Version, Is.EqualTo(1));
        }

        [Test] public void SuccessfulTransferMovesAllocationOnceAndUsesDestinationFootprint()
        {
            var source = new SlotInventory(3); var target = new SlotInventory(5);
            source.Reserve("a", new[] { 0, 1 });
            Assert.That(source.TransferTo(target, "a", new[] { 1, 2, 4 }), Is.EqualTo(SlotResult.Success));
            Assert.That(source.FreeSlotCount, Is.EqualTo(3));
            Assert.That(target.TryGetReservation("a", out var reservation), Is.True);
            Assert.That(reservation.Slots, Is.EqualTo(new[] { 1, 2, 4 }));
            Assert.That(source.TransferTo(target, "a", new[] { 0 }), Is.EqualTo(SlotResult.UnknownReservation));
        }

        [Test] public void TransferRejectsDuplicateDestinationKeyAndSupportsSameInventoryMove()
        {
            var a = new SlotInventory(4); var b = new SlotInventory(4);
            a.Reserve("key", new[] { 0 }); b.Reserve("key", new[] { 1 });
            Assert.That(a.TransferTo(b, "key", new[] { 2 }), Is.EqualTo(SlotResult.AlreadyReserved));
            Assert.That(a.TransferTo(a, "key", new[] { 2 }), Is.EqualTo(SlotResult.Success));
            Assert.That(a.IsOccupied(0), Is.False); Assert.That(a.IsOccupied(2), Is.True);
        }

        [Test] public void CallerArraysAndReturnedSnapshotsCannotChangeLiveState()
        {
            var slots = new[] { 0, 1 }; var inventory = new SlotInventory(4);
            inventory.Reserve("a", slots); slots[0] = 3;
            var snapshot = inventory.Snapshot();
            Assert.Throws<NotSupportedException>(() => ((IList<int>)snapshot[0].Slots)[0] = 3);
            inventory.Move("a", new[] { 2, 3 });
            Assert.That(snapshot[0].Slots, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(inventory.IsOccupied(0), Is.False);
        }

        [Test] public void SnapshotCanRebuildSeparateOccupancyWithoutItemKnowledge()
        {
            var inventory = new SlotInventory(new[] { 2, 4, 8 });
            inventory.Reserve("a", new[] { 2, 8 });
            var restored = new SlotInventory(inventory.SlotIds);
            foreach (var reservation in inventory.Snapshot())
                Assert.That(restored.Reserve(reservation.Key, reservation.Slots), Is.EqualTo(SlotResult.Success));
            inventory.Release("a");
            Assert.That(restored.OccupiedSlotCount, Is.EqualTo(2));
        }

        [Test] public void GridMapsFootprintWithoutKnowingWhatOccupiesIt()
        {
            var grid = new GridLayout(5, 3);
            Assert.That(grid.TryGetRectangle(1, 1, 2, 2, out var cells), Is.True);
            Assert.That(cells, Is.EqualTo(new[] { 6, 7, 11, 12 }));
            var inventory = new SlotInventory(grid.SlotIds);
            Assert.That(inventory.Reserve("opaque-allocation", cells), Is.EqualTo(SlotResult.Success));
            Assert.That(grid.TryGetCoordinates(12, out int x, out int y), Is.True);
            Assert.That(x, Is.EqualTo(2)); Assert.That(y, Is.EqualTo(2));
        }

        [Test] public void GridRejectsBlockedCellsOutOfBoundsAndOverflow()
        {
            var grid = new GridLayout(4, 3, new[] { 5 });
            Assert.That(grid.SlotIds.Count, Is.EqualTo(11));
            Assert.That(grid.TryGetRectangle(0, 0, 2, 2, out var cells), Is.False);
            Assert.That(cells, Is.Empty);
            Assert.That(grid.TryGetRectangle(3, 0, 2, 1, out _), Is.False);
            Assert.That(grid.TryGetRectangle(int.MaxValue, 0, 2, 1, out _), Is.False);
            Assert.That(grid.TryGetRectangle(0, 0, int.MaxValue, 1, out _), Is.False);
            Assert.That(grid.TryGetRectangle(0, 0, 0, 1, out _), Is.False);
            Assert.That(grid.TryGetSlot(-1, 0, out _), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => new GridLayout(int.MaxValue, 2));
            Assert.Throws<ArgumentException>(() => new GridLayout(2, 2, new[] { 4 }));
        }

        [Test] public void DifferentPresentationsCanUseTheSameOccupancyState()
        {
            var inventory = new SlotInventory(6);
            inventory.Reserve("a", new[] { 0, 1 });
            var wide = new GridLayout(3, 2); var narrow = new GridLayout(2, 3);
            Assert.That(wide.TryGetCoordinates(4, out int wx, out int wy), Is.True);
            Assert.That(narrow.TryGetCoordinates(4, out int nx, out int ny), Is.True);
            Assert.That(new[] { wx, wy }, Is.EqualTo(new[] { 1, 1 }));
            Assert.That(new[] { nx, ny }, Is.EqualTo(new[] { 0, 2 }));
            Assert.That(inventory.OccupiedSlotCount, Is.EqualTo(2));
            Assert.That(inventory.Version, Is.EqualTo(1));
        }

        [Test] public void RepeatedOperationsPreserveExclusiveOccupancy()
        {
            var inventory = new SlotInventory(16); var random = new Random(1789);
            for (int step = 0; step < 500; step++)
            {
                string key = "reservation-" + random.Next(8);
                int cell = random.Next(16);
                switch (random.Next(3))
                {
                    case 0: inventory.Reserve(key, new[] { cell }); break;
                    case 1: inventory.Move(key, new[] { cell }); break;
                    default: inventory.Release(key); break;
                }
                var snapshot = inventory.Snapshot();
                var occupied = snapshot.SelectMany(r => r.Slots).ToArray();
                Assert.That(occupied.Distinct().Count(), Is.EqualTo(occupied.Length));
                Assert.That(inventory.OccupiedSlotCount, Is.EqualTo(occupied.Length));
                Assert.That(inventory.FreeSlotCount + occupied.Length, Is.EqualTo(16));
                foreach (var reservation in snapshot)
                    foreach (int slot in reservation.Slots)
                    {
                        Assert.That(inventory.TryGetOccupant(slot, out var occupant), Is.True);
                        Assert.That(occupant, Is.EqualTo(reservation.Key));
                    }
            }
        }
    }
}
