using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Merchant.ArtTestPacks
{
    [Serializable] public class ParallaxLayer
    {
        public RectTransform target;
        public Vector2 pointerRange = new Vector2(12, 6);
        public Vector2 scrollVelocity;
        public float repeatWidth;
        [NonSerialized] public Vector2 origin, scroll;
    }
    public class LayerParallax : MonoBehaviour
    {
        public ParallaxLayer[] layers;
        public bool pointerEnabled = true, reducedMotion;
        [Min(0)] public float smoothing = 6;
        Vector2 pointer;
        void OnEnable() { foreach (var l in layers) if (l.target) { l.origin = l.target.anchoredPosition; l.scroll = Vector2.zero; } }
        void Update()
        {
            Vector2 requested = Vector2.zero;
            if (pointerEnabled && !reducedMotion && Mouse.current != null) {
                var p = Mouse.current.position.ReadValue(); requested = new Vector2(Mathf.Clamp(p.x / Mathf.Max(1, Screen.width) * 2 - 1, -1, 1), Mathf.Clamp(p.y / Mathf.Max(1, Screen.height) * 2 - 1, -1, 1));
            }
            pointer = Vector2.Lerp(pointer, requested, 1 - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
            foreach (var l in layers) if (l.target) {
                if (!reducedMotion) l.scroll += l.scrollVelocity * Time.unscaledDeltaTime;
                if (l.repeatWidth > 0) l.scroll.x = Mathf.Repeat(l.scroll.x + l.repeatWidth / 2, l.repeatWidth) - l.repeatWidth / 2;
                l.target.anchoredPosition = l.origin + Vector2.Scale(pointer, l.pointerRange) + l.scroll;
            }
        }
        public void TogglePointer() { pointerEnabled = !pointerEnabled; }
        void OnDisable() { foreach (var l in layers) if (l.target) l.target.anchoredPosition = l.origin; pointer = Vector2.zero; }
    }
}
