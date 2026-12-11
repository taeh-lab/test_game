using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Merchant.ArtTestPacks
{
    public class LayerLightView : MonoBehaviour
    {
        public Light2D ambient, lamp;
        public Gradient timeColors = new Gradient();
        [Range(0, 1)] public float timeOfDay;
        public float dayIntensity = 1, nightIntensity = .28f, lampIntensity = 1.4f;
        public bool flickerEnabled = true, reducedMotion;
        public PresentationSignal signals;
        public void SetTime(float value) { timeOfDay = Mathf.Clamp01(value); if (signals) signals.Emit("lighting.time/" + timeOfDay.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)); }
        public void Day() { SetTime(0); }
        public void Night() { SetTime(1); }
        public void ToggleFlicker() { flickerEnabled = !flickerEnabled; }
        void Update()
        {
            if (ambient) { ambient.color = timeColors.Evaluate(timeOfDay); ambient.intensity = Mathf.Lerp(dayIntensity, nightIntensity, timeOfDay); }
            if (lamp) lamp.intensity = lampIntensity * (flickerEnabled && !reducedMotion ? 1 + .055f * Mathf.Sin(Time.unscaledTime * 8) + .025f * Mathf.Sin(Time.unscaledTime * 13.7f) : 1);
        }
        void OnDisable() { if (lamp) lamp.intensity = lampIntensity; }
    }
}
