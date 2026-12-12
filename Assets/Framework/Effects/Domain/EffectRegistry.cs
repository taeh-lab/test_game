using System;
using System.Collections.Generic;
using System.Linq;

namespace StarterKit.Features.Effects
{
    // State transitions only. Querying does not tick time, register effects or change a basis value.
    public sealed class EffectRegistry : IEffectReader, IEffectCommands
    {
        readonly EffectCatalog catalog;
        readonly IEffectStore store;
        readonly int limit;
        bool busy;
        public event Action Changed;
        public event Action<Exception> ObserverFailed;
        public EffectSnapshot State => store.Read();
        public EffectRegistry(EffectCatalog catalog, IEffectStore store, int maximumActive = 256)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog)); this.store = store ?? throw new ArgumentNullException(nameof(store));
            if (maximumActive < 1) throw new ArgumentOutOfRangeException(nameof(maximumActive)); limit = maximumActive;
            if (!Validate(store.Read())) throw new ArgumentException("Invalid initial snapshot/catalog.");
        }
        bool Validate(EffectSnapshot state)
        {
            if (state == null || state.CatalogRevision != catalog.Revision || state.Active.Count > limit) return false;
            foreach (var entry in state.Active)
            {
                if (!catalog.TryGet(entry.DefinitionId, out var def) || entry.Stacks > def.MaxStacks) return false;
                switch (def.Lifetime)
                {
                    case EffectLifetime.Permanent: if (entry.RunId != null || entry.ExpiresAt.HasValue) return false; break;
                    case EffectLifetime.Run: if (string.IsNullOrWhiteSpace(entry.RunId) || entry.ExpiresAt.HasValue) return false; break;
                    case EffectLifetime.Timed: if (entry.RunId != null || !entry.ExpiresAt.HasValue || entry.ExpiresAt.Value <= state.Clock || entry.ExpiresAt.Value - state.Clock > def.Duration * (1 + 1e-9)) return false; break;
                }
            }
            return true;
        }
        EffectDecision Change(Func<EffectSnapshot, EffectSnapshot> prepare)
        {
            if (busy) return EffectDecision.No("busy"); busy = true;
            try
            {
                var before = State; var candidate = prepare(before);
                if (ReferenceEquals(candidate, before)) return EffectDecision.Ok();
                if (!Validate(candidate)) return EffectDecision.No("invalid_snapshot");
                var committed = store.TryCommit(before.Version, candidate); if (!committed.Success) return committed;
                if (Changed != null) foreach (Action callback in Changed.GetInvocationList())
                    try { callback(); } catch (Exception error) { if (ObserverFailed != null) foreach (Action<Exception> handler in ObserverFailed.GetInvocationList()) try { handler(error); } catch { } }
                return EffectDecision.Ok();
            }
            catch (Rejection rejected) { return EffectDecision.No(rejected.Code); }
            catch (OverflowException) { return EffectDecision.No("state_overflow"); }
            catch (ArgumentException) { return EffectDecision.No("invalid_request"); }
            catch { return EffectDecision.No("effect_error"); }
            finally { busy = false; }
        }
        sealed class Rejection : Exception { public string Code; public Rejection(string code) { Code = code; } }
        EffectSnapshot Next(EffectSnapshot before, IEnumerable<ActiveEffect> active, double? clock = null) =>
            new EffectSnapshot(before.Scope, catalog.Revision, active, clock ?? before.Clock, checked(before.Version + 1));
        public EffectDecision Register(string definition, string source, string target, string runId = null) => Change(before =>
        {
            if (!catalog.TryGet(definition, out var def)) throw new Rejection("unknown_definition");
            if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(target) || (def.Lifetime == EffectLifetime.Run ? string.IsNullOrWhiteSpace(runId) : runId != null)) throw new Rejection("invalid_identity_or_run");
            if (before.Active.Any(x => x.DefinitionId == definition && x.SourceId == source && x.TargetId == target)) throw new Rejection("already_registered");
            if (before.Active.Count >= limit) throw new Rejection("effect_limit");
            double? expires = def.Lifetime == EffectLifetime.Timed ? (double?)(before.Clock + def.Duration) : null;
            if (expires.HasValue && (!StatCalculator.Finite(expires.Value) || expires.Value <= before.Clock)) throw new Rejection("invalid_duration");
            return Next(before, before.Active.Concat(new[] { new ActiveEffect(Guid.NewGuid().ToString("N"), definition, source, target, runId: runId, expiresAt: expires) }));
        });
        public EffectDecision AddStack(string instanceId) => Change(before =>
        {
            var current = before.Active.FirstOrDefault(x => x.Id == instanceId); if (current == null) throw new Rejection("effect_not_found");
            catalog.TryGet(current.DefinitionId, out var def); if (current.Stacks >= def.MaxStacks) throw new Rejection("stack_limit");
            return Next(before, before.Active.Select(x => x.Id == instanceId ? x.WithStacks(x.Stacks + 1) : x));
        });
        public EffectDecision Remove(string instanceId) => Change(before =>
        { if (!before.Active.Any(x => x.Id == instanceId)) throw new Rejection("effect_not_found"); return Next(before, before.Active.Where(x => x.Id != instanceId)); });
        public EffectDecision RemoveSource(string sourceId) => Change(before =>
        {
            if (string.IsNullOrWhiteSpace(sourceId)) throw new Rejection("invalid_source");
            return before.Active.Any(x => x.SourceId == sourceId) ? Next(before, before.Active.Where(x => x.SourceId != sourceId)) : before;
        });
        public EffectDecision EndRun(string runId) => Change(before =>
        {
            if (string.IsNullOrWhiteSpace(runId)) throw new Rejection("invalid_run");
            return before.Active.Any(x => x.RunId == runId) ? Next(before, before.Active.Where(x => x.RunId != runId)) : before;
        });
        public EffectDecision Advance(double seconds) => Change(before =>
        {
            if (!StatCalculator.Finite(seconds) || seconds < 0 || !StatCalculator.Finite(before.Clock + seconds)) throw new Rejection("invalid_delta");
            if (seconds == 0) return before;
            double now = before.Clock + seconds;
            return Next(before, before.Active.Where(x => !x.ExpiresAt.HasValue || x.ExpiresAt.Value > now), now);
        });
        public EffectDecision Restore(EffectSnapshot saved, long expectedVersion) => Change(before =>
        {
            if (before.Version != expectedVersion) throw new Rejection("stale_state");
            if (saved == null || saved.Scope != before.Scope || !Validate(saved)) throw new Rejection("invalid_snapshot");
            return Next(before, saved.Active, saved.Clock);
        });
        public StatResult Evaluate(StatPolicy policy, double basis, string targetId, EffectContext context)
        {
            if (policy == null || string.IsNullOrWhiteSpace(targetId) || context == null) throw new ArgumentException("Query policy/target/context required.");
            var terms = new List<StatContribution>();
            foreach (var instance in State.Active)
            {
                catalog.TryGet(instance.DefinitionId, out var def); if (def.StatId != policy.Id) continue;
                string reason = instance.TargetId == targetId ? "matched" : "target_mismatch";
                if (reason == "matched") foreach (var condition in def.Conditions)
                {
                    EffectDecision result;
                    try { result = condition.Check(context); } catch { result = EffectDecision.No("condition_error"); }
                    if (!result.Success) { reason = result.Code ?? "condition_failed"; break; }
                }
                terms.Add(new StatContribution(instance.Id, instance.SourceId, def.Operation, def.Amount, instance.Stacks, reason == "matched", reason));
            }
            return StatCalculator.Evaluate(policy, basis, terms);
        }
    }
}
