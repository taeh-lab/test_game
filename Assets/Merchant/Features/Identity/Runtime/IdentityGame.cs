using System;
using System.Collections.Generic;
using System.Linq;
using Merchant.Core;
using Merchant.Features.Appraisal;
using Merchant.Features.GameFlow;
using Merchant.Features.DayCycle;
using Merchant.Features.ItemInteraction;
using Merchant.Features.Trading;
using UnityEngine;

namespace Merchant.Features.Identity
{
    // The checked P5 model is restored through its public commands; no private-state reflection.
    public sealed class IdentityGame
    {
        readonly LocalGameStore store;
        readonly DailyRunSettings rules;
        readonly ProgressionSettings progression;
        readonly int capacity;
        readonly string configurationHash;
        readonly Dictionary<string,AppraisalEntry> appraisalRules;
        readonly bool requireAppraisal;
        readonly Dictionary<string,IdentityData> identities;
        readonly bool requireNotice,requireExamination;
        HashSet<string> examined=new HashSet<string>(StringComparer.Ordinal),allowed=new HashSet<string>(StringComparer.Ordinal),
            refused=new HashSet<string>(StringComparer.Ordinal),visited=new HashSet<string>(StringComparer.Ordinal);
        bool noticeRead;
        public string NoticeId { get; }
        public string NoticeName { get; }
        public string NoticeDescription { get; }
        public string NoticeMark { get; }
        public bool NoticeScar { get; }
        public bool PosterRead=>noticeRead;
        public int ExaminedCount=>examined.Count;
        public int AllowedCount=>allowed.Count;
        public int RefusedCount=>refused.Count;
        public string CurrentVisitKey=>VisitKey(Model);
        public IdentityData CurrentIdentity=>Model?.CurrentCustomer&&identities.TryGetValue(Model.CurrentCustomer.customerId,out var p)?p:null;
        public bool EntryAllowed=>CurrentVisitKey!=null&&allowed.Contains(CurrentVisitKey);
        public bool EntryPending=>Model?.CurrentCustomer&&!EntryAllowed;
        public bool VisitorExamined=>CurrentVisitKey!=null&&examined.Contains(CurrentVisitKey);
        public bool CanDecideEntry=>EntryPending&&!StorageBlocked&&Model.DraggingId==null&&
            (!requireNotice||noticeRead)&&(!requireExamination||VisitorExamined);
        HashSet<string> known=new HashSet<string>(StringComparer.Ordinal);
        public string ToolId { get; }
        public string ToolName { get; }
        public bool SaleNeedsAppraisal => requireAppraisal;
        public string SavedRunId => data?.run?.runId;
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

