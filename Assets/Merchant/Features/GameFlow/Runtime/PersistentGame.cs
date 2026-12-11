using System;
using System.Collections.Generic;
using System.Linq;
using Merchant.Core;
using Merchant.Features.DayCycle;
using Merchant.Features.ItemInteraction;
using Merchant.Features.Trading;
using UnityEngine;

namespace Merchant.Features.GameFlow
{
    // The checked P5 model is restored through its public commands; no private-state reflection.
    public sealed class PersistentGame
    {
        readonly LocalGameStore store;
        readonly DailyRunSettings rules;
        readonly ProgressionSettings progression;
        readonly int capacity;
        readonly string configurationHash;
        GameSave data;
        public DailyShopSession Model { get; private set; }
        public string Error { get; private set; }
        public bool StorageBlocked { get; private set; }
        public bool Loaded => data != null;
        public bool HasRun => data?.run != null;
        public bool CanContinue => HasRun && data.run.configurationHash == configurationHash;
        public int Points => data?.meta.points ?? 0;
        public bool HasStarterPerk => data != null && data.meta.starterPerk;
        public bool HasBackup => store.HasBackup;
        public bool Exists => store.Exists;
        public bool Stable => Model != null && Model.Visitor == VisitKind.None && Model.DraggingId == null;
        public int PerkCost => progression.starterPerkCost;
        public int PerkBonus => progression.starterGoldBonus;
        public string DataPath => store.PathName;

