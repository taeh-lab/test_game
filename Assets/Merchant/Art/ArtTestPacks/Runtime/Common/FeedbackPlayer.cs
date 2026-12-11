using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class FeedbackPlayer : MonoBehaviour
    {
        public Graphic target;
        public AudioSource audioSource;
        public AudioClip successClip, failureClip, pickupClip;
        public Color success = new Color(.4f, .9f, .7f), failure = new Color(1, .4f, .3f);
        [Min(.01f)] public float duration = .22f;
        public bool reducedMotion;
        Color original; Vector3 scale; Coroutine running;
        void Awake() { if (target) { original = target.color; scale = target.transform.localScale; } }
        public void PlaySuccess() { Play(true); }
        public void PlayFailure() { Play(false); }
        public void Pickup() { if (audioSource && pickupClip) audioSource.PlayOneShot(pickupClip); }
        void Play(bool ok)
        {
            if (!target) return;
            if (running != null) StopCoroutine(running);
            if (audioSource && (ok ? successClip : failureClip)) audioSource.PlayOneShot(ok ? successClip : failureClip);
            running = StartCoroutine(Pulse(ok));
        }
        IEnumerator Pulse(bool ok)
        {
            float elapsed = 0;
            while (elapsed < duration) {
                elapsed += Time.unscaledDeltaTime; float t = Mathf.Clamp01(elapsed / duration);
                target.color = Color.Lerp(ok ? success : failure, original, t);
                target.transform.localScale = scale * (1 + (reducedMotion ? 0 : .07f * Mathf.Sin(t * Mathf.PI)));
                yield return null;
            }
            Restore(); running = null;
        }
        void Restore() { if (target) { target.color = original; target.transform.localScale = scale; } }
        void OnDisable() { if (running != null) StopCoroutine(running); running = null; Restore(); }
    }
}
