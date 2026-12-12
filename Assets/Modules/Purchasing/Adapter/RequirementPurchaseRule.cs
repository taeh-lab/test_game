using System;
using StarterKit.Features.CommonTools.Requirements;
using StarterKit.Features.Purchasing;

namespace StarterKit.Features.CommonTools.Adapters
{
    public sealed class RequirementPurchaseRule : IPurchaseRule
    {
        readonly IRequirement requirement;
        readonly Func<string, PurchaseSnapshot, RequirementFacts> facts;
        public RequirementPurchaseRule(IRequirement requirement, Func<string, PurchaseSnapshot, RequirementFacts> facts)
        { this.requirement = requirement ?? throw new ArgumentNullException(nameof(requirement)); this.facts = facts ?? throw new ArgumentNullException(nameof(facts)); }
        public PurchaseDecision Evaluate(string offerId, PurchaseSnapshot state)
        {
            try { var result = RequirementCheck.Evaluate(requirement, facts(offerId, state)); return result.Passed ? PurchaseDecision.Allow() : PurchaseDecision.Deny(result.Code); }
            catch { return PurchaseDecision.Deny("requirement_error"); }
        }
    }
}
