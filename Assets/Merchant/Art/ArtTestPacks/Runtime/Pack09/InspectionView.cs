using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class InspectionView : MonoBehaviour
    {
        public GameObject panel;
        public Image artwork, magnified;
        public RectTransform lens, viewport;
        public Text title;
        public PresentationSignal signals;
        [Range(1, 4)] public float zoom = 1;
        public bool IsOpen => panel && panel.activeSelf;
        public void Open(DraggableView item)
        {
            if (!item || !panel) return;
            artwork.sprite = item.artwork.sprite; magnified.sprite = artwork.sprite;
            title.text = item.displayName + " / WHEEL: ZOOM / ESC: CLOSE";
            zoom = 1; artwork.rectTransform.localScale = Vector3.one; panel.SetActive(true);
            signals.Emit("inspection.opened/" + item.viewId);
        }
        public void Close() { if (!IsOpen) return; panel.SetActive(false); signals.Emit("inspection.closed"); }
        void Update()
        {
            if (!IsOpen || Mouse.current == null) return;
            zoom = Mathf.Clamp(zoom + Mouse.current.scroll.ReadValue().y * .0015f, 1, 3);
            artwork.rectTransform.localScale = Vector3.one * zoom;
            var canvas = viewport.GetComponentInParent<Canvas>(); Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, Mouse.current.position.ReadValue(), cam, out var p);
            p.x = Mathf.Clamp(p.x, viewport.rect.xMin + 75, viewport.rect.xMax - 75); p.y = Mathf.Clamp(p.y, viewport.rect.yMin + 75, viewport.rect.yMax - 75);
            lens.anchoredPosition = p;
            magnified.rectTransform.sizeDelta = artwork.rectTransform.sizeDelta * zoom * 2;
            magnified.rectTransform.anchoredPosition = -p * 2;
        }
    }
}
