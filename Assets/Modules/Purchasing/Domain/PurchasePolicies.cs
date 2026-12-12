using System;
using System.Collections.Generic;

namespace StarterKit.Features.Purchasing
{
    public sealed class FixedPurchasePrice : IPurchasePrice
    {
        readonly PurchaseCost[] costs;
        public FixedPurchasePrice(params PurchaseCost[] costs) { this.costs = costs == null ? throw new ArgumentNullException(nameof(costs)) : (PurchaseCost[])costs.Clone(); }
        public IEnumerable<PurchaseCost> Calculate(string offerId, PurchaseSnapshot state) => Array.AsReadOnly(costs);
    }
    public sealed class LinearPurchasePrice : IPurchasePrice
    {
        readonly string currency; readonly long basis;
        public LinearPurchasePrice(string currency, long baseCost)
        { var check = new PurchaseCost(currency, baseCost); this.currency = check.CurrencyId; basis = check.Amount; }
        public IEnumerable<PurchaseCost> Calculate(string offerId, PurchaseSnapshot state) => new[] { new PurchaseCost(currency, checked(basis * ((long)state.Count(offerId) + 1))) };
    }
    public sealed class PurchaseCountLimit : IPurchaseRule
    {
        readonly int maximum;
        public PurchaseCountLimit(int maximum) { if (maximum < 1) throw new ArgumentOutOfRangeException(nameof(maximum)); this.maximum = maximum; }
        public PurchaseDecision Evaluate(string offerId, PurchaseSnapshot state) => state.Count(offerId) < maximum ? PurchaseDecision.Allow() : PurchaseDecision.Deny("purchase_limit");
    }
    public sealed class PurchasePrerequisite : IPurchaseRule
    {
        readonly string required; readonly int count;
        public PurchasePrerequisite(string requiredOffer, int count = 1)
        { if (string.IsNullOrWhiteSpace(requiredOffer) || count < 1) throw new ArgumentException("Invalid prerequisite."); required = requiredOffer; this.count = count; }
        public PurchaseDecision Evaluate(string offerId, PurchaseSnapshot state) => state.Count(required) >= count ? PurchaseDecision.Allow() : PurchaseDecision.Deny("prerequisite_required");
    }
    public sealed class PurchaseStockAvailable : IPurchaseRule
    {
        readonly string stock;
        public PurchaseStockAvailable(string stockId) { if (string.IsNullOrWhiteSpace(stockId)) throw new ArgumentException("Stock ID required."); stock = stockId; }
        public PurchaseDecision Evaluate(string offerId, PurchaseSnapshot state) => state.Stock(stock) > 0 ? PurchaseDecision.Allow() : PurchaseDecision.Deny("out_of_stock");
    }
    public sealed class ConsumePurchaseStock : IPurchaseOutcome
    {
        readonly string stock;
        public ConsumePurchaseStock(string stockId) { if (string.IsNullOrWhiteSpace(stockId)) throw new ArgumentException("Stock ID required."); stock = stockId; }
        public PurchaseDecision Prepare(string offerId, PurchaseSnapshot state, PurchaseDraft draft) => draft.ConsumeStock(stock);
    }
}