        public IdentityGame(LocalGameStore storage, DailyRunSettings settings, ProgressionSettings meta, int slots, AppraisalCatalog appraisal, IdentityCatalog identityCatalog)
        {
            if (!settings || settings.ConfigurationError() != null || !meta || !meta.IsValid) throw new ArgumentException("Invalid run/progression settings");
            store = storage; rules = settings; progression = meta; capacity = slots;
            if(!appraisal||appraisal.ConfigurationError(settings)!=null)throw new ArgumentException("Invalid appraisal configuration");
            appraisalRules=appraisal.entries.ToDictionary(e=>e.definitionId,e=>new AppraisalEntry{definitionId=e.definitionId,counterfeit=e.counterfeit,
                claimedValue=e.claimedValue,confirmedValue=e.confirmedValue,finding=e.finding},StringComparer.Ordinal);
            requireAppraisal=appraisal.requireAppraisalBeforeSale;ToolId=appraisal.tool.toolId;ToolName=appraisal.tool.displayName;
            if(!identityCatalog||identityCatalog.ConfigurationError(settings)!=null)throw new ArgumentException("Invalid identity configuration");
            identities=identityCatalog.Snapshot().ToDictionary(p=>p.customerId,p=>p,StringComparer.Ordinal);
            requireNotice=identityCatalog.requireNoticeRead;requireExamination=identityCatalog.requireExamination;
            NoticeId=identityCatalog.notice.noticeId;NoticeName=identityCatalog.notice.wantedName;NoticeDescription=identityCatalog.notice.description;
            NoticeMark=identityCatalog.notice.identifyingMark;NoticeScar=identityCatalog.notice.leftEyeScar;
            configurationHash=LocalGameStore.Hash(ConfigurationHash(settings,slots)+"|identity-v1|"+appraisal.ConfigurationStamp()+identityCatalog.ConfigurationStamp());ReloadProfile();
        }
        public void ReloadProfile()
        {
            Model = null; StorageBlocked = false; known.Clear(); noticeRead=false;examined.Clear();allowed.Clear();refused.Clear();visited.Clear();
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
            var previous = data; var previousModel = Model; var previousKnown=known;var oldRead=noticeRead;var oldExamined=examined;var oldAllowed=allowed;var oldRefused=refused;var oldVisited=visited;
            try {
                int initial = checked(rules.startingGold + (data.meta.starterPerk ? progression.starterGoldBonus : 0));
                Model = CreateModel(initial); data = GameSave.Copy(data); known=new HashSet<string>(StringComparer.Ordinal);noticeRead=false;
                examined=new HashSet<string>(StringComparer.Ordinal);allowed=new HashSet<string>(StringComparer.Ordinal);
                refused=new HashSet<string>(StringComparer.Ordinal);visited=new HashSet<string>(StringComparer.Ordinal);
                data.run = new SavedRun { runId=Model.RunId,configurationHash=configurationHash,initialGold=initial,
                    minimumReward=progression.minimumRunReward,pointsPerPaidDay=progression.pointsPerPaidDay };
                if (Save(new Dictionary<string,Vector2>())) return true;
            } catch(Exception e) { Error=e.Message; }
            data=previous;Model=previousModel;known=previousKnown;noticeRead=oldRead;examined=oldExamined;allowed=oldAllowed;refused=oldRefused;visited=oldVisited;StorageBlocked=false;return false;
        }
        public bool Continue()
        {
            if (!CanContinue) return false;
            try {
                var model=CreateModel(data.run.initialGold);var replayedVisits=new HashSet<string>(StringComparer.Ordinal);
                var decisionProof=JsonUtility.FromJson<IdentityCheckpoint>(data.run.checkpoint);
                if(decisionProof==null||decisionProof.format!=2||decisionProof.allowed==null||decisionProof.refused==null)
                    throw new InvalidOperationException("Missing identity decision checkpoint");
                foreach(var c in data.run.commands) {
                    if((c.action=="buy"||c.action=="sell")&&!decisionProof.allowed.Contains(VisitKey(model)))
                        throw new InvalidOperationException("Saved trade has no entry approval");
                    if(c.action=="reject"&&!decisionProof.allowed.Contains(VisitKey(model))&&!decisionProof.refused.Contains(VisitKey(model)))
                        throw new InvalidOperationException("Saved refusal has no identity decision");
                    var r=Apply(model,c); if(!r.Success) throw new InvalidOperationException("Saved action cannot be restored: "+c.action+" / "+r.Code);
                    if(c.action=="next")replayedVisits.Add(VisitKey(model));
                }
                var packed=JsonUtility.FromJson<IdentityCheckpoint>(data.run.checkpoint);
                if(packed==null||packed.format!=2||packed.modelCheckpoint==null||packed.knownItems==null||packed.knownItems.Count>256||
                    packed.knownItems.Distinct(StringComparer.Ordinal).Count()!=packed.knownItems.Count||
                    !StableModel(model)||Checkpoint(model)!=packed.modelCheckpoint)throw new InvalidOperationException("Restored appraisal checkpoint mismatch");
                var keys=new HashSet<string>(model.Items.Select(i=>Key(model,i.Id)),StringComparer.Ordinal);
                if(data.run.positions.Any(p=>!keys.Contains(p.item))) throw new InvalidOperationException("Saved item position references an unknown item");
                if(packed.knownItems.Any(k=>!keys.Contains(k)))throw new InvalidOperationException("Appraisal references an unknown item");
                if(!ValidHistory(packed.examined,replayedVisits)||!ValidHistory(packed.allowed,replayedVisits)||!ValidHistory(packed.refused,replayedVisits)||
                    packed.allowed.Intersect(packed.refused,StringComparer.Ordinal).Any()||
                    (requireExamination&&packed.allowed.Concat(packed.refused).Any(k=>!packed.examined.Contains(k)))||
                    (requireNotice&&packed.allowed.Concat(packed.refused).Any()&&!packed.noticeRead))throw new InvalidOperationException("Invalid identity decision history");
                examined=new HashSet<string>(packed.examined,StringComparer.Ordinal);allowed=new HashSet<string>(packed.allowed,StringComparer.Ordinal);
                refused=new HashSet<string>(packed.refused,StringComparer.Ordinal);visited=replayedVisits;noticeRead=packed.noticeRead;
                known=new HashSet<string>(packed.knownItems,StringComparer.Ordinal);Model=model;StorageBlocked=false;Error=null;return true;
            }catch(Exception e){Error=e.Message;return false;}
        }
        static bool StableModel(DailyShopSession m)=>m.Visitor==VisitKind.None&&m.DraggingId==null;
        public OperationResult Command(string action,string id=null,int slot=0)
        {
            if(Model==null || StorageBlocked) return new OperationResult{Success=false,Code="save_required",Message=Error};
            if(data.run.commands.Count>=20000) return new OperationResult{Success=false,Code="prototype_action_limit",Message="Prototype save limit reached"};
            if((action=="buy"||action=="sell")&&!EntryAllowed)return new OperationResult{Code="entry_decision_required"};
            if(action=="reject"&&!EntryAllowed&&!refused.Contains(CurrentVisitKey))return new OperationResult{Code="entry_decision_required"};
            if(action=="sell"&&requireAppraisal&&!IsAppraised(id))return new OperationResult{Success=false,Code="appraisal_required",Message="Use the lens before selling"};
            var c=new RunCommand{action=action,item=id==null?null:Key(Model,id),slot=slot};
            var result=Apply(Model,c); if(result.Success){data.run.commands.Add(c);if(action=="next")visited.Add(CurrentVisitKey);}return result;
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
            var candidate=GameSave.Copy(data);candidate.run.checkpoint=PackCheckpoint();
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


        static string VisitKey(DailyShopSession m)=>m?.CurrentCustomer?"day/"+m.Day+"/visit/"+m.VisitId+"/"+m.CurrentCustomer.customerId:null;
        static bool ValidHistory(List<string> values,HashSet<string> actual)=>values!=null&&values.Count<=20000&&
            values.Distinct(StringComparer.Ordinal).Count()==values.Count&&values.All(k=>k!=null&&actual.Contains(k));
        public OperationResult ReadNotice()
        {
            if(Model==null||StorageBlocked)return new OperationResult{Code="notice_unavailable"};
            if(noticeRead)return new OperationResult{Code="already_read"};
            noticeRead=true;return new OperationResult{Success=true,Code="ok"};
        }
        public OperationResult ExamineVisitor()
        {
            if(Model?.CurrentCustomer==null||StorageBlocked||Model.DraggingId!=null)return new OperationResult{Code="visitor_unavailable"};
            if(!examined.Add(CurrentVisitKey))return new OperationResult{Code="already_examined"};
            return new OperationResult{Success=true,Code="ok"};
        }
        public OperationResult DecideEntry(bool admit)
        {
            if(Model?.CurrentCustomer==null||StorageBlocked||Model.DraggingId!=null||Model.Phase!=DayPhase.Trading)return new OperationResult{Code="visitor_unavailable"};
            var key=CurrentVisitKey;
            if(allowed.Contains(key)||refused.Contains(key))return new OperationResult{Code="already_decided"};
            if(requireNotice&&!noticeRead)return new OperationResult{Code="read_notice_first"};
            if(requireExamination&&!VisitorExamined)return new OperationResult{Code="examine_visitor_first"};
            if(admit){allowed.Add(key);return new OperationResult{Success=true,Code="ok"};}
            refused.Add(key);var result=Command("reject");if(!result.Success)refused.Remove(key);return result;
        }
        public AppraisalEntry RuleFor(string id)
        {
            var item=Model?.Find(id);return item!=null&&appraisalRules.TryGetValue(item.DefinitionId,out var rule)?rule:null;
        }
        public bool IsAppraised(string id)=>Model?.Find(id)!=null&&known.Contains(Key(Model,id));
        public OperationResult Appraise(string id)
        {
            if(Model==null||StorageBlocked||Model.Phase!=DayPhase.Trading||Model.DraggingId!=null||!Model.Visible(id)||RuleFor(id)==null)
                return new OperationResult{Code="appraisal_unavailable"};
            if(!known.Add(Key(Model,id)))return new OperationResult{Code="already_appraised"};
            return new OperationResult{Success=true,Code="ok",Message=RuleFor(id).finding};
        }
        [Serializable]sealed class IdentityCheckpoint
        {
            public int format=2;
            public string modelCheckpoint;
            public List<string> knownItems=new List<string>();
            public bool noticeRead;
            public List<string> examined=new List<string>(),allowed=new List<string>(),refused=new List<string>();
        }
        string PackCheckpoint()
        {
            var active=new HashSet<string>(Model.Items.Select(i=>Key(Model,i.Id)),StringComparer.Ordinal);
            return JsonUtility.ToJson(new IdentityCheckpoint{modelCheckpoint=Checkpoint(Model),
                knownItems=known.Where(active.Contains).OrderBy(k=>k,StringComparer.Ordinal).ToList(),noticeRead=noticeRead,
                examined=examined.OrderBy(k=>k,StringComparer.Ordinal).ToList(),allowed=allowed.OrderBy(k=>k,StringComparer.Ordinal).ToList(),
                refused=refused.OrderBy(k=>k,StringComparer.Ordinal).ToList()});
        }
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
