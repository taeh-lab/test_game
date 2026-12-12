using System;
using System.Linq;
using StarterKit.Features.ObjectManipulation.Rules;
using UnityEngine;

namespace StarterKit.Features.ObjectManipulation.RuleBindings
{
    [Serializable] public sealed class RectDropRegion { public string key; public RectTransform rect; }
    // Geometry adapter only: all four displayed object corners must fit in an enabled configured region.
    public sealed class RectDropCondition : MonoBehaviour, IManipulationGuard
    {
        public RectDropRegion[] regions = Array.Empty<RectDropRegion>();
        public ManipulationDecision Evaluate(ManipulationAttempt attempt)
        {
            if (attempt.Action != ManipulationAction.Drop) return ManipulationDecision.Allow();
            if (!attempt.Target || regions == null || regions.Length == 0) return ManipulationDecision.Deny("drop_area_unconfigured");
            if (regions.Any(r => r == null || string.IsNullOrWhiteSpace(r.key) || !r.rect) || regions.Select(r => r.key).Distinct().Count() != regions.Length)
                return ManipulationDecision.Deny("drop_area_unconfigured");
            var corners = new Vector3[4]; ((RectTransform)attempt.Target.transform).GetWorldCorners(corners);
            string target = null;
            foreach (var region in regions)
            {
                if (!region.rect.gameObject.activeInHierarchy) continue;
                bool inside = true;
                foreach (var corner in corners) if (!region.rect.rect.Contains(region.rect.InverseTransformPoint(corner))) inside = false;
                if (inside) { target = region.key; break; }
            }
            return new DropTargetRule(regions.Select(r => r.key)).Evaluate(new ManipulationFacts(attempt.Target.Key, attempt.Action, target));
        }
    }
}
