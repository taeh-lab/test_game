using System;

namespace StarterKit.Features.Saving
{
    public sealed class SaveSession<T> : ISaveEndpoint
    {
        readonly ISaveStore store; readonly SavePipeline<T> pipeline; readonly ISaveState<T> state;
        bool busy;
        public SaveStamp Stamp { get; private set; }
        public long MemoryVersion => state.Version;
        public bool RequiresLoad { get; private set; }
        public event Action Changed;
        public event Action<Exception> ObserverFailed;
        public SaveSession(ISaveStore store, SavePipeline<T> pipeline, ISaveState<T> state)
        { this.store = store ?? throw new ArgumentNullException(nameof(store)); this.pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline)); this.state = state ?? throw new ArgumentNullException(nameof(state)); }
        SaveDecision Run(Func<SaveDecision> action)
        {
            if (busy) return SaveDecision.No("busy"); busy = true;
            try
            {
                var result = action();
                if (result.Success && Changed != null) foreach (Action callback in Changed.GetInvocationList())
                    try { callback(); } catch (Exception error) { if (ObserverFailed != null) foreach (Action<Exception> handler in ObserverFailed.GetInvocationList()) try { handler(error); } catch { } }
                return result;
            }
            catch { return SaveDecision.No("session_failed"); }
            finally { busy = false; }
        }
        public SaveDecision Save() => Run(() =>
        {
            if (RequiresLoad) return SaveDecision.No("load_required");
            var valid = pipeline.Encode(state.Capture(), out var document); if (!valid.Success) return valid;
            var result = store.Write(document, Stamp);
            if (result.Decision.Success) Stamp = result.Record.Stamp;
            else if (result.Decision.Code == "stale_save") RequiresLoad = true;
            return result.Decision;
        });
        public SaveDecision Load() => Run(() =>
        {
            long expected = state.Version; var read = store.Read(); if (!read.Decision.Success) return read.Decision;
            var valid = pipeline.Decode(read.Record.Document, out var prepared); if (!valid.Success) return valid;
            var applied = state.TryReplace(expected, prepared);
            if (applied.Success) { Stamp = read.Record.Stamp; RequiresLoad = false; }
            return applied;
        });
        public SaveDecision Recover() => Run(() =>
        {
            var result = store.Recover(pipeline.TypeId, pipeline.CurrentSchema, record => pipeline.Decode(record.Document, out _));
            if (result.Decision.Success) RequiresLoad = true;
            return result.Decision;
        });
    }
}
