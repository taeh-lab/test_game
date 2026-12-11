using System;

namespace Merchant.Core
{
    // Declarations only. No runtime service or existing-system adapter is installed.
    [Serializable]
    public struct OperationResult
    {
        public bool Success;
        public string Code;
        public string Message;
    }

    [Serializable]
    public sealed class DomainEvent
    {
        public int SchemaVersion = 1;
        public string EventId;
        public string Name;
        public string SourceId;
        public string PayloadJson;
    }

    public interface IDomainEventSource
    {
        event Action<DomainEvent> Published;
    }

    public interface IStateStore<T>
    {
        OperationResult TryLoad(out T state);
        OperationResult Save(T state);
    }
}
