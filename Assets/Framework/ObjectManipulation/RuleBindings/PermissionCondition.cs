using StarterKit.Features.ObjectManipulation.Rules;
using UnityEngine;

namespace StarterKit.Features.ObjectManipulation.RuleBindings
{
    // Standalone switches for tests/static objects. A future ownership adapter can implement the same guard contract.
    public sealed class PermissionCondition : MonoBehaviour, IManipulationGuard
    {
        public bool canPress = true, canDrag = true, canDrop = true;
        public ManipulationDecision Evaluate(ManipulationAttempt attempt) => new ActionPermissionRule(canPress, canDrag, canDrop)
            .Evaluate(new ManipulationFacts(attempt.Target.Key, attempt.Action));
    }
}
