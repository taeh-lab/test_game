using UnityEngine;
using UnityEngine.UI;

namespace StarterKit.Features.Overlays
{
    // Content-agnostic window host. Content/data lifetime belongs to its own systems.
    public sealed class OpenableOverlay : MonoBehaviour
    {
        public Button closeButton;
        public RectTransform frame;
        public RectTransform contentRoot;
        public Text title;
        public bool bringToFront = true;
        Button boundClose;
        public bool IsOpen => gameObject.activeSelf;

        public void Open()
        {
            BindClose();
            gameObject.SetActive(true);
            if (bringToFront) transform.SetAsLastSibling();
        }
        public void Close()
        {
            UnbindClose();
            gameObject.SetActive(false);
        }
        void BindClose()
        {
            if (boundClose == closeButton) return;
            UnbindClose(); boundClose = closeButton;
            if (boundClose) boundClose.onClick.AddListener(Close);
        }
        void UnbindClose()
        {
            if (boundClose) boundClose.onClick.RemoveListener(Close);
            boundClose = null;
        }
        void OnEnable() { BindClose(); }
        void OnDisable() { UnbindClose(); }
        void OnDestroy() { UnbindClose(); }
    }
}
