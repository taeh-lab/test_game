using System.Collections.Generic;

namespace StarterKit.Features.Inventory.Domain
{
    // Give this surface to a renderer. Route mutations through the owning application service.
    public interface IReadOnlySlotInventory
    {
        IReadOnlyList<int> SlotIds { get; }
        int SlotCount { get; }
        int OccupiedSlotCount { get; }
        int FreeSlotCount { get; }
        int ReservationCount { get; }
        long Version { get; }
        bool ContainsSlot(int slot);
        bool IsOccupied(int slot);
        bool TryGetOccupant(int slot, out string reservationKey);
        bool TryGetReservation(string key, out SlotReservation reservation);
        IReadOnlyList<SlotReservation> Snapshot();
    }
}
