using UnityEngine;

namespace Merchant.ArtTestPacks
{
    public class DrawerView : MonoBehaviour
    {
        public RectTransform tray;
        public CanvasGroup visibility;
        public bool isOpen = true, reducedMotion;
        public float duration = .25f, slideDistance = 100;
        Vector2 home; float amount = 1;
        void Awake() { home = tray.anchoredPosition; amount = isOpen ? 1 : 0; }
        public void Toggle() { isOpen = !isOpen; }
        void Update()
        {
            amount = Mathf.MoveTowards(amount, isOpen ? 1 : 0, Time.unscaledDeltaTime / Mathf.Max(.01f, duration));
            tray.anchoredPosition = home - Vector2.up * (reducedMotion ? 0 : (1 - Mathf.SmoothStep(0, 1, amount)) * slideDistance);
            visibility.alpha = amount; visibility.blocksRaycasts = isOpen && amount > .99f; visibility.interactable = visibility.blocksRaycasts;
        }
        void OnDisable() { if (tray) tray.anchoredPosition = home; }
    }
}
