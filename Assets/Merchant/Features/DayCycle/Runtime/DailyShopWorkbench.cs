using System;
using System.Collections.Generic;
using System.Linq;
using Merchant.Core;
using Merchant.Features.ItemInteraction;
using Merchant.Features.Trading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.DayCycle
{
    public sealed class DailyShopWorkbench : MonoBehaviour, IDomainEventSource
    {
        [Tooltip("P4 panel used as serialized UI references only; its controller stays disabled.")]
        public TradeWorkbench layout;
        public DailyRunSettings settings;
        public Button endDayButton, nextDayButton;
        public Text dayLabel, settlementText;
        public GameObject settlementPanel;
        public UnityEvent purchased = new UnityEvent(), sold = new UnityEvent(), daySettled = new UnityEvent();
        public DailyShopSession Session { get; private set; }
        public event Action<DomainEvent> Published;
        readonly Dictionary<string, ItemInteractionView> views = new Dictionary<string, ItemInteractionView>();
        readonly Dictionary<string, Vector2> positions = new Dictionary<string, Vector2>();
        ItemInteractionView pressed;
        string selected;
        Vector2 down, offset;
        bool dragging;
        bool Inspecting => layout.inspectionPanel.activeSelf;
        void Awake() { if (layout) layout.enabled = false; }
        void Start()
        {
            try {
                if (!layout || !layout.canvas || !layout.counterArea || !layout.offerArea || !layout.itemPrefab || !layout.customerPresenter ||
                    layout.slots == null || !endDayButton || !nextDayButton || !dayLabel || !settlementPanel || !settlementText)
                    throw new ArgumentException("Daily shop references are incomplete");
                var error = settings ? settings.ConfigurationError() : "Run Settings is missing";
                if (error != null) throw new ArgumentException(error);
                var size = layout.itemPrefab.Rect.sizeDelta;
                int cells = Mathf.FloorToInt(layout.counterArea.rect.width / (size.x + 10)) * Mathf.FloorToInt(layout.counterArea.rect.height / (size.y + 10));
                if (settings.maxOwnedItems + settings.dayTemplates.Max(t => t.stock.Length) > cells)
                    throw new ArgumentException("Counter must fit Max Owned Items + largest daily stock; enlarge counter or reduce the settings");
                Session = new DailyShopSession(settings, layout.slots.Length, name);
            } catch (Exception e) { Debug.LogError("Daily shop setup: " + e.Message, this); enabled = false; return; }
            Session.Changed += Refresh; Session.Published += Relay;
            layout.nextButton.onClick.AddListener(CallNext); layout.buyButton.onClick.AddListener(Buy);
            layout.sellButton.onClick.AddListener(Sell); layout.rejectButton.onClick.AddListener(Reject);
            endDayButton.onClick.AddListener(EndDay); nextDayButton.onClick.AddListener(NextDay);
            layout.inspectionPanel.SetActive(false); settlementPanel.SetActive(false);
            Refresh(); Notice("Day 1: trade, or END DAY when no customer is present. No save data is written.");
        }
        void OnDestroy()
        {
            if (Session != null) { Session.Changed -= Refresh; Session.Published -= Relay; }
            if (layout) {
                layout.nextButton.onClick.RemoveListener(CallNext); layout.buyButton.onClick.RemoveListener(Buy);
                layout.sellButton.onClick.RemoveListener(Sell); layout.rejectButton.onClick.RemoveListener(Reject);
            }
            if (endDayButton) endDayButton.onClick.RemoveListener(EndDay); if (nextDayButton) nextDayButton.onClick.RemoveListener(NextDay);
        }
        void Update()
        {
            if (Session == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Cancel();
            var m = Mouse.current; if (m == null || Session.Phase != DayPhase.Trading) return;
            var p = m.position.ReadValue();
            if (m.leftButton.wasPressedThisFrame) Down(p);
            if (m.leftButton.isPressed) Move(p);
            if (m.leftButton.wasReleasedThisFrame) Up(p);
        }
        void Down(Vector2 p)
        {
            if (Inspecting) { if (Contains(layout.inspectionClose, p)) { layout.inspectionPanel.SetActive(false); Refresh(); } return; }
            if (Session.DraggingId != null) return;
            pressed = null;
            foreach (var v in views.Values) if (v.gameObject.activeInHierarchy && Contains(v.Rect, p) &&
                (!pressed || v.transform.GetSiblingIndex() > pressed.transform.GetSiblingIndex())) pressed = v;
            if (!pressed) return;
            selected = pressed.instanceId; down = p; offset = pressed.Rect.anchoredPosition - Point(p); dragging = false; Refresh();
        }
        void Move(Vector2 p)
        {
            if (!pressed || Inspecting) return;
            if (!dragging && Vector2.Distance(p, down) >= 10) {
                var r = Session.BeginDrag(pressed.instanceId); if (!r.Success) { pressed = null; Show(r); return; }
                dragging = true; pressed.transform.SetAsLastSibling(); Refresh();
            }
            if (dragging) pressed.Rect.anchoredPosition = Point(p) + offset;
        }
        void Up(Vector2 p)
        {
            if (!pressed) return;
            var v = pressed; bool moved = dragging; pressed = null; dragging = false;
            if (!moved) { Inspect(v); return; }
            for (int i = 0; i < layout.slots.Length; i++) if (Contains(layout.slots[i], p)) { Show(Session.DropInSlot(i), "Stored in drawer " + (i + 1)); return; }
            if (Contains(layout.counterArea, p)) {
                var half = layout.counterArea.rect.size / 2 - v.Rect.sizeDelta / 2;
                var c = layout.counterArea.anchoredPosition; var target = Point(p) + offset;
                positions[v.instanceId] = new Vector2(Mathf.Clamp(target.x, c.x - half.x, c.x + half.x), Mathf.Clamp(target.y, c.y - half.y, c.y + half.y));
                Show(Session.DropOnCounter(), "On counter");
            } else { Session.CancelDrag(); Notice("Invalid drop: original location restored"); }
        }
        void Inspect(ItemInteractionView view)
        {
            var r = Session.Inspect(view.instanceId); if (!r.Success) { Show(r); return; }
            var item = Session.Find(view.instanceId);
            layout.inspectionImage.sprite = item.Icon; layout.inspectionImage.color = Color.white;
            layout.inspectionTitle.text = item.Title;
            layout.inspectionDescription.text = item.Description + "\n\nOwner: " + item.Owner + "\nBuy " + item.PurchasePrice + " G / Sell " + item.SalePrice + " G";
            layout.inspectionPanel.SetActive(true); layout.inspectionPanel.transform.SetAsLastSibling(); Refresh();
        }
        bool Ready => Session != null && Session.Phase == DayPhase.Trading && !Inspecting && Session.DraggingId == null;
        public void CallNext() { if (!Ready) return; selected = null; Show(Session.CallNext(), "Customer arrived"); }
        public void Buy()
        {
            if (!Ready) return; var id = Session.OfferedId; var r = Session.Buy(Session.Day, Session.VisitId);
            if (r.Success) selected = id; Refresh(); Show(r, "Purchased. Owned goods survive day changes.");
        }
        public void Sell() { if (!Ready) return; var r = Session.Sell(Session.Day, Session.VisitId, selected); if (r.Success) selected = null; Refresh(); Show(r, "Sold. Gold received once."); }
        public void Reject() { if (!Ready) return; var r = Session.Reject(Session.Day, Session.VisitId); if (Session.Find(selected)?.Owner != GoodsOwner.Player) selected = null; Refresh(); Show(r, "Customer departed"); }
        public void EndDay() { if (!Ready) return; Show(Session.EndDay(Session.Day), "Day settled once. Check the summary."); }
        public void NextDay()
        {
            if (Session == null || !Session.CanStartNextDay) return;
            selected = null; Show(Session.StartNextDay(Session.Day), "New day. Owned goods and drawer slots were retained.");
        }
        public void Cancel()
        {
            pressed = null; dragging = false;
            if (Session != null && Session.DraggingId != null) Session.CancelDrag();
            if (layout && layout.inspectionPanel) layout.inspectionPanel.SetActive(false);
            if (Session != null) Refresh();
        }
        void OnEnable() { if (Session != null) Refresh(); }
        void OnDisable() { Cancel(); if (layout && layout.customerPresenter) layout.customerPresenter.Hide(); }
        void OnApplicationFocus(bool focus) { if (!focus) Cancel(); }
        void SyncViews()
        {
            var current = new HashSet<string>(Session.Items.Select(i => i.Id), StringComparer.Ordinal);
            foreach (var id in views.Keys.Where(id => !current.Contains(id)).ToArray()) {
                views[id].gameObject.SetActive(false); Destroy(views[id].gameObject); views.Remove(id); positions.Remove(id);
            }
            foreach (var item in Session.Items) if (!views.ContainsKey(item.Id)) {
                var v = Instantiate(layout.itemPrefab, layout.canvas.transform, false); v.name = "Goods / " + item.Id;
                v.Configure(item.Id, item.DefinitionId, item.Title, item.Description, item.Icon);
                positions.Add(item.Id, FreeCounterPosition(v.Rect.sizeDelta)); views.Add(item.Id, v);
            }
        }
        Vector2 FreeCounterPosition(Vector2 size)
        {
            int columns = Mathf.Max(1, Mathf.FloorToInt(layout.counterArea.rect.width / (size.x + 10)));
            int rows = Mathf.Max(1, Mathf.FloorToInt(layout.counterArea.rect.height / (size.y + 10)));
            for (int y = 0; y < rows; y++) for (int x = 0; x < columns; x++) {
                var p = layout.counterArea.anchoredPosition + new Vector2((x - (columns - 1) / 2f) * (size.x + 10), ((rows - 1) / 2f - y) * (size.y + 10));
                if (!positions.Values.Any(other => Mathf.Abs(other.x - p.x) < size.x && Mathf.Abs(other.y - p.y) < size.y)) return p;
            }
            return layout.counterArea.anchoredPosition;
        }
        void Refresh()
        {
            SyncViews();
            foreach (var item in Session.Items) {
                var v = views[item.Id]; v.gameObject.SetActive(Session.Visible(item.Id)); if (!v.gameObject.activeSelf) continue;
                v.label.text = item.Title + (item.Owner == GoodsOwner.Player ? "\nOWNED" : "\nVISITOR");
                if (item.Owner == GoodsOwner.Visitor) v.Rect.anchoredPosition = layout.offerArea.anchoredPosition;
                else if (Session.TryGetLocation(item.Id, out var s)) {
                    if (s.Location == ItemLocation.Slot) v.Rect.position = layout.slots[s.Slot].position;
                    else if (s.Location == ItemLocation.Counter) v.Rect.anchoredPosition = positions[item.Id];
                }
            }
            bool idle = Ready; var chosen = Session.Find(selected); var offered = Session.Find(Session.OfferedId);
            layout.nextButton.interactable = idle && Session.CanCallNext;
            layout.buyButton.interactable = idle && offered != null && Session.Gold >= offered.PurchasePrice && Session.OwnedCount < Session.MaxOwned;
            layout.sellButton.interactable = idle && chosen?.Owner == GoodsOwner.Player && Session.Accepts(selected) &&
                Session.TryGetLocation(selected, out var loc) && loc.Location == ItemLocation.Counter;
            layout.rejectButton.interactable = idle && Session.Visitor != VisitKind.None;
            endDayButton.interactable = idle && Session.CanEndDay; nextDayButton.interactable = Session.CanStartNextDay;
            dayLabel.text = "DAY " + Session.Day + " / " + Session.Phase + " / living cost " + Session.LivingCost + " G";
            layout.goldLabel.text = "GOLD " + Session.Gold + " G";
            layout.visitorLabel.text = Session.CurrentCustomer ? Session.CurrentCustomer.displayName + " / " + Session.VisitId + " of " + Session.VisitCount : "NO CUSTOMER";
            layout.offerLabel.text = offered != null ? "Offers " + offered.Title + " for " + offered.PurchasePrice + " G" :
                Session.Visitor == VisitKind.Buyer ? "Select an owned item on the counter, inspect / close, then SELL." : "Owned " + Session.OwnedCount + "/" + Session.MaxOwned + ". Call a customer or end the day.";
            layout.selectedLabel.text = "Selected: " + (chosen == null ? "none" : chosen.Title + " / sale " + chosen.SalePrice + " G");
            layout.customerPresenter.Present(Session.CurrentCustomer);
            bool settled = Session.Phase != DayPhase.Trading; settlementPanel.SetActive(settled);
            if (settled) {
                var s = Session.LastSettlement;
                settlementText.text = "DAY " + s.Day + " / SETTLEMENT\n\nOpening " + s.OpeningGold + " G\nPurchases -" + s.Purchases + " G\nSales +" + s.Sales + " G\nTrade net " + (s.Sales - s.Purchases) + " G\nLiving cost " + s.Paid + " / " + s.Cost + " G\nBalance " + s.GoldAfter + " G\n\n" +
                    (Session.Phase == DayPhase.Ended ? "RUN ENDED: " + Session.EndReason + "\nNo inheritance reward or save is implemented." : "Owned goods and drawer positions will carry over.");
                settlementPanel.transform.SetAsLastSibling();
            }
        }
        void Relay(DomainEvent e)
        {
            layout.eventLabel.text = "Last event: " + e.Name; Published?.Invoke(e);
            if (e.Name == "trade.purchased") purchased.Invoke(); else if (e.Name == "trade.sold") sold.Invoke(); else if (e.Name == "day.settled") daySettled.Invoke();
        }
        void Notice(string text) { layout.statusLabel.text = text; }
        void Show(OperationResult result, string text = "Done") { Notice(result.Success ? text : "Action refused: " + result.Code); }
        bool Contains(RectTransform rect, Vector2 p) => rect && RectTransformUtility.RectangleContainsScreenPoint(rect, p, null);
        Vector2 Point(Vector2 p) { RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)layout.canvas.transform, p, null, out var point); return point; }
    }
}
