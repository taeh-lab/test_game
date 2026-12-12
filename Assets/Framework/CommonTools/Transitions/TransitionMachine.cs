using System;
using System.Collections.Generic;
using System.Linq;

namespace StarterKit.Features.CommonTools.Transitions
{
    public readonly struct TransitionDecision
    {
        public readonly bool Allowed; public readonly string Code;
        TransitionDecision(bool allowed, string code) { Allowed = allowed; Code = code; }
        public static TransitionDecision Yes() => new TransitionDecision(true, "ok");
        public static TransitionDecision No(string code) => new TransitionDecision(false, string.IsNullOrWhiteSpace(code) ? "denied" : code);
    }
    public readonly struct TransitionEdge
    {
        public readonly string From, To;
        public TransitionEdge(string from, string to) { From = from; To = to; }
    }
    // Pure stage management. No clock, scene loading, settlement/rewards or file IO.
    public sealed class TransitionMachine
    {
        readonly Dictionary<string, HashSet<string>> graph = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        readonly Func<string, string, TransitionDecision> guard;
        bool busy;
        public string State { get; private set; }
        public long Version { get; private set; }
        public event Action Changed;
        public event Action<Exception> ObserverFailed;
        public TransitionMachine(IEnumerable<string> states, IEnumerable<TransitionEdge> edges, string initial, Func<string, string, TransitionDecision> guard = null)
        {
            if (states == null || edges == null) throw new ArgumentNullException();
            foreach (string state in states) { if (string.IsNullOrWhiteSpace(state) || graph.ContainsKey(state)) throw new ArgumentException("Invalid state."); graph.Add(state, new HashSet<string>(StringComparer.Ordinal)); }
            if (initial == null || !graph.ContainsKey(initial)) throw new ArgumentException("Unknown initial state.");
            foreach (var edge in edges) if (edge.From == null || edge.To == null || edge.From == edge.To || !graph.ContainsKey(edge.From) || !graph.ContainsKey(edge.To) || !graph[edge.From].Add(edge.To)) throw new ArgumentException("Invalid edge.");
            State = initial; this.guard = guard;
        }
        public TransitionDecision Move(string expectedState, long expectedVersion, string to)
        {
            if (busy) return TransitionDecision.No("busy"); busy = true;
            try
            {
                if (expectedVersion != Version || expectedState != State) return TransitionDecision.No("stale_transition");
                if (to == null || !graph.ContainsKey(to)) return TransitionDecision.No("unknown_state");
                if (!graph[State].Contains(to)) return TransitionDecision.No("transition_not_allowed");
                if (guard != null) { var result = guard(State, to); if (!result.Allowed) return result; }
                long next = checked(Version + 1); State = to; Version = next;
                if (Changed != null) foreach (Action handler in Changed.GetInvocationList())
                    try { handler(); } catch (Exception e) { if (ObserverFailed != null) foreach (Action<Exception> observer in ObserverFailed.GetInvocationList()) try { observer(e); } catch { } }
                return TransitionDecision.Yes();
            }
            catch (OverflowException) { return TransitionDecision.No("version_overflow"); }
            catch { return TransitionDecision.No("transition_error"); }
            finally { busy = false; }
        }
    }
}
