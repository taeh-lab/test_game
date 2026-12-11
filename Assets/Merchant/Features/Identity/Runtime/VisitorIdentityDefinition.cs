using UnityEngine;

namespace Merchant.Features.Identity
{
    [CreateAssetMenu(menuName="Merchant/Identity/Visitor Identity",fileName="VisitorIdentity")]
    public sealed class VisitorIdentityDefinition:ScriptableObject
    {
        public string customerId,declaredName;
        [TextArea]public string observedFeature;
        public bool leftEyeScar;
        [Tooltip("Ground truth for future event consumers; never used to auto-select the player's decision.")]
        public string wantedNoticeId;
    }
    [System.Serializable]public sealed class IdentityData
    {
        public string customerId,declaredName,observedFeature,wantedNoticeId;
        public bool leftEyeScar;
    }
}
