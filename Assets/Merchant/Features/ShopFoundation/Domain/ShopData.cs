using System;
using System.Collections.Generic;
using System.Linq;

namespace Merchant.Features.ShopFoundation.Domain
{
    [Serializable] public sealed class ProductRow { public string id,name,icon,finding; public int buy,sell,claimed; public bool fake; }
    [Serializable] public sealed class CustomerRow { public string id,name,role,feature,notice,productFilter; public bool scar; }
    [Serializable] public sealed class VisitRow { public int day,order; public string customer,product; }
    [Serializable] public sealed class ModifierRow { public string id,source,stat,operation; public double value; }
    [Serializable] public sealed class DifficultyRow { public string id,name; }
    [Serializable] public sealed class RelicRow { public string id,name; public int cost; }
    [Serializable] public sealed class ToolRow { public string id,name,action; public double zoom; }
    [Serializable] public sealed class NoticeRow { public string id,name,text,mark; public bool scar; }
    [Serializable] public sealed class BaseRules
    {
        public int startingGold=100,livingCost=15,ownedCapacity=6,slots=6,equipLimit=2,pointsPerDay=1,minimumReward=1;
        public bool repeatLastDay=true,identityRequired=true,appraisalRequired=true;
        public string defaultDifficulty="normal";
    }
    [Serializable] public sealed class ShopDatabase
    {
        public int format=1;public string sourceHash;
        public BaseRules rules=new BaseRules();public NoticeRow notice=new NoticeRow();
        public List<ProductRow> products=new List<ProductRow>();public List<CustomerRow> customers=new List<CustomerRow>();
        public List<VisitRow> visits=new List<VisitRow>();public List<ModifierRow> modifiers=new List<ModifierRow>();
        public List<DifficultyRow> difficulties=new List<DifficultyRow>();public List<RelicRow> relics=new List<RelicRow>();public List<ToolRow> tools=new List<ToolRow>();
        // Optional extension. An old run keeps its own empty definition set on load.
        public List<EffectRow> effectRows=new List<EffectRow>();
        public List<ProgressionNodeRow> progressionNodes=new List<ProgressionNodeRow>();
        public ProductRow Product(string id)=>products.FirstOrDefault(x=>x.id==id);
        public CustomerRow Customer(string id)=>customers.FirstOrDefault(x=>x.id==id);
        public List<VisitRow> Plan(int day)
        {
            int last=visits.Max(v=>v.day);int chosen=rules.repeatLastDay?Math.Min(day,last):day;
            return visits.Where(v=>v.day==chosen).OrderBy(v=>v.order).ToList();
        }
        public void Validate()
        {
            if(format!=1||rules==null||notice==null||products==null||customers==null||visits==null||modifiers==null||difficulties==null||relics==null||tools==null)throw new ArgumentException("Missing data tables");
            Unique(products.Select(p=>p.id),"products");Unique(customers.Select(c=>c.id),"customers");Unique(modifiers.Select(m=>m.id),"modifiers");
            Unique(difficulties.Select(d=>d.id),"difficulties");Unique(relics.Select(r=>r.id),"relics");Unique(tools.Select(t=>t.id),"tools");
            if(products.Count==0||customers.Count==0||visits.Count==0||tools.Count==0||!difficulties.Any(d=>d.id==rules.defaultDifficulty)||string.IsNullOrWhiteSpace(notice.id))throw new ArgumentException("Empty/default data missing");
            if(rules.startingGold<0||rules.livingCost<0||rules.ownedCapacity<1||rules.ownedCapacity>32||rules.slots<1||rules.slots>32||rules.equipLimit<0||rules.equipLimit>8||rules.pointsPerDay<0||rules.minimumReward<0)throw new ArgumentException("Invalid base rules");
            foreach(var p in products)if(p.buy<0||p.sell<0||p.claimed<0||string.IsNullOrWhiteSpace(p.name)||string.IsNullOrWhiteSpace(p.finding))throw new ArgumentException("Invalid product "+p.id);
            foreach(var c in customers)if((c.role!="seller"&&c.role!="buyer")||string.IsNullOrWhiteSpace(c.name)||string.IsNullOrWhiteSpace(c.feature)||(!string.IsNullOrEmpty(c.notice)&&c.notice!=notice.id)||(!string.IsNullOrEmpty(c.productFilter)&&Product(c.productFilter)==null))throw new ArgumentException("Invalid customer "+c.id);
            foreach(var v in visits)if(v.day<1||v.order<1||Customer(v.customer)==null||(Customer(v.customer).role=="seller"?Product(v.product)==null:!string.IsNullOrEmpty(v.product)))throw new ArgumentException("Invalid visit row");
            foreach(var group in visits.GroupBy(v=>v.day))if(!group.Select(v=>v.order).OrderBy(x=>x).SequenceEqual(Enumerable.Range(1,group.Count())))throw new ArgumentException("Visit order must be 1..N per day");
            if(!visits.Select(v=>v.day).Distinct().OrderBy(x=>x).SequenceEqual(Enumerable.Range(1,visits.Max(v=>v.day))))throw new ArgumentException("Day groups must be consecutive");
            foreach(var r in relics)if(r.cost<0||string.IsNullOrWhiteSpace(r.name))throw new ArgumentException("Invalid relic "+r.id);
            foreach(var t in tools)if(string.IsNullOrWhiteSpace(t.name)||t.action!="appraise"||double.IsNaN(t.zoom)||double.IsInfinity(t.zoom)||t.zoom<1||t.zoom>4)throw new ArgumentException("Unsupported tool action/zoom");
            foreach(var m in modifiers){
                if(!new[]{"starting_gold","living_cost","owned_capacity","buy_price","sell_price"}.Contains(m.stat)||!new[]{"flat","percent","multiply"}.Contains(m.operation)||double.IsNaN(m.value)||double.IsInfinity(m.value)||Math.Abs(m.value)>100000||
                    (m.operation=="multiply"&&m.value<0)||(!difficulties.Any(d=>m.source=="difficulty."+d.id)&&!relics.Any(r=>m.source=="relic."+r.id)))throw new ArgumentException("Invalid modifier "+m.id);
            }
            EffectValidation.Definitions(this);
            ProgressionRules.Validate(this);
        }
        static void Unique(IEnumerable<string> values,string table){var ids=values.ToArray();if(ids.Any(string.IsNullOrWhiteSpace)||ids.Distinct(StringComparer.Ordinal).Count()!=ids.Length)throw new ArgumentException("Duplicate/empty ID in "+table);}
    }
    public sealed class NumberRules
    {
        readonly ShopDatabase data;readonly HashSet<string> sources;readonly Dictionary<string,int> levels;
        public NumberRules(ShopDatabase data,IEnumerable<string> active,IEnumerable<SourceLevel> sourceLevels=null){this.data=data;sources=new HashSet<string>(active,StringComparer.Ordinal);levels=(sourceLevels??Enumerable.Empty<SourceLevel>()).ToDictionary(x=>x.source,x=>x.level,StringComparer.Ordinal);}
        public int Value(string stat,int basis)
        {
            return (int)Evaluate(stat,basis).Value;
        }
        public StatEvaluation Evaluate(string stat,double basis)=>StatEvaluator.Evaluate(StatPolicy.For(stat),basis,LegacyTerms(stat),dataHash:data.sourceHash);
        internal IEnumerable<StatTerm> LegacyTerms(string stat)=>data.modifiers.Where(m=>m.stat==stat).Select(m=>
            new StatTerm("legacy/"+m.id,m.source,m.operation,m.value,stacks:SourceRank(m.source),applied:sources.Contains(m.source),reason:sources.Contains(m.source)?"matched":"inactive_source"));
        public int SourceRank(string source)=>levels.TryGetValue(source,out var rank)?rank:1;
    }
}
