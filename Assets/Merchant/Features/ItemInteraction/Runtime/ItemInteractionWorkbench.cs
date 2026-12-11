using System;
using System.Collections.Generic;
using Merchant.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.ItemInteraction
{
    public sealed class ItemInteractionWorkbench : MonoBehaviour, IDomainEventSource
    {
        public Canvas canvas;
        public RectTransform counterArea;
        public ItemInteractionView[] items;
        public RectTransform[] slots;
        public Text status, eventLog;
        public GameObject inspectionPanel;
        public RectTransform inspectionClose;
        public Image inspectionImage;
        public Text inspectionTitle, inspectionDescription;
        public InteractionState State { get; private set; }
        public string SelectedId { get; private set; }
        public bool InspectionOpen => inspectionPanel && inspectionPanel.activeSelf;
        public event Action<DomainEvent> Published;
        readonly Dictionary<string, Vector2> counterPositions = new Dictionary<string, Vector2>();
        ItemInteractionView pressed;
        Vector2 pressScreen, pressOffset;
        bool dragging;
        const float DragThreshold = 10f;

        void Start()
        {
            if (!canvas || !counterArea || slots == null || slots.Length == 0 || items == null ||
                !inspectionPanel || !inspectionClose || !inspectionImage || !inspectionTitle || !inspectionDescription) {
                Debug.LogError("Item workbench references are incomplete", this); enabled = false; return;
            }
            State = new InteractionState(slots.Length, name);
            foreach (var item in items) {
                if (!item || !State.Register(item.instanceId, item.definitionId).Success) {
                    Debug.LogError("Item workbench contains missing or duplicate item identities", this); enabled = false; return;
                }
                counterPositions.Add(item.instanceId, item.Rect.anchoredPosition);
            }
            State.Changed += RefreshViews; State.Published += Relay;
            inspectionPanel.SetActive(false); RefreshViews(); SetStatus("Click to inspect. Drag to a drawer or counter. Esc cancels.");
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) CancelInteraction();
            var mouse = Mouse.current; if (mouse == null || State == null) return;
            var position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame) PointerDown(position);
            if (mouse.leftButton.isPressed) PointerMove(position);
            if (mouse.leftButton.wasReleasedThisFrame) PointerUp(position);
        }
        public void PointerDown(Vector2 screen)
        {
            if (State == null) return;
            if (InspectionOpen) { if (Contains(inspectionClose, screen)) CloseInspection(); return; }
            if (State.DraggingId != null) return;
            pressed = null;
            foreach (var item in items) if (Contains(item.Rect, screen) && (!pressed || item.transform.GetSiblingIndex() > pressed.transform.GetSiblingIndex())) pressed = item;
            if (!pressed) return;
            SelectedId = pressed.instanceId; pressScreen = screen; dragging = false;
            pressOffset = pressed.Rect.anchoredPosition - CanvasPoint(screen);
        }
        public void PointerMove(Vector2 screen)
        {
            if (!pressed || InspectionOpen) return;
            if (!dragging && Vector2.Distance(screen, pressScreen) >= DragThreshold) {
                var result = State.BeginDrag(pressed.instanceId);
                if (!result.Success) { SetStatus(result.Code); pressed = null; return; }
                dragging = true; pressed.transform.SetAsLastSibling();
            }
            if (dragging) pressed.Rect.anchoredPosition = CanvasPoint(screen) + pressOffset;
        }
        public void PointerUp(Vector2 screen)
        {
            if (!pressed) return;
            var item = pressed; var wasDragging = dragging; pressed = null; dragging = false;
            if (!wasDragging) { InspectItem(item.instanceId); return; }
            OperationResult result;
            for (int i = 0; i < slots.Length; i++) if (Contains(slots[i], screen)) {
                result = State.DropInSlot(i); SetStatus(result.Success ? "Stored in drawer " + (i + 1) : "Returned: " + result.Code); return;
            }
            if (Contains(counterArea, screen)) {
                var next = ClampToCounter(CanvasPoint(screen) + pressOffset, item.Rect.sizeDelta);
                counterPositions[item.instanceId] = next;
                result = State.DropOnCounter(); SetStatus(result.Success ? "Placed on counter" : result.Code);
            } else { State.Cancel(); SetStatus("Invalid drop: returned to original location"); }
        }
        public OperationResult InspectItem(string id)
        {
            var result = State.Inspect(id); if (!result.Success) { SetStatus(result.Code); return result; }
            var item = FindView(id); SelectedId = id;
            inspectionImage.sprite = item.icon.sprite; inspectionImage.color = item.icon.color;
            inspectionTitle.text = item.displayName;
            inspectionDescription.text = item.description + "\n\nDefinition: " + item.definitionId + "\nInstance: " + item.instanceId;
            inspectionPanel.SetActive(true); inspectionPanel.transform.SetAsLastSibling();
            SetStatus("Inspecting " + item.displayName + " — close or Esc to return"); return result;
        }
        public void CloseInspection() { inspectionPanel.SetActive(false); }
        public void CancelInteraction()
        {
            pressed = null; dragging = false;
            if (State != null && State.DraggingId != null) { State.Cancel(); SetStatus("Cancelled: original location restored"); }
            if (InspectionOpen) CloseInspection();
        }
        void OnDisable() { CancelInteraction(); }
        void OnApplicationFocus(bool focused) { if (!focused) CancelInteraction(); }
        void OnDestroy() { if (State != null) { State.Changed -= RefreshViews; State.Published -= Relay; } }
        bool Contains(RectTransform rect, Vector2 screen) => rect && RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null);
        Vector2 CanvasPoint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screen, null, out var point); return point;
        }
        Vector2 ClampToCounter(Vector2 point, Vector2 size)
        {
            var center = counterArea.anchoredPosition; var half = counterArea.rect.size / 2 - size / 2;
            return new Vector2(Mathf.Clamp(point.x, center.x - half.x, center.x + half.x), Mathf.Clamp(point.y, center.y - half.y, center.y + half.y));
        }
        ItemInteractionView FindView(string id) { foreach (var item in items) if (item.instanceId == id) return item; return null; }
        void RefreshViews()
        {
            foreach (var item in items) {
                if (!item || !State.TryGet(item.instanceId, out var state)) continue;
                if (state.Location == ItemLocation.Slot) item.Rect.position = slots[state.Slot].position;
                else if (state.Location == ItemLocation.Counter) item.Rect.anchoredPosition = counterPositions[item.instanceId];
            }
        }
        void Relay(DomainEvent message)
        {
            if (eventLog) eventLog.text = "Last event: " + message.Name;
            Published?.Invoke(message);
        }
        void SetStatus(string value) { if (status) status.text = value; }
    }
}
