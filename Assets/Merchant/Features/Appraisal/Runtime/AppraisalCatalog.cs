using System;
using System.Collections.Generic;
using System.Linq;
using Merchant.Features.DayCycle;
using Merchant.Features.GameFlow;
using UnityEngine;

namespace Merchant.Features.Appraisal
{
    [Serializable] public sealed class AppraisalEntry
    {
        public string definitionId;
        public bool counterfeit;
        [Min(0)] public int claimedValue,confirmedValue;
        [TextArea] public string finding;
    }
    [CreateAssetMenu(menuName="Merchant/Appraisal/Catalog",fileName="AppraisalCatalog")]
    public sealed class AppraisalCatalog : ScriptableObject
    {
        public AppraisalToolDefinition tool;
        public bool requireAppraisalBeforeSale=true;
        public AppraisalEntry[] entries=Array.Empty<AppraisalEntry>();
        public AppraisalEntry Find(string id)=>entries==null?null:Array.Find(entries,e=>e!=null&&e.definitionId==id);
        public string ConfigurationError(DailyRunSettings settings)
        {
            if(!settings||settings.ConfigurationError()!=null)return "Run settings are missing or invalid.";
            if(!tool||string.IsNullOrWhiteSpace(tool.toolId)||string.IsNullOrWhiteSpace(tool.displayName))return "Appraisal tool requires ID and name.";
            if(entries==null||entries.Length==0)return "Appraisal entries are empty.";
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var entry in entries)if(entry==null||string.IsNullOrWhiteSpace(entry.definitionId)||!ids.Add(entry.definitionId)||
                entry.claimedValue<0||entry.confirmedValue<0||string.IsNullOrWhiteSpace(entry.finding))return "Appraisal entries require unique IDs, values and findings.";
            foreach(var item in settings.dayTemplates.SelectMany(d=>d.stock)){
                var rule=Find(item.product.definitionId);
                if(rule==null||rule.confirmedValue!=item.product.salePrice)return "Every product requires an appraisal entry matching its actual sale price.";
            }
            return null;
        }
        [Serializable]sealed class Stamp{public int version=1;public string toolId;public bool require;public AppraisalEntry[] rules;}
        public string ConfigurationStamp()=>LocalGameStore.Hash(JsonUtility.ToJson(new Stamp{toolId=tool.toolId,require=requireAppraisalBeforeSale,
            rules=entries.OrderBy(e=>e.definitionId,StringComparer.Ordinal).ToArray()}));
    }
}
