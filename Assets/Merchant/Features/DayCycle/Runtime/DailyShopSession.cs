using System;
using System.Collections.Generic;
using System.Linq;
using Merchant.Core;
using Merchant.Features.ItemInteraction;
using Merchant.Features.Trading;
using UnityEngine;

namespace Merchant.Features.DayCycle
{
    public enum DayPhase { Trading, Settlement, Ended }

    public sealed class DayGoods
    {
        public string Id { get; internal set; }
        public string DefinitionId { get; internal set; }
        public string Title { get; internal set; }
        public string Description { get; internal set; }
        public Sprite Icon { get; internal set; }
        public int PurchasePrice { get; internal set; }
        public int SalePrice { get; internal set; }
        public GoodsOwner Owner { get; internal set; }
    }
    public sealed class DaySettlement
    {
        public int Day { get; internal set; }
        public int OpeningGold { get; internal set; }
        public long Purchases { get; internal set; }
        public long Sales { get; internal set; }
        public int GoldBefore { get; internal set; }
        public int Cost { get; internal set; }
        public int Paid { get; internal set; }
        public int GoldAfter { get; internal set; }
        public bool Survived { get; internal set; }
    }

    // P5 is additive: old TradeSession/save models are not mutated or used as wallets.
    public sealed class DailyShopSession : IDomainEventSource
    {
        sealed class Template
        {
            public DayGoods[] goods;
            public string[] baseIds;
            public PlanVisit[] visits;
        }
        sealed class PlanVisit
        {
            public CustomerDefinition customer;
            public VisitKind role;
            public string offeredId, acceptedId;
        }
        readonly Template[] templates;
        readonly bool repeat;
        readonly int fee, capacity, maxOwned;
        readonly string source;
        readonly List<DayGoods> goods = new List<DayGoods>();
        readonly IReadOnlyList<DayGoods> readOnlyGoods;
        readonly Dictionary<string, DayGoods> byId = new Dictionary<string, DayGoods>(StringComparer.Ordinal);
        InteractionState locations;
        PlanVisit[] schedule;
        PlanVisit current;
        int visit;
        public string RunId { get; } = Guid.NewGuid().ToString("N");
        public int Day { get; private set; } = 1;
        public int Gold { get; private set; }
        public int OpeningGold { get; private set; }
        public long Purchases { get; private set; }
        public long Sales { get; private set; }
        public int LivingCost => fee;
        public int MaxOwned => maxOwned;
        public int OwnedCount => goods.Count(g => g.Owner == GoodsOwner.Player);
        public DayPhase Phase { get; private set; }
        public string EndReason { get; private set; }
        public DaySettlement LastSettlement { get; private set; }
        public int VisitId => visit;
        public int VisitCount => schedule.Length;
        public VisitKind Visitor => current == null ? VisitKind.None : current.role;
        public CustomerDefinition CurrentCustomer => current?.customer;
        public string OfferedId => current?.offeredId;
        public string DraggingId => locations.DraggingId;
        public IReadOnlyList<DayGoods> Items => readOnlyGoods;
        public bool CanCallNext => Phase == DayPhase.Trading && current == null && visit < schedule.Length && DraggingId == null;
        public bool CanEndDay => Phase == DayPhase.Trading && current == null && DraggingId == null;
        public bool CanStartNextDay => Phase == DayPhase.Settlement;
        public event Action Changed;
        public event Action<DomainEvent> Published;

