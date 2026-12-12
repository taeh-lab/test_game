using System;
using System.Collections.Generic;
using System.Linq;
using StarterKit.Features.Effects.Storage;

namespace StarterKit.Features.Effects.Checks
{
    public static class EffectChecks
    {
        sealed class Persistence : IEffectPersistence
        {
            public bool Fail, Throw;
            public EffectSnapshot Saved;
            public EffectDecision Save(EffectSnapshot candidate)
            { if (Throw) throw new Exception("Injected save error"); if (Fail) return EffectDecision.No("save_failed"); Saved = candidate; return EffectDecision.Ok(); }
        }
        sealed class BrokenCondition : IEffectCondition { public EffectDecision Check(EffectContext context) => throw new Exception("Injected condition error"); }
        static EffectCatalog Catalog() => new EffectCatalog("v1", new[] {
            new EffectDefinition("flat", "money", StatOperation.Flat, 20),
            new EffectDefinition("percent", "money", StatOperation.Percent, 10, EffectLifetime.Run, 3),
            new EffectDefinition("timed", "money", StatOperation.Multiply, 1.5, EffectLifetime.Timed, 3, 5),
            new EffectDefinition("conditional", "money", StatOperation.Flat, 10, conditions: new[] { new RequiredContextValue("mode", "on") }),
            new EffectDefinition("broken", "money", StatOperation.Flat, 10, conditions: new[] { new BrokenCondition() }) });
        static EffectRegistry Registry(int limit = 256) => new EffectRegistry(Catalog(), new MemoryEffectStore(new EffectSnapshot("test", "v1")), limit);
        static StatResult Read(EffectRegistry registry, string target = "a", EffectContext context = null) => registry.Evaluate(new StatPolicy("money", 0, 10000), 100, target, context ?? new EffectContext());
        public static int Run()
        {
            int checks = 0;
            void Check(bool valid) { if (!valid) throw new Exception("Effect check failed: " + (checks + 1)); checks++; }
            bool Throws(Action action) { try { action(); return false; } catch { return true; } }
            bool Near(double a, double b) => Math.Abs(a - b) < .0000001;
            var terms = new[] { new StatContribution("c", "s", StatOperation.Multiply, 1.5), new StatContribution("a", "s", StatOperation.Flat, 20), new StatContribution("b", "s", StatOperation.Percent, 10) };
            var money = new StatPolicy("money", 0, 10000, StatRounding.NearestAwayFromZero);
            var result = StatCalculator.Evaluate(money, 100, terms); Check(Near(result.Value, 198) && result.Terms[0].Id == "a");
            Check(Near(StatCalculator.Evaluate(money, 100, terms.Reverse()).Value, result.Value));
            var excluded = new[] { new StatContribution("x", "s", StatOperation.Flat, 999, applied: false, reason: "no") };
            Check(StatCalculator.Evaluate(money, 100, excluded).Value == 100 && !excluded[0].Applied);
            Check(StatCalculator.Evaluate(new StatPolicy("p", 0, 1), .6, new[] { new StatContribution("x", "s", StatOperation.Multiply, 3) }).Clamped);
            Check(Throws(() => StatCalculator.Evaluate(new StatPolicy("p", 0, 1, range: StatRange.Reject), 2, Array.Empty<StatContribution>())));
            Check(StatCalculator.Evaluate(new StatPolicy("n", -100, 100, StatRounding.NearestAwayFromZero), -1.5, Array.Empty<StatContribution>()).Value == -2);
            Check(StatCalculator.Evaluate(new StatPolicy("n", -100, 100, StatRounding.Floor), 1.9, Array.Empty<StatContribution>()).Value == 1);
            Check(StatCalculator.Evaluate(new StatPolicy("n", -100, 100, StatRounding.Ceiling), 1.1, Array.Empty<StatContribution>()).Value == 2);
            Check(Throws(() => new StatPolicy("bad", .1, 10, StatRounding.Floor)));
            Check(Throws(() => new StatContribution("bad", "s", StatOperation.Multiply, -1)));
            Check(Throws(() => new StatContribution("bad", "s", StatOperation.Flat, double.NaN)));
            Check(Throws(() => StatCalculator.Evaluate(money, 0, new[] { terms[0], terms[0] })));
            Check(Throws(() => StatCalculator.Evaluate(money, 0, new StatContribution[] { null })));
            Check(Throws(() => StatCalculator.Evaluate(money, double.PositiveInfinity, Array.Empty<StatContribution>())));
            Check(Throws(() => StatCalculator.Evaluate(new StatPolicy("overflow", 0, double.MaxValue), double.MaxValue, new[] { new StatContribution("x", "s", StatOperation.Multiply, 2) })));
            Check(Near(StatCalculator.Evaluate(money, 100, new[] { new StatContribution("m", "s", StatOperation.Multiply, 2, 3) }).Value, 800));
            var registry = Registry(); var initial = registry.State;
            Check(registry.Register("flat", "item", "a").Success && Read(registry).Value == 120 && initial.Active.Count == 0);
            long version = registry.State.Version;
            Check(registry.Register("flat", "item", "a").Code == "already_registered" && registry.State.Version == version);
            Check(registry.Register("flat", "other", "a").Success && Read(registry).Value == 140);
            Check(Read(registry, "b").Value == 100 && Read(registry, "b").Terms.All(x => x.Reason == "target_mismatch"));
            version = registry.State.Version; var snapshot = registry.State;
            for (int i = 0; i < 100; i++) Read(registry);
            Check(registry.State.Version == version && ReferenceEquals(registry.State, snapshot));
            Check(registry.AddStack(registry.State.Active[0].Id).Code == "stack_limit");
            Check(registry.Register("percent", "run", "a").Code == "invalid_identity_or_run");
            Check(registry.Register("flat", "invalid", "a", "run1").Code == "invalid_identity_or_run");
            Check(registry.Register("percent", "run", "a", "run1").Success);
            string percentId = registry.State.Active.First(x => x.DefinitionId == "percent").Id;
            Check(registry.AddStack(percentId).Success && registry.AddStack(percentId).Success && registry.AddStack(percentId).Code == "stack_limit");
            Check(Near(Read(registry).Value, 182));
            Check(registry.RemoveSource("item").Success && Near(Read(registry).Value, 156));
            Check(registry.Remove(registry.State.Active.First(x => x.DefinitionId == "flat").Id).Success);
            Check(registry.Remove("missing").Code == "effect_not_found" && registry.AddStack("missing").Code == "effect_not_found");
            Check(registry.Register("timed", "timer", "a").Success && Near(Read(registry).Value, 195));
            string timerId = registry.State.Active.First(x => x.DefinitionId == "timed").Id;
            Check(registry.Advance(2).Success && registry.State.Clock == 2);
            double? expiry = registry.State.Active.First(x => x.Id == timerId).ExpiresAt;
            Check(registry.AddStack(timerId).Success && registry.State.Active.First(x => x.Id == timerId).ExpiresAt == expiry);
            Check(registry.Register("timed", "timer", "a").Code == "already_registered");
            var checkpoint = registry.State; Check(registry.Advance(3).Success && !registry.State.Active.Any(x => x.Id == timerId));
            version = registry.State.Version; Check(registry.Restore(checkpoint, version).Success && registry.State.Version == version + 1 && registry.State.Clock == 2 && registry.State.Active.Any(x => x.Id == timerId));
            Check(registry.Restore(checkpoint, version).Code == "stale_state");
            Check(registry.Restore(new EffectSnapshot("other", "v1"), registry.State.Version).Code == "invalid_snapshot");
            Check(registry.Restore(new EffectSnapshot("test", "v2"), registry.State.Version).Code == "invalid_snapshot");
            snapshot = registry.State;
            Check(registry.Advance(-1).Code == "invalid_delta" && registry.Advance(double.NaN).Code == "invalid_delta" && registry.Advance(double.PositiveInfinity).Code == "invalid_delta" && ReferenceEquals(snapshot, registry.State));
            Check(registry.Advance(0).Success && ReferenceEquals(snapshot, registry.State));
            registry.Register("flat", "permanent", "a"); registry.Register("percent", "run2", "a", "run2");
            Check(registry.EndRun("run1").Success && registry.State.Active.All(x => x.RunId != "run1") && registry.State.Active.Any(x => x.RunId == "run2") && registry.State.Active.Any(x => x.Id == timerId) && registry.State.Active.Any(x => x.SourceId == "permanent"));
            Check(registry.EndRun(null).Code == "invalid_run" && registry.RemoveSource(null).Code == "invalid_source");
            var conditional = Registry(); conditional.Register("conditional", "condition", "a");
            var input = new Dictionary<string, string> { { "mode", "on" } }; var context = new EffectContext(input); input["mode"] = "off";
            Check(Read(conditional, context: context).Value == 110);
            version = conditional.State.Version; Check(Read(conditional).Value == 100 && Read(conditional).Terms[0].Reason == "context_mismatch" && conditional.State.Version == version);
            conditional.Register("broken", "broken", "a"); Check(Read(conditional).Terms.Any(x => x.Reason == "condition_error") && Read(conditional).Value == 100);
            var small = Registry(1); small.Register("flat", "a", "a"); Check(small.Register("flat", "b", "a").Code == "effect_limit");
            Check(small.Register("missing", "x", "a").Code == "unknown_definition");
            var invalid = new EffectSnapshot("test", "v1", new[] { new ActiveEffect("id", "missing", "s", "a") });
            Check(conditional.Restore(invalid, conditional.State.Version).Code == "invalid_snapshot");
            invalid = new EffectSnapshot("test", "v1", new[] { new ActiveEffect("id", "flat", "s", "a", 2) });
            Check(conditional.Restore(invalid, conditional.State.Version).Code == "invalid_snapshot");
            invalid = new EffectSnapshot("test", "v1", new[] { new ActiveEffect("id", "timed", "s", "a", expiresAt: 1) }, clock: 1);
            Check(conditional.Restore(invalid, conditional.State.Version).Code == "invalid_snapshot");
            Check(Throws(() => new EffectSnapshot("test", "v1", new[] { new ActiveEffect("id", "flat", "s", "a"), new ActiveEffect("id2", "flat", "s", "a") })));
            var persistence = new Persistence { Fail = true }; var store = new MemoryEffectStore(new EffectSnapshot("test", "v1"), persistence);
            var persisted = new EffectRegistry(Catalog(), store); initial = persisted.State;
            Check(persisted.Register("flat", "s", "a").Code == "save_failed" && ReferenceEquals(initial, persisted.State));
            persistence.Fail = false; persistence.Throw = true; Check(persisted.Register("flat", "s", "a").Code == "save_failed" && persisted.State.Active.Count == 0);
            persistence.Throw = false; Check(persisted.Register("timed", "s", "a").Success && ReferenceEquals(persistence.Saved, persisted.State));
            persistence.Fail = true; snapshot = persisted.State; Check(persisted.Advance(5).Code == "save_failed" && ReferenceEquals(snapshot, persisted.State) && persisted.State.Clock == 0);
            Check(store.TryCommit(0, initial).Code == "stale_state");
            var observer = Registry(); int errors = 0; string reentrant = null;
            observer.ObserverFailed += _ => errors++; observer.Changed += () => { reentrant = observer.RemoveSource("x").Code; throw new Exception("observer"); };
            Check(observer.Register("flat", "x", "a").Success && observer.State.Active.Count == 1 && errors == 1 && reentrant == "busy");
            var fullVersion = new EffectRegistry(Catalog(), new MemoryEffectStore(new EffectSnapshot("test", "v1", version: long.MaxValue)));
            Check(fullVersion.Register("flat", "x", "a").Code == "state_overflow" && fullVersion.State.Active.Count == 0);
            var array = new[] { new ActiveEffect("id", "flat", "s", "a") }; var copied = new EffectSnapshot("test", "v1", array); array[0] = new ActiveEffect("other", "flat", "s", "b");
            Check(copied.Active[0].Id == "id");
            invalid = new EffectSnapshot("test", "v1", new[] { new ActiveEffect("id", "timed", "s", "a", expiresAt: 100) });
            Check(conditional.Restore(invalid, conditional.State.Version).Code == "invalid_snapshot");
            Check(Throws(() => new EffectDefinition("bad-time", "money", StatOperation.Flat, 1, EffectLifetime.Timed)));
            return checks;
        }
    }
}
