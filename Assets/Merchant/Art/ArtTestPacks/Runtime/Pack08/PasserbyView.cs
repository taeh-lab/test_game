using UnityEngine;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class PasserbyView : MonoBehaviour
    {
        public RectTransform bounds;
        public Image template;
        public Sprite[] appearances;
        public PresentationSignal signals;
        [Range(1, 32)] public int poolSize = 10;
        public bool autonomous = true, reducedMotion;
        public float spawnInterval = 2.5f, speed = 65;
        class Walker { public Image image; public float x, y, direction, pace, distance; public string cue; public bool active; }
        Walker[] pool; float next; System.Random rng = new System.Random(803);
        float Random(float a, float b) { return Mathf.Lerp(a, b, (float)rng.NextDouble()); }
        void Awake()
        {
            pool = new Walker[poolSize];
            for (int i = 0; i < pool.Length; i++) { var image = Instantiate(template, bounds); image.gameObject.SetActive(false); pool[i] = new Walker { image = image }; }
            template.gameObject.SetActive(false);
        }
        public bool SpawnCue(string id, int appearance, bool rightward)
        {
            if (pool == null || appearances.Length == 0) return false;
            foreach (var w in pool) if (!w.active) {
                w.active = true; w.direction = rightward ? 1 : -1; w.distance = Random(.65f, 1); w.x = rightward ? bounds.rect.xMin - 50 : bounds.rect.xMax + 50;
                w.y = bounds.rect.yMin + 35 + (1 - w.distance) * 75; w.pace = Random(.7f, 1.3f); w.cue = id;
                w.image.sprite = appearances[Mathf.Clamp(appearance, 0, appearances.Length - 1)]; w.image.rectTransform.localScale = new Vector3(w.direction * w.distance, w.distance, 1); w.image.gameObject.SetActive(true);
                signals.Emit("passerby.started/" + id); return true;
            }
            return false;
        }
        public void DemoCue() { SpawnCue("demo-guard", appearances.Length - 1, true); }
        void Update()
        {
            if (pool == null) return;
            if (autonomous && Time.unscaledTime > next) { next = Time.unscaledTime + Mathf.Max(.2f, spawnInterval); SpawnCue("ambient", rng.Next(Mathf.Max(1, appearances.Length)), rng.Next(2) == 0); }
            foreach (var w in pool) if (w.active) {
                w.x += speed * w.pace * w.direction * Time.unscaledDeltaTime;
                w.image.rectTransform.anchoredPosition = new Vector2(w.x, w.y + (reducedMotion ? 0 : Mathf.Sin(Time.unscaledTime * w.pace * 8) * 2));
                if (w.x < bounds.rect.xMin - 65 || w.x > bounds.rect.xMax + 65) { w.active = false; w.image.gameObject.SetActive(false); signals.Emit("passerby.finished/" + w.cue); }
            }
        }
        public void ToggleAmbient() { autonomous = !autonomous; }
        void OnDisable() { if (pool != null) foreach (var w in pool) { w.active = false; w.image.gameObject.SetActive(false); } }
    }
}
