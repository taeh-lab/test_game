using System;
using UnityEngine;

namespace Merchant.AudioSynthesisLab
{
    [Serializable] public class AudioLayer
    {
        public string sourceId;
        public AudioClip clip;
        [Min(0)] public float delay;
    }
    [Serializable] public class AudioVariation
    {
        public string label;
        public AudioClip baked;
        public AudioLayer[] layers;
    }
    [CreateAssetMenu(menuName="Merchant Audio Lab/Cue")]
    public class AudioCue : ScriptableObject
    {
        public string cueId;
        public float seconds;
        public AudioVariation[] variations;
    }
}
