using System;
using System.Collections.Generic;
using Merchant.Core;
using Merchant.Features.ItemInteraction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.Trading
{
    public sealed class TradeWorkbench : MonoBehaviour, IDomainEventSource
    {
        [Header("Configurable setup (empty keeps the original P4 scene)")]
        public TradeScenario scenario;
        public ItemInteractionView itemPrefab;
        public CustomerPresenter customerPresenter;
        public Canvas canvas;
        public RectTransform counterArea, offerArea;
        public RectTransform[] slots;
        public ItemInteractionView[] items;
        public TradeSample[] catalog;
        public int startingGold = 100;
        public Button nextButton, buyButton, sellButton, rejectButton;
        public Text goldLabel, visitorLabel, offerLabel, selectedLabel, statusLabel, eventLabel;
        public GameObject customerVisual, inspectionPanel;
        public SpriteRenderer customerCoat;
        public Image inspectionImage;
        public Text inspectionTitle, inspectionDescription;
        public RectTransform inspectionClose;
        public TradeSession Session { get; private set; }
        public string SelectedId { get; private set; }
        public event Action<DomainEvent> Published;
        readonly Dictionary<string, Vector2> positions = new Dictionary<string, Vector2>();
        ItemInteractionView pressed;
        Vector2 pressScreen, offset;
        bool dragging;
        bool InspectionOpen => inspectionPanel.activeSelf;

        void Start()
        {
            if (scenario) {
                try { ConfigureScenario(); }
                catch (Exception e) { Debug.LogError("Trade configuration: " + e.Message, this); enabled = false; return; }
            }
            if (!canvas || !counterArea || !offerArea || slots == null || slots.Length == 0 || items == null ||
                catalog == null || items.Length != catalog.Length || !nextButton || !buyButton || !sellButton ||
                !rejectButton || !inspectionPanel || !inspectionImage || !inspectionClose || !inspectionTitle || !inspectionDescription) {
                Debug.LogError("Trade workbench references are incomplete", this); enabled = false; return;
            }
            try {
                Session = scenario ? new TradeSession(catalog, scenario.CreateVisits(), startingGold, slots.Length, name)
                    : new TradeSession(catalog, startingGold, slots.Length, name);
                foreach (var item in items) {
                    if (!item || !item.icon || !item.label || !Array.Exists(catalog, s => s.instanceId == item.instanceId && s.definitionId == item.definitionId))
                        throw new ArgumentException("Trade view/catalog identity mismatch");
                    positions.Add(item.instanceId, item.Rect.anchoredPosition);
                }
            } catch (Exception e) { Debug.LogError("Trade setup: " + e.Message, this); enabled = false; return; }
            Session.Changed += Refresh; Session.Published += Relay;
            nextButton.onClick.AddListener(Next); buyButton.onClick.AddListener(Buy);
            sellButton.onClick.AddListener(Sell); rejectButton.onClick.AddListener(Reject);
            inspectionPanel.SetActive(false); Refresh(); Notice("Call NEXT CUSTOMER to begin. Starting wallet: " + startingGold + " G.");
        }
        void ConfigureScenario()
        {
            var error = scenario.ConfigurationError(); if (error != null) throw new ArgumentException(error);
            if (!canvas || !counterArea || !itemPrefab || !itemPrefab.icon || !itemPrefab.label || !customerPresenter)
                throw new ArgumentException("Scenario requires canvas, counter, item prefab and customer presenter");
            if (items != null && items.Length > 0) throw new ArgumentException("Scenario creates its own views; serialized items must be empty");
            catalog = scenario.CreateCatalog(); startingGold = scenario.startingGold;
            var size = itemPrefab.Rect.sizeDelta;
            if (size.x <= 0 || size.y <= 0) throw new ArgumentException("Item prefab size must be positive");
            int columns = Mathf.Min(scenario.stock.Length, Mathf.FloorToInt(counterArea.rect.width / (size.x + 10)));
            int rows = Mathf.CeilToInt((float)scenario.stock.Length / Mathf.Max(1, columns));
            if (columns < 1 || rows * (size.y + 10) > counterArea.rect.height) throw new ArgumentException("Stock views do not fit the counter; enlarge it or reduce stock");
            items = new ItemInteractionView[scenario.stock.Length];
            for (int i = 0; i < items.Length; i++) {
                var entry = scenario.stock[i]; var product = entry.product;
                var view = Instantiate(itemPrefab, canvas.transform, false); view.name = "Goods / " + entry.instanceId;
                view.Configure(entry.instanceId, product.definitionId, product.displayName, product.description, product.icon);
                view.Rect.anchoredPosition = counterArea.anchoredPosition + new Vector2(
                    (i % columns - (columns - 1) / 2f) * (size.x + 10), ((rows - 1) / 2f - i / columns) * (size.y + 10));
                view.gameObject.SetActive(true); items[i] = view;
            }
        }
        void OnDestroy()
        {
            if (Session != null) { Session.Changed -= Refresh; Session.Published -= Relay; }
            if (nextButton) nextButton.onClick.RemoveListener(Next); if (buyButton) buyButton.onClick.RemoveListener(Buy);
            if (sellButton) sellButton.onClick.RemoveListener(Sell); if (rejectButton) rejectButton.onClick.RemoveListener(Reject);
        }
        void Update()
        {
            if (Session == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CancelInteraction();
            var mouse = Mouse.current; if (mouse == null) return;
            var p = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame) PointerDown(p);
            if (mouse.leftButton.isPressed) PointerMove(p);
            if (mouse.leftButton.wasReleasedThisFrame) PointerUp(p);
        }
        void PointerDown(Vector2 p)
        {
            if (InspectionOpen) { if (Contains(inspectionClose, p)) { inspectionPanel.SetActive(false); Refresh(); } return; }
            if (Session.DraggingId != null) return;
            pressed = null;
            foreach (var item in items) if (item.gameObject.activeInHierarchy && Contains(item.Rect, p) &&
                (!pressed || item.transform.GetSiblingIndex() > pressed.transform.GetSiblingIndex())) pressed = item;
            if (!pressed) return;
            SelectedId = pressed.instanceId; pressScreen = p; offset = pressed.Rect.anchoredPosition - Point(p); dragging = false; Refresh();
        }
        void PointerMove(Vector2 p)
        {
            if (!pressed || InspectionOpen) return;
            if (!dragging && Vector2.Distance(p, pressScreen) >= 10) {
                var r = Session.BeginDrag(pressed.instanceId);
                if (!r.Success) { pressed = null; Show(r); return; }
                dragging = true; pressed.transform.SetAsLastSibling(); Refresh();
            }
            if (dragging) pressed.Rect.anchoredPosition = Point(p) + offset;
        }
        void PointerUp(Vector2 p)
        {
            if (!pressed) return;
            var item = pressed; var moved = dragging; pressed = null; dragging = false;
            if (!moved) { Inspect(item); return; }
            for (int i = 0; i < slots.Length; i++) if (Contains(slots[i], p)) { Show(Session.DropInSlot(i), "Stored in drawer " + (i + 1)); return; }
            if (Contains(counterArea, p)) {
                var half = counterArea.rect.size / 2 - item.Rect.sizeDelta / 2;
                var c = counterArea.anchoredPosition; var target = Point(p) + offset;
                positions[item.instanceId] = new Vector2(Mathf.Clamp(target.x, c.x - half.x, c.x + half.x), Mathf.Clamp(target.y, c.y - half.y, c.y + half.y));
                Show(Session.DropOnCounter(), "On counter. Click to select for sale.");
            } else { Session.CancelDrag(); Notice("Invalid drop: original position restored."); }
        }
        void Inspect(ItemInteractionView item)
        {
            var r = Session.Inspect(item.instanceId); if (!r.Success) { Show(r); return; }
            inspectionImage.sprite = item.icon.sprite; inspectionImage.color = item.icon.color;
            inspectionTitle.text = item.displayName;
            inspectionDescription.text = item.description + "\n\nOwner: " + Session.OwnerOf(item.instanceId) +
                "\nBuy: " + Session.PurchasePrice(item.instanceId) + " G / Sell: " + Session.SalePrice(item.instanceId) + " G\nInspection does not appraise the item.";
            inspectionPanel.SetActive(true); inspectionPanel.transform.SetAsLastSibling(); Refresh();
        }
        public void Next() { if (!Ready()) return; SelectedId = null; Show(Session.CallNext(), "Customer arrived. Inspect the offer or choose an action."); }
        public void Buy() { if (!Ready()) return; var id = Session.OfferedId; var r = Session.Buy(Session.VisitId); if (r.Success) SelectedId = id; Refresh(); Show(r, "Purchased. You can now move and store this item. Call next customer."); }
        public void Sell() { if (!Ready()) return; var r = Session.Sell(Session.VisitId, SelectedId); if (r.Success) SelectedId = null; Refresh(); Show(r, "Sold. Gold received once; customer departed."); }
        public void Reject() { if (!Ready()) return; var r = Session.Reject(Session.VisitId); if (r.Success && Session.OwnerOf(SelectedId) != GoodsOwner.Player) SelectedId = null; Refresh(); Show(r, "Customer departed. Gold and owned goods unchanged."); }
        bool Ready() => Session != null && !InspectionOpen && Session.DraggingId == null;
        public void CancelInteraction()
        {
            pressed = null; dragging = false;
            if (Session != null && Session.DraggingId != null) { Session.CancelDrag(); Notice("Cancelled: original position restored."); }
            if (inspectionPanel) inspectionPanel.SetActive(false);
            if (Session != null) Refresh();
        }
        void OnEnable() { if (Session != null) Refresh(); }
        void OnDisable() { CancelInteraction(); if (customerPresenter) customerPresenter.Hide(); }
        void OnApplicationFocus(bool focused) { if (!focused) CancelInteraction(); }
        void Refresh()
        {
            foreach (var item in items) {
                bool visible = Session.IsVisible(item.instanceId); item.gameObject.SetActive(visible); if (!visible) continue;
                var owner = Session.OwnerOf(item.instanceId);
                item.label.text = item.displayName + (owner == GoodsOwner.Visitor ? "\nVISITOR" : "\nOWNED");
                if (owner == GoodsOwner.Visitor) item.Rect.anchoredPosition = offerArea.anchoredPosition;
                else if (Session.TryGetLocation(item.instanceId, out var s)) {
                    if (s.Location == ItemLocation.Slot) item.Rect.position = slots[s.Slot].position;
                    else if (s.Location == ItemLocation.Counter) item.Rect.anchoredPosition = positions[item.instanceId];
                }
            }
            bool idle = !InspectionOpen && Session.DraggingId == null;
            nextButton.interactable = idle && Session.CanCallNext;
            buyButton.interactable = idle && Session.Visitor == VisitKind.Seller && Session.Gold >= Session.PurchasePrice(Session.OfferedId);
            bool owned = Session.OwnerOf(SelectedId) == GoodsOwner.Player;
            bool onCounter = Session.TryGetLocation(SelectedId, out var selected) && selected.Location == ItemLocation.Counter;
            sellButton.interactable = idle && Session.Visitor == VisitKind.Buyer && owned && onCounter && Session.Accepts(SelectedId);
            rejectButton.interactable = idle && Session.Visitor != VisitKind.None;
            if (goldLabel) goldLabel.text = "GOLD  " + Session.Gold + " G";
            if (visitorLabel) visitorLabel.text = Session.Visitor == VisitKind.None ? (Session.CanCallNext ? "NO CUSTOMER" : "DEMO COMPLETE / Play again to reset") :
                "CUSTOMER " + Session.VisitId + " / " + Session.CustomerName;
            if (offerLabel) offerLabel.text = Session.Visitor == VisitKind.Seller ? "Offers " + Title(Session.OfferedId) + " for " + Session.PurchasePrice(Session.OfferedId) + " G" :
                Session.Visitor == VisitKind.Buyer ? "Wants: " + RequestedTitle() + ". Retrieve, click, close, then SELL." :
                scenario ? "Configured visits: " + scenario.visits.Length + " / fixed product prices" : "Fixed-price sample / 3 sellers + 3 buyers";
            if (selectedLabel) selectedLabel.text = "Selected: " + (SelectedId == null ? "none" : Title(SelectedId)) +
                (owned ? " / sale " + Session.SalePrice(SelectedId) + " G" + (onCounter ? "" : " / retrieve first") : "");
            if (scenario && customerPresenter) customerPresenter.Present(Session.Visitor == VisitKind.None ? null : scenario.visits[Session.VisitId - 1].customer);
            else {
                if (customerVisual) customerVisual.SetActive(Session.Visitor != VisitKind.None);
                if (customerCoat) customerCoat.color = Session.Visitor == VisitKind.Seller ? new Color(.38f,.52f,.40f) : new Color(.47f,.38f,.62f);
            }
        }
        string RequestedTitle()
        {
            if (string.IsNullOrEmpty(Session.AcceptedDefinitionId)) return "any owned item";
            foreach (var item in items) if (item.definitionId == Session.AcceptedDefinitionId) return item.displayName;
            return Session.AcceptedDefinitionId;
        }
        string Title(string id) { foreach (var i in items) if (i.instanceId == id) return i.displayName; return "none"; }
        void Relay(DomainEvent e) { if (eventLabel) eventLabel.text = "Last event: " + e.Name; Published?.Invoke(e); }
        void Show(OperationResult r, string success = "Done") { Notice(r.Success ? success : "Action refused: " + r.Code); }
        void Notice(string text) { if (statusLabel) statusLabel.text = text; }
        bool Contains(RectTransform rect, Vector2 p) => rect && RectTransformUtility.RectangleContainsScreenPoint(rect, p, null);
        Vector2 Point(Vector2 p) { RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, p, null, out var point); return point; }
    }
}
