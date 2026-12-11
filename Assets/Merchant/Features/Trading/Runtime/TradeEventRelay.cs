using Merchant.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Merchant.Features.Trading
{
    // Inspector hook for AudioSource.Play, particles, animation, or other independent feedback.
    public sealed class TradeEventRelay : MonoBehaviour
    {
        public TradeWorkbench source;
        public UnityEvent purchased = new UnityEvent(), sold = new UnityEvent(), inspected = new UnityEvent();
        TradeWorkbench bound;
        void OnEnable() { bound = source; if (bound) bound.Published += Receive; }
        void OnDisable() { if (bound) bound.Published -= Receive; bound = null; }
        void Receive(DomainEvent e)
        {
            switch (e.Name) {
                case "trade.purchased": purchased.Invoke(); break;
                case "trade.sold": sold.Invoke(); break;
                case "interaction.inspected": inspected.Invoke(); break;
            }
        }
    }
}
