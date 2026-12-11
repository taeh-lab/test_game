using System;
using System.Collections.Generic;
using Merchant.Core;
using Merchant.Features.ItemInteraction;

namespace Merchant.Features.Trading
{
    public enum GoodsOwner { Stock, Visitor, Player, Departed }
    public enum VisitKind { None, Seller, Buyer }

    [Serializable]
    public sealed class TradeSample
    {
        public string instanceId, definitionId;
        public int purchasePrice = 30, salePrice = 45;
    }

    // This demo wallet/ownership model is independent of existing save models.
    public sealed class TradeSession : IDomainEventSource
    {
        readonly TradeSample[] samples;
        readonly Dictionary<string, int> indices = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly GoodsOwner[] owners;
        readonly InteractionState locations;
        readonly string source;
        readonly TradeVisitSpec[] schedule;
        int visits;
        public int Gold { get; private set; }
        public int VisitId => visits;
        public VisitKind Visitor { get; private set; }
        public string OfferedId { get; private set; }
        public bool CanCallNext => Visitor == VisitKind.None && visits < schedule.Length;
        public string CustomerName => Visitor == VisitKind.None ? null : schedule[visits - 1].customerName;
        public string AcceptedDefinitionId => Visitor == VisitKind.Buyer ? schedule[visits - 1].acceptedDefinitionId : null;
        public string DraggingId => locations.DraggingId;
        public event Action Changed;
        public event Action<DomainEvent> Published;

        public TradeSession(TradeSample[] catalog, int gold, int capacity, string sourceId)
            : this(catalog, LegacyVisits(catalog), gold, capacity, sourceId) { }

        // Compatibility constructor above keeps the previously checked P4 scene intact.
        static TradeVisitSpec[] LegacyVisits(TradeSample[] catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var result = new TradeVisitSpec[catalog.Length * 2];
            for (int i = 0; i < catalog.Length; i++) {
                result[i * 2] = new TradeVisitSpec { role = VisitKind.Seller, customerName = "SELLER", offeredInstanceId = catalog[i]?.instanceId };
                result[i * 2 + 1] = new TradeVisitSpec { role = VisitKind.Buyer, customerName = "BUYER" };
            }
            return result;
        }
        public TradeSession(TradeSample[] catalog, TradeVisitSpec[] visitPlan, int gold, int capacity, string sourceId)
        {
            if (catalog == null || catalog.Length == 0 || gold < 0) throw new ArgumentException("Invalid trade setup");
            samples = new TradeSample[catalog.Length]; owners = new GoodsOwner[catalog.Length];
            Gold = gold; source = sourceId; locations = new InteractionState(capacity, sourceId);
            for (int i = 0; i < catalog.Length; i++) {
                var s = catalog[i];
                if (s == null || s.purchasePrice < 0 || s.salePrice < 0 ||
                    !locations.Register(s.instanceId, s.definitionId).Success) throw new ArgumentException("Invalid trade catalog");
                samples[i] = new TradeSample { instanceId = s.instanceId, definitionId = s.definitionId,
                    purchasePrice = s.purchasePrice, salePrice = s.salePrice };
                indices.Add(s.instanceId, i);
            }
            if (visitPlan == null || visitPlan.Length == 0) throw new ArgumentException("Visit plan is empty");
            schedule = new TradeVisitSpec[visitPlan.Length];
            var offers = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < visitPlan.Length; i++) {
                var v = visitPlan[i];
                if (v == null || (v.role != VisitKind.Seller && v.role != VisitKind.Buyer)) throw new ArgumentException("Invalid visit role");
                if (v.role == VisitKind.Seller && (v.offeredInstanceId == null || !indices.ContainsKey(v.offeredInstanceId) || !offers.Add(v.offeredInstanceId)))
                    throw new ArgumentException("Invalid or repeated stock offer");
                if (v.role == VisitKind.Buyer && !string.IsNullOrEmpty(v.offeredInstanceId)) throw new ArgumentException("Buyer cannot offer stock");
                if (!string.IsNullOrEmpty(v.acceptedDefinitionId) && !Array.Exists(samples, s => s.definitionId == v.acceptedDefinitionId))
                    throw new ArgumentException("Buyer product filter is unknown");
                schedule[i] = new TradeVisitSpec { customerId = v.customerId, customerName = v.customerName, role = v.role,
                    offeredInstanceId = v.offeredInstanceId, acceptedDefinitionId = v.acceptedDefinitionId };
            }
            locations.Published += e => Published?.Invoke(e);
        }
        static OperationResult Result(bool success, string code) => new OperationResult { Success = success, Code = code, Message = code };
        bool Index(string id, out int index) { index = -1; return id != null && indices.TryGetValue(id, out index); }
        public GoodsOwner OwnerOf(string id) => Index(id, out var i) ? owners[i] : GoodsOwner.Departed;
        public bool IsVisible(string id) => OwnerOf(id) == GoodsOwner.Player || OwnerOf(id) == GoodsOwner.Visitor;
        public bool TryGetLocation(string id, out ItemSnapshot item) => locations.TryGet(id, out item);
        public string SlotItem(int index) => locations.SlotItem(index);
        public int PurchasePrice(string id) => Index(id, out var i) ? samples[i].purchasePrice : 0;
        public int SalePrice(string id) => Index(id, out var i) ? samples[i].salePrice : 0;

