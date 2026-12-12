using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace StarterKit.Features.Effects.UI
{
    [Serializable] public sealed class EffectContextValue { public string key, value; }
    public sealed class EffectReadout : MonoBehaviour
    {
        public EffectSource source;
        public string statId = "value", targetId = "target";
        public double basis = 100, minimum, maximum = 10000;
        public StatRounding rounding;
        public StatRange range = StatRange.Clamp;
        public EffectContextValue[] context = Array.Empty<EffectContextValue>();
        public Text result, trace;
        EffectSource subscribed;
        void OnEnable() { subscribed = source; if (subscribed) subscribed.Changed += Refresh; Refresh(); }
        void OnDisable() { if (subscribed) subscribed.Changed -= Refresh; subscribed = null; }
        public void Refresh()
        {
            if (!source || source.Reader == null) { if (result) result.text = "SOURCE NOT BOUND"; if (trace) trace.text = ""; return; }
            var values = context.ToDictionary(x => x.key, x => x.value, StringComparer.Ordinal);
            var evaluated = source.Reader.Evaluate(new StatPolicy(statId, minimum, maximum, rounding, range), basis, targetId, new EffectContext(values));
            string N(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
            if (result) result.text = "BASE " + N(evaluated.Basis) + "  ->  " + N(evaluated.Value) +
                (evaluated.Clamped ? "  CLAMPED" : "") + (evaluated.Rounded ? "  ROUNDED" : "");
            if (trace) trace.text = "(" + N(basis) + " + " + N(evaluated.Flat) + ") x (1 + " + N(evaluated.Percent) + "% ) x " + N(evaluated.Multiplier) +
                "\nRAW: " + N(evaluated.Raw) + "\n" + string.Join("\n", evaluated.Terms.Select(t => (t.Applied ? "+ " : "- ") + t.Operation + " " + N(t.Amount) + " x" + t.Stacks + " / " + t.Reason));
        }
    }
}
