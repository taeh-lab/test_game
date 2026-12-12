using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace StarterKit.Features.Effects
{
    public readonly struct EffectDecision
    {
        public readonly bool Success;
        public readonly string Code;
        EffectDecision(bool success, string code) { Success = success; Code = code; }
        public static EffectDecision Ok() => new EffectDecision(true, "ok");
        public static EffectDecision No(string code) => new EffectDecision(false, string.IsNullOrWhiteSpace(code) ? "rejected" : code);
    }
    public enum EffectLifetime { Permanent, Run, Timed }
    public sealed class EffectContext
    {
        public IReadOnlyDictionary<string, string> Values { get; }
        public EffectContext(IDictionary<string, string> values = null)
        { Values = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(values ?? new Dictionary<string, string>(), StringComparer.Ordinal)); }
    }
    public interface IEffectCondition { EffectDecision Check(EffectContext context); }
    public sealed class RequiredContextValue : IEffectCondition
    {
        readonly string key, value;
        public RequiredContextValue(string key, string value)
        { if (string.IsNullOrWhiteSpace(key) || value == null) throw new ArgumentException("Context condition required."); this.key = key; this.value = value; }
        public EffectDecision Check(EffectContext context) => context.Values.TryGetValue(key, out var actual) && actual == value ? EffectDecision.Ok() : EffectDecision.No("context_mismatch");
    }
    public sealed class EffectDefinition
    {
        public string Id { get; }
        public string StatId { get; }
        public StatOperation Operation { get; }
        public double Amount { get; }
        public int MaxStacks { get; }
        public EffectLifetime Lifetime { get; }
        public double Duration { get; }
        public IReadOnlyList<IEffectCondition> Conditions { get; }
        public EffectDefinition(string id, string statId, StatOperation operation, double amount, EffectLifetime lifetime = EffectLifetime.Permanent,
            int maxStacks = 1, double duration = 0, IEnumerable<IEffectCondition> conditions = null)
        {
            new StatContribution(id, "validation", operation, amount);
            if (string.IsNullOrWhiteSpace(statId) || maxStacks < 1 || maxStacks > 1024 || !Enum.IsDefined(typeof(EffectLifetime), lifetime) ||
                !StatCalculator.Finite(duration) || (lifetime == EffectLifetime.Timed ? duration <= 0 : duration != 0)) throw new ArgumentException("Invalid effect definition.");
            var copy = (conditions ?? Array.Empty<IEffectCondition>()).ToArray(); if (copy.Any(c => c == null)) throw new ArgumentException("Null condition.");
            Id = id; StatId = statId; Operation = operation; Amount = amount; Lifetime = lifetime; MaxStacks = maxStacks; Duration = duration; Conditions = Array.AsReadOnly(copy);
        }
    }
    public sealed class EffectCatalog
    {
        readonly Dictionary<string, EffectDefinition> definitions;
        public string Revision { get; }
        public EffectCatalog(string revision, IEnumerable<EffectDefinition> definitions)
        {
            if (string.IsNullOrWhiteSpace(revision) || definitions == null) throw new ArgumentException("Catalog required.");
            Revision = revision; this.definitions = definitions.ToDictionary(d => d.Id, StringComparer.Ordinal);
        }
        public bool TryGet(string id, out EffectDefinition definition) { definition = null; return id != null && definitions.TryGetValue(id, out definition); }
    }
    public sealed class ActiveEffect
    {
        public string Id { get; }
        public string DefinitionId { get; }
        public string SourceId { get; }
        public string TargetId { get; }
        public string RunId { get; }
        public int Stacks { get; }
        public double? ExpiresAt { get; }
        public ActiveEffect(string id, string definitionId, string sourceId, string targetId, int stacks = 1, string runId = null, double? expiresAt = null)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(definitionId) || string.IsNullOrWhiteSpace(sourceId) || string.IsNullOrWhiteSpace(targetId) ||
                stacks < 1 || stacks > 1024 || (expiresAt.HasValue && !StatCalculator.Finite(expiresAt.Value))) throw new ArgumentException("Invalid effect state.");
            Id = id; DefinitionId = definitionId; SourceId = sourceId; TargetId = targetId; Stacks = stacks; RunId = runId; ExpiresAt = expiresAt;
        }
        internal ActiveEffect WithStacks(int stacks) => new ActiveEffect(Id, DefinitionId, SourceId, TargetId, stacks, RunId, ExpiresAt);
    }
    public sealed class EffectSnapshot
    {
        public string Scope { get; }
        public string CatalogRevision { get; }
        public long Version { get; }
        public double Clock { get; }
        public IReadOnlyList<ActiveEffect> Active { get; }
        public EffectSnapshot(string scope, string catalogRevision, IEnumerable<ActiveEffect> active = null, double clock = 0, long version = 0)
        {
            if (string.IsNullOrWhiteSpace(scope) || string.IsNullOrWhiteSpace(catalogRevision) || !StatCalculator.Finite(clock) || clock < 0 || version < 0) throw new ArgumentException("Invalid effect snapshot.");
            var copy = (active ?? Array.Empty<ActiveEffect>()).ToArray();
            if (copy.Any(x => x == null) || copy.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != copy.Length ||
                copy.GroupBy(x => new { x.DefinitionId, x.SourceId, x.TargetId }).Any(g => g.Count() > 1)) throw new ArgumentException("Duplicate/null effect state.");
            Scope = scope; CatalogRevision = catalogRevision; Version = version; Clock = clock; Active = Array.AsReadOnly(copy);
        }
    }
    public interface IEffectStore
    {
        EffectSnapshot Read();
        EffectDecision TryCommit(long expectedVersion, EffectSnapshot candidate);
    }
    public interface IEffectReader
    {
        EffectSnapshot State { get; }
        StatResult Evaluate(StatPolicy policy, double basis, string targetId, EffectContext context);
    }
    public interface IEffectCommands
    {
        EffectDecision Register(string definition, string source, string target, string runId = null);
        EffectDecision AddStack(string instanceId);
        EffectDecision Remove(string instanceId);
        EffectDecision RemoveSource(string sourceId);
        EffectDecision EndRun(string runId);
        EffectDecision Advance(double seconds);
        EffectDecision Restore(EffectSnapshot snapshot, long expectedVersion);
    }
}
