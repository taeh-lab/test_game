using UnityEngine;

namespace Merchant.Features.Appraisal
{
    [CreateAssetMenu(menuName="Merchant/Appraisal/Tool",fileName="AppraisalTool")]
    public sealed class AppraisalToolDefinition : ScriptableObject
    {
        public string toolId="magnifying_lens",displayName="MAGNIFYING LENS";
        [TextArea] public string description="Inspect the maker's mark and material through the lens.";
    }
}
