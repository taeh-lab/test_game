using System;
using UnityEngine;

namespace StarterKit.Features.Saving.UI
{
    public sealed class SaveSource : MonoBehaviour
    {
        public ISaveEndpoint Endpoint { get; private set; }
        public string LastCode { get; private set; } = "unbound";
        public event Action Changed;
        public void Bind(ISaveEndpoint endpoint)
        {
            if (Endpoint != null) Endpoint.Changed -= Refresh;
            Endpoint = endpoint;
            if (Endpoint != null) Endpoint.Changed += Refresh;
            LastCode = endpoint == null ? "unbound" : "ready"; Refresh();
        }
        public void Refresh() { if (Changed != null) foreach (Action callback in Changed.GetInvocationList()) try { callback(); } catch (Exception e) { Debug.LogException(e, this); } }
        void Command(Func<SaveDecision> command) { LastCode = command == null ? "unbound" : command().Code; Refresh(); }
        public void Save() => Command(Endpoint == null ? null : (Func<SaveDecision>)Endpoint.Save);
        public void Load() => Command(Endpoint == null ? null : (Func<SaveDecision>)Endpoint.Load);
        public void Recover() => Command(Endpoint == null ? null : (Func<SaveDecision>)Endpoint.Recover);
        void OnDestroy() { if (Endpoint != null) Endpoint.Changed -= Refresh; }
    }
}
