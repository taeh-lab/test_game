using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StarterKit.Features.Purchasing
{
    public readonly struct PurchaseDecision
    {
        public readonly bool Allowed;
        public readonly string Code;
        PurchaseDecision(bool allowed, string code) { Allowed = allowed; Code = code; }
        public static PurchaseDecision Allow() => new PurchaseDecision(true, "ok");
        public static PurchaseDecision Deny(string code) => new PurchaseDecision(false, string.IsNullOrWhiteSpace(code) ? "denied" : code);
    }
    public readonly struct PurchaseCost
    {
        public readonly string CurrencyId;
        public readonly long Amount;
        public PurchaseCost(string currencyId, long amount)
        {
            if (string.IsNullOrWhiteSpace(currencyId) || amount < 0) throw new ArgumentException("Invalid purchase cost.");
            CurrencyId = currencyId; Amount = amount;
        }
    }
    public interface IPurchasePrice { IEnumerable<PurchaseCost> Calculate(string offerId, PurchaseSnapshot state); }
    public interface IPurchaseRule { PurchaseDecision Evaluate(string offerId, PurchaseSnapshot state); }
    public interface IPurchaseOutcome { PurchaseDecision Prepare(string offerId, PurchaseSnapshot state, PurchaseDraft draft); }
    public interface IPurchaseStore
    {
        PurchaseSnapshot Read();
        // Implementations must atomically persist/publish the entire candidate, or leave the old state unchanged.
        PurchaseDecision TryCommit(long expectedVersion, PurchaseSnapshot candidate);
    }
    public interface IPurchaseReader
    {
        PurchaseSnapshot State { get; }
        PurchaseDecision Quote(string offerId, out PurchaseQuote quote);
    }
    public interface IPurchaseCommands { PurchaseResult Buy(PurchaseQuote quote, string requestId); }
    public sealed class PurchaseOffer
    {
        public string Id { get; }
        public IPurchasePrice Price { get; }
        public IReadOnlyList<IPurchaseRule> Rules { get; }
        public IPurchaseOutcome Outcome { get; }
        public PurchaseOffer(string id, IPurchasePrice price, IEnumerable<IPurchaseRule> rules = null, IPurchaseOutcome outcome = null)
        {
            if (string.IsNullOrWhiteSpace(id) || price == null) throw new ArgumentException("Offer ID/price required.");
            var copy = (rules ?? Array.Empty<IPurchaseRule>()).ToArray();
            if (copy.Any(x => x == null)) throw new ArgumentException("Null purchase rule.");
            Id = id; Price = price; Rules = Array.AsReadOnly(copy); Outcome = outcome;
        }
    }
    public sealed class PurchaseQuote
    {
        internal object Issuer { get; }
        internal string Token { get; } = Guid.NewGuid().ToString("N");
        public string OfferId { get; }
        public long Version { get; }
        public string Scope { get; }
        public IReadOnlyList<PurchaseCost> Costs { get; }
        internal PurchaseQuote(object issuer, string id, string scope, long version, PurchaseCost[] costs)
        { Issuer = issuer; OfferId = id; Scope = scope; Version = version; Costs = Array.AsReadOnly((PurchaseCost[])costs.Clone()); }
    }
    public sealed class PurchaseReceipt
    {
        public string RequestId { get; }
        public string OfferId { get; }
        public string QuoteToken { get; }
        public long Version { get; }
        public int PurchaseCount { get; }
        public IReadOnlyList<PurchaseCost> Costs { get; }
        internal PurchaseReceipt(string request, PurchaseQuote quote, long version, int count)
        { RequestId = request; OfferId = quote.OfferId; QuoteToken = quote.Token; Version = version; PurchaseCount = count; Costs = Array.AsReadOnly(quote.Costs.ToArray()); }
    }
    public readonly struct PurchaseResult
    {
        public readonly bool Success;
        public readonly string Code;
        public readonly PurchaseReceipt Receipt;
        PurchaseResult(bool success, string code, PurchaseReceipt receipt) { Success = success; Code = code; Receipt = receipt; }
        public static PurchaseResult Failed(string code) => new PurchaseResult(false, code ?? "failed", null);
        public static PurchaseResult Completed(PurchaseReceipt receipt, bool repeated = false) => new PurchaseResult(true, repeated ? "already_processed" : "ok", receipt);
    }
    // Immutable projections supplied by a store adapter. No Unity, item types, effects or file formats.
    public sealed class PurchaseSnapshot
    {
        public string Scope { get; }
        public long Version { get; }
        public IReadOnlyDictionary<string, long> Balances { get; }
        public IReadOnlyDictionary<string, int> Counts { get; }
        public IReadOnlyDictionary<string, int> Stocks { get; }
        public IReadOnlyDictionary<string, PurchaseReceipt> Receipts { get; }
        public PurchaseSnapshot(string scope, IDictionary<string, long> balances, IDictionary<string, int> counts = null,
            IDictionary<string, int> stocks = null, long version = 0, IDictionary<string, PurchaseReceipt> receipts = null)
        {
            if (string.IsNullOrWhiteSpace(scope) || version < 0 || balances == null) throw new ArgumentException("Invalid purchase snapshot.");
            var money = new Dictionary<string, long>(balances, StringComparer.Ordinal);
            var purchases = new Dictionary<string, int>(counts ?? new Dictionary<string, int>(), StringComparer.Ordinal);
            var inventory = new Dictionary<string, int>(stocks ?? new Dictionary<string, int>(), StringComparer.Ordinal);
            var history = new Dictionary<string, PurchaseReceipt>(receipts ?? new Dictionary<string, PurchaseReceipt>(), StringComparer.Ordinal);
            if (money.Any(x => string.IsNullOrWhiteSpace(x.Key) || x.Value < 0) || purchases.Any(x => string.IsNullOrWhiteSpace(x.Key) || x.Value < 0) ||
                inventory.Any(x => string.IsNullOrWhiteSpace(x.Key) || x.Value < 0) || history.Any(x => x.Value == null || x.Key != x.Value.RequestId))
                throw new ArgumentException("Invalid purchase state values.");
            Scope = scope; Version = version;
            Balances = new ReadOnlyDictionary<string, long>(money); Counts = new ReadOnlyDictionary<string, int>(purchases);
            Stocks = new ReadOnlyDictionary<string, int>(inventory); Receipts = new ReadOnlyDictionary<string, PurchaseReceipt>(history);
        }
        public long Balance(string currency) => currency != null && Balances.TryGetValue(currency, out var value) ? value : 0;
        public int Count(string offer) => offer != null && Counts.TryGetValue(offer, out var value) ? value : 0;
        public int Stock(string key) => key != null && Stocks.TryGetValue(key, out var value) ? value : 0;
    }
    // Private candidate workspace for outcome adapters; nothing here mutates a live wallet.
    public sealed class PurchaseDraft
    {
        readonly PurchaseSnapshot origin;
        readonly Dictionary<string, long> balances;
        readonly Dictionary<string, int> counts, stocks;
        internal PurchaseDraft(PurchaseSnapshot source)
        {
            origin = source; balances = source.Balances.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
            counts = source.Counts.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
            stocks = source.Stocks.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
        }
        internal void Debit(PurchaseCost cost) { balances[cost.CurrencyId] = checked(origin.Balance(cost.CurrencyId) - cost.Amount); }
        internal int RecordPurchase(string offer) { int count = checked(origin.Count(offer) + 1); counts[offer] = count; return count; }
        public PurchaseDecision ConsumeStock(string stockId, int amount = 1)
        {
            if (string.IsNullOrWhiteSpace(stockId) || amount < 1) return PurchaseDecision.Deny("invalid_stock_request");
            int available = stocks.TryGetValue(stockId, out var value) ? value : 0;
            if (available < amount) return PurchaseDecision.Deny("out_of_stock");
            stocks[stockId] = available - amount; return PurchaseDecision.Allow();
        }
        internal PurchaseSnapshot Complete(PurchaseReceipt receipt)
        {
            var history = origin.Receipts.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal); history.Add(receipt.RequestId, receipt);
            return new PurchaseSnapshot(origin.Scope, balances, counts, stocks, receipt.Version, history);
        }
    }
}
