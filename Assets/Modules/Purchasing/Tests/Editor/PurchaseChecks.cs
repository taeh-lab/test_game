using System;
using System.Collections.Generic;
using StarterKit.Features.Purchasing.Storage;

namespace StarterKit.Features.Purchasing.Checks
{
    public static class PurchaseChecks
    {
        sealed class Persistence : IPurchasePersistence
        {
            public bool Fail, Throw;
            public PurchaseSnapshot Saved;
            public Action DuringSave;
            public PurchaseDecision Save(PurchaseSnapshot state)
            {
                DuringSave?.Invoke();
                if (Throw) throw new InvalidOperationException("Injected save failure");
                if (Fail) return PurchaseDecision.Deny("save_failed");
                Saved = state; return PurchaseDecision.Allow();
            }
        }
        sealed class SwitchingStore : IPurchaseStore
        {
            public IPurchaseStore Current;
            public PurchaseSnapshot Read() => Current.Read();
            public PurchaseDecision TryCommit(long version, PurchaseSnapshot candidate) => Current.TryCommit(version, candidate);
        }
        sealed class SwitchRule : IPurchaseRule
        {
            public bool Enabled = true;
            public PurchaseDecision Evaluate(string id, PurchaseSnapshot state) => Enabled ? PurchaseDecision.Allow() : PurchaseDecision.Deny("locked");
        }
        sealed class Price : IPurchasePrice
        {
            public long Amount = 2;
            public IEnumerable<PurchaseCost> Calculate(string id, PurchaseSnapshot state) => new[] { new PurchaseCost("gold", Amount) };
        }
        sealed class FailedOutcome : IPurchaseOutcome
        {
            public PurchaseDecision Prepare(string id, PurchaseSnapshot state, PurchaseDraft draft)
            { draft.ConsumeStock("stock"); return PurchaseDecision.Deny("delivery_failed"); }
        }
        static PurchaseSnapshot Initial(long money = 20, int count = 0, long version = 0) => new PurchaseSnapshot("checks",
            new Dictionary<string, long> { { "gold", money }, { "skill", 3 } },
            new Dictionary<string, int> { { "a", count } }, new Dictionary<string, int> { { "stock", 2 } }, version);
        static PurchaseQuote Quote(PurchaseService service, string id = "a")
        {
            var result = service.Quote(id, out var quote);
            if (!result.Allowed) throw new InvalidOperationException("Expected valid quote: " + result.Code);
            return quote;
        }
        public static int Run()
        {
            int checks = 0;
            void Check(bool valid) { if (!valid) throw new InvalidOperationException("Purchase check failed: " + (checks + 1)); checks++; }
            var balances = new Dictionary<string, long> { { "gold", 20 } };
            var immutable = new PurchaseSnapshot("immutable", balances); balances["gold"] = 0;
            Check(immutable.Balance("gold") == 20 && immutable.Balance("missing") == 0);
            var store = new MemoryPurchaseStore(Initial());
            var service = new PurchaseService(store, new[] { new PurchaseOffer("a", new FixedPurchasePrice(new PurchaseCost("gold", 4)),
                new IPurchaseRule[] { new PurchaseCountLimit(2), new PurchaseStockAvailable("stock") }, new ConsumePurchaseStock("stock")),
                new PurchaseOffer("b", new FixedPurchasePrice()) });
            int events = 0; service.Purchased += _ => events++;
            Check(!service.Quote("missing", out _).Allowed);
            var a = Quote(service); var before = service.State;
            Check(a.Costs.Count == 1 && a.Costs[0].Amount == 4 && a.Version == 0);
            Check(!service.Buy(a, "").Success && ReferenceEquals(before, service.State));
            var bought = service.Buy(a, "r1"); Check(bought.Success && service.State.Balance("gold") == 16 && service.State.Count("a") == 1 && service.State.Stock("stock") == 1);
            Check(service.State.Version == 1 && events == 1 && before.Balance("gold") == 20);
            Check(service.Buy(a, "r1").Code == "already_processed" && service.State.Balance("gold") == 16 && events == 1);
            Check(service.Buy(Quote(service), "r1").Code == "request_conflict");
            Check(service.Buy(a, "r2").Code == "stale_quote");
            var other = new PurchaseService(store, new[] { new PurchaseOffer("a", new FixedPurchasePrice()) });
            Check(other.Buy(Quote(service), "other").Code == "foreign_quote");
            Check(service.Buy(Quote(service), "r2").Success && service.State.Stock("stock") == 0);
            Check(service.Quote("a", out _).Code == "purchase_limit");
            Check(service.Buy(Quote(service, "b"), "free").Success && service.State.Balance("gold") == 12);

            var multi = new PurchaseService(new MemoryPurchaseStore(Initial(5)), new[] { new PurchaseOffer("a", new FixedPurchasePrice(new PurchaseCost("gold", 3), new PurchaseCost("gold", 3))) });
            Check(multi.Quote("a", out _).Code == "insufficient_funds" && multi.State.Balance("gold") == 5);
            multi = new PurchaseService(new MemoryPurchaseStore(Initial(10)), new[] { new PurchaseOffer("a", new FixedPurchasePrice(new PurchaseCost("gold", 2), new PurchaseCost("gold", 3), new PurchaseCost("skill", 4))) });
            Check(multi.Quote("a", out _).Code == "insufficient_funds" && multi.State.Balance("gold") == 10 && multi.State.Balance("skill") == 3);
            multi = new PurchaseService(new MemoryPurchaseStore(Initial(10)), new[] { new PurchaseOffer("a", new FixedPurchasePrice(new PurchaseCost("gold", 2), new PurchaseCost("gold", 3), new PurchaseCost("skill", 1))) });
            var mq = Quote(multi); Check(mq.Costs.Count == 2 && multi.Buy(mq, "multi").Success && multi.State.Balance("gold") == 5 && multi.State.Balance("skill") == 2);

            var persistence = new Persistence { Fail = true }; var persistedStore = new MemoryPurchaseStore(Initial(), persistence);
            var persisted = new PurchaseService(persistedStore, new[] { new PurchaseOffer("a", new FixedPurchasePrice(new PurchaseCost("gold", 4)), outcome: new ConsumePurchaseStock("stock")) });
            var pq = Quote(persisted); var original = persisted.State;
            Check(persisted.Buy(pq, "save").Code == "save_failed" && ReferenceEquals(original, persisted.State) && persistence.Saved == null);
            Check(persisted.State.Stock("stock") == 2 && persisted.State.Count("a") == 0 && persisted.State.Receipts.Count == 0);
            persistence.Throw = true; Check(persisted.Buy(pq, "save").Code == "save_failed" && ReferenceEquals(original, persisted.State));
            persistence.Throw = false; persistence.Fail = false;
            Check(persisted.Buy(pq, "save").Success && ReferenceEquals(persistence.Saved, persisted.State));
            Check(persisted.Buy(pq, "save").Code == "already_processed" && persisted.State.Balance("gold") == 16);
            var restored = new MemoryPurchaseStore(persistence.Saved); Check(restored.Read().Balance("gold") == 16 && restored.Read().Stock("stock") == 1 && restored.Read().Receipts.ContainsKey("save"));
            Check(persistedStore.TryCommit(0, original).Code == "stale_quote");

            var failed = new PurchaseService(new MemoryPurchaseStore(Initial()), new[] { new PurchaseOffer("a", new FixedPurchasePrice(new PurchaseCost("gold", 4)), outcome: new FailedOutcome()) });
            Check(failed.Buy(Quote(failed), "delivery").Code == "delivery_failed" && failed.State.Balance("gold") == 20 && failed.State.Stock("stock") == 2 && failed.State.Count("a") == 0);
            var rule = new SwitchRule(); var guarded = new PurchaseService(new MemoryPurchaseStore(Initial()), new[] { new PurchaseOffer("a", new FixedPurchasePrice(), new[] { rule }) });
            var gq = Quote(guarded); rule.Enabled = false;
            Check(guarded.Buy(gq, "lock").Code == "locked" && guarded.State.Count("a") == 0);
            rule.Enabled = true; Check(guarded.Buy(gq, "lock").Success);
            var price = new Price(); var dynamic = new PurchaseService(new MemoryPurchaseStore(Initial()), new[] { new PurchaseOffer("a", price) });
            var dq = Quote(dynamic); price.Amount = 3;
            Check(dynamic.Buy(dq, "price").Code == "price_changed" && dynamic.State.Balance("gold") == 20);
            Check(dynamic.Buy(Quote(dynamic), "price").Success && dynamic.State.Balance("gold") == 17);
            var linear = new PurchaseService(new MemoryPurchaseStore(Initial()), new[] { new PurchaseOffer("a", new LinearPurchasePrice("gold", 2)) });
            Check(Quote(linear).Costs[0].Amount == 2 && linear.Buy(Quote(linear), "l1").Success && Quote(linear).Costs[0].Amount == 4);
            var prerequisite = new PurchaseService(new MemoryPurchaseStore(Initial()), new[] { new PurchaseOffer("a", new FixedPurchasePrice()), new PurchaseOffer("b", new FixedPurchasePrice(), new[] { new PurchasePrerequisite("a") }) });
            Check(prerequisite.Quote("b", out _).Code == "prerequisite_required"); prerequisite.Buy(Quote(prerequisite), "root"); Check(prerequisite.Quote("b", out _).Allowed);
            var stock = new PurchaseService(new MemoryPurchaseStore(new PurchaseSnapshot("empty", new Dictionary<string, long>(), stocks: new Dictionary<string, int>())), new[] { new PurchaseOffer("a", new FixedPurchasePrice(), new[] { new PurchaseStockAvailable("stock") }) });
            Check(stock.Quote("a", out _).Code == "out_of_stock");
            var overflow = new PurchaseService(new MemoryPurchaseStore(Initial(long.MaxValue)), new[] { new PurchaseOffer("a", new FixedPurchasePrice(new PurchaseCost("gold", long.MaxValue), new PurchaseCost("gold", 1))) });
            Check(overflow.Quote("a", out _).Code == "cost_overflow");
            overflow = new PurchaseService(new MemoryPurchaseStore(Initial(0, int.MaxValue)), new[] { new PurchaseOffer("a", new FixedPurchasePrice()) });
            Check(overflow.Buy(Quote(overflow), "count").Code == "state_overflow" && overflow.State.Version == 0);
            overflow = new PurchaseService(new MemoryPurchaseStore(Initial(0, 0, long.MaxValue)), new[] { new PurchaseOffer("a", new FixedPurchasePrice()) });
            Check(overflow.Buy(Quote(overflow), "version").Code == "state_overflow");
            var eventService = new PurchaseService(new MemoryPurchaseStore(Initial()), new[] { new PurchaseOffer("a", new FixedPurchasePrice()) });
            int observerErrors = 0; string reentry = null;
            eventService.ObserverFailed += _ => observerErrors++;
            eventService.Purchased += _ => { reentry = eventService.Buy(Quote(eventService), "nested").Code; throw new InvalidOperationException("Injected observer"); };
            Check(eventService.Buy(Quote(eventService), "event").Success && eventService.State.Count("a") == 1 && observerErrors == 1 && reentry == "busy");
            var checkStore = new MemoryPurchaseStore(Initial());
            Check(checkStore.TryCommit(0, new PurchaseSnapshot("foreign", new Dictionary<string, long>(), version: 1)).Code == "invalid_candidate");
            Check(checkStore.TryCommit(0, new PurchaseSnapshot("checks", new Dictionary<string, long>(), version: 2)).Code == "invalid_candidate");
            var sharedPersistence = new Persistence(); var sharedStore = new MemoryPurchaseStore(Initial(), sharedPersistence);
            var s1 = new PurchaseService(sharedStore, new[] { new PurchaseOffer("a", new FixedPurchasePrice()) });
            var s2 = new PurchaseService(sharedStore, new[] { new PurchaseOffer("a", new FixedPurchasePrice()) });
            var q2 = Quote(s2); string nestedCode = null;
            sharedPersistence.DuringSave = () => nestedCode = s2.Buy(q2, "nested-store").Code;
            Check(s1.Buy(Quote(s1), "outer-store").Success && nestedCode == "store_busy" && sharedStore.Read().Count("a") == 1);
            Check(s2.Buy(q2, "late").Code == "stale_quote");
            var switching = new SwitchingStore { Current = new MemoryPurchaseStore(Initial()) };
            var scoped = new PurchaseService(switching, new[] { new PurchaseOffer("a", new FixedPurchasePrice()) }); var oldScopeQuote = Quote(scoped);
            switching.Current = new MemoryPurchaseStore(new PurchaseSnapshot("new-run", new Dictionary<string, long>()));
            Check(scoped.Buy(oldScopeQuote, "scope").Code == "scope_changed" && scoped.State.Count("a") == 0);
            return checks;
        }
    }
}
