using UnityEngine;

namespace StarterKit.Features.ObjectManipulation.RuleBindings
{
    // Ordered AND composition. Inspector references are explicit; null/disabled/mistyped rules deny.
    public sealed class ManipulationPolicy : MonoBehaviour, IManipulationGuard
    {
        public MonoBehaviour[] conditions = new MonoBehaviour[0];
        bool evaluating;
        public ManipulationDecision Evaluate(ManipulationAttempt attempt)
        {
            if (evaluating) return ManipulationDecision.Deny("policy_cycle");
            if (!isActiveAndEnabled || conditions == null) return ManipulationDecision.Deny("policy_unavailable");
            evaluating = true;
            try
            {
                foreach (var source in conditions)
                {
                    if (!source || !source.isActiveAndEnabled || !(source is IManipulationGuard condition))
                        return ManipulationDecision.Deny("condition_unavailable");
                    var decision = condition.Evaluate(attempt);
                    if (!decision.Allowed) return decision;
                }
                return ManipulationDecision.Allow();
            }
            finally { evaluating = false; }
        }
    }
}
