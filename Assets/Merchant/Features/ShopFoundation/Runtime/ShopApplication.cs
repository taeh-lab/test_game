using System;
using System.IO;
using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    // Scene composition + save boundaries. No price, appraisal, or visitor rules live here.
    public sealed class ShopApplication:MonoBehaviour
    {
        public ShopCatalog catalog;public TradePanelView trade;public IdentityPanelView identity;public ShopMenuView menus;
        public TableInputRouter input;public TableSurface table;public CustomerObject customer;public ZoomView zoom;
        public ShopSession Session { get; private set; }public ShopDocument Document { get; private set; }
        public ShopSaveStore Store { get; private set; }public bool SaveBlocked { get; private set; }
        public string Selected { get; set; }public string Status { get; private set; }
        public event Action<ShopSession> SessionChanged;
        public event Action ProfileChanged;
        public event Action<ShopSignal> ProfileCommitted;
        public bool ActionsEnabled=>Session!=null&&menus.IsGame&&!SaveBlocked&&!identity.Blocking&&!zoom.Blocking;
        public bool TableEnabled=>ActionsEnabled&&Session.Run.phase==RunPhase.Open;
        void Start()
        {
            Store=new ShopSaveStore(Path.Combine(Application.persistentDataPath,"MerchantUnified-v1"));LoadProfile();
            input.app=this;table.app=this;zoom.app=this;foreach(var tool in input.tools)tool.app=this;
            trade.Bind(this);identity.Bind(this);menus.Bind(this);Refresh();
        }
        public bool LoadProfile(){Session=null;SessionChanged?.Invoke(null);Selected=null;SaveBlocked=false;bool ok=Store.Load(out var d);Document=d;Status=ok?"Ready":Store.Error;NotifyProfileChanged();return ok;}
        void NotifyProfileChanged(){if(ProfileChanged==null)return;foreach(Action listener in ProfileChanged.GetInvocationList())try{listener();}catch(Exception e){Debug.LogException(e);}}
        public bool NewRun(string difficulty)
        {
            try{
                var next=RunFactory.New(catalog.Snapshot(),JsonCopy.Copy(Document.profile),difficulty,Document.revision);
                if(!Store.Save(next.Document)){Status=Store.Error;return false;}
                Attach(next);return true;
            }catch(Exception e){Status=e.Message;return false;}
        }
        public bool ContinueRun()
        {
            if(!Store.Load(out var d)||d.run==null){Status=Store.Error??"No saved run";return false;}
            try{Attach(new ShopSession(d));return true;}catch(Exception e){Status=e.Message;return false;}
        }
        void Attach(ShopSession session){input.Cancel();Session=session;Document=session.Document;SaveBlocked=false;Selected=null;table.Clear();zoom.Hide();Session.Signals.ObserverFailed+=Debug.LogException;SessionChanged?.Invoke(session);Status="Run ready";Refresh();}
        public ActionResult Execute(Func<ActionResult> action)
        {
            if(Session==null||SaveBlocked)return ActionResult.No("save_required");
            ActionResult result;try{result=action();}catch(Exception e){Status=e.Message;Refresh();return ActionResult.No("rule_error");}
            Status=result.ok?"Done":result.code;
            if(result.ok&&Session.Stable&&!Store.Save(Document)){SaveBlocked=true;Status="Save failed: "+Store.Error+" / MENU > SAVE to retry";}
            Refresh();return result;
        }
        public bool Save()
        {
            CancelInteraction();if(Session==null||!Session.Stable){Status="Finish the customer before saving";Refresh();return false;}
            bool ok=Store.Save(Document);SaveBlocked=!ok;Status=ok?"Saved":Store.Error;Refresh();return ok;
        }
        public void ProfileAction(Func<RelicService,ActionResult> action)
        {
            if(Document==null)return;var copy=JsonCopy.Copy(Document);var result=action(new RelicService(copy.profile,catalog.database));
            if(result.ok&&Store.Save(copy))Document=copy;Status=result.ok?(Store.Error??"Updated"):result.code;Refresh();
        }
        public ActionResult CommitProgression(Func<ProgressionService,ActionResult> action,string eventName=null,string nodeId=null)
        {
            if(Document==null||Session!=null||SaveBlocked)return ActionResult.No("profile_not_editable");
            try
            {
                var copy=JsonCopy.Copy(Document);var result=action(new ProgressionService(copy.profile,catalog.database));
                if(result.ok&&!Store.Save(copy))result=ActionResult.No("profile_save_failed");
                if(result.ok){Document=copy;NotifyProfileCommitted(eventName,nodeId);}
                Status=result.ok?"Updated":result.code+(Store.Error==null?"":" / "+Store.Error);
                NotifyProfileChanged();Refresh();return result;
            }
            catch(Exception e){Status=e.Message;NotifyProfileChanged();Refresh();return ActionResult.No("profile_error");}
        }
        void NotifyProfileCommitted(string name,string nodeId)
        {
            if(ProfileCommitted==null||string.IsNullOrEmpty(name))return;
            var signal=new ShopSignal{name=name,id=nodeId,value=Document.profile.points,eventId=Guid.NewGuid().ToString("N")};
            foreach(Action<ShopSignal> listener in ProfileCommitted.GetInvocationList())try{listener(signal);}catch(Exception e){Debug.LogException(e);}
        }
        public void CancelInteraction(){input.Cancel();Session?.Inventory.Cancel();zoom.Hide();Refresh();}
        public void Refresh()
        {
            if(!trade||!identity||!menus||!table)return;
            table.Sync();identity.Refresh();trade.Refresh();menus.Refresh();customer.Show(Session?.Visitors.Current);input.enabled=Session!=null;
        }
    }
}
