using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StarterKit.Features.Inventory.Domain
{
    public enum SlotResult
    {
        Success, InvalidKey, AlreadyReserved, UnknownReservation,
        InvalidSlots, UnknownSlot, SlotOccupied, InvalidTarget
    }

    // The key identifies an allocation, not an item. Only the caller knows what it represents.
    public sealed class SlotReservation
    {
        public string Key { get; }
        public ReadOnlyCollection<int> Slots { get; }
        internal SlotReservation(string key, int[] slots)
        {
            Key = key;
            Slots = Array.AsReadOnly((int[])slots.Clone());
        }
    }

    /// <summary>
    /// Slot occupancy only: no items, grids, quantities, ownership, Unity, UI or persistence.
    /// Use from one application thread. Rejected operations never change either inventory.
    /// </summary>
    public sealed class SlotInventory : IReadOnlySlotInventory
    {
        readonly HashSet<int> available;
        readonly Dictionary<int, string> occupants = new Dictionary<int, string>();
        readonly Dictionary<string, int[]> reservations = new Dictionary<string, int[]>(StringComparer.Ordinal);
        public IReadOnlyList<int> SlotIds { get; }
        public int SlotCount => available.Count;
        public int OccupiedSlotCount => occupants.Count;
        public int FreeSlotCount => SlotCount - OccupiedSlotCount;
        public int ReservationCount => reservations.Count;
        public long Version { get; private set; }

        public SlotInventory(int slotCount) : this(ConsecutiveSlots(slotCount)) { }

        public SlotInventory(IEnumerable<int> slotIds)
        {
            if (slotIds == null) throw new ArgumentNullException(nameof(slotIds));
            available = new HashSet<int>();
            foreach (int slot in slotIds)
                if (slot < 0 || !available.Add(slot)) throw new ArgumentException("Slot IDs must be distinct and nonnegative.", nameof(slotIds));
            SlotIds = Array.AsReadOnly(available.OrderBy(s => s).ToArray());
        }

        static IEnumerable<int> ConsecutiveSlots(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            return Enumerable.Range(0, count);
        }

        public bool ContainsSlot(int slot) => available.Contains(slot);
        public bool IsOccupied(int slot) => occupants.ContainsKey(slot);
        public bool TryGetOccupant(int slot, out string reservationKey) => occupants.TryGetValue(slot, out reservationKey);

        public bool TryGetReservation(string key, out SlotReservation reservation)
        {
            reservation = null;
            if (key == null || !reservations.TryGetValue(key, out var slots)) return false;
            reservation = new SlotReservation(key, slots);
            return true;
        }

        public IReadOnlyList<SlotReservation> Snapshot() => Array.AsReadOnly(reservations
            .OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new SlotReservation(p.Key, p.Value)).ToArray());

        public SlotResult CheckReserve(string key, IEnumerable<int> slots) => Prepare(key, slots, false, out _);
        public SlotResult CheckMove(string key, IEnumerable<int> slots) => Prepare(key, slots, true, out _);

        public SlotResult Reserve(string key, IEnumerable<int> slots)
        {
            var result = Prepare(key, slots, false, out var next);
            if (result != SlotResult.Success) return result;
            Add(key, next);
            Version++;
            return SlotResult.Success;
        }

        public SlotResult Move(string key, IEnumerable<int> slots)
        {
            var result = Prepare(key, slots, true, out var next);
            if (result != SlotResult.Success) return result;
            if (reservations[key].SequenceEqual(next)) return SlotResult.Success;
            Remove(key);
            Add(key, next);
            Version++;
            return SlotResult.Success;
        }

        public SlotResult Release(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return SlotResult.InvalidKey;
            if (!reservations.ContainsKey(key)) return SlotResult.UnknownReservation;
            Remove(key);
            Version++;
            return SlotResult.Success;
        }

        public SlotResult TransferTo(SlotInventory target, string key, IEnumerable<int> targetSlots)
        {
            if (target == null) return SlotResult.InvalidTarget;
            if (ReferenceEquals(this, target)) return Move(key, targetSlots);
            if (string.IsNullOrWhiteSpace(key)) return SlotResult.InvalidKey;
            if (!reservations.ContainsKey(key)) return SlotResult.UnknownReservation;
            var result = target.Prepare(key, targetSlots, false, out var next);
            if (result != SlotResult.Success) return result;
            // Both validations finish before either allocation changes. No callbacks during commit.
            target.Add(key, next);
            Remove(key);
            Version++;
            target.Version++;
            return SlotResult.Success;
        }

        SlotResult Prepare(string key, IEnumerable<int> slots, bool moving, out int[] next)
        {
            next = null;
            if (string.IsNullOrWhiteSpace(key)) return SlotResult.InvalidKey;
            bool exists = reservations.ContainsKey(key);
            if (moving && !exists) return SlotResult.UnknownReservation;
            if (!moving && exists) return SlotResult.AlreadyReserved;
            if (slots == null) return SlotResult.InvalidSlots;
            var requested = new HashSet<int>();
            foreach (int slot in slots)
            {
                if (!requested.Add(slot)) return SlotResult.InvalidSlots;
                if (!available.Contains(slot)) return SlotResult.UnknownSlot;
                if (occupants.TryGetValue(slot, out var occupant) && (!moving || occupant != key)) return SlotResult.SlotOccupied;
            }
            if (requested.Count == 0) return SlotResult.InvalidSlots;
            next = requested.OrderBy(s => s).ToArray();
            return SlotResult.Success;
        }

        void Add(string key, int[] slots)
        {
            reservations.Add(key, slots);
            foreach (int slot in slots) occupants.Add(slot, key);
        }

        void Remove(string key)
        {
            foreach (int slot in reservations[key]) occupants.Remove(slot);
            reservations.Remove(key);
        }
    }
}
