using UnityEngine;

namespace StarterKit.Features.Effects.UI
{
    // Optional unscaled-time adapter; the domain only receives explicit elapsed seconds.
    public sealed class EffectClock : MonoBehaviour
    {
        public EffectSource source;
        public bool automatic = true;
        [Min(.05f)] public float interval = .25f;
        double pending;
        IEffectCommands endpoint;
        public void ResetPending() { pending = 0; }
        void Update()
        {
            if (!source || source.Commands == null || !automatic) { pending = 0; return; }
            if (!ReferenceEquals(endpoint, source.Commands)) { endpoint = source.Commands; pending = 0; }
            pending += Time.unscaledDeltaTime;
            if (pending < Mathf.Max(.05f, interval)) return;
            var result = endpoint.Advance(pending); pending = 0;
            if (!result.Success) { automatic = false; Debug.LogWarning("Effect clock stopped: " + result.Code); }
        }
        void OnDisable() { pending = 0; }
    }
}
