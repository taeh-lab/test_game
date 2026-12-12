using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace StarterKit.Features.Purchasing.UI
{
    // One replaceable view. Trees/lists can bind the same endpoints without this widget.
    public sealed class PurchaseWidget : MonoBehaviour
    {
        public PurchaseSource source;
        public string offerId, displayName;
        public Text title, details, status;
        public Button buy, retry;
        PurchaseQuote quote, lastQuote;
        string lastRequest;
        PurchaseSource subscribed;
        IPurchaseCommands historyOwner;
        void OnEnable()
        {
            subscribed = source;
            if (subscribed) subscribed.Changed += Refresh;
            buy.onClick.AddListener(Buy); if (retry) retry.onClick.AddListener(Retry);
            Refresh();
        }
        void OnDisable()
        {
            if (subscribed) subscribed.Changed -= Refresh; subscribed = null;
            if (buy) buy.onClick.RemoveListener(Buy); if (retry) retry.onClick.RemoveListener(Retry);
        }
        public void Refresh()
        {
            if (title) title.text = displayName;
            if (!source || source.Reader == null)
            { quote = null; buy.interactable = false; if (retry) retry.interactable = false; if (details) details.text = "SOURCE NOT BOUND"; return; }
            if (!ReferenceEquals(historyOwner, source.Commands)) { lastQuote = null; lastRequest = null; historyOwner = source.Commands; }
            var decision = source.Reader.Quote(offerId, out quote);
            buy.interactable = decision.Allowed && source.Commands != null;
            if (retry) retry.interactable = lastQuote != null;
            if (details) details.text = "PURCHASE COUNT: " + source.Reader.State.Count(offerId) + "\n" +
                (quote == null ? decision.Code : "COST: " + (quote.Costs.Count == 0 ? "FREE" : string.Join(" + ", quote.Costs.Select(x => x.Amount + " " + x.CurrencyId))));
        }
        void Buy()
        {
            if (quote == null || source.Commands == null) return;
            lastQuote = quote; lastRequest = Guid.NewGuid().ToString("N"); ExecuteLast();
        }
        void Retry() { if (lastQuote != null && source && source.Commands != null) ExecuteLast(); }
        void ExecuteLast()
        {
            var result = source.Commands.Buy(lastQuote, lastRequest);
            if (status) status.text = result.Code;
            source.Refresh();
        }
    }
}
