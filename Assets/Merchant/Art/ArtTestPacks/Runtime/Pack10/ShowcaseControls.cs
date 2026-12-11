using UnityEngine;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    // Sample-only coordinator. Packs can be used without this component.
    public class ShowcaseControls : MonoBehaviour
    {
        public WeatherView weather;
        public WeatherProfile[] weatherProfiles;
        public LayerParallax parallax;
        public CharacterView character;
        public PasserbyView walkers;
        public ObjectWorkbench workbench;
        public DraggableView[] items;
        public MotionEffect[] motions;
        public Text profileLabel, eventLog, motionLabel;
        public PresentationSignal signals;
        public bool reducedMotion;
        int profileIndex; string last = "READY / sample presentation only";
        void Start() { if (weather) { profileIndex = System.Array.IndexOf(weatherProfiles, weather.profile); if (profileLabel && weather.profile) profileLabel.text = weather.profile.name; } }
        void OnEnable() { if (signals) signals.Published += Log; }
        void OnDisable() { if (signals) signals.Published -= Log; }
        void Log(string message) { last = message; if (eventLog) eventLog.text = message; }
        public void NextWeather() { if (weatherProfiles.Length == 0 || !weather) return; profileIndex = (profileIndex + 1) % weatherProfiles.Length; weather.Apply(weatherProfiles[profileIndex]); if (profileLabel) profileLabel.text = weatherProfiles[profileIndex].name; }
        public void ToggleMotion()
        {
            reducedMotion = !reducedMotion;
            if (weather) weather.reducedMotion = reducedMotion; if (parallax) parallax.reducedMotion = reducedMotion;
            if (character) character.reducedMotion = reducedMotion; if (walkers) walkers.reducedMotion = reducedMotion;
            if (workbench && workbench.drawer) workbench.drawer.reducedMotion = reducedMotion;
            foreach (var item in items) if (item) { item.reducedMotion = reducedMotion; if (item.feedback) item.feedback.reducedMotion = reducedMotion; }
            foreach (var motion in motions) if (motion) motion.reducedMotion = reducedMotion;
            if (motionLabel) motionLabel.text = reducedMotion ? "MOTION / REDUCED" : "MOTION / FULL";
            Log("motion.reduced/" + reducedMotion);
        }
        public void DemoSuccess() { if (workbench) workbench.PresentResult(true); }
        public void DemoFailure() { if (workbench) workbench.PresentResult(false); }
        public void DemoTool() { if (workbench) workbench.RequestTool("magnifier"); }
    }
}
