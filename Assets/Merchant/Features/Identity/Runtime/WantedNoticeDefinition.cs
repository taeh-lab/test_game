using UnityEngine;

namespace Merchant.Features.Identity
{
    [CreateAssetMenu(menuName="Merchant/Identity/Wanted Notice",fileName="WantedNotice")]
    public sealed class WantedNoticeDefinition:ScriptableObject
    {
        public string noticeId="ash_courier",wantedName="THE ASH COURIER";
        [TextArea]public string description="Travels under borrowed names. Compare physical features, not the claimed name.";
        [TextArea]public string identifyingMark="A diagonal scar crosses the LEFT eye (viewer-left).";
        public bool leftEyeScar=true;
    }
}
