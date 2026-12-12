using System;
using System.Collections.Generic;
using System.Linq;

namespace StarterKit.Features.CommonTools.Requirements
{
    public readonly struct RequirementDecision
    {
        public readonly bool Passed; public readonly string Code;
        RequirementDecision(bool passed, string code) { Passed = passed; Code = code; }
        public static RequirementDecision Yes() => new RequirementDecision(true, "ok");
        public static RequirementDecision No(string code) => new RequirementDecision(false, string.IsNullOrWhiteSpace(code) ? "requirement_failed" : code);
    }
    // One immutable fact snapshot per evaluation; never reads or changes a live wallet/item owner.
    public sealed class RequirementFacts
    {
        readonly Dictionary<string, long> numbers;
        readonly Dictionary<string, bool> flags;
        readonly Dictionary<string, string> texts;
        public RequirementFacts(IDictionary<string, long> numbers = null, IDictionary<string, bool> flags = null, IDictionary<string, string> texts = null)
        {
            this.numbers = new Dictionary<string, long>(numbers ?? new Dictionary<string, long>(), StringComparer.Ordinal);
            this.flags = new Dictionary<string, bool>(flags ?? new Dictionary<string, bool>(), StringComparer.Ordinal);
            this.texts = new Dictionary<string, string>(texts ?? new Dictionary<string, string>(), StringComparer.Ordinal);
            if (this.numbers.Keys.Concat(this.flags.Keys).Concat(this.texts.Keys).Any(string.IsNullOrWhiteSpace) || this.texts.Values.Any(x => x == null)) throw new ArgumentException("Invalid facts.");
        }
        public bool Number(string key, out long value) => numbers.TryGetValue(key, out value);
        public bool Flag(string key, out bool value) => flags.TryGetValue(key, out value);
        public bool Text(string key, out string value) => texts.TryGetValue(key, out value);
    }
    public interface IRequirement { RequirementDecision Check(RequirementFacts facts); }
    public static class RequirementCheck
    {
        public static RequirementDecision Evaluate(IRequirement rule, RequirementFacts facts)
        { if (rule == null || facts == null) return RequirementDecision.No("requirement_unavailable"); try { return rule.Check(facts); } catch { return RequirementDecision.No("requirement_error"); } }
        internal static void Key(string key) { if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Fact key required."); }
    }
    public sealed class NumberAtLeast : IRequirement
    {
        readonly string key, reason; readonly long minimum;
        public NumberAtLeast(string key, long minimum, string reason = "insufficient_value") { RequirementCheck.Key(key); this.key = key; this.minimum = minimum; this.reason = reason; }
        public RequirementDecision Check(RequirementFacts facts) => !facts.Number(key, out var value) ? RequirementDecision.No("missing_fact") : value >= minimum ? RequirementDecision.Yes() : RequirementDecision.No(reason);
    }
    public sealed class FlagEquals : IRequirement
    {
        readonly string key, reason; readonly bool expected;
        public FlagEquals(string key, bool expected = true, string reason = "flag_mismatch") { RequirementCheck.Key(key); this.key = key; this.expected = expected; this.reason = reason; }
        public RequirementDecision Check(RequirementFacts facts) => !facts.Flag(key, out var value) ? RequirementDecision.No("missing_fact") : value == expected ? RequirementDecision.Yes() : RequirementDecision.No(reason);
    }
    public sealed class TextEquals : IRequirement
    {
        readonly string key, expected, reason;
        public TextEquals(string key, string expected, string reason = "state_mismatch") { RequirementCheck.Key(key); this.key = key; this.expected = expected ?? throw new ArgumentNullException(nameof(expected)); this.reason = reason; }
        public RequirementDecision Check(RequirementFacts facts) => !facts.Text(key, out var value) ? RequirementDecision.No("missing_fact") : value == expected ? RequirementDecision.Yes() : RequirementDecision.No(reason);
    }
    public sealed class AllRequirements : IRequirement
    {
        readonly IRequirement[] rules;
        public AllRequirements(params IRequirement[] rules) { this.rules = (IRequirement[])(rules ?? throw new ArgumentNullException(nameof(rules))).Clone(); if (this.rules.Any(x => x == null)) throw new ArgumentException("Null rule."); }
        public RequirementDecision Check(RequirementFacts facts) { foreach (var rule in rules) { var result = RequirementCheck.Evaluate(rule, facts); if (!result.Passed) return result; } return RequirementDecision.Yes(); }
    }
    public sealed class AnyRequirement : IRequirement
    {
        readonly IRequirement[] rules;
        public AnyRequirement(params IRequirement[] rules) { this.rules = (IRequirement[])(rules ?? throw new ArgumentNullException(nameof(rules))).Clone(); if (this.rules.Any(x => x == null)) throw new ArgumentException("Null rule."); }
        public RequirementDecision Check(RequirementFacts facts) { foreach (var rule in rules) if (RequirementCheck.Evaluate(rule, facts).Passed) return RequirementDecision.Yes(); return RequirementDecision.No("no_alternative_passed"); }
    }
}