        public DailyShopSession(DailyRunSettings settings, int slotCapacity, string sourceId)
        {
            if (!settings) throw new ArgumentNullException(nameof(settings));
            var error = settings.ConfigurationError(); if (error != null) throw new ArgumentException(error);
            if (slotCapacity < 1 || slotCapacity > 128) throw new ArgumentOutOfRangeException(nameof(slotCapacity));
            capacity = slotCapacity; source = sourceId; fee = settings.dailyLivingCost;
            maxOwned = settings.maxOwnedItems; repeat = settings.repeatLastDay; Gold = settings.startingGold;
            readOnlyGoods = goods.AsReadOnly();
            // Copy the entire run configuration so Inspector edits cannot change an active run's prices/rules.
            templates = settings.dayTemplates.Select(s => new Template {
                baseIds = s.stock.Select(e => e.instanceId).ToArray(),
                goods = s.stock.Select(e => new DayGoods { DefinitionId = e.product.definitionId, Title = e.product.displayName,
                    Description = e.product.description, Icon = e.product.icon, PurchasePrice = e.product.purchasePrice, SalePrice = e.product.salePrice }).ToArray(),
                visits = s.visits.Select(v => new PlanVisit { customer = v.customer, role = v.customer.role, offeredId = v.offeredInstanceId,
                    acceptedId = v.customer.acceptedProduct ? v.customer.acceptedProduct.definitionId : null }).ToArray()
            }).ToArray();
            BeginDay();
        }
        static OperationResult Result(bool success, string code) => new OperationResult { Success = success, Code = code, Message = code };
        public DayGoods Find(string id) => id != null && byId.TryGetValue(id, out var item) ? item : null;
        public bool Visible(string id) { var item = Find(id); return item != null && (item.Owner == GoodsOwner.Player || item.Owner == GoodsOwner.Visitor); }
        public bool TryGetLocation(string id, out ItemSnapshot item) => locations.TryGet(id, out item);
        public bool Accepts(string id)
        {
            var item = Find(id);
            return Visitor == VisitKind.Buyer && item != null && (string.IsNullOrEmpty(current.acceptedId) || item.DefinitionId == current.acceptedId);
        }
        public OperationResult CallNext()
        {
            if (!CanCallNext) return Result(false, "visitor_or_day_busy");
            current = schedule[visit++];
            if (current.role == VisitKind.Seller) byId[current.offeredId].Owner = GoodsOwner.Visitor;
            Changed?.Invoke(); return Result(true, "ok");
        }
        public OperationResult Buy(int day, int expectedVisit)
        {
            if (day != Day || expectedVisit != visit || Phase != DayPhase.Trading || Visitor != VisitKind.Seller) return Result(false, "stale_offer");
            if (DraggingId != null) return Result(false, "drag_busy");
            var item = byId[OfferedId];
            if (item.Owner != GoodsOwner.Visitor) return Result(false, "not_visitor_owned");
            if (Gold < item.PurchasePrice) return Result(false, "insufficient_gold");
            if (goods.Count(g => g.Owner == GoodsOwner.Player) >= maxOwned) return Result(false, "inventory_full");
            int before = Gold; Gold -= item.PurchasePrice; Purchases += item.PurchasePrice;
            item.Owner = GoodsOwner.Player; current = null; Changed?.Invoke();
            TradeEvent("trade.purchased", item, item.PurchasePrice, before, "visitor", "player");
            return Result(true, "ok");
        }
        public OperationResult Sell(int day, int expectedVisit, string id)
        {
            if (day != Day || expectedVisit != visit || Phase != DayPhase.Trading || Visitor != VisitKind.Buyer) return Result(false, "stale_offer");
            if (DraggingId != null) return Result(false, "drag_busy");
            var item = Find(id); if (item == null || item.Owner != GoodsOwner.Player) return Result(false, "not_owned");
            if (!Accepts(id)) return Result(false, "product_not_requested");
            locations.TryGet(id, out var location); if (location.Location != ItemLocation.Counter) return Result(false, "retrieve_first");
            if (Gold > int.MaxValue - item.SalePrice) return Result(false, "gold_overflow");
            int before = Gold; Gold += item.SalePrice; Sales += item.SalePrice;
            item.Owner = GoodsOwner.Departed; current = null; Changed?.Invoke();
            TradeEvent("trade.sold", item, item.SalePrice, before, "player", "visitor");
            return Result(true, "ok");
        }
        public OperationResult Reject(int day, int expectedVisit)
        {
            if (day != Day || expectedVisit != visit || Phase != DayPhase.Trading || current == null) return Result(false, "stale_offer");
            if (DraggingId != null) return Result(false, "drag_busy");
            if (Visitor == VisitKind.Seller) byId[OfferedId].Owner = GoodsOwner.Departed;
            current = null; Changed?.Invoke(); return Result(true, "ok");
        }
        public OperationResult Inspect(string id) => Visible(id) ? locations.Inspect(id) : Result(false, "not_visible");
        public OperationResult BeginDrag(string id) => Phase == DayPhase.Trading && Find(id)?.Owner == GoodsOwner.Player
            ? locations.BeginDrag(id) : Result(false, "not_movable");
        public OperationResult DropInSlot(int slot) { var r = locations.DropInSlot(slot); Changed?.Invoke(); return r; }
        public OperationResult DropOnCounter() { var r = locations.DropOnCounter(); Changed?.Invoke(); return r; }
        public OperationResult CancelDrag() { var r = locations.Cancel(); Changed?.Invoke(); return r; }
        public OperationResult EndDay(int expectedDay)
        {
            if (expectedDay != Day || Phase != DayPhase.Trading) return Result(false, "already_settled");
            if (!CanEndDay) return Result(false, "finish_interaction_first");
            bool survived = Gold >= fee; int before = Gold, paid = survived ? fee : 0;
            Gold -= paid;
            LastSettlement = new DaySettlement { Day = Day, OpeningGold = OpeningGold, Purchases = Purchases, Sales = Sales,
                GoldBefore = before, Cost = fee, Paid = paid, GoldAfter = Gold, Survived = survived };
            Phase = survived ? DayPhase.Settlement : DayPhase.Ended;
            EndReason = survived ? null : "unpaid_living_cost";
            if (survived && !repeat && Day >= templates.Length) { Phase = DayPhase.Ended; EndReason = "schedule_complete"; }
            Changed?.Invoke();
            Publish("day.settled", new DayPayload { runId = RunId, day = Day, openingGold = OpeningGold, purchases = Purchases,
                sales = Sales, requiredCost = fee, paidCost = paid, goldBefore = before, goldAfter = Gold,
                outcome = survived ? "paid" : "unpaid" });
            return Result(true, "ok");
        }
        public OperationResult StartNextDay(int expectedDay)
        {
            if (expectedDay != Day || Phase != DayPhase.Settlement) return Result(false, "not_waiting_for_next_day");
            if (Day == int.MaxValue) return Result(false, "day_overflow");
            Day++; BeginDay(); Changed?.Invoke();
            Publish("day.started", new DayPayload { runId = RunId, day = Day, openingGold = OpeningGold, goldBefore = Gold, goldAfter = Gold, outcome = "trading" });
            return Result(true, "ok");
        }
        void BeginDay()
        {
            var owned = goods.Where(g => g.Owner == GoodsOwner.Player).ToArray();
            var oldSlots = new Dictionary<string, int>();
            foreach (var item in owned) if (locations.TryGet(item.Id, out var s) && s.Location == ItemLocation.Slot) oldSlots[item.Id] = s.Slot;
            if (locations != null) locations.Published -= Forward;
            goods.Clear(); byId.Clear();
            locations = new InteractionState(capacity, source);
            foreach (var item in owned) Add(item);
            var t = templates[Math.Min(Day - 1, templates.Length - 1)];
            var ids = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < t.goods.Length; i++) {
                var p = t.goods[i]; string id = RunId + "/day/" + Day + "/" + t.baseIds[i]; ids.Add(t.baseIds[i], id);
                Add(new DayGoods { Id = id, DefinitionId = p.DefinitionId, Title = p.Title, Description = p.Description,
                    Icon = p.Icon, PurchasePrice = p.PurchasePrice, SalePrice = p.SalePrice, Owner = GoodsOwner.Stock });
            }
            foreach (var pair in oldSlots) { locations.BeginDrag(pair.Key); locations.DropInSlot(pair.Value); }
            schedule = t.visits.Select(v => new PlanVisit { customer = v.customer, role = v.role, acceptedId = v.acceptedId,
                offeredId = v.role == VisitKind.Seller ? ids[v.offeredId] : null }).ToArray();
            locations.Published += Forward;
            OpeningGold = Gold; Purchases = 0; Sales = 0; visit = 0; current = null; Phase = DayPhase.Trading; EndReason = null;
        }
        void Add(DayGoods item) { goods.Add(item); byId.Add(item.Id, item); locations.Register(item.Id, item.DefinitionId); }
        void Forward(DomainEvent e) { Published?.Invoke(e); }
        [Serializable] sealed class TradePayload
        {
            public string runId, instanceId, definitionId, fromOwner, toOwner;
            public int day, visitId, price, goldBefore, goldAfter;
        }
        [Serializable] sealed class DayPayload
        {
            public string runId, outcome;
            public int day, openingGold, requiredCost, paidCost, goldBefore, goldAfter;
            public long purchases, sales;
        }
        void TradeEvent(string name, DayGoods item, int price, int before, string from, string to) => Publish(name,
            new TradePayload { runId = RunId, day = Day, visitId = visit, price = price, instanceId = item.Id, definitionId = item.DefinitionId,
                fromOwner = from, toOwner = to, goldBefore = before, goldAfter = Gold });
        void Publish(string name, object payload) { Published?.Invoke(new DomainEvent { EventId = Guid.NewGuid().ToString("N"),
            Name = name, SourceId = source, PayloadJson = JsonUtility.ToJson(payload) }); }
    }
}
