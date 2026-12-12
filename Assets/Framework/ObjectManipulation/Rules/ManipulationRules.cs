using System;
using System.Collections.Generic;

namespace StarterKit.Features.ObjectManipulation.Rules
{
    public readonly struct ManipulationFacts
    {
        public readonly string ObjectKey, DropTargetKey;
        public readonly ManipulationAction Action;
        public ManipulationFacts(string objectKey, ManipulationAction action, string dropTargetKey = null)
        { ObjectKey = objectKey; Action = action; DropTargetKey = dropTargetKey; }
    }
    public interface IManipulationRule { ManipulationDecision Evaluate(ManipulationFacts facts); }

    public sealed class ActionPermissionRule : IManipulationRule
    {
        readonly bool press, drag, drop;
        public ActionPermissionRule(bool canPress, bool canDrag, bool canDrop)
        { press = canPress; drag = canDrag; drop = canDrop; }
        public ManipulationDecision Evaluate(ManipulationFacts facts)
        {
            switch (facts.Action)
            {
                case ManipulationAction.Press: return press ? ManipulationDecision.Allow() : ManipulationDecision.Deny("press_locked");
                case ManipulationAction.BeginDrag: return drag ? ManipulationDecision.Allow() : ManipulationDecision.Deny("move_locked");
                case ManipulationAction.Drop: return drop ? ManipulationDecision.Allow() : ManipulationDecision.Deny("drop_locked");
                default: return ManipulationDecision.Deny("unknown_action");
            }
        }
    }
    public sealed class DropTargetRule : IManipulationRule
    {
        readonly HashSet<string> allowed;
        public DropTargetRule(IEnumerable<string> targetKeys)
        { allowed = new HashSet<string>(targetKeys ?? Array.Empty<string>(), StringComparer.Ordinal); allowed.Remove(null); allowed.Remove(""); }
        public ManipulationDecision Evaluate(ManipulationFacts facts) => facts.Action != ManipulationAction.Drop ||
            (facts.DropTargetKey != null && allowed.Contains(facts.DropTargetKey))
            ? ManipulationDecision.Allow() : ManipulationDecision.Deny("outside_drop_area");
    }
}
