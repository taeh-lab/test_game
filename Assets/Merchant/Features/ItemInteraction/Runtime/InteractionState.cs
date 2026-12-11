using System;
using System.Collections.Generic;
using System.Text;
using Merchant.Core;

namespace Merchant.Features.ItemInteraction
{
    public enum ItemLocation { Counter, Dragging, Slot }

    public struct ItemSnapshot
    {
        public readonly string InstanceId, DefinitionId;
        public readonly ItemLocation Location;
        public readonly int Slot;
        public ItemSnapshot(string instanceId, string definitionId, ItemLocation location, int slot)
        { InstanceId = instanceId; DefinitionId = definitionId; Location = location; Slot = slot; }
    }

    // Owns location, not price, appraisal, quantity, saves, or Unity transforms.
    public sealed class InteractionState : IDomainEventSource
    {
        sealed class Entry { public string Id, Definition; public ItemLocation Location; public int Slot = -1; }
        readonly Dictionary<string, Entry> items = new Dictionary<string, Entry>(StringComparer.Ordinal);
        readonly string[] slots;
        readonly string source;
        ItemLocation origin;
        int originSlot = -1;
        public string DraggingId { get; private set; }
        public int Capacity => slots.Length;
        public int ReservedSlot => DraggingId != null && origin == ItemLocation.Slot ? originSlot : -1;
        public event Action Changed;
        public event Action<DomainEvent> Published;

        public InteractionState(int capacity, string sourceId = "item_workbench")
        {
            if (capacity < 1 || capacity > 128) throw new ArgumentOutOfRangeException(nameof(capacity));
            slots = new string[capacity]; source = sourceId;
        }
        static OperationResult Result(bool success, string code, string message = "") =>
            new OperationResult { Success = success, Code = code, Message = message };
        public OperationResult Register(string instanceId, string definitionId)
        {
            if (string.IsNullOrWhiteSpace(instanceId) || string.IsNullOrWhiteSpace(definitionId)) return Result(false, "invalid_item");
            if (items.ContainsKey(instanceId)) return Result(false, "duplicate_item");
            items.Add(instanceId, new Entry { Id = instanceId, Definition = definitionId });
            Changed?.Invoke(); return Result(true, "ok");
        }
        public bool TryGet(string id, out ItemSnapshot snapshot)
        {
            if (id != null && items.TryGetValue(id, out var item)) {
                snapshot = new ItemSnapshot(item.Id, item.Definition, item.Location, item.Slot); return true;
            }
            snapshot = default; return false;
        }
        public string SlotItem(int index) => index >= 0 && index < slots.Length ? slots[index] : null;
        public OperationResult BeginDrag(string id)
        {
            if (DraggingId != null) return Result(false, "busy");
            if (id == null || !items.TryGetValue(id, out var item)) return Result(false, "not_found");
            origin = item.Location; originSlot = item.Slot;
            if (origin == ItemLocation.Slot) slots[originSlot] = null;
            DraggingId = id; item.Location = ItemLocation.Dragging; item.Slot = -1;
            Changed?.Invoke(); return Result(true, "ok");
        }
        public OperationResult DropInSlot(int index)
        {
            if (DraggingId == null) return Result(false, "not_dragging");
            if (index < 0 || index >= slots.Length) return RejectDrop("invalid_slot");
            if (slots[index] != null) return RejectDrop("slot_occupied");
            var item = items[DraggingId]; var from = Address(origin, originSlot);
            var unchanged = origin == ItemLocation.Slot && originSlot == index;
            slots[index] = item.Id; item.Location = ItemLocation.Slot; item.Slot = index; EndDrag();
            Changed?.Invoke();
            if (!unchanged) Publish("interaction.stored", item, from, Address(ItemLocation.Slot, index));
            return Result(true, "ok");
        }
        public OperationResult DropOnCounter()
        {
            if (DraggingId == null) return Result(false, "not_dragging");
            var item = items[DraggingId]; var from = Address(origin, originSlot); var retrieved = origin == ItemLocation.Slot;
            item.Location = ItemLocation.Counter; item.Slot = -1; EndDrag(); Changed?.Invoke();
            if (retrieved) Publish("interaction.retrieved", item, from, "counter");
            return Result(true, "ok");
        }
        public OperationResult Cancel()
        {
            if (DraggingId == null) return Result(false, "not_dragging");
            var item = items[DraggingId]; item.Location = origin; item.Slot = originSlot;
            if (origin == ItemLocation.Slot) slots[originSlot] = item.Id;
            EndDrag(); Changed?.Invoke(); return Result(true, "ok");
        }
        public OperationResult Inspect(string id)
        {
            if (DraggingId != null) return Result(false, "busy");
            if (id == null || !items.TryGetValue(id, out var item)) return Result(false, "not_found");
            var address = Address(item.Location, item.Slot);
            Publish("interaction.inspected", item, address, address); return Result(true, "ok");
        }
        OperationResult RejectDrop(string code) { Cancel(); return Result(false, code); }
        void EndDrag() { DraggingId = null; originSlot = -1; }
        static string Address(ItemLocation location, int slot) => location == ItemLocation.Slot ? "slot/" + slot : "counter";
        static string Json(string value)
        {
            var b = new StringBuilder("\"");
            foreach (var c in value) {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }
        void Publish(string name, Entry item, string from, string to)
        {
            Published?.Invoke(new DomainEvent {
                EventId = Guid.NewGuid().ToString("N"), Name = name, SourceId = source,
                PayloadJson = "{\"instanceId\":" + Json(item.Id) + ",\"definitionId\":" + Json(item.Definition) +
                    ",\"from\":" + Json(from) + ",\"to\":" + Json(to) + "}"
            });
        }
    }
}
