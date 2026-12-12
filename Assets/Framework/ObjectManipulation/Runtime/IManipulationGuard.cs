using UnityEngine;

namespace StarterKit.Features.ObjectManipulation
{
    public readonly struct ManipulationAttempt
    {
        public readonly ManipulableObject Target;
        public readonly ManipulationAction Action;
        public readonly Vector2 ScreenPoint;
        public readonly Camera Camera;
        public ManipulationAttempt(ManipulableObject target, ManipulationAction action, Vector2 point, Camera camera)
        { Target = target; Action = action; ScreenPoint = point; Camera = camera; }
    }
    // Optional external dependency. Input does not reference any concrete rule module.
    public interface IManipulationGuard { ManipulationDecision Evaluate(ManipulationAttempt attempt); }
    public readonly struct ManipulationRejection
    {
        public readonly ManipulationAttempt Attempt;
        public readonly string Code;
        public ManipulationRejection(ManipulationAttempt attempt, string code) { Attempt = attempt; Code = code; }
    }
}
