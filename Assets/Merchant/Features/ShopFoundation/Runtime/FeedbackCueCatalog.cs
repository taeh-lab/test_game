using System;
using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    [Serializable]
    public sealed class FeedbackCue
    {
        public string id, eventName;
        public AudioClip clip;
        public float volume = .3f, duration = .2f, pulse = .1f, cooldown = .1f;
    }

    public sealed class FeedbackCueCatalog : ScriptableObject
    {
        public string sourceHash;
        public FeedbackCue[] cues = Array.Empty<FeedbackCue>();
    }
}