        public OperationResult CallNext()
        {
            if (Visitor != VisitKind.None) return Result(false, "visitor_busy");
            if (DraggingId != null) return Result(false, "drag_busy");
            if (!CanCallNext) return Result(false, "demo_complete");
            var next = schedule[visits];
            if (next.role == VisitKind.Seller && owners[indices[next.offeredInstanceId]] != GoodsOwner.Stock) return Result(false, "stock_unavailable");
            Visitor = next.role; visits++;
            OfferedId = Visitor == VisitKind.Seller ? next.offeredInstanceId : null;
            if (OfferedId != null) owners[indices[OfferedId]] = GoodsOwner.Visitor;
            Changed?.Invoke(); return Result(true, "ok");
        }
        public OperationResult Buy(int expectedVisit)
        {
            if (expectedVisit != VisitId || Visitor != VisitKind.Seller) return Result(false, "stale_offer");
            if (DraggingId != null) return Result(false, "drag_busy");
            int i = indices[OfferedId]; var item = samples[i];
            if (owners[i] != GoodsOwner.Visitor) return Result(false, "not_visitor_owned");
            if (Gold < item.purchasePrice) return Result(false, "insufficient_gold");
            int before = Gold;
            Gold -= item.purchasePrice; owners[i] = GoodsOwner.Player; Visitor = VisitKind.None; OfferedId = null;
            Changed?.Invoke(); Publish("trade.purchased", item, item.purchasePrice, before, "visitor", "player");
            return Result(true, "ok");
        }
        public OperationResult Sell(int expectedVisit, string id)
        {
            if (expectedVisit != VisitId || Visitor != VisitKind.Buyer) return Result(false, "stale_offer");
            if (DraggingId != null) return Result(false, "drag_busy");
            if (!Index(id, out var i) || owners[i] != GoodsOwner.Player) return Result(false, "not_owned");
            if (!Accepts(id)) return Result(false, "product_not_requested");
            locations.TryGet(id, out var location);
            if (location.Location != ItemLocation.Counter) return Result(false, "retrieve_first");
            var item = samples[i];
            if (Gold > int.MaxValue - item.salePrice) return Result(false, "gold_overflow");
            int before = Gold;
            Gold += item.salePrice; owners[i] = GoodsOwner.Departed; Visitor = VisitKind.None; OfferedId = null;
            Changed?.Invoke(); Publish("trade.sold", item, item.salePrice, before, "player", "visitor");
            return Result(true, "ok");
        }
        public OperationResult Reject(int expectedVisit)
        {
            if (expectedVisit != VisitId || Visitor == VisitKind.None) return Result(false, "stale_offer");
            if (DraggingId != null) return Result(false, "drag_busy");
            if (OfferedId != null) owners[indices[OfferedId]] = GoodsOwner.Departed;
            Visitor = VisitKind.None; OfferedId = null; Changed?.Invoke(); return Result(true, "ok");
        }
        public OperationResult Inspect(string id)
        {
            if (!IsVisible(id)) return Result(false, "not_visible");
            return locations.Inspect(id);
        }
        public OperationResult BeginDrag(string id) => OwnerOf(id) == GoodsOwner.Player
            ? locations.BeginDrag(id) : Result(false, "buy_before_moving");
        public bool Accepts(string id) => Visitor == VisitKind.Buyer && Index(id, out var i) &&
            (string.IsNullOrEmpty(AcceptedDefinitionId) || samples[i].definitionId == AcceptedDefinitionId);
        public OperationResult DropInSlot(int slot) { var r = locations.DropInSlot(slot); Changed?.Invoke(); return r; }
        public OperationResult DropOnCounter() { var r = locations.DropOnCounter(); Changed?.Invoke(); return r; }
        public OperationResult CancelDrag() { var r = locations.Cancel(); Changed?.Invoke(); return r; }

        [Serializable] sealed class TradePayload
        {
            public int visitId, price, goldBefore, goldAfter;
            public string instanceId, definitionId, fromOwner, toOwner;
        }
        void Publish(string name, TradeSample item, int price, int before, string from, string to)
        {
            Published?.Invoke(new DomainEvent { EventId = Guid.NewGuid().ToString("N"), Name = name, SourceId = source,
                PayloadJson = UnityEngine.JsonUtility.ToJson(new TradePayload { visitId = visits, price = price,
                    goldBefore = before, goldAfter = Gold, instanceId = item.instanceId, definitionId = item.definitionId,
                    fromOwner = from, toOwner = to }) });
        }
    }
}
