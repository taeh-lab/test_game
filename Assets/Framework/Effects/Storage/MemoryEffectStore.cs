using System;

namespace StarterKit.Features.Effects.Storage
{
    public interface IEffectPersistence
    {
        // A failed save must preserve the previous checkpoint. Definitions/results/Unity objects are not stored.
        EffectDecision Save(EffectSnapshot candidate);
    }
    public sealed class MemoryEffectStore : IEffectStore
    {
        readonly object sync = new object(); readonly IEffectPersistence persistence;
        EffectSnapshot state; bool writing;
        public MemoryEffectStore(EffectSnapshot initial, IEffectPersistence persistence = null) { state = initial ?? throw new ArgumentNullException(nameof(initial)); this.persistence = persistence; }
        public EffectSnapshot Read() { lock (sync) return state; }
        public EffectDecision TryCommit(long expectedVersion, EffectSnapshot candidate)
        {
            lock (sync)
            {
                if (writing) return EffectDecision.No("store_busy");
                if (state.Version != expectedVersion) return EffectDecision.No("stale_state");
                if (candidate == null || candidate.Scope != state.Scope || candidate.CatalogRevision != state.CatalogRevision || expectedVersion == long.MaxValue || candidate.Version != expectedVersion + 1) return EffectDecision.No("invalid_candidate");
                writing = true;
                try
                {
                    if (persistence != null) { var result = persistence.Save(candidate); if (!result.Success) return result; }
                    state = candidate; return EffectDecision.Ok();
                }
                catch { return EffectDecision.No("save_failed"); }
                finally { writing = false; }
            }
        }
    }
}
