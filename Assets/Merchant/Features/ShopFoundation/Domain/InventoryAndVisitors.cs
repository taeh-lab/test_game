using System;
using System.Linq;

namespace Merchant.Features.ShopFoundation.Domain
{
    public sealed class InventoryService
    {
        readonly RunState run;readonly NumberRules numbers;readonly Signals signals;
        public string Dragging { get; private set; }
        public InventoryService(RunState run,NumberRules numbers,Signals signals){this.run=run;this.numbers=numbers;this.signals=signals;}
        public ItemState Find(string id)=>id==null?null:run.inventory.FirstOrDefault(i=>i.id==id);
        public bool Visible(ItemState i)=>i!=null&&(i.owner==Owner.Visitor||i.owner==Owner.Player);
        public int Owned=>run.inventory.Count(i=>i.owner==Owner.Player);
        public int Capacity=>numbers.Value("owned_capacity",run.database.rules.ownedCapacity);
        public ActionResult BeginDrag(string id)
        {
            var item=Find(id);if(run.phase!=RunPhase.Open||Dragging!=null||item?.owner!=Owner.Player)return ActionResult.No("not_draggable");
            Dragging=id;return ActionResult.Yes();
        }
        public void Cancel(){Dragging=null;}
        public ActionResult DropSlot(int slot)
        {
            var item=Find(Dragging);Dragging=null;if(item==null)return ActionResult.No("not_dragging");
            if(slot<0||slot>=run.database.rules.slots||run.inventory.Any(i=>i.owner==Owner.Player&&i.id!=item.id&&i.slot==slot))return ActionResult.No("slot_occupied_or_invalid");
            bool changed=item.slot!=slot;item.slot=slot;if(changed)signals.Emit("interaction.stored",item.id);return ActionResult.Yes();
        }
        public ActionResult DropCounter(float x,float y)
        {
            var item=Find(Dragging);Dragging=null;if(item==null)return ActionResult.No("not_dragging");
            if(float.IsNaN(x)||float.IsInfinity(x)||float.IsNaN(y)||float.IsInfinity(y))return ActionResult.No("invalid_position");
            bool retrieved=item.slot>=0;item.slot=-1;item.x=Math.Max(0,Math.Min(1,x));item.y=Math.Max(0,Math.Min(1,y));
            if(retrieved)signals.Emit("interaction.retrieved",item.id);return ActionResult.Yes();
        }
        public void PrepareStock()
        {
            run.inventory.RemoveAll(i=>i.owner!=Owner.Player);
            var plan=run.database.Plan(run.day);int n=0;
            foreach(var visit in plan.Where(v=>run.database.Customer(v.customer).role=="seller")){
                var p=run.database.Product(visit.product);
                run.inventory.Add(new ItemState{id=StockId(visit.order),product=p.id,buy=numbers.Value("buy_price",p.buy),sell=numbers.Value("sell_price",p.sell),owner=Owner.Stock,x=.15f+(n++%3)*.30f,y=.5f});
            }
        }
        public string StockId(int order)=>run.id+"/day/"+run.day+"/offer/"+order;
    }
    public sealed class WalletService
    {
        readonly WalletState wallet;public WalletService(WalletState wallet){this.wallet=wallet;}
        public int Gold=>wallet.gold;
        public bool CanCredit(int value)=>value>=0&&wallet.gold<=int.MaxValue-value;
        public bool Spend(int value){if(value<0||wallet.gold<value)return false;wallet.gold-=value;return true;}
        public bool Credit(int value){if(!CanCredit(value))return false;wallet.gold+=value;return true;}
    }
    public sealed class VisitorService
    {
        readonly RunState run;readonly InventoryService inventory;readonly Signals signals;
        public VisitorService(RunState run,InventoryService inventory,Signals signals){this.run=run;this.inventory=inventory;this.signals=signals;}
        public CustomerRow Current=>run.database.Customer(run.visitor.customer);
        public string Key=>Current==null?null:"day/"+run.day+"/visit/"+run.visitor.index+"/"+Current.id;
        public VisitDecision Decision=>Key==null?null:run.visitor.decisions.FirstOrDefault(d=>d.key==Key);
        public bool CanNext=>run.phase==RunPhase.Open&&Current==null&&inventory.Dragging==null&&run.visitor.index<run.database.Plan(run.day).Count;
        public ActionResult Next()
        {
            if(!CanNext)return ActionResult.No("visitor_or_day_busy");
            var v=run.database.Plan(run.day)[run.visitor.index++];run.visitor.customer=v.customer;
            run.visitor.offer=Current.role=="seller"?inventory.StockId(v.order):null;
            if(run.visitor.offer!=null)inventory.Find(run.visitor.offer).owner=Owner.Visitor;
            run.visitor.decisions.Add(new VisitDecision{key=Key});signals.Emit("visitor.arrived",Current.id);return ActionResult.Yes();
        }
        public void Finish()
        {
            var item=inventory.Find(run.visitor.offer);if(item?.owner==Owner.Visitor)item.owner=Owner.Departed;
            run.visitor.customer=null;run.visitor.offer=null;
        }
        public void PrepareDay(){run.visitor.index=0;run.visitor.customer=null;run.visitor.offer=null;inventory.PrepareStock();}
    }
    public sealed class IdentityService
    {
        readonly RunState run;readonly VisitorService visitors;readonly InventoryService inventory;readonly Signals signals;
        public IdentityService(RunState run,VisitorService visitors,InventoryService inventory,Signals signals){this.run=run;this.visitors=visitors;this.inventory=inventory;this.signals=signals;}
        public bool Approved=>!run.database.rules.identityRequired||visitors.Decision?.allowed==true;
        public bool Pending=>visitors.Current!=null&&!Approved;
        public ActionResult ReadNotice(){if(run.noticeRead)return ActionResult.No("already_read");run.noticeRead=true;signals.Emit("identity.notice_read",run.database.notice.id);return ActionResult.Yes();}
        public ActionResult Examine()
        {
            if(visitors.Current==null||inventory.Dragging!=null)return ActionResult.No("no_visitor");
            if(visitors.Decision.examined)return ActionResult.No("already_examined");visitors.Decision.examined=true;signals.Emit("identity.examined",visitors.Key);return ActionResult.Yes();
        }
        public ActionResult Decide(bool allow)
        {
            var decision=visitors.Decision;
            if(decision==null||decision.allowed||decision.refused||inventory.Dragging!=null)return ActionResult.No("no_pending_decision");
            if(run.database.rules.identityRequired&&(!run.noticeRead||!decision.examined))return ActionResult.No("read_and_examine_first");
            decision.allowed=allow;decision.refused=!allow;string key=visitors.Key;if(!allow)visitors.Finish();
            signals.Emit(allow?"identity.entry_allowed":"identity.entry_refused",key);return ActionResult.Yes();
        }
    }
    public sealed class AppraisalService
    {
        readonly InventoryService inventory;readonly RunState run;readonly Signals signals;
        readonly EffectService effects;
        public StatEvaluation LastEvaluation { get; private set; }
        public AppraisalService(RunState run,InventoryService inventory,Signals signals,EffectService effects=null){this.run=run;this.inventory=inventory;this.signals=signals;this.effects=effects??new EffectService(run,new NumberRules(run.database,run.activeSources,run.activeSourceLevels),signals);}
        public StatEvaluation Preview(string toolId,string itemId=null)
        {
            var tool=run.database.tools.FirstOrDefault(t=>t.id==toolId&&t.action=="appraise");
            if(tool==null)throw new ArgumentException("Unknown appraisal tool: "+toolId);
            var item=inventory.Find(itemId);
            if(itemId!=null&&!inventory.Visible(item))throw new ArgumentException("Appraisal target is not visible");
            return effects.Evaluate("tool_zoom",tool.zoom,new EvaluationContext("appraise",tool.id,item?.product,run.day));
        }
        public ActionResult Apply(string toolId,string itemId)
        {
            var tool=run.database.tools.FirstOrDefault(t=>t.id==toolId);var item=inventory.Find(itemId);
            if(tool?.action!="appraise"||!inventory.Visible(item)||inventory.Dragging!=null||run.phase!=RunPhase.Open)return ActionResult.No("tool_target_invalid");
            if(item.appraised)return ActionResult.No("already_appraised");
            var evaluation=Preview(toolId,itemId);LastEvaluation=evaluation;
            item.appraised=true;signals.Emit("item.appraised",item.id,item.sell);return ActionResult.Yes();
        }
    }
}
