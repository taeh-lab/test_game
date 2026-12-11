using System;
using System.Collections.Generic;
using System.Linq;
using Merchant.Core;
using Merchant.Features.DayCycle;
using Merchant.Features.ItemInteraction;
using Merchant.Features.Trading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Merchant.Features.Identity
{
    public sealed class IdentityWorkbench : MonoBehaviour, IDomainEventSource
    {
        [Tooltip("P4 panel used as serialized UI references only; its controller stays disabled.")]
        public TradeWorkbench layout;
        public Button appraiseButton;
        public Text appraisalHint;
        public IdentityReviewPanel identityPanel;
        bool IdentityBlocking=>identityPanel&&identityPanel.Blocking;
        public DailyRunSettings settings;
        public Button endDayButton, nextDayButton;
        public Text dayLabel, settlementText;
        public GameObject settlementPanel;
        public UnityEvent purchased = new UnityEvent(), sold = new UnityEvent(), daySettled = new UnityEvent();
        public IdentityGame Game { get; private set; }
        public DailyShopSession Session => Game?.Model;
        public bool InputBlocked { get; private set; } = true;
        public bool IsInspecting => Session!=null && Inspecting;
        public bool IsDragging => Session?.DraggingId!=null;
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
            appraiseButton.onClick.AddListener(AppraiseSelected);
            layout.nextButton.onClick.AddListener(CallNext); layout.buyButton.onClick.AddListener(Buy);
            layout.sellButton.onClick.AddListener(Sell); layout.rejectButton.onClick.AddListener(Reject);
            endDayButton.onClick.AddListener(EndDay); nextDayButton.onClick.AddListener(NextDay);
            layout.inspectionPanel.SetActive(false); settlementPanel.SetActive(false);
        }
        public void Bind(IdentityGame game)
        {
            Detach(); Game=game;
            if (Session==null) throw new ArgumentException("No active run");
            Session.Changed += Refresh; Session.Published += Relay;
            Refresh();
            foreach(var p in Game.RestoredPositions()) positions[p.Key]=p.Value;
            Refresh(); Notice("Run ready. MENU opens save / title controls.");
        }
        public void Detach()
        {
            if(Session!=null){Session.Changed-=Refresh;Session.Published-=Relay;}
            foreach(var view in views.Values){view.gameObject.SetActive(false);Destroy(view.gameObject);}
            views.Clear();positions.Clear();selected=null;pressed=null;dragging=false;Game=null;
            if(identityPanel)identityPanel.Hide();
            if(layout&&layout.customerPresenter)layout.customerPresenter.Hide();
        }
        public void SetBlocked(bool blocked)
        {
            if(blocked)Cancel();InputBlocked=blocked;if(Session!=null)Refresh();
        }
        public bool SaveNow()
        {
            if(Game==null||Session==null)return false;
            var ok=Game.Save(positions);Notice(ok?"Saved.":"Save failed: "+Game.Error);
            Refresh();return ok;
        }
        void OnDestroy()
        {
            if(appraiseButton)appraiseButton.onClick.RemoveListener(AppraiseSelected);
            if (Session != null) { Session.Changed -= Refresh; Session.Published -= Relay; }
            if (layout) {
                layout.nextButton.onClick.RemoveListener(CallNext); layout.buyButton.onClick.RemoveListener(Buy);
                layout.sellButton.onClick.RemoveListener(Sell); layout.rejectButton.onClick.RemoveListener(Reject);
            }
            if (endDayButton) endDayButton.onClick.RemoveListener(EndDay); if (nextDayButton) nextDayButton.onClick.RemoveListener(NextDay);
        }
        void Update()
        {
            if (Session == null || InputBlocked || Game.StorageBlocked || IdentityBlocking) return;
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
            for (int i = 0; i < layout.slots.Length; i++) if (Contains(layout.slots[i], p)) { Show(Game.Command("store",v.instanceId,i), "Stored in drawer " + (i + 1)); return; }
            if (Contains(layout.counterArea, p)) {
                var half = layout.counterArea.rect.size / 2 - v.Rect.sizeDelta / 2;
                var c = layout.counterArea.anchoredPosition; var target = Point(p) + offset;
                positions[v.instanceId] = new Vector2(Mathf.Clamp(target.x, c.x - half.x, c.x + half.x), Mathf.Clamp(target.y, c.y - half.y, c.y + half.y));
                Show(Game.Command("counter",v.instanceId), "On counter");
            } else { Session.CancelDrag(); Notice("Invalid drop: original location restored"); }
        }
        void Inspect(ItemInteractionView view)
        {
            var r = Session.Inspect(view.instanceId); if (!r.Success) { Show(r); return; }
            var item = Session.Find(view.instanceId);
            layout.inspectionImage.sprite = item.Icon; layout.inspectionImage.color = Color.white;
            layout.inspectionTitle.text = item.Title;
            layout.inspectionDescription.text = Describe(view.instanceId);
            layout.inspectionPanel.SetActive(true); layout.inspectionPanel.transform.SetAsLastSibling(); Refresh();
        }

        public void AppraiseSelected()
        {
            if(Session==null||InputBlocked||Game.StorageBlocked||!Inspecting)return;
            var result=Game.Appraise(selected);
            if(!result.Success){Notice("Appraisal refused: "+result.Code);Refresh();return;}
            var item=Session.Find(selected);var rule=Game.RuleFor(selected);
            Relay(new DomainEvent{EventId=Guid.NewGuid().ToString("N"),Name="item.appraised",SourceId=name,
                PayloadJson=JsonUtility.ToJson(new AppraisalPayload{instanceId=selected,definitionId=item.DefinitionId,runId=Game.SavedRunId,
                    toolId=Game.ToolId,result=rule.counterfeit?"counterfeit":"authentic",confirmedValue=rule.confirmedValue})});
            if(Game.Stable&&!Game.Save(positions))Notice("Finding recorded, but save failed: "+Game.Error);
            else Notice("Lens finding: "+(rule.counterfeit?"COUNTERFEIT":"AUTHENTIC")+" / "+rule.confirmedValue+" G");
            Refresh();
        }
        [Serializable]sealed class AppraisalPayload
        {
            public string instanceId,definitionId,runId,toolId,result;
            public int confirmedValue;
        }
        string Describe(string id)
        {
            var item=Session.Find(id);var rule=Game.RuleFor(id);
            if(item==null||rule==null)return "No appraisal data.";
            string finding=Game.IsAppraised(id)
                ? "LENS: "+(rule.counterfeit?"COUNTERFEIT":"AUTHENTIC")+"\n"+rule.finding+"\nConfirmed sale value: "+rule.confirmedValue+" G"
                : "Claimed value: "+rule.claimedValue+" G\nTrue value: UNVERIFIED\nUse the magnifying lens to inspect the maker's mark.";
            return item.Description+"\n\nOwner: "+item.Owner+" / Buy "+item.PurchasePrice+" G\n\n"+finding;
        }

        public void RefreshIdentity(){if(Session!=null)Refresh();}
        public bool TryCloseIdentityDocument()
        {
            if(!identityPanel||!identityPanel.PosterOpen)return false;
            identityPanel.ClosePoster();return true;
        }
        public void IdentityChange(OperationResult result,string eventName,string payload,string message)
        {
            if(result.Success){
                Relay(new DomainEvent{EventId=Guid.NewGuid().ToString("N"),Name=eventName,SourceId=name,PayloadJson=payload});
                if(Game.Stable&&!Game.Save(positions))message="Save failed: "+Game.Error;
            }
            Notice(result.Success?message:"Identity check refused: "+result.Code);Refresh();
        }
        bool Ready => Session != null && !InputBlocked && !Game.StorageBlocked && !IdentityBlocking && Session.Phase == DayPhase.Trading && !Inspecting && Session.DraggingId == null;
        public void CallNext() { if (!Ready) return; selected = null; Show(Game.Command("next"), "Customer arrived"); }
        public void Buy()
        {
            if (!Ready) return; var id = Session.OfferedId; var r = Game.Command("buy");
            if (r.Success) selected = id; Refresh(); Show(r, "Purchased. Owned goods survive day changes.");
        }
        public void Sell() { if (!Ready) return; var r = Game.Command("sell",selected); if (r.Success) selected = null; Refresh(); Show(r, "Sold. Gold received once."); }
        public void Reject() { if (!Ready) return; var r = Game.Command("reject"); if (Session.Find(selected)?.Owner != GoodsOwner.Player) selected = null; Refresh(); Show(r, "Customer departed"); }
        public void EndDay() { if (!Ready) return; Show(Game.Command("end"), "Day settled once. Check the summary."); }
        public void NextDay()
        {
            if (Session == null || InputBlocked || Game.StorageBlocked || !Session.CanStartNextDay) return;
            selected = null; Show(Game.Command("day"), "New day. Owned goods and drawer slots were retained.");
        }
        public void Cancel()
        {
            pressed = null; dragging = false;
            if (Session != null && Session.DraggingId != null) Session.CancelDrag();
            if (layout && layout.inspectionPanel) layout.inspectionPanel.SetActive(false);
            if (Session != null) Refresh();
        }
        void OnEnable() { if (Session != null) Refresh(); }
        void OnDisable() { Cancel(); if(identityPanel)identityPanel.Hide(); if (layout && layout.customerPresenter) layout.customerPresenter.Hide(); }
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
            identityPanel.Render(Game,this);
            foreach (var item in Session.Items) {
                var v = views[item.Id]; v.gameObject.SetActive(Session.Visible(item.Id)); if (!v.gameObject.activeSelf) continue;
                v.label.text = item.Title + (item.Owner == GoodsOwner.Player ? "\nOWNED" : "\nVISITOR") + (Game.IsAppraised(item.Id)?(Game.RuleFor(item.Id).counterfeit?" / FAKE":" / REAL"):" / ?");
                if (item.Owner == GoodsOwner.Visitor) v.Rect.anchoredPosition = layout.offerArea.anchoredPosition;
                else if (Session.TryGetLocation(item.Id, out var s)) {
                    if (s.Location == ItemLocation.Slot) v.Rect.position = layout.slots[s.Slot].position;
                    else if (s.Location == ItemLocation.Counter) v.Rect.anchoredPosition = positions[item.Id];
                }
            }
            bool idle = Ready; var chosen = Session.Find(selected); var offered = Session.Find(Session.OfferedId);
            appraiseButton.interactable = !InputBlocked && !Game.StorageBlocked && !IdentityBlocking && Inspecting && selected!=null && Session.Visible(selected) && !Game.IsAppraised(selected);
            appraiseButton.GetComponentInChildren<Text>().text="USE "+Game.ToolName;
            appraisalHint.text=Game.StorageBlocked?"NOT SAVED: close and use MENU > SAVE.":Game.IsAppraised(selected)?"Finding recorded"+(Game.Stable?"":"; finish this customer to save."):"Use the lens to verify the mark.";
            if(Inspecting && chosen!=null)layout.inspectionDescription.text=Describe(selected);
            layout.nextButton.interactable = idle && Session.CanCallNext;
            layout.buyButton.interactable = idle && offered != null && Session.Gold >= offered.PurchasePrice && Session.OwnedCount < Session.MaxOwned;
            layout.sellButton.interactable = idle && chosen?.Owner == GoodsOwner.Player && (!Game.SaleNeedsAppraisal || Game.IsAppraised(selected)) && Session.Accepts(selected) &&
                Session.TryGetLocation(selected, out var loc) && loc.Location == ItemLocation.Counter;
            layout.rejectButton.interactable = idle && Session.Visitor != VisitKind.None;
            endDayButton.interactable = idle && Session.CanEndDay; nextDayButton.interactable = !InputBlocked && !Game.StorageBlocked && Session.CanStartNextDay;
            dayLabel.text = "DAY " + Session.Day + " / " + Session.Phase + " / living cost " + Session.LivingCost + " G";
            layout.goldLabel.text = "GOLD " + Session.Gold + " G";
            layout.visitorLabel.text = Session.CurrentCustomer ? Session.CurrentCustomer.displayName + " / " + Session.VisitId + " of " + Session.VisitCount : "NO CUSTOMER";
            layout.offerLabel.text = offered != null ? "Offers " + offered.Title + " for " + offered.PurchasePrice + " G" :
                Session.Visitor == VisitKind.Buyer ? "Inspect an owned item with the lens. Close inspection, then SELL." : "Owned " + Session.OwnedCount + "/" + Session.MaxOwned + ". Call a customer or end the day.";
            layout.selectedLabel.text = "Selected: " + (chosen == null ? "none" : chosen.Title + " / sale " + (Game.IsAppraised(selected)?chosen.SalePrice+" G":"UNVERIFIED"));
            layout.customerPresenter.Present(Session.CurrentCustomer);
            bool settled = Session.Phase != DayPhase.Trading; settlementPanel.SetActive(settled);
            if (settled) {
                var s = Session.LastSettlement;
                settlementText.text = "DAY " + s.Day + " / SETTLEMENT\n\nOpening " + s.OpeningGold + " G\nPurchases -" + s.Purchases + " G\nSales +" + s.Sales + " G\nTrade net " + (s.Sales - s.Purchases) + " G\nLiving cost " + s.Paid + " / " + s.Cost + " G\nBalance " + s.GoldAfter + " G\n\n" +
                    (Session.Phase == DayPhase.Ended ? "RUN ENDED: " + Session.EndReason + "\nInheritance: " + Game.Points + " P (saved once per run)." : "Owned goods and drawer positions will carry over.");
                settlementPanel.transform.SetAsLastSibling();
            }
        }
        void Relay(DomainEvent e)
        {
            layout.eventLabel.text = "Last event: " + e.Name; Published?.Invoke(e);
            if (e.Name == "trade.purchased") purchased.Invoke(); else if (e.Name == "trade.sold") sold.Invoke(); else if (e.Name == "day.settled") daySettled.Invoke();
        }
        void Notice(string text) { layout.statusLabel.text = text; }
        void Show(OperationResult result, string text = "Done")
        {
            if(result.Success && Game.Stable && !Game.Save(positions)) text="Save failed: "+Game.Error+" / use MENU > SAVE to retry.";
            Notice(result.Success ? text : "Action refused: "+result.Code);
            Refresh();
        }
        bool Contains(RectTransform rect, Vector2 p) => rect && RectTransformUtility.RectangleContainsScreenPoint(rect, p, null);
        Vector2 Point(Vector2 p) { RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)layout.canvas.transform, p, null, out var point); return point; }
    }
}
