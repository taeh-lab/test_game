using System.Collections;
using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    // Animate only the visual child. Inventory/layout keeps ownership of the root transform.
    public sealed class FeedbackTarget : MonoBehaviour
    {
        public Transform visual;
        Coroutine running;
        Vector3 originalScale;
        bool captured;

        public void Pulse(float strength, float duration)
        {
            if (!visual || visual == transform || !gameObject.activeInHierarchy) return;
            ResetVisual();originalScale = visual.localScale;captured = true;
            running = StartCoroutine(Animate(Mathf.Clamp(strength, 0, .5f), Mathf.Clamp(duration, .05f, 2)));
        }

        IEnumerator Animate(float strength, float duration)
        {
            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                if (!visual) break;
                visual.localScale = originalScale * (1 + Mathf.Sin(elapsed / duration * Mathf.PI) * strength);
                yield return null;
            }
            if (visual && captured) visual.localScale = originalScale;
            running = null;captured = false;
        }

        void ResetVisual()
        {
            if (running != null) StopCoroutine(running);
            if (visual && captured) visual.localScale = originalScale;
            running = null;captured = false;
        }

        void OnDisable() => ResetVisual();
    }
}
