using System;
using System.Collections.Generic;
using System.Linq;

namespace StarterKit.Features.Purchasing
{
    public sealed class PurchaseService : IPurchaseReader, IPurchaseCommands
    {
        readonly IPurchaseStore store;
        readonly Dictionary<string, PurchaseOffer> offers;
        bool busy;
        public event Action<PurchaseReceipt> Purchased;
        public event Action<Exception> ObserverFailed;
        public PurchaseSnapshot State => store.Read();
        public PurchaseService(IPurchaseStore store, IEnumerable<PurchaseOffer> offers)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.offers = (offers ?? throw new ArgumentNullException(nameof(offers))).ToDictionary(x => x.Id, StringComparer.Ordinal);
        }
        PurchaseDecision Evaluate(PurchaseOffer offer, PurchaseSnapshot state, out PurchaseCost[] costs)
        {
            costs = null;
            try
            {
                foreach (var rule in offer.Rules) { var result = rule.Evaluate(offer.Id, state); if (!result.Allowed) return result; }
                var amounts = new Dictionary<string, long>(StringComparer.Ordinal);
                var raw = offer.Price.Calculate(offer.Id, state);
                if (raw == null) return PurchaseDecision.Deny("invalid_price");
                foreach (var cost in raw)
                {
                    if (string.IsNullOrWhiteSpace(cost.CurrencyId) || cost.Amount < 0) return PurchaseDecision.Deny("invalid_price");
                    amounts.TryGetValue(cost.CurrencyId, out var old); amounts[cost.CurrencyId] = checked(old + cost.Amount);
                }
                costs = amounts.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => new PurchaseCost(x.Key, x.Value)).ToArray();
                return costs.Any(x => state.Balance(x.CurrencyId) < x.Amount) ? PurchaseDecision.Deny("insufficient_funds") : PurchaseDecision.Allow();
            }
            catch (OverflowException) { return PurchaseDecision.Deny("cost_overflow"); }
            catch { return PurchaseDecision.Deny("rule_error"); }
        }
        public PurchaseDecision Quote(string offerId, out PurchaseQuote quote)
        {
            quote = null;
            if (offerId == null || !offers.TryGetValue(offerId, out var offer)) return PurchaseDecision.Deny("unknown_offer");
            var state = store.Read(); var result = Evaluate(offer, state, out var costs);
            if (result.Allowed) quote = new PurchaseQuote(this, offerId, state.Scope, state.Version, costs);
            return result;
        }
        public PurchaseResult Buy(PurchaseQuote quote, string requestId)
        {
            if (busy) return PurchaseResult.Failed("busy");
            if (quote == null || !ReferenceEquals(quote.Issuer, this)) return PurchaseResult.Failed("foreign_quote");
            if (string.IsNullOrWhiteSpace(requestId)) return PurchaseResult.Failed("invalid_request");
            busy = true;
            try
            {
                var state = store.Read();
                if (state.Scope != quote.Scope) return PurchaseResult.Failed("scope_changed");
                if (state.Receipts.TryGetValue(requestId, out var previous))
                    return previous.OfferId == quote.OfferId && previous.QuoteToken == quote.Token ? PurchaseResult.Completed(previous, true) : PurchaseResult.Failed("request_conflict");
                if (state.Version != quote.Version) return PurchaseResult.Failed("stale_quote");
                var offer = offers[quote.OfferId]; var check = Evaluate(offer, state, out var costs);
                if (!check.Allowed) return PurchaseResult.Failed(check.Code);
                if (costs.Length != quote.Costs.Count || costs.Where((cost, i) => cost.CurrencyId != quote.Costs[i].CurrencyId || cost.Amount != quote.Costs[i].Amount).Any())
                    return PurchaseResult.Failed("price_changed");
                var draft = new PurchaseDraft(state);
                foreach (var cost in costs) draft.Debit(cost);
                int count = draft.RecordPurchase(offer.Id);
                if (offer.Outcome != null) { check = offer.Outcome.Prepare(offer.Id, state, draft); if (!check.Allowed) return PurchaseResult.Failed(check.Code); }
                var receipt = new PurchaseReceipt(requestId, quote, checked(state.Version + 1), count);
                var candidate = draft.Complete(receipt);
                var committed = store.TryCommit(state.Version, candidate);
                if (!committed.Allowed) return PurchaseResult.Failed(committed.Code);
                if (Purchased != null) foreach (Action<PurchaseReceipt> callback in Purchased.GetInvocationList())
                    try { callback(receipt); } catch (Exception error) { NotifyObserverFailure(error); }
                return PurchaseResult.Completed(receipt);
            }
            catch (OverflowException) { return PurchaseResult.Failed("state_overflow"); }
            catch { return PurchaseResult.Failed("purchase_error"); }
            finally { busy = false; }
        }
        void NotifyObserverFailure(Exception error)
        {
            if (ObserverFailed == null) return;
            foreach (Action<Exception> callback in ObserverFailed.GetInvocationList()) try { callback(error); } catch { }
        }
    }
}
