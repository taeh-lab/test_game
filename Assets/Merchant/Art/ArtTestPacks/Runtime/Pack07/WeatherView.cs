using System;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class WeatherView : MonoBehaviour
    {
        public RectTransform bounds;
        public Image particleTemplate, splashTemplate, streakTemplate, lightningOverlay;
        public Image sky, interiorTint;
        public Sprite rain, snow, fog, dust, smoke, fire;
        public WeatherProfile profile;
        [Range(16, 512)] public int poolSize = 160;
        public bool reducedMotion;
        public float transitionSeconds = 1.2f;
        public AudioSource ambientA, ambientB;
        public bool soundEnabled;
        public PresentationSignal signals;
        class Mote { public Image image, splash, streak; public Vector2 p; public float factor, phase, splashTime; }
        Mote[] pool; System.Random random;
        Color skyFrom, tintFrom; float transition, nextFlash, flash, clock;
        AudioSource current, outgoing;
        float R(float low, float high) { return Mathf.Lerp(low, high, (float)random.NextDouble()); }
        void Awake()
        {
            random = new System.Random(7041); pool = new Mote[poolSize];
            for (int i = 0; i < pool.Length; i++) {
                var p = new Mote { image = Instantiate(particleTemplate, bounds), splash = Instantiate(splashTemplate, bounds), streak = Instantiate(streakTemplate, bounds), factor = R(.5f, 1.5f), phase = R(0, 20) };
                p.image.gameObject.SetActive(false); p.splash.gameObject.SetActive(false); p.streak.gameObject.SetActive(false); pool[i] = p;
            }
            particleTemplate.gameObject.SetActive(false); splashTemplate.gameObject.SetActive(false); streakTemplate.gameObject.SetActive(false);
            if (profile) Apply(profile);
        }
        public void Apply(WeatherProfile value)
        {
            if (!value) return; profile = value;
            skyFrom = sky ? sky.color : value.sky; tintFrom = interiorTint ? interiorTint.color : value.tint;
            transition = 0; nextFlash = 5; clock = 0;
            if (pool != null) for (int i = 0; i < pool.Length; i++) {
                var p = pool[i]; p.p = new Vector2(R(bounds.rect.xMin, bounds.rect.xMax), R(bounds.rect.yMin, bounds.rect.yMax));
                p.image.sprite = SpriteFor(value.style); p.image.color = value.particle;
                p.image.rectTransform.sizeDelta = SizeFor(value.style) * p.factor;
                p.image.rectTransform.localEulerAngles = value.style == WeatherStyle.Rain ? new Vector3(0, 0, -value.wind * .1f) : Vector3.zero;
                p.splashTime = 0; p.splash.gameObject.SetActive(false); p.streak.gameObject.SetActive(false);
                p.image.gameObject.SetActive(i < Count());
            }
            if (ambientA && ambientB) {
                if (current && current.clip == value.ambience) { outgoing = null; var other = current == ambientA ? ambientB : ambientA; other.Stop(); }
                else { outgoing = current; current = current == ambientA ? ambientB : ambientA; current.clip = value.ambience; current.loop = true; current.volume = 0; if (soundEnabled && current.clip && isActiveAndEnabled) current.Play(); }
            }
            if (signals) signals.Emit("weather.applied/" + value.name);
        }
        int Count() { return !profile || profile.style == WeatherStyle.Clear ? 0 : Mathf.RoundToInt(pool.Length * profile.density * (profile.style == WeatherStyle.Fog ? .12f : 1)); }
        Sprite SpriteFor(WeatherStyle s) { switch (s) { case WeatherStyle.Rain: return rain; case WeatherStyle.Snow: return snow; case WeatherStyle.Fog: return fog; case WeatherStyle.Dust: return dust; case WeatherStyle.Smoke: return smoke; case WeatherStyle.Fire: return fire; default: return dust; } }
        Vector2 SizeFor(WeatherStyle s) { switch (s) { case WeatherStyle.Rain: return new Vector2(3, 30); case WeatherStyle.Fog: return new Vector2(450, 110); case WeatherStyle.Smoke: return new Vector2(80, 100); case WeatherStyle.Fire: return new Vector2(16, 35); case WeatherStyle.Snow: return new Vector2(8, 8); default: return new Vector2(4, 4); } }
        void Update()
        {
            if (!profile || pool == null) return;
            float dt = Time.unscaledDeltaTime; transition += dt; clock += dt;
            float mix = Mathf.Clamp01(transition / Mathf.Max(.01f, transitionSeconds));
            if (sky) sky.color = Color.Lerp(skyFrom, profile.sky, mix);
            if (interiorTint) interiorTint.color = Color.Lerp(tintFrom, profile.tint, mix);
            if (current) current.volume = soundEnabled ? profile.volume * mix : 0;
            if (outgoing) { outgoing.volume = Mathf.MoveTowards(outgoing.volume, 0, dt / Mathf.Max(.01f, transitionSeconds)); if (mix >= 1) { outgoing.Stop(); outgoing = null; } }
            var rect = bounds.rect; int count = Count();
            for (int i = 0; i < count; i++) {
                var p = pool[i]; float move = reducedMotion ? .12f : 1;
                p.p.x += (profile.wind + Mathf.Sin(clock + p.phase) * (profile.style == WeatherStyle.Snow ? 25 : 3)) * dt * p.factor * move;
                float direction = profile.style == WeatherStyle.Smoke || profile.style == WeatherStyle.Fire ? 1 : -1;
                p.p.y += profile.speed * direction * dt * p.factor * move;
                if (p.p.y < rect.yMin || p.p.y > rect.yMax) {
                    if (profile.style == WeatherStyle.Rain) { p.splashTime = .22f; p.splash.rectTransform.anchoredPosition = new Vector2(p.p.x, rect.yMin + R(8, 50)); }
                    p.p.y = direction < 0 ? rect.yMax : rect.yMin; p.p.x = R(rect.xMin, rect.xMax);
                }
                if (p.p.x < rect.xMin - 80) p.p.x = rect.xMax + 70; if (p.p.x > rect.xMax + 80) p.p.x = rect.xMin - 70;
                p.image.rectTransform.anchoredPosition = p.p;
                p.splashTime -= dt; bool splashActive = p.splashTime > 0;
                p.splash.gameObject.SetActive(splashActive);
                if (splashActive) { float t = 1 - p.splashTime / .22f; p.splash.rectTransform.sizeDelta = new Vector2(25, 8) * (1 + t); p.splash.color = new Color(.7f, .85f, 1, 1-t); }
                bool streakActive = profile.windowStreaks && i < 8; p.streak.gameObject.SetActive(streakActive);
                if (streakActive) p.streak.rectTransform.anchoredPosition = new Vector2(rect.xMin + (i + 1) * rect.width / 9, Mathf.Repeat(clock * -25 * p.factor + i * 53, rect.height) + rect.yMin);
                if (profile.style == WeatherStyle.Fire || profile.style == WeatherStyle.Smoke) { var c = profile.particle; c.a *= Mathf.Sin(Mathf.InverseLerp(rect.yMin, rect.yMax, p.p.y) * Mathf.PI); p.image.color = c; }
            }
            if (profile.lightning && !reducedMotion && clock > nextFlash) { flash = .38f; nextFlash = clock + R(6, 12); }
            flash = Mathf.MoveTowards(flash, 0, dt * 2);
            if (lightningOverlay) lightningOverlay.color = new Color(1, 1, 1, flash);
        }
        public void ToggleSound()
        {
            soundEnabled = !soundEnabled;
            if (soundEnabled && current && current.clip) current.Play();
            if (!soundEnabled) { if (ambientA) ambientA.Stop(); if (ambientB) ambientB.Stop(); }
        }
        void OnEnable() { if (soundEnabled && current && current.clip) current.Play(); }
        void OnDisable() { if (ambientA) ambientA.Stop(); if (ambientB) ambientB.Stop(); if (lightningOverlay) lightningOverlay.color = Color.clear; }
    }
}
