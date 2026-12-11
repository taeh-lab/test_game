using System;
using System.Collections.Generic;
using System.Linq;

namespace Merchant.Features.ShopFoundation.Domain
{
    [Serializable]
    public sealed class EffectRow
    {
        public string id, source, stat, operation, tool, product, action;
        public double value;
        public string stacking = "unique", lifetime = "run";
        public int maxStacks = 1;
    }

    [Serializable]
    public sealed class ActiveEffectState
    {
        public string instanceId, definitionId, sourceId, targetId;
        public int stacks = 1;
    }

    public static class EffectValidation
    {
        public static IEnumerable<EffectRow> Rows(ShopDatabase data) => data.effectRows ?? Enumerable.Empty<EffectRow>();
        public static IEnumerable<ActiveEffectState> Active(RunState run) => run.activeEffects ?? Enumerable.Empty<ActiveEffectState>();

        public static void Definitions(ShopDatabase data)
        {
            var rows = Rows(data).ToArray();
            if (rows.Any(r => r == null || string.IsNullOrWhiteSpace(r.id)) || rows.Select(r => r.id).Distinct().Count() != rows.Length)
                throw new ArgumentException("Duplicate/empty effect ID");
            foreach (var row in rows)
            {
                if (row.stat != "tool_zoom" || row.lifetime != "run" ||
                    !new[] { "flat", "percent", "multiply" }.Contains(row.operation) || !StatEvaluator.Finite(row.value) ||
                    Math.Abs(row.value) > 100000 || (row.operation == "multiply" && row.value < 0) ||
                    !new[] { "unique", "stack" }.Contains(row.stacking) || row.maxStacks < 1 || row.maxStacks > 16 ||
                    (row.stacking == "unique" && row.maxStacks != 1) ||
                    (row.source != "runtime" && !data.difficulties.Any(d => row.source == "difficulty." + d.id) &&
                        !data.relics.Any(r => row.source == "relic." + r.id)) ||
                    (!string.IsNullOrEmpty(row.tool) && !data.tools.Any(t => t.id == row.tool)) ||
                    (!string.IsNullOrEmpty(row.product) && data.Product(row.product) == null) ||
                    (!string.IsNullOrEmpty(row.action) && row.action != "appraise"))
                    throw new ArgumentException("Unsupported effect definition: " + row.id);
            }
        }

        public static void State(RunState run)
        {
            var active = Active(run).ToArray();
            if (active.Length > 64 || active.Any(s => s == null || !Guid.TryParseExact(s.instanceId, "N", out _) ||
                string.IsNullOrWhiteSpace(s.sourceId) || s.sourceId.Length > 128 || !run.database.tools.Any(t => t.id == s.targetId)))
                throw new ArgumentException("Invalid active effects");
            if (active.Select(s => s.instanceId).Distinct().Count() != active.Length ||
                active.GroupBy(s => new { s.definitionId, s.sourceId, s.targetId }).Any(g => g.Count() > 1))
                throw new ArgumentException("Duplicate active effect instance/source");
            foreach (var state in active)
            {
                var row = Rows(run.database).FirstOrDefault(r => r.id == state.definitionId);
                if (row == null || row.source != "runtime" || state.stacks < 1 || state.stacks > row.maxStacks ||
                    (!string.IsNullOrEmpty(row.tool) && row.tool != state.targetId))
                    throw new ArgumentException("Invalid active effect definition/target");
            }
        }
    }

    // Runtime effects are owned by this service; evaluation remains a read-only query.
    public sealed class EffectService
    {
        readonly RunState run;
        readonly NumberRules numbers;
        readonly Signals signals;
        public int Revision { get; private set; }
        public EffectService(RunState run, NumberRules numbers, Signals signals)
        { this.run = run; this.numbers = numbers; this.signals = signals; }

        public ActionResult Register(string definitionId, string sourceId, string toolId)
        {
            var row = EffectValidation.Rows(run.database).FirstOrDefault(r => r.id == definitionId);
            if (run.phase != RunPhase.Open || row == null || row.source != "runtime" || string.IsNullOrWhiteSpace(sourceId) ||
                sourceId.Length > 128 || !run.database.tools.Any(t => t.id == toolId) ||
                (!string.IsNullOrEmpty(row.tool) && row.tool != toolId)) return ActionResult.No("effect_target_invalid");
            if (EffectValidation.Active(run).Any(s => s.definitionId == definitionId && s.sourceId == sourceId && s.targetId == toolId))
                return ActionResult.No("effect_already_registered");
            if (EffectValidation.Active(run).Count() >= 64) return ActionResult.No("effect_limit");
            if (run.activeEffects == null) run.activeEffects = new List<ActiveEffectState>();
            var state = new ActiveEffectState { instanceId = Guid.NewGuid().ToString("N"), definitionId = definitionId,
                sourceId = sourceId, targetId = toolId };
            run.activeEffects.Add(state);Revision++;signals.Emit("effect.registered", state.instanceId, state.stacks);
            return ActionResult.Yes();
        }

        public ActionResult AddStack(string instanceId)
        {
            var state = EffectValidation.Active(run).FirstOrDefault(s => s.instanceId == instanceId);
            var row = EffectValidation.Rows(run.database).FirstOrDefault(r => r.id == state?.definitionId);
            if (run.phase != RunPhase.Open || row?.stacking != "stack" || state.stacks >= row.maxStacks)
                return ActionResult.No("effect_cannot_stack");
            state.stacks++;Revision++;signals.Emit("effect.stacked", state.instanceId, state.stacks);return ActionResult.Yes();
        }

        public ActionResult Remove(string definitionId, string sourceId, string toolId)
        {
            var state = EffectValidation.Active(run).FirstOrDefault(s => s.definitionId == definitionId && s.sourceId == sourceId && s.targetId == toolId);
            if (run.phase != RunPhase.Open || state == null) return ActionResult.No("effect_not_registered");
            run.activeEffects.Remove(state);Revision++;signals.Emit("effect.removed", state.instanceId);return ActionResult.Yes();
        }

        public StatEvaluation Evaluate(string stat, double basis, EvaluationContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var terms = numbers.LegacyTerms(stat).ToList();
            foreach (var row in EffectValidation.Rows(run.database).Where(r => r.stat == stat))
            {
                string reason = !string.IsNullOrEmpty(row.tool) && row.tool != context.ToolId ? "tool_mismatch" :
                    !string.IsNullOrEmpty(row.product) && row.product != context.ProductId ? "product_mismatch" :
                    !string.IsNullOrEmpty(row.action) && row.action != context.Action ? "action_mismatch" : "matched";
                if (row.source == "runtime")
                {
                    var instances = EffectValidation.Active(run).Where(s => s.definitionId == row.id && s.targetId == context.ToolId).ToArray();
                    if (instances.Length == 0) terms.Add(new StatTerm("effect/" + row.id, "runtime", row.operation, row.value,
                        applied: false, reason: reason == "matched" ? "not_registered" : reason));
                    foreach (var state in instances) terms.Add(new StatTerm("effect/" + row.id + "/" + state.instanceId,
                        state.sourceId, row.operation, row.value, state.stacks, reason == "matched", reason));
                }
                else
                {
                    bool enabled = run.activeSources.Contains(row.source);
                    terms.Add(new StatTerm("effect/" + row.id, row.source, row.operation, row.value,
                        stacks: numbers.SourceRank(row.source), applied: enabled && reason == "matched", reason: enabled ? reason : "inactive_source"));
                }
            }
            return StatEvaluator.Evaluate(StatPolicy.For(stat), basis, terms, context, run.database.sourceHash, Revision);
        }
    }
}
