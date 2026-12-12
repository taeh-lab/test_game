using System;

namespace StarterKit.Features.ObjectManipulation
{
    public enum ManipulationStage { Idle, Pressed, Dragging, AwaitingDrop }
    public enum ReleaseKind { None, Click, DropRequest }

    // Gesture ownership only. Keys are opaque; no items, transforms, drop rules or persistence.
    public interface IReadOnlyManipulationSession
    {
        long Ticket { get; }
        string ActiveKey { get; }
        string SelectedKey { get; }
        ManipulationStage Stage { get; }
        bool Busy { get; }
    }

    public sealed class ManipulationSession : IReadOnlyManipulationSession
    {
        long sequence;
        public long Ticket { get; private set; }
        public string ActiveKey { get; private set; }
        public string SelectedKey { get; private set; }
        public ManipulationStage Stage { get; private set; }
        public bool Busy => Stage != ManipulationStage.Idle;
        public long Press(string key)
        {
            if (Busy || string.IsNullOrWhiteSpace(key)) return 0;
            Ticket = ++sequence; ActiveKey = SelectedKey = key;
            Stage = ManipulationStage.Pressed; return Ticket;
        }
        public bool BeginDrag(long ticket)
        {
            if (!Matches(ticket) || Stage != ManipulationStage.Pressed) return false;
            Stage = ManipulationStage.Dragging; return true;
        }
        public ReleaseKind Release(long ticket)
        {
            if (!Matches(ticket)) return ReleaseKind.None;
            if (Stage == ManipulationStage.Pressed) { End(); return ReleaseKind.Click; }
            if (Stage != ManipulationStage.Dragging) return ReleaseKind.None;
            Stage = ManipulationStage.AwaitingDrop; return ReleaseKind.DropRequest;
        }
        public bool ResolveDrop(long ticket)
        {
            if (!Matches(ticket) || Stage != ManipulationStage.AwaitingDrop) return false;
            End(); return true;
        }
        public bool Cancel(long ticket)
        {
            if (!Matches(ticket)) return false;
            End(); return true;
        }
        public bool ClearSelection()
        {
            if (Busy) return false;
            SelectedKey = null; return true;
        }
        bool Matches(long ticket) => Busy && ticket != 0 && Ticket == ticket;
        void End() { Stage = ManipulationStage.Idle; ActiveKey = null; }
    }
}
