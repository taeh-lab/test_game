using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.ShopFoundation
{
    public sealed class TradePanelView:MonoBehaviour
    {
        public Canvas canvas;public Button next,buy,sell,decline,endDay,nextDay,restart,title;
        public Text gold,day,visitor,selected,status,summary;public GameObject settlement;
        ShopApplication app;
        public void Bind(ShopApplication app)
        {
            this.app=app;next.onClick.AddListener(()=>Act(()=>app.Session.Visitors.Next()));
            buy.onClick.AddListener(()=>{if(app.TableEnabled){app.Selected=app.Session.Run.visitor.offer;app.Execute(()=>app.Session.Trades.Buy());}});
            sell.onClick.AddListener(()=>Act(()=>app.Session.Trades.Sell(app.Selected)));decline.onClick.AddListener(()=>Act(()=>app.Session.Trades.Decline()));
            endDay.onClick.AddListener(()=>Act(()=>app.Session.Days.Close()));nextDay.onClick.AddListener(()=>Act(()=>app.Session.Days.Next()));
            restart.onClick.AddListener(()=>app.menus.RequestNew());title.onClick.AddListener(()=>app.menus.ReturnTitle());app.zoom.close.onClick.AddListener(()=>{app.zoom.Hide();app.Refresh();});
        }
        void Act(System.Func<ActionResult> action){if(app.ActionsEnabled)app.Execute(action);}
        public void Refresh()
        {
            canvas.enabled=app.menus.GameVisible;var s=app.Session;if(s==null){settlement.SetActive(false);return;}
            var item=s.Inventory.Find(app.Selected);var offer=s.Inventory.Find(s.Run.visitor.offer);var c=s.Visitors.Current;
            gold.text="GOLD "+s.Wallet.Gold+" G";day.text="DAY "+s.Run.day+" / "+s.Run.phase+" / cost "+s.Days.Cost+" G";
            visitor.text=c==null?"NO VISITOR":c.name+" / "+c.role.ToUpperInvariant();
            selected.text=item==null?"Select an item":s.Run.database.Product(item.product).name+" / "+(item.appraised?item.sell+" G":"UNVERIFIED");status.text=app.Status;
            next.interactable=app.TableEnabled&&s.Visitors.CanNext;buy.interactable=app.TableEnabled&&c?.role=="seller"&&offer!=null&&s.Wallet.Gold>=offer.buy&&s.Inventory.Owned<s.Inventory.Capacity;
            sell.interactable=app.TableEnabled&&c?.role=="buyer"&&item?.owner==Owner.Player&&item.slot<0&&(!s.Run.database.rules.appraisalRequired||item.appraised);
            decline.interactable=app.TableEnabled&&c!=null;endDay.interactable=app.TableEnabled&&s.Stable;
            bool done=s.Run.phase!=RunPhase.Open;settlement.SetActive(done);
            if(done){var x=s.Run.settlement;summary.text="DAY "+x.day+" / SETTLEMENT\n\nOpening "+x.opening+" G\nPurchases -"+x.purchases+" G\nSales +"+x.sales+" G\nLiving cost "+x.paid+" / "+x.cost+" G\nBalance "+x.balance+" G\n\n"+(s.Run.phase==RunPhase.Ended?"RUN ENDED: "+s.Run.endReason+"\nInheritance "+app.Document.profile.points+" P":"Owned items and slots carry over.");settlement.transform.SetAsLastSibling();}
            nextDay.gameObject.SetActive(s.Run.phase==RunPhase.Settlement);nextDay.interactable=app.ActionsEnabled;
            restart.gameObject.SetActive(s.Run.phase==RunPhase.Ended);title.gameObject.SetActive(s.Run.phase==RunPhase.Ended);
            restart.interactable=title.interactable=!app.SaveBlocked;
        }
    }
}
