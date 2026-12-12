using System;
using UnityEngine;

namespace StarterKit.Features.Effects.UI
{
    public sealed class EffectSource : MonoBehaviour
    {
        public IEffectReader Reader { get; private set; }
        public IEffectCommands Commands { get; private set; }
        EffectRegistry registry;
        public event Action Changed;
        public void Bind(EffectRegistry endpoint)
        {
            if (registry != null) registry.Changed -= Refresh;
            registry = endpoint; Reader = endpoint; Commands = endpoint;
            if (registry != null) registry.Changed += Refresh;
            Refresh();
        }
        public void Refresh()
        {
            if (Changed == null) return;
            foreach (Action callback in Changed.GetInvocationList()) try { callback(); } catch (Exception error) { Debug.LogException(error); }
        }
        void OnDestroy() { if (registry != null) registry.Changed -= Refresh; }
    }
}
