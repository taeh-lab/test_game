using System.Collections.Generic;
using System.Linq;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    public sealed class CueFeedbackPresenter : MonoBehaviour
    {
        public ShopApplication app;
        public FeedbackCueCatalog catalog;
        public AudioSource audioSource;
        readonly HashSet<string> seen = new HashSet<string>();
        readonly Queue<string> history = new Queue<string>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        ShopSession session;

        void OnEnable()
        {
            if (!app) return;
            app.SessionChanged += Bind;app.ProfileCommitted += Receive;Bind(app.Session);
        }

        void OnDisable()
        {
            if (app) {app.SessionChanged -= Bind;app.ProfileCommitted -= Receive;}
            Bind(null);if (audioSource) audioSource.Stop();
        }

        void Bind(ShopSession next)
        {
            if (session != null) session.Signals.Published -= Receive;
            session = next;seen.Clear();history.Clear();lastPlayed.Clear();
            if (session != null) session.Signals.Published += Receive;
            if (audioSource) audioSource.Stop();
        }

        void Receive(ShopSignal signal)
        {
            if (!catalog || string.IsNullOrEmpty(signal.eventId) || !seen.Add(signal.eventId)) return;
            history.Enqueue(signal.eventId);if (history.Count > 256) seen.Remove(history.Dequeue());
            foreach (var cue in catalog.cues.Where(c => c.eventName == signal.name))
            {
                string key = cue.id + "/" + signal.id;
                if (lastPlayed.TryGetValue(key, out var time) && Time.unscaledTime - time < cue.cooldown) continue;
                if (lastPlayed.Count >= 256) lastPlayed.Clear();
                lastPlayed[key] = Time.unscaledTime;
                var item = app && app.table ? app.table.Actors.OfType<ItemObject>().FirstOrDefault(i => i.ItemId == signal.id) : null;
                var target = item ? item.GetComponent<FeedbackTarget>() : null;
                // Missing sound or visual bindings are independent and never change the domain result.
                if (target) target.Pulse(cue.pulse, cue.duration);
                if (audioSource && cue.clip)
                {
                    audioSource.Stop(); // One-shot channel policy: replace, at most one voice.
                    audioSource.clip = cue.clip;audioSource.volume = cue.volume;audioSource.Play();
                }
            }
        }
    }
}
