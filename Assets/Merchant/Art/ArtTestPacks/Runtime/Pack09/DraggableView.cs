using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class DraggableView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public string viewId = "sample";
        public string displayName = "Object";
        public bool allowDrag = true;
        public Image artwork, shadow;
        public Sprite front, back;
        public ObjectWorkbench workbench;
        public FeedbackPlayer feedback;
        [Range(0, 20)] public float dragTilt = 7;
        public bool reducedMotion;
        public RectTransform Rect => (RectTransform)transform;
        public bool IsDragging { get; private set; }
        public bool IsPending { get; private set; }
        Transform source; Vector2 sourcePosition, offset; int sourceSibling;
        Quaternion sourceRotation; Vector3 sourceScale; CanvasGroup group;
        int requestId; Coroutine settling; bool flipped;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging || IsPending || !workbench) return;
            workbench.Select(this);
            if (e.button == PointerEventData.InputButton.Right) workbench.InspectSelected();
        }
        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !allowDrag || IsPending || !workbench || !workbench.TryCapture(this)) return;
            if (settling != null) { StopCoroutine(settling); settling = null; Rect.localScale = sourceScale; }
            source = transform.parent; sourcePosition = Rect.anchoredPosition; sourceSibling = transform.GetSiblingIndex();
            sourceRotation = transform.localRotation; sourceScale = transform.localScale;
            group = GetComponent<CanvasGroup>(); IsDragging = true;
            transform.SetParent(workbench.dragLayer, true); transform.SetAsLastSibling();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(workbench.dragLayer, e.position, e.pressEventCamera, out var point);
            offset = Rect.anchoredPosition - point;
            group.blocksRaycasts = false;
            if (shadow) shadow.rectTransform.anchoredPosition = new Vector2(12, -16);
            if (feedback) feedback.Pickup();
            workbench.Highlight(this, true); workbench.Select(this);
            workbench.signals.Emit("object.pickup/" + viewId);
        }
        public void OnDrag(PointerEventData e)
        {
            if (!IsDragging) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(workbench.dragLayer, e.position, e.pressEventCamera, out var point);
            Rect.anchoredPosition = point + offset;
            transform.localRotation = sourceRotation * Quaternion.Euler(0, 0, reducedMotion ? 0 : Mathf.Clamp(e.delta.x, -dragTilt, dragTilt));
        }
        public void OnEndDrag(PointerEventData e)
        {
            if (!IsDragging) return;
            IsDragging = false; group.blocksRaycasts = true;
            workbench.Highlight(this, false);
            DropZoneView zone = workbench.ZoneAt(e.position, e.pressEventCamera, this);
            if (!zone) { Cancel(); if (feedback) feedback.PlayFailure(); return; }
            IsPending = true; requestId = workbench.NextRequestId();
            workbench.RequestDrop(this, zone, requestId);
        }
        public bool Resolve(int id, DropZoneView target, bool accepted)
        {
            if (!IsPending || requestId != id) return false;
            IsPending = false;
            if (!accepted || !target || !target.CanReceive(this)) { Cancel(); if (feedback) feedback.PlayFailure(); return true; }
            Vector3 dropWorld = Rect.position;
            transform.SetParent(target.content, false);
            if (target.singleItem) Rect.anchoredPosition = Vector2.zero;
            else {
                // Keep the drop point within the visible surface, accounting for object size.
                Vector3 local = target.content.InverseTransformPoint(dropWorld);
                Rect.anchoredPosition = new Vector2(Mathf.Clamp(local.x, target.content.rect.xMin + Rect.rect.width / 2, target.content.rect.xMax - Rect.rect.width / 2), Mathf.Clamp(local.y, target.content.rect.yMin + Rect.rect.height / 2, target.content.rect.yMax - Rect.rect.height / 2));
            }
            transform.localRotation = sourceRotation;
            source = null; RestoreShadow(); workbench.Release(this);
            workbench.signals.Emit("object.drop.accepted/" + viewId + "/" + target.zoneId);
            if (!reducedMotion) settling = StartCoroutine(Settle());
            return true;
        }
        IEnumerator Settle()
        {
            float t = 0;
            while (t < .24f) { t += Time.unscaledDeltaTime; transform.localScale = sourceScale * (1 + .09f * Mathf.Sin(t / .24f * Mathf.PI) * Mathf.Exp(-t * 8)); yield return null; }
            transform.localScale = sourceScale; settling = null;
        }
        public void Cancel()
        {
            bool active = IsDragging || IsPending || source;
            IsDragging = false; IsPending = false; requestId = -1;
            if (settling != null) StopCoroutine(settling); settling = null;
            if (source) { transform.SetParent(source, false); Rect.anchoredPosition = sourcePosition; transform.SetSiblingIndex(sourceSibling); transform.localRotation = sourceRotation; transform.localScale = sourceScale; }
            source = null; if (group) group.blocksRaycasts = true; RestoreShadow();
            if (workbench) { workbench.Highlight(this, false); workbench.Release(this); if (active) workbench.signals.Emit("object.drop.cancelled/" + viewId); }
        }
        void RestoreShadow() { if (shadow) shadow.rectTransform.anchoredPosition = new Vector2(4, -5); }
        public void Flip() { if (!back || IsDragging || IsPending) return; flipped = !flipped; artwork.sprite = flipped ? back : front; workbench?.signals.Emit("object.flipped/" + viewId); }
        public void Rotate(float degrees) { if (!IsDragging && !IsPending) transform.Rotate(0, 0, degrees); }
        void OnDisable() { if (IsDragging || IsPending) Cancel(); }
    }
}
