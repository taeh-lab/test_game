using System;
using System.Collections.Generic;
using System.Linq;
using StarterKit.Features.CommonTools.Instances;
using StarterKit.Features.CommonTools.Transitions;
using StarterKit.Features.CommonTools.Requirements;
using StarterKit.Features.CommonTools.Randomness;

namespace StarterKit.Features.CommonTools.Checks
{
    public static class CommonChecks
    {
        sealed class Ids : IInstanceIds { public string Id = "fixed"; public bool Throws; public string Next() { if (Throws) throw new Exception(); return Id; } }
        sealed class BadRequirement : IRequirement { public RequirementDecision Check(RequirementFacts facts) => throw new Exception(); }
        sealed class Bits : IRandomBits { public ulong Value; public int Calls; public bool Throws; public ulong NextUInt64() { Calls++; if (Throws) throw new Exception(); return Value; } }
        public static string Run()
        {
            int count = 0; Action<bool, string> check = (ok, label) => { if (!ok) throw new InvalidOperationException(label); count++; };
            var registry = new InstanceRegistry(id => id == "sword");
            var five = Enumerable.Range(0, 5).Select(_ => registry.Create("sword", "shop").Item).ToArray();
            check(five.All(x => x != null) && five.Select(x => x.Id).Distinct().Count() == 5, "unique instance IDs");
            check(five.All(x => x.DefinitionId == "sword" && x.OwnerId == "shop"), "shared definition");
            var snapshot = registry.Capture(); long v = registry.Version;
            check(registry.Create("missing", "shop").Code == "unknown_definition" && registry.Version == v, "invalid definition");
            check(registry.Create("sword", " ").Code == "invalid_identity", "invalid owner");
            var item = five[0]; var moved = registry.Transfer(item.Id, "shop", 0, "player");
            check(moved.Success && moved.Item.Id == item.Id && moved.Item.Revision == 1, "ownership transfer");
            check(snapshot[item.Id].OwnerId == "shop" && item.OwnerId == "shop", "immutable snapshots");
            check(five.Skip(1).All(x => registry.Find(x.Id, out var other) && other.OwnerId == "shop"), "siblings unchanged");
            check(registry.Transfer(item.Id, "shop", 0, "player").Code == "stale_instance", "duplicate transfer rejected");
            check(registry.Transfer(item.Id, "shop", 1, "other").Code == "owner_mismatch", "expected owner check");
            check(registry.Transfer(item.Id, "player", 1, "player").Code == "same_owner", "same owner no operation");
            check(registry.Transfer(item.Id, "player", 1, "shop").Success, "transfer back");
            check(registry.Transfer(item.Id, "shop", 0, "player").Code == "stale_instance", "ownership ABA rejected");
            check(registry.Remove(item.Id, "player", 2).Code == "owner_mismatch", "remove owner check");
            check(registry.Remove(item.Id, "shop", 2).Success && registry.Capture().Count == 4, "remove exact instance");
            check(registry.Remove(item.Id, "shop", 2).Code == "instance_missing", "duplicate remove");
            check(!registry.Find(null, out _), "null lookup");
            var ids = new Ids(); var collisions = new InstanceRegistry(x => true, ids);
            check(collisions.Create("x", "owner").Success && collisions.Create("x", "owner").Code == "invalid_or_reused_id", "ID collision rejected");
            collisions.Remove("fixed", "owner", 0); check(collisions.Create("x", "owner").Code == "invalid_or_reused_id", "removed ID never recycled");
            ids.Id = null; check(!collisions.Create("x", "owner").Success && collisions.Capture().Count == 0, "invalid provider ID");
            ids.Throws = true; check(collisions.Create("x", "owner").Code == "instance_error" && collisions.Capture().Count == 0, "ID provider exception");
            var bounded = new InstanceRegistry(x => true, maximumLive: 1, maximumIssued: 1); var one = bounded.Create("x", "a");
            check(bounded.Create("x", "a").Code == "instance_limit", "live limit"); bounded.Remove(one.Item.Id, "a", 0);
            check(bounded.Create("x", "a").Code == "instance_limit", "issued lifetime limit");
            int noticed = 0; string reentrant = null; registry.Changed += () => throw new Exception(); registry.Changed += () => { noticed++; reentrant = registry.Create("sword", "shop").Code; };
            check(registry.Create("sword", "shop").Success && noticed == 1 && reentrant == "busy", "instance observers/reentrancy");
            string[] states = { "start", "open", "settle", "end" }; var edges = new[] { new TransitionEdge("start", "open"), new TransitionEdge("open", "settle"), new TransitionEdge("settle", "open"), new TransitionEdge("settle", "end") };
            var machine = new TransitionMachine(states, edges, "start"); states[0] = "bad";
            check(machine.Move("start", 0, "end").Code == "transition_not_allowed" && machine.Version == 0, "illegal transition");
            check(machine.Move("start", 0, "open").Allowed && machine.State == "open", "valid transition/copied graph");
            check(machine.Move("start", 0, "open").Code == "stale_transition", "duplicate transition");
            check(machine.Move("open", 1, "unknown").Code == "unknown_state", "unknown state");
            check(machine.Move("open", 1, "open").Code == "transition_not_allowed", "self transition");
            check(machine.Move("open", 1, "settle").Allowed && machine.Move("settle", 2, "open").Allowed, "settlement cycle");
            check(machine.Move("open", 1, "settle").Code == "stale_transition", "state ABA rejected");
            machine.Move("open", 3, "settle"); check(machine.Move("settle", 4, "end").Allowed && !machine.Move("end", 5, "open").Allowed, "terminal state");
            var deny = new TransitionMachine(new[] { "a", "b" }, new[] { new TransitionEdge("a", "b") }, "a", (a,b) => TransitionDecision.No("pending_work"));
            check(deny.Move("a", 0, "b").Code == "pending_work" && deny.State == "a" && deny.Version == 0, "transition guard");
            var throws = new TransitionMachine(new[] { "a", "b" }, new[] { new TransitionEdge("a", "b") }, "a", (a,b) => throw new Exception());
            check(throws.Move("a", 0, "b").Code == "transition_error" && throws.State == "a", "guard exception atomic");
            var observed = new TransitionMachine(new[] { "a", "b" }, new[] { new TransitionEdge("a", "b") }, "a"); string busy = null;
            observed.Changed += () => throw new Exception(); observed.Changed += () => busy = observed.Move("b", 1, "a").Code;
            check(observed.Move("a", 0, "b").Allowed && busy == "busy", "transition observer isolation");
            bool badGraph = false; try { new TransitionMachine(new[] { "a" }, new[] { new TransitionEdge("a", "b") }, "a"); } catch { badGraph = true; } check(badGraph, "graph rejects unknown node");
            var numbers = new Dictionary<string, long> { { "gold", 5 }, { "items", 2 } }; var flags = new Dictionary<string, bool> { { "unlocked", true } }; var text = new Dictionary<string, string> { { "stage", "open" } };
            var facts = new RequirementFacts(numbers, flags, text); numbers["gold"] = 0; flags["unlocked"] = false; text["stage"] = "end";
            check(RequirementCheck.Evaluate(new NumberAtLeast("gold", 5), facts).Passed, "number boundary/immutable facts");
            check(RequirementCheck.Evaluate(new NumberAtLeast("gold", 6, "no_gold"), facts).Code == "no_gold", "insufficient reason");
            check(RequirementCheck.Evaluate(new NumberAtLeast("absent", 0), facts).Code == "missing_fact", "missing is not zero");
            check(RequirementCheck.Evaluate(new FlagEquals("unlocked"), facts).Passed, "flag check/immutable facts");
            check(!RequirementCheck.Evaluate(new FlagEquals("unlocked", false), facts).Passed, "flag mismatch");
            check(RequirementCheck.Evaluate(new TextEquals("stage", "open"), facts).Passed, "state text/immutable facts");
            check(!RequirementCheck.Evaluate(new TextEquals("stage", "OPEN"), facts).Passed, "ordinal state check");
            check(RequirementCheck.Evaluate(new AllRequirements(new NumberAtLeast("gold", 5), new FlagEquals("unlocked"), new TextEquals("stage", "open")), facts).Passed, "all requirements");
            check(RequirementCheck.Evaluate(new AllRequirements(new NumberAtLeast("gold", 6, "first"), new FlagEquals("unlocked", false)), facts).Code == "first", "ordered AND reason");
            check(RequirementCheck.Evaluate(new AnyRequirement(new NumberAtLeast("gold", 6), new FlagEquals("unlocked")), facts).Passed, "alternative requirement");
            check(!RequirementCheck.Evaluate(new AnyRequirement(), facts).Passed && RequirementCheck.Evaluate(new AllRequirements(), facts).Passed, "empty composition semantics");
            check(RequirementCheck.Evaluate(new BadRequirement(), facts).Code == "requirement_error", "condition exception");
            check(!RequirementCheck.Evaluate(null, facts).Passed && !RequirementCheck.Evaluate(new AllRequirements(), null).Passed, "null evaluation rejected");
            check(numbers["gold"] == 0 && flags["unlocked"] == false && text["stage"] == "end", "evaluation never changes caller data");
            var options = new[] { new WeightedOption("a", 1), new WeightedOption("b", 3), new WeightedOption("never", 0) }; var fixedBits = new Bits { Value = 0 };
            check(WeightedSelection.Draw(options, 1, true, fixedBits).Ids[0] == "a", "first weight boundary"); fixedBits.Value = 1;
            check(WeightedSelection.Draw(options, 1, true, fixedBits).Ids[0] == "b", "second weight boundary"); fixedBits.Value = 3;
            check(WeightedSelection.Draw(options, 1, true, fixedBits).Ids[0] == "b", "last weight boundary");
            var r1 = new SeededRandomBits(123); var r2 = new SeededRandomBits(123);
            var draws = WeightedSelection.Draw(options, 1000, true, r1);
            check(draws.Success && draws.Ids.SequenceEqual(WeightedSelection.Draw(options, 1000, true, r2).Ids), "same seed reproducibility");
            check(!draws.Ids.Contains("never") && draws.Ids.Contains("a") && draws.Ids.Contains("b"), "zero excluded");
            var unique = WeightedSelection.Draw(options, 2, false, new SeededRandomBits(2)); check(unique.Success && unique.Ids.Distinct().Count() == 2, "without replacement");
            fixedBits = new Bits { Value = ulong.MaxValue }; check(WeightedSelection.Draw(options, 3, false, fixedBits).Code == "not_enough_options" && fixedBits.Calls == 0, "validate before consuming RNG");
            check(WeightedSelection.Draw(new[] { new WeightedOption("a", -1) }, 1, true, fixedBits).Code == "invalid_options", "negative weight");
            check(WeightedSelection.Draw(new[] { new WeightedOption("a", 1), new WeightedOption("a", 1) }, 1, true, fixedBits).Code == "invalid_options", "duplicate option");
            check(WeightedSelection.Draw(new[] { new WeightedOption("a", 0) }, 1, true, fixedBits).Code == "empty_weight", "zero total");
            check(WeightedSelection.Draw(new[] { new WeightedOption("a", long.MaxValue), new WeightedOption("b", 1) }, 1, true, fixedBits).Code == "weight_overflow", "sum overflow");
            check(WeightedSelection.Draw(options, 0, false, fixedBits).Success && fixedBits.Calls == 0, "zero draws");
            check(!WeightedSelection.Draw(options, -1, true, fixedBits).Success && !WeightedSelection.Draw(null, 1, true, fixedBits).Success, "invalid draw inputs");
            var reject = new Bits { Value = 0 }; check(WeightedSelection.Draw(new[] { new WeightedOption("a", 3) }, 1, true, reject).Code == "random_rejected" && reject.Calls == 128, "bounded unbiased rejection");
            var badBits = new Bits { Throws = true }; check(WeightedSelection.Draw(options, 1, true, badBits).Code == "random_error", "RNG exception");
            var sequence = new SeededRandomBits(1); check(sequence.NextUInt64() == (((ulong)270369 << 32) | 67634689), "stable algorithm vector");
            var replay = new SeededRandomBits(sequence.State); check(sequence.NextUInt64() == replay.NextUInt64(), "explicit RNG state replay");
            check(options[0].Weight == 1 && options[1].Weight == 3, "draw input untouched");
            return count + " common-part checks passed (identity/ownership, transitions, requirements, weighted selection).";
        }
    }
}
