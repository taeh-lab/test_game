using System;
using System.Linq;

namespace Merchant.Features.ShopFoundation.Domain
{
    public sealed class TradeService
    {
        readonly RunState run;readonly WalletService wallet;readonly InventoryService inventory;readonly VisitorService visitors;readonly IdentityService identity;readonly Signals signals;
        public TradeService(RunState run,WalletService wallet,InventoryService inventory,VisitorService visitors,IdentityService identity,Signals signals)
        {this.run=run;this.wallet=wallet;this.inventory=inventory;this.visitors=visitors;this.identity=identity;this.signals=signals;}
        public ActionResult Buy()
        {
            var item=inventory.Find(run.visitor.offer);
            if(run.phase!=RunPhase.Open||visitors.Current?.role!="seller"||!identity.Approved||inventory.Dragging!=null||item?.owner!=Owner.Visitor)return ActionResult.No("not_ready_to_buy");
            if(inventory.Owned>=inventory.Capacity)return ActionResult.No("inventory_full");
            if(!wallet.Spend(item.buy))return ActionResult.No("insufficient_gold");
            run.wallet.purchases+=item.buy;item.owner=Owner.Player;visitors.Finish();signals.Emit("trade.purchased",item.id,item.buy);return ActionResult.Yes();
        }
        public ActionResult Sell(string id)
        {
            var item=inventory.Find(id);var customer=visitors.Current;
            if(run.phase!=RunPhase.Open||customer?.role!="buyer"||!identity.Approved||inventory.Dragging!=null||item?.owner!=Owner.Player)return ActionResult.No("not_ready_to_sell");
            if(item.slot>=0)return ActionResult.No("retrieve_first");if(run.database.rules.appraisalRequired&&!item.appraised)return ActionResult.No("appraisal_required");
            if(!string.IsNullOrEmpty(customer.productFilter)&&customer.productFilter!=item.product)return ActionResult.No("product_not_requested");
            if(!wallet.Credit(item.sell))return ActionResult.No("gold_overflow");
            run.wallet.sales+=item.sell;item.owner=Owner.Departed;visitors.Finish();signals.Emit("trade.sold",item.id,item.sell);return ActionResult.Yes();
        }
        public ActionResult Decline()
        {
            if(visitors.Current==null||!identity.Approved||inventory.Dragging!=null)return ActionResult.No("finish_identity_first");
            visitors.Finish();signals.Emit("trade.declined");return ActionResult.Yes();
        }
    }
    public sealed class DayService
    {
        readonly RunState run;readonly ProfileState profile;readonly WalletService wallet;readonly InventoryService inventory;readonly VisitorService visitors;readonly NumberRules numbers;readonly Signals signals;
        public DayService(RunState run,ProfileState profile,WalletService wallet,InventoryService inventory,VisitorService visitors,NumberRules numbers,Signals signals)
        {this.run=run;this.profile=profile;this.wallet=wallet;this.inventory=inventory;this.visitors=visitors;this.numbers=numbers;this.signals=signals;}
        public int Cost=>numbers.Value("living_cost",run.database.rules.livingCost);
        public ActionResult Close()
        {
            if(run.phase!=RunPhase.Open||visitors.Current!=null||inventory.Dragging!=null)return ActionResult.No("finish_interaction_first");
            int cost=Cost;bool survived=wallet.Gold>=cost;int paid=survived?cost:0;if(survived)wallet.Spend(paid);
            run.settlement=new SettlementState{day=run.day,opening=run.wallet.opening,purchases=run.wallet.purchases,sales=run.wallet.sales,cost=cost,paid=paid,balance=wallet.Gold,survived=survived};
            if(survived)run.paidDays++;
            bool scheduleDone=!run.database.rules.repeatLastDay&&run.day>=run.database.visits.Max(v=>v.day);
            run.phase=!survived||scheduleDone?RunPhase.Ended:RunPhase.Settlement;run.endReason=!survived?"unpaid_living_cost":scheduleDone?"schedule_complete":null;
            if(run.phase==RunPhase.Ended&&!profile.claimedRuns.Contains(run.id)){
                long reward=Math.Max(run.database.rules.minimumReward,(long)run.paidDays*run.database.rules.pointsPerDay);
                profile.points=(int)Math.Min(int.MaxValue,(long)profile.points+reward);profile.claimedRuns.Add(run.id);
            }
            signals.Emit("day.settled",run.id,paid);return ActionResult.Yes();
        }
        public ActionResult Next()
        {
            if(run.phase!=RunPhase.Settlement||run.day==int.MaxValue)return ActionResult.No("not_waiting_for_day");
            run.day++;run.phase=RunPhase.Open;run.wallet.opening=wallet.Gold;run.wallet.purchases=run.wallet.sales=0;visitors.PrepareDay();
            signals.Emit("day.started",run.id,run.day);return ActionResult.Yes();
        }
    }
    public sealed class RelicService
    {
        readonly ProfileState profile;readonly ShopDatabase data;
        public RelicService(ProfileState profile,ShopDatabase data){this.profile=profile;this.data=data;}
        public ActionResult Buy(string id)
        {
            var node=ProgressionRules.Nodes(data).FirstOrDefault(n=>n.relic==id);if(node!=null)return new ProgressionService(profile,data).Buy(node.id);
            var row=data.relics.FirstOrDefault(r=>r.id==id);if(row==null||profile.ownedRelics.Contains(id))return ActionResult.No("unknown_or_owned_relic");
            if(profile.points<row.cost)return ActionResult.No("insufficient_points");profile.points-=row.cost;profile.ownedRelics.Add(id);return ActionResult.Yes();
        }
        public ActionResult Toggle(string id)
        {
            var node=ProgressionRules.Nodes(data).FirstOrDefault(n=>n.relic==id);if(node!=null)return new ProgressionService(profile,data).Toggle(node.id);
            if(!profile.ownedRelics.Contains(id)||!data.relics.Any(r=>r.id==id))return ActionResult.No("relic_not_owned");
            if(profile.equippedRelics.Remove(id))return ActionResult.Yes();
            if(profile.equippedRelics.Count>=data.rules.equipLimit)return ActionResult.No("equip_limit");profile.equippedRelics.Add(id);return ActionResult.Yes();
        }
        public ActionResult UnequipAll(){profile.equippedRelics.Clear();return ActionResult.Yes();}
    }
    // Composition only: each service owns its rules, not this session object.
    public sealed class ShopSession
    {
        public readonly ShopDocument Document;public RunState Run=>Document.run;
        public readonly Signals Signals=new Signals();public readonly NumberRules Numbers;
        public readonly InventoryService Inventory;public readonly WalletService Wallet;public readonly VisitorService Visitors;
        public readonly IdentityService Identity;public readonly AppraisalService Appraisal;public readonly TradeService Trades;public readonly DayService Days;
        public readonly EffectService Effects;
        public bool Stable=>Visitors.Current==null&&Inventory.Dragging==null;
        public ShopSession(ShopDocument document)
        {
            StateValidation.Validate(document);Document=document;var r=Run;Numbers=new NumberRules(r.database,r.activeSources,r.activeSourceLevels);
            Effects=new EffectService(r,Numbers,Signals);
            Inventory=new InventoryService(r,Numbers,Signals);Wallet=new WalletService(r.wallet);Visitors=new VisitorService(r,Inventory,Signals);
            Identity=new IdentityService(r,Visitors,Inventory,Signals);Appraisal=new AppraisalService(r,Inventory,Signals,Effects);
            Trades=new TradeService(r,Wallet,Inventory,Visitors,Identity,Signals);Days=new DayService(r,document.profile,Wallet,Inventory,Visitors,Numbers,Signals);
        }
    }
    public static class RunFactory
    {
        public static ShopSession New(ShopDatabase snapshot,ProfileState profile,string difficulty,int revision)
        {
            ProgressionRules.ValidateProfile(profile,snapshot);
            snapshot.Validate();if(!snapshot.difficulties.Any(d=>d.id==difficulty)||ProgressionRules.UsedCapacity(profile,snapshot)>snapshot.rules.equipLimit||profile.equippedRelics.Any(id=>!profile.ownedRelics.Contains(id)||!snapshot.relics.Any(r=>r.id==id)))throw new ArgumentException("Unknown difficulty/equipped relic or capacity exceeded");
            var r=new RunState{id=Guid.NewGuid().ToString("N"),difficulty=difficulty,database=snapshot};
            r.activeSources.Add("difficulty."+difficulty);r.activeSources.AddRange(profile.equippedRelics.Select(id=>"relic."+id));r.activeSourceLevels=ProgressionRules.Capture(profile,snapshot);var numbers=new NumberRules(snapshot,r.activeSources,r.activeSourceLevels);
            int capacity=numbers.Value("owned_capacity",snapshot.rules.ownedCapacity);if(capacity<1||capacity>32)throw new ArgumentException("Owned capacity must remain 1..32");
            numbers.Value("living_cost",snapshot.rules.livingCost);foreach(var p in snapshot.products){numbers.Value("buy_price",p.buy);numbers.Value("sell_price",p.sell);}
            r.wallet.gold=r.wallet.opening=numbers.Value("starting_gold",snapshot.rules.startingGold);
            var session=new ShopSession(new ShopDocument{revision=revision,profile=profile,run=r});session.Visitors.PrepareDay();return session;
        }
    }
}
