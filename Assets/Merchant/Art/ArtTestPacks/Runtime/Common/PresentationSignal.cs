using System;
using UnityEngine;
using UnityEngine.Events;

namespace Merchant.ArtTestPacks
{
    [Serializable] public class PresentationEvent : UnityEvent<string> { }

    // Presentation messages only. No ownership, price, inventory or save state.
    public class PresentationSignal : MonoBehaviour
    {
        public PresentationEvent onSignal = new PresentationEvent();
        public event Action<string> Published;
        public void Emit(string message) { onSignal.Invoke(message); Published?.Invoke(message); }
    }
}
