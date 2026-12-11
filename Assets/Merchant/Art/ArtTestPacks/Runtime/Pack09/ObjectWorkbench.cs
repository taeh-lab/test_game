using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.ArtTestPacks
{
    public class ObjectWorkbench : MonoBehaviour
    {
        public RectTransform dragLayer;
        public DropZoneView[] zones;
        public InspectionView inspection;
        public DocumentView document;
        public PresentationSignal signals;
        public Text status;
        public DropZoneView combinationA, combinationB;
        public DrawerView drawer;
        public bool demoAutoResolve = true, demoRejectNext;
        public DraggableView Selected { get; private set; }
        public event Action<int, DraggableView, DropZoneView> DropRequested;
        public event Action<string, DraggableView> ToolRequested;
        public event Action<DraggableView, DraggableView> CombinationRequested;
        DraggableView captured; int sequence;
        public int NextRequestId() { return ++sequence; }
        public bool TryCapture(DraggableView item) { if (captured || (inspection && inspection.IsOpen) || (document && document.IsOpen)) return false; captured = item; return true; }
        public void Release(DraggableView item) { if (captured == item) captured = null; }
        public void Select(DraggableView item) { Selected = item; if (status) status.text = item.displayName + " / SELECTED"; signals.Emit("object.selected/" + item.viewId); }
        public void Highlight(DraggableView item, bool enabled) { foreach (var z in zones) if (z) z.Highlight(enabled && z.CanReceive(item)); }
        public DropZoneView ZoneAt(Vector2 screen, Camera camera, DraggableView item)
        {
            for (int i = zones.Length - 1; i >= 0; i--) {
                var z = zones[i]; if (drawer && !drawer.isOpen && z && z.transform.IsChildOf(drawer.tray)) continue;
                if (z && z.isActiveAndEnabled && z.CanReceive(item) && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)z.transform, screen, camera)) return z;
            }
            return null;
        }
        public void RequestDrop(DraggableView item, DropZoneView zone, int id)
        {
            if (status) status.text = "DROP REQUEST / " + zone.zoneId;
            signals.Emit("object.drop.requested/" + item.viewId + "/" + zone.zoneId);
            DropRequested?.Invoke(id, item, zone);
            if (demoAutoResolve) { bool accepted = !demoRejectNext; demoRejectNext = false; ResolveDrop(id, item, zone, accepted); }
        }
        public bool ResolveDrop(int id, DraggableView item, DropZoneView zone, bool accepted) { return item && item.Resolve(id, zone, accepted); }
        public void InspectSelected() { if (Selected && !captured && inspection && (!document || !document.IsOpen)) inspection.Open(Selected); }
        public void FlipSelected() { if (Selected && !captured) Selected.Flip(); }
        public void RotateSelected() { if (Selected && !captured && (!inspection || !inspection.IsOpen) && (!document || !document.IsOpen)) Selected.Rotate(15); }
        public void RequestTool(string tool)
        {
            if (!Selected || captured) return;
            ToolRequested?.Invoke(tool, Selected); signals.Emit("tool.requested/" + tool + "/" + Selected.viewId);
            if (demoAutoResolve) PresentResult(true);
        }
        static DraggableView ItemIn(DropZoneView zone) { return zone && zone.content ? zone.content.GetComponentInChildren<DraggableView>() : null; }
        public void RequestCombination()
        {
            if (captured) return;
            var a = ItemIn(combinationA); var b = ItemIn(combinationB);
            if (!a || !b) { if (status) status.text = "PLACE AN OBJECT IN BOTH A AND B"; return; }
            CombinationRequested?.Invoke(a, b); signals.Emit("combination.requested/" + a.viewId + "/" + b.viewId);
            if (demoAutoResolve) { if (a.feedback) a.feedback.PlaySuccess(); if (b.feedback) b.feedback.PlaySuccess(); if (status) status.text = "DEMO COMBINATION / NO ITEMS CONSUMED"; }
        }
        public void PresentResult(bool success) { if (Selected && Selected.feedback) { if (success) Selected.feedback.PlaySuccess(); else Selected.feedback.PlayFailure(); } if (status) status.text = success ? "DEMO / SUCCESS" : "DEMO / REJECTED"; }
        public void RejectNext() { demoRejectNext = true; if (status) status.text = "NEXT DROP WILL BE REJECTED"; }
        public void ToggleDocument() { if (captured || (inspection && inspection.IsOpen)) return; if (document) document.Toggle(); }
        public void ToggleDrawer() { if (!captured && drawer) drawer.Toggle(); }
        void Update()
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) {
                if (captured) captured.Cancel();
                else if (inspection && inspection.IsOpen) inspection.Close();
                else if (document && document.IsOpen) document.Close();
            }
            if (Keyboard.current.rKey.wasPressedThisFrame) RotateSelected();
            if (Keyboard.current.fKey.wasPressedThisFrame) FlipSelected();
        }
        void OnDisable() { if (captured) captured.Cancel(); if (inspection) inspection.Close(); if (document) document.Close(); }
    }
}
