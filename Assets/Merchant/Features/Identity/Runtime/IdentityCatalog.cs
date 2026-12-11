using System;
using System.Linq;
using Merchant.Features.DayCycle;
using Merchant.Features.GameFlow;
using UnityEngine;

namespace Merchant.Features.Identity
{
    [CreateAssetMenu(menuName="Merchant/Identity/Catalog",fileName="IdentityCatalog")]
    public sealed class IdentityCatalog:ScriptableObject
    {
        public WantedNoticeDefinition notice;
        public VisitorIdentityDefinition[] visitors=Array.Empty<VisitorIdentityDefinition>();
        public bool requireNoticeRead=true,requireExamination=true;
        public string ConfigurationError(DailyRunSettings settings)
        {
            if(!settings||settings.ConfigurationError()!=null)return "Invalid run configuration.";
            if(!notice||string.IsNullOrWhiteSpace(notice.noticeId)||string.IsNullOrWhiteSpace(notice.wantedName)||string.IsNullOrWhiteSpace(notice.identifyingMark))return "Wanted notice needs ID, name and mark.";
            if(visitors==null||visitors.Length==0||visitors.Any(v=>!v||string.IsNullOrWhiteSpace(v.customerId)||string.IsNullOrWhiteSpace(v.declaredName)||string.IsNullOrWhiteSpace(v.observedFeature))||
                visitors.Select(v=>v.customerId).Distinct(StringComparer.Ordinal).Count()!=visitors.Length)return "Identity profiles require unique IDs, names and visible features.";
            foreach(var p in visitors)if(!string.IsNullOrEmpty(p.wantedNoticeId)&&(p.wantedNoticeId!=notice.noticeId||p.leftEyeScar!=notice.leftEyeScar))return "Wanted profile must match the notice's mark.";
            foreach(var customer in settings.dayTemplates.SelectMany(t=>t.visits).Select(v=>v.customer)){
                var p=visitors.FirstOrDefault(v=>v.customerId==customer.customerId);
                if(!p||p.declaredName!=customer.displayName)return "Each customer requires a matching identity profile/name.";
                var appearance=customer.visualPrefab.GetComponent<VisitorIdentityAppearance>();
                if(p.leftEyeScar!=(appearance&&appearance.HasLeftEyeScar))return "Portrait feature and customer prefab mark differ.";
            }
            return null;
        }
        public IdentityData[] Snapshot()=>visitors.Select(v=>new IdentityData{customerId=v.customerId,declaredName=v.declaredName,
            observedFeature=v.observedFeature,wantedNoticeId=v.wantedNoticeId,leftEyeScar=v.leftEyeScar}).ToArray();
        [Serializable]sealed class Stamp{public int version=1;public string noticeId,name,description,mark;public bool scar,requireNotice,requireExam;public IdentityData[] visitors;}
        public string ConfigurationStamp()=>LocalGameStore.Hash(JsonUtility.ToJson(new Stamp{noticeId=notice.noticeId,name=notice.wantedName,description=notice.description,
            mark=notice.identifyingMark,scar=notice.leftEyeScar,requireNotice=requireNoticeRead,requireExam=requireExamination,
            visitors=Snapshot().OrderBy(v=>v.customerId,StringComparer.Ordinal).ToArray()}));
    }
}
