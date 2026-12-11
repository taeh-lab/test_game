using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class CharacterView : MonoBehaviour
    {
        public RectTransform body;
        public CanvasGroup visibility;
        public Image eyes, mouth, face;
        public Sprite eyesOpen, eyesClosed, mouthClosed, mouthOpen;
        public Sprite[] expressions;
        public MotionEffect breathing;
        public PresentationSignal signals;
        public bool speaking, reducedMotion;
        [Min(.01f)] public float entranceDuration = .5f;
        public float blinkMin = 2, blinkMax = 5;
        float nextBlink, blinkEnd; int expression; Vector2 home; Coroutine transition;
        System.Random rng = new System.Random(8101);
        void Awake() { home = body.anchoredPosition; NextBlink(); }
        void NextBlink() { nextBlink = Time.unscaledTime + Mathf.Lerp(blinkMin, blinkMax, (float)rng.NextDouble()); }
        void Update()
        {
            if (Time.unscaledTime >= nextBlink) { blinkEnd = Time.unscaledTime + .12f; NextBlink(); }
            if (eyes) eyes.sprite = Time.unscaledTime < blinkEnd ? eyesClosed : eyesOpen;
            if (mouth) mouth.sprite = speaking && (int)(Time.unscaledTime * 9) % 2 == 0 ? mouthOpen : mouthClosed;
            if (breathing) breathing.reducedMotion = reducedMotion;
        }
        public void SetSpeaking(bool value) { speaking = value; }
        public void ToggleSpeaking() { speaking = !speaking; }
        public void SetExpression(int value) { if (expressions.Length == 0 || !face) return; expression = Mathf.Clamp(value, 0, expressions.Length - 1); face.sprite = expressions[expression]; signals.Emit("character.expression/" + expression); }
        public void NextExpression() { SetExpression((expression + 1) % Mathf.Max(1, expressions.Length)); }
        public void Enter() { Animate(true); }
        public void Exit() { Animate(false); }
        void Animate(bool entering) { if (transition != null) StopCoroutine(transition); transition = StartCoroutine(Transition(entering)); }
        IEnumerator Transition(bool entering)
        {
            float t = 0; float startAlpha = visibility.alpha; Vector2 start = body.anchoredPosition;
            if (entering && visibility.alpha < .01f) start = home + Vector2.right * 150;
            Vector2 end = entering ? home : home + Vector2.right * 150;
            while (t < entranceDuration) { t += Time.unscaledDeltaTime; float p = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / entranceDuration)); visibility.alpha = Mathf.Lerp(startAlpha, entering ? 1 : 0, p); body.anchoredPosition = reducedMotion ? home : Vector2.Lerp(start, end, p); yield return null; }
            visibility.alpha = entering ? 1 : 0; visibility.blocksRaycasts = entering; body.anchoredPosition = entering || reducedMotion ? home : end;
            transition = null; signals.Emit(entering ? "character.entered" : "character.exited");
        }
        void OnDisable() { if (transition != null) StopCoroutine(transition); transition = null; if (body) body.anchoredPosition = home; }
    }
}