        public PersistentGame(LocalGameStore storage, DailyRunSettings settings, ProgressionSettings meta, int slots)
        {
            if (!settings || settings.ConfigurationError() != null || !meta || !meta.IsValid) throw new ArgumentException("Invalid run/progression settings");
            store = storage; rules = settings; progression = meta; capacity = slots;
            configurationHash = ConfigurationHash(settings,slots); ReloadProfile();
        }
        public void ReloadProfile()
        {
            Model = null; StorageBlocked = false;
            store.TryLoad(out data,out var error); Error = error;
            if (data?.run != null && !CanContinue) Error = "Saved run uses different game settings. Restore its settings or start a new run.";
        }
        DailyShopSession CreateModel(int initialGold)
        {
            var copy = UnityEngine.Object.Instantiate(rules); copy.startingGold = initialGold;
            try { return new DailyShopSession(copy,capacity,"persistent_shop"); }
            finally { if (Application.isPlaying) UnityEngine.Object.Destroy(copy); else UnityEngine.Object.DestroyImmediate(copy); }
        }
        public bool NewRun()
        {
            if (!Loaded) return false;
            var previous = data; var previousModel = Model;
            try {
                int initial = checked(rules.startingGold + (data.meta.starterPerk ? progression.starterGoldBonus : 0));
                Model = CreateModel(initial); data = GameSave.Copy(data);
                data.run = new SavedRun { runId=Model.RunId,configurationHash=configurationHash,initialGold=initial,
                    minimumReward=progression.minimumRunReward,pointsPerPaidDay=progression.pointsPerPaidDay };
                if (Save(new Dictionary<string,Vector2>())) return true;
            } catch(Exception e) { Error=e.Message; }
            data=previous;Model=previousModel;StorageBlocked=false;return false;
        }
        public bool Continue()
        {
            if (!CanContinue) return false;
            try {
                var model=CreateModel(data.run.initialGold);
                foreach(var c in data.run.commands) {
                    var r=Apply(model,c); if(!r.Success) throw new InvalidOperationException("Saved action cannot be restored: "+c.action+" / "+r.Code);
                }
                if(!StableModel(model) || Checkpoint(model)!=data.run.checkpoint) throw new InvalidOperationException("Restored state does not match the saved checkpoint");
                var keys=new HashSet<string>(model.Items.Select(i=>Key(model,i.Id)),StringComparer.Ordinal);
                if(data.run.positions.Any(p=>!keys.Contains(p.item))) throw new InvalidOperationException("Saved item position references an unknown item");
                Model=model;StorageBlocked=false;Error=null;return true;
            }catch(Exception e){Error=e.Message;return false;}
        }
        static bool StableModel(DailyShopSession m)=>m.Visitor==VisitKind.None&&m.DraggingId==null;
        public OperationResult Command(string action,string id=null,int slot=0)
        {
            if(Model==null || StorageBlocked) return new OperationResult{Success=false,Code="save_required",Message=Error};
            if(data.run.commands.Count>=20000) return new OperationResult{Success=false,Code="prototype_action_limit",Message="Prototype save limit reached"};
            var c=new RunCommand{action=action,item=id==null?null:Key(Model,id),slot=slot};
            var result=Apply(Model,c); if(result.Success)data.run.commands.Add(c);return result;
        }
        static OperationResult Apply(DailyShopSession m,RunCommand c)
        {
            string id=c.item==null?null:m.RunId+c.item;
            switch(c.action){
                case "next":return m.CallNext();case "buy":return m.Buy(m.Day,m.VisitId);
                case "sell":return m.Sell(m.Day,m.VisitId,id);case "reject":return m.Reject(m.Day,m.VisitId);
                case "end":return m.EndDay(m.Day);case "day":return m.StartNextDay(m.Day);
                case "store":case "counter":
                    if(m.DraggingId!=id){if(m.DraggingId!=null)return new OperationResult{Code="drag_busy"};var begin=m.BeginDrag(id);if(!begin.Success)return begin;}
                    return c.action=="store"?m.DropInSlot(c.slot):m.DropOnCounter();
                default:return new OperationResult{Code="unknown_saved_action"};
            }
        }
        public bool Save(Dictionary<string,Vector2> positions)
        {
            if(!Stable){Error="Finish the customer interaction and drag before saving.";return false;}
            var candidate=GameSave.Copy(data);candidate.run.checkpoint=Checkpoint(Model);
            candidate.run.positions=positions.Where(p=>Model.Find(p.Key)?.Owner==GoodsOwner.Player)
                .Select(p=>new SavedPosition{item=Key(Model,p.Key),x=p.Value.x,y=p.Value.y}).ToList();
            if(Model.Phase==DayPhase.Ended&&!candidate.meta.rewardedRuns.Contains(candidate.run.runId)){
                int paidDays=candidate.run.commands.Count(c=>c.action=="day")+(Model.LastSettlement!=null&&Model.LastSettlement.Survived?1:0);
                long reward=Math.Max(candidate.run.minimumReward,(long)paidDays*candidate.run.pointsPerPaidDay);
                candidate.meta.points=(int)Math.Min(int.MaxValue,(long)candidate.meta.points+reward);
                candidate.meta.rewardedRuns.Add(candidate.run.runId);
            }
            if(!store.Commit(candidate,data.revision,out var error)){Error=error;StorageBlocked=true;return false;}
            data=candidate;Error=null;StorageBlocked=false;return true;
        }
        public Dictionary<string,Vector2> RestoredPositions()=>data.run.positions.ToDictionary(p=>Model.RunId+p.item,p=>new Vector2(p.x,p.y),StringComparer.Ordinal);
        public bool BuyStarterPerk()
        {
            if(!Loaded||data.meta.starterPerk||data.meta.points<progression.starterPerkCost){Error="Not enough points, or perk already owned.";return false;}
            var candidate=GameSave.Copy(data);candidate.meta.points-=progression.starterPerkCost;candidate.meta.starterPerk=true;
            if(!store.Commit(candidate,data.revision,out var error)){Error=error;return false;}data=candidate;Error=null;return true;
        }
        public bool RestoreBackup(){if(!store.RestoreBackup(out var error)){Error=error;return false;}ReloadProfile();return Loaded;}
        static string Key(DailyShopSession m,string id)
        {
            if(id==null||!id.StartsWith(m.RunId+"/",StringComparison.Ordinal))throw new ArgumentException("Item does not belong to this run");
            return id.Substring(m.RunId.Length);
        }
        [Serializable]sealed class ItemCheck{public string key,definition;public int owner,location,slot,buy,sell;}
        [Serializable]sealed class Check{public int day,gold,phase,visit,opening;public long purchases,sales;public string reason;public List<ItemCheck> items;}
        static string Checkpoint(DailyShopSession m)
        {
            return JsonUtility.ToJson(new Check{day=m.Day,gold=m.Gold,phase=(int)m.Phase,visit=m.VisitId,opening=m.OpeningGold,purchases=m.Purchases,sales=m.Sales,reason=m.EndReason,
                items=m.Items.OrderBy(i=>Key(m,i.Id),StringComparer.Ordinal).Select(i=>{m.TryGetLocation(i.Id,out var loc);return new ItemCheck{key=Key(m,i.Id),definition=i.DefinitionId,owner=(int)i.Owner,location=(int)loc.Location,slot=loc.Slot,buy=i.PurchasePrice,sell=i.SalePrice};}).ToList()});
        }
        [Serializable]sealed class ProductStamp{public string instance,id,title,description,icon;public int buy,sell;}
        [Serializable]sealed class VisitStamp{public string id,name,offered,accepted;public int role;}
        [Serializable]sealed class DayStamp{public List<ProductStamp> products;public List<VisitStamp> visits;}
        [Serializable]sealed class SettingsStamp{public int format=1,gold,fee,maxOwned,slots;public bool repeat;public List<DayStamp> days;}
        static string ConfigurationHash(DailyRunSettings r,int slots)=>LocalGameStore.Hash(JsonUtility.ToJson(new SettingsStamp{
            gold=r.startingGold,fee=r.dailyLivingCost,maxOwned=r.maxOwnedItems,repeat=r.repeatLastDay,slots=slots,
            days=r.dayTemplates.Select(d=>new DayStamp{
                products=d.stock.Select(s=>new ProductStamp{instance=s.instanceId,id=s.product.definitionId,title=s.product.displayName,description=s.product.description,
                    icon=s.product.icon.name,buy=s.product.purchasePrice,sell=s.product.salePrice}).ToList(),
                visits=d.visits.Select(v=>new VisitStamp{id=v.customer.customerId,name=v.customer.displayName,offered=v.offeredInstanceId??"",role=(int)v.customer.role,
                    accepted=v.customer.acceptedProduct?v.customer.acceptedProduct.definitionId:""}).ToList()
            }).ToList()}));
    }
}
