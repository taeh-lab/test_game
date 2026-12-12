using System;
using StarterKit.Features.CommonTools.Requirements;
using StarterKit.Features.ObjectManipulation;
using UnityEngine;

namespace StarterKit.Features.CommonTools.Adapters
{
    public sealed class RequirementManipulationGuard : MonoBehaviour, IManipulationGuard
    {
        IRequirement rule; Func<ManipulationAttempt, RequirementFacts> facts;
        public void Bind(IRequirement rule, Func<ManipulationAttempt, RequirementFacts> facts) { this.rule = rule; this.facts = facts; }
        public ManipulationDecision Evaluate(ManipulationAttempt attempt)
        {
            if (!isActiveAndEnabled || rule == null || facts == null) return ManipulationDecision.Deny("requirement_unavailable");
            try { var result = RequirementCheck.Evaluate(rule, facts(attempt)); return result.Passed ? ManipulationDecision.Allow() : ManipulationDecision.Deny(result.Code); }
            catch { return ManipulationDecision.Deny("requirement_error"); }
        }
    }
}
