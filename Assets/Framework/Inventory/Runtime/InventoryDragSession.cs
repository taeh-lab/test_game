using StarterKit.Features.Inventory.Placement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StarterKit.Features.Inventory.UI
{
    // Explicitly injected interaction scope, shared by related widgets. No global singleton.
    public sealed class InventoryDragSession : MonoBehaviour
    {
        public RectTransform dragRoot;
        public InventoryWidget Origin { get; private set; }
        public bool Active => Origin != null;
        string key;
        long sourceVersion;
        int pointerId, offsetX, offsetY;
        bool rotate;
        GridPlacement placement;
        RectTransform ghost;
        Image ghostIcon;
        Text ghostLabel;
        InventoryWidget previewTarget;
        int previewSlot;

        public void Begin(InventoryWidget origin, int slot, PointerEventData e)
        {
            Cancel();
            if (origin.Data == null || origin.Commands == null || !origin.Data.TryGetAt(slot % origin.Data.Layout.Columns, slot / origin.Data.Layout.Columns, out placement)) return;
            if (placement.Pinned) { origin.Report("Unpin before moving."); return; }
            Origin = origin; key = placement.Key; pointerId = e.pointerId; sourceVersion = origin.Data.Version;
            offsetX = slot % origin.Data.Layout.Columns - placement.X; offsetY = slot / origin.Data.Layout.Columns - placement.Y;
            origin.Select(key);
            if (!dragRoot) dragRoot = (RectTransform)transform;
            ghost = InventoryWidget.Box("Drag Ghost", dragRoot, Vector2.zero, origin.FootprintSize(placement.Width, placement.Height), origin.Visual(key).Color * new Color(1, 1, 1, .75f), false);
            ghost.pivot = new Vector2(0, 1); ghost.SetAsLastSibling();
            var visual = origin.Visual(key);
            if (visual.Icon)
            {
                ghostIcon = InventoryWidget.Box("Icon", ghost, Vector2.zero, ghost.sizeDelta, Color.white, false).GetComponent<Image>();
                ghostIcon.sprite = visual.Icon; ghostIcon.preserveAspect = true;
            }
            ghostLabel = InventoryWidget.Label("Label", ghost, visual.Label, Vector2.zero, ghost.sizeDelta, 14);
            UpdateGhostShape();
            MovePointer(e);
        }
        public void MovePointer(PointerEventData e)
        {
            if (!Active || e.pointerId != pointerId || !ghost) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(dragRoot, e.position, e.pressEventCamera, out var local))
                ghost.anchoredPosition = local - new Vector2(offsetX * Origin.Pitch + Origin.style.cellSize / 2, -offsetY * Origin.Pitch - Origin.style.cellSize / 2);
        }
        public void Preview(InventoryWidget target, int slot)
        {
            if (!Active || target.Data == null || target.Commands == null) return;
            if (previewTarget) previewTarget.ClearPreview();
            previewTarget = target; previewSlot = slot;
            int x = slot % target.Data.Layout.Columns - offsetX, y = slot / target.Data.Layout.Columns - offsetY;
            var result = Origin.Commands.PreviewTransfer(key, target.Commands, x, y, sourceVersion, target.Data.Version, rotate);
            target.ShowPreview(x, y, rotate ? placement.Height : placement.Width, rotate ? placement.Width : placement.Height, result == InventoryResult.Ok);
        }
        public void Drop(InventoryWidget target, int slot, int id)
        {
            if (!Active || id != pointerId || target.Data == null || target.Commands == null) return;
            int x = slot % target.Data.Layout.Columns - offsetX, y = slot / target.Data.Layout.Columns - offsetY;
            var result = Origin.Commands.Transfer(key, target.Commands, x, y, sourceVersion, target.Data.Version, rotate);
            target.Report("Drop: " + result); Cancel();
        }
        public void End(int id) { if (id == pointerId) Cancel(); }
        public void Cancel()
        {
            if (previewTarget) previewTarget.ClearPreview();
            if (ghost) InventoryWidget.RemoveGenerated(ghost.gameObject);
            Origin = null; ghost = null; ghostIcon = null; ghostLabel = null; previewTarget = null; placement = null; key = null; rotate = false;
        }
        public void RotateHeld()
        {
            if (!Active || !placement.CanRotate) return;
            int oldX = offsetX, oldY = offsetY;
            if (!rotate) { offsetX = placement.Height - 1 - oldY; offsetY = oldX; }
            else { offsetX = oldY; offsetY = placement.Height - 1 - oldX; }
            rotate = !rotate; UpdateGhostShape();
            if (previewTarget) Preview(previewTarget, previewSlot);
        }
        void UpdateGhostShape()
        {
            if (!ghost) return;
            ghost.sizeDelta = Origin.FootprintSize(rotate ? placement.Height : placement.Width, rotate ? placement.Width : placement.Height);
            if (ghostLabel) ghostLabel.rectTransform.sizeDelta = ghost.sizeDelta;
            if (ghostIcon)
            {
                bool rotated = placement.Rotated ^ rotate;
                ghostIcon.rectTransform.sizeDelta = rotated ? new Vector2(ghost.sizeDelta.y, ghost.sizeDelta.x) : ghost.sizeDelta;
                ghostIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, rotated ? -90 : 0);
            }
        }
        void Update()
        {
            if (!Active) return;
            if (Origin.Data.Version != sourceVersion) { Origin.Report("Inventory changed. Drag cancelled."); Cancel(); return; }
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) { Cancel(); return; }
            if (keyboard.rKey.wasPressedThisFrame) RotateHeld();
        }
        void OnDisable() { Cancel(); }
        void OnApplicationFocus(bool focus) { if (!focus) Cancel(); }
    }
}
