using System;
using System.Collections.Generic;
using System.Linq;

namespace Merchant.Features.ShopFoundation.Domain
{
    public enum RunPhase { Open,Settlement,Ended }
    public enum Owner { Stock,Visitor,Player,Departed }
    [Serializable]public sealed class WalletState { public int gold,opening;public long purchases,sales; }
    [Serializable]public sealed class ItemState
    {
        public string id,product;public Owner owner;public int slot=-1,buy,sell;public float x=.5f,y=.5f;public bool appraised;
    }
    [Serializable]public sealed class VisitDecision { public string key;public bool examined,allowed,refused; }
    [Serializable]public sealed class VisitorState { public int index;public string customer,offer;public List<VisitDecision> decisions=new List<VisitDecision>(); }
    [Serializable]public sealed class SettlementState { public int day,opening,cost,paid,balance;public long purchases,sales;public bool survived; }
    [Serializable]public sealed class RunState
    {
        public string id,difficulty,endReason;public int day=1,paidDays;public RunPhase phase;
        public ShopDatabase database;public List<string> activeSources=new List<string>();
        public WalletState wallet=new WalletState();public List<ItemState> inventory=new List<ItemState>();public VisitorState visitor=new VisitorState();
        public bool noticeRead;public SettlementState settlement;
        public List<ActiveEffectState> activeEffects=new List<ActiveEffectState>();
        public List<SourceLevel> activeSourceLevels=new List<SourceLevel>();
    }
    [Serializable]public sealed class ProfileState
    {
        public int points;public List<string> ownedRelics=new List<string>(),equippedRelics=new List<string>(),claimedRuns=new List<string>();
        public List<NodeRank> nodeRanks=new List<NodeRank>();
    }
    [Serializable]public sealed class ShopDocument { public int version=1,revision;public ProfileState profile=new ProfileState();public RunState run; }
    public struct ActionResult
    {
        public bool ok;public string code;
        public static ActionResult Yes()=>new ActionResult{ok=true,code="ok"};
        public static ActionResult No(string code)=>new ActionResult{code=code};
    }
    public sealed class ShopSignal { public string name,id,eventId;public int value; }
    public sealed class Signals
    {
        public event Action<ShopSignal> Published;
        public event Action<Exception> ObserverFailed;
        public void Emit(string name,string id=null,int value=0)
        {
            var signal=new ShopSignal{name=name,id=id,value=value,eventId=Guid.NewGuid().ToString("N")};if(Published==null)return;
            foreach(Action<ShopSignal> listener in Published.GetInvocationList())try{listener(signal);}catch(Exception e){try{ObserverFailed?.Invoke(e);}catch(Exception){}}
        }
    }
    public static class StateValidation
    {
        public static void Validate(ShopDocument d)
        {
            if(d==null||d.version!=1||d.revision<0||d.profile==null||d.profile.points<0||d.profile.ownedRelics==null||d.profile.equippedRelics==null||d.profile.claimedRuns==null)throw new ArgumentException("Invalid save/profile");
            if(d.profile.ownedRelics.Distinct().Count()!=d.profile.ownedRelics.Count||d.profile.equippedRelics.Distinct().Count()!=d.profile.equippedRelics.Count||d.profile.equippedRelics.Any(x=>!d.profile.ownedRelics.Contains(x))||d.profile.claimedRuns.Distinct().Count()!=d.profile.claimedRuns.Count)throw new ArgumentException("Invalid profile IDs");
            if(d.profile.nodeRanks!=null&&(d.profile.nodeRanks.Any(n=>n==null||string.IsNullOrWhiteSpace(n.id)||n.level<1||n.level>16)||d.profile.nodeRanks.Select(n=>n.id).Distinct().Count()!=d.profile.nodeRanks.Count))throw new ArgumentException("Invalid node ranks");
            var r=d.run;if(r==null)return;
            if(!Guid.TryParseExact(r.id,"N",out _)||r.day<1||r.paidDays<0||r.database==null||r.wallet==null||r.wallet.gold<0||r.wallet.opening<0||r.wallet.purchases<0||r.wallet.sales<0||r.inventory==null||r.visitor==null||r.visitor.decisions==null||r.activeSources==null||!Enum.IsDefined(typeof(RunPhase),r.phase))throw new ArgumentException("Invalid run");
            r.database.Validate();
            EffectValidation.State(r);
            if(r.activeSourceLevels!=null&&(r.activeSourceLevels.Any(x=>x==null||x.level<1||x.level>16||!r.activeSources.Contains(x.source))||r.activeSourceLevels.Select(x=>x.source).Distinct().Count()!=r.activeSourceLevels.Count))throw new ArgumentException("Invalid captured source ranks");
            if(!r.database.difficulties.Any(x=>x.id==r.difficulty)||r.activeSources.Distinct().Count()!=r.activeSources.Count||!r.activeSources.Contains("difficulty."+r.difficulty)||r.activeSources.Any(x=>x!="difficulty."+r.difficulty&&!r.database.relics.Any(y=>x=="relic."+y.id)))throw new ArgumentException("Invalid active modifiers");
            if(r.inventory.Any(i=>i==null||string.IsNullOrEmpty(i.id)||r.database.Product(i.product)==null||!Enum.IsDefined(typeof(Owner),i.owner)||i.buy<0||i.sell<0||i.slot < -1||i.slot>=r.database.rules.slots||float.IsNaN(i.x)||float.IsInfinity(i.x)||float.IsNaN(i.y)||float.IsInfinity(i.y)||i.x<0||i.x>1||i.y<0||i.y>1|| (i.slot>=0&&i.owner!=Owner.Player))||r.inventory.Select(i=>i.id).Distinct().Count()!=r.inventory.Count)throw new ArgumentException("Invalid inventory");
            var slots=r.inventory.Where(i=>i.owner==Owner.Player&&i.slot>=0).ToArray();if(slots.Select(i=>i.slot).Distinct().Count()!=slots.Length)throw new ArgumentException("Duplicate slot owner");
            var plan=r.database.Plan(r.day);if(r.visitor.index<0||r.visitor.index>plan.Count||r.visitor.decisions.Any(v=>v==null||string.IsNullOrEmpty(v.key)||v.allowed&&v.refused)||r.visitor.decisions.Select(v=>v.key).Distinct().Count()!=r.visitor.decisions.Count)throw new ArgumentException("Invalid visitor state");
            if(!string.IsNullOrEmpty(r.visitor.customer)&&(r.phase!=RunPhase.Open||r.visitor.index==0||plan[r.visitor.index-1].customer!=r.visitor.customer))throw new ArgumentException("Invalid active customer");
            if(!string.IsNullOrEmpty(r.visitor.customer)&&!r.visitor.decisions.Any(x=>x.key=="day/"+r.day+"/visit/"+r.visitor.index+"/"+r.visitor.customer))throw new ArgumentException("Missing visitor decision");
            if(!string.IsNullOrEmpty(r.visitor.offer)&&!r.inventory.Any(i=>i.id==r.visitor.offer&&i.owner==Owner.Visitor))throw new ArgumentException("Invalid offer owner");
            if(r.phase!=RunPhase.Open&&(r.settlement==null||r.settlement.day!=r.day||r.settlement.balance!=r.wallet.gold))throw new ArgumentException("Invalid settlement");
        }
    }
}
