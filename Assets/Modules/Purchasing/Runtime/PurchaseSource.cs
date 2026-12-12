using System;
using UnityEngine;

namespace StarterKit.Features.Purchasing.UI
{
    // Endpoints only. This component does not create a wallet or decide how it is saved.
    public sealed class PurchaseSource : MonoBehaviour
    {
        public IPurchaseReader Reader { get; private set; }
        public IPurchaseCommands Commands { get; private set; }
        PurchaseService service;
        public event Action Changed;
        public void Bind(PurchaseService endpoint)
        {
            if (service != null) service.Purchased -= Purchased;
            service = endpoint; Reader = endpoint; Commands = endpoint;
            if (service != null) service.Purchased += Purchased;
            Refresh();
        }
        void Purchased(PurchaseReceipt receipt) { Refresh(); }
        public void Refresh()
        {
            if (Changed == null) return;
            foreach (Action callback in Changed.GetInvocationList()) try { callback(); } catch (Exception error) { Debug.LogException(error); }
        }
        void OnDestroy() { if (service != null) service.Purchased -= Purchased; }
    }
}
