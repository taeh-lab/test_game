using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StarterKit.Features.ObjectManipulation
{
    public enum ManipulationPhase { Pressed, DragStarted, Dragged, Clicked, DropRequested, DropAccepted, Cancelled }
    public readonly struct ManipulationNotice
    {
        public readonly ManipulableObject Target;
        public readonly long Ticket;
        public readonly ManipulationPhase Phase;
        public readonly Vector2 ScreenPoint;
        public readonly Camera Camera;
        public ManipulationNotice(ManipulableObject target, long ticket, ManipulationPhase phase, Vector2 point, Camera camera)
        { Target = target; Ticket = ticket; Phase = phase; ScreenPoint = point; Camera = camera; }
    }

    // Explicit shared input scope. A drop stays pending until an external owner resolves it.
    public sealed class ManipulationContext : MonoBehaviour
    {
        readonly ManipulationSession session = new ManipulationSession();
        public IReadOnlyManipulationSession Session => session;
        public event Action<ManipulationNotice> Changed;
        public event Action<ManipulationRejection> Rejected;
        bool evaluatingGuard;
        ManipulableObject active;
        int pointer;
        Vector2 point;
        Camera camera;
        bool notifying;
        readonly Queue<ManipulationNotice> notices = new Queue<ManipulationNotice>();

        public bool Press(ManipulableObject target, int pointerId, Vector2 position, Camera eventCamera)
        {
            if (notifying || evaluatingGuard || !isActiveAndEnabled || !target || !target.isActiveAndEnabled || session.Busy) return false;
            if (!Allowed(target, ManipulationAction.Press, position, eventCamera)) return false;
            if (session.Press(target.Key) == 0) return false;
            active = target; pointer = pointerId; point = position; camera = eventCamera;
            Emit(ManipulationPhase.Pressed); return true;
        }
        public bool Owns(ManipulableObject target, int pointerId) => session.Busy && active == target && pointer == pointerId;
        public void BeginDrag(ManipulableObject target, int pointerId, Vector2 position)
        {
            if (!Owns(target, pointerId) || notifying || evaluatingGuard) return;
            point = position;
            if (Allowed(target, ManipulationAction.BeginDrag, position, camera) && session.BeginDrag(session.Ticket)) Emit(ManipulationPhase.DragStarted);
        }
        public void Drag(ManipulableObject target, int pointerId, Vector2 position)
        {
            if (!Owns(target, pointerId) || notifying || evaluatingGuard || session.Stage != ManipulationStage.Dragging) return;
            point = position; Emit(ManipulationPhase.Dragged);
        }
        public void Release(ManipulableObject target, int pointerId, Vector2 position, bool clickInside)
        {
            if (!Owns(target, pointerId) || notifying || evaluatingGuard) return;
            point = position;
            if (session.Stage == ManipulationStage.Pressed && !clickInside) { Cancel(); return; }
            var kind = session.Release(session.Ticket);
            if (kind == ReleaseKind.Click) { Emit(ManipulationPhase.Clicked); active = null; }
            else if (kind == ReleaseKind.DropRequest) Emit(ManipulationPhase.DropRequested);
        }
        public bool ResolveDrop(long ticket, bool accepted)
        {
            // Resolving from a DropRequested observer is supported; no new gesture can start during delivery.
            if (evaluatingGuard || session.Stage != ManipulationStage.AwaitingDrop || session.Ticket != ticket) return false;
            if (accepted) accepted = Allowed(active, ManipulationAction.Drop, point, camera);
            if (!session.ResolveDrop(ticket)) return false;
            Emit(accepted ? ManipulationPhase.DropAccepted : ManipulationPhase.Cancelled); active = null; return true;
        }
        public void Cancel(ManipulableObject target = null)
        {
            if ((target && active != target) || !session.Cancel(session.Ticket)) return;
            Emit(ManipulationPhase.Cancelled); active = null;
        }
        bool Allowed(ManipulableObject target, ManipulationAction action, Vector2 position, Camera eventCamera)
        {
            var attempt = new ManipulationAttempt(target, action, position, eventCamera);
            ManipulationDecision decision;
            if (evaluatingGuard) return false;
            evaluatingGuard = true;
            try
            {
                if (!target) decision = ManipulationDecision.Deny("object_unavailable");
                else if (ReferenceEquals(target.guard, null)) decision = ManipulationDecision.Allow();
                else if (!target.guard || !target.guard.isActiveAndEnabled || !(target.guard is IManipulationGuard guard))
                    decision = ManipulationDecision.Deny("guard_unavailable");
                else decision = guard.Evaluate(attempt);
            }
            catch (Exception error) { Debug.LogException(error); decision = ManipulationDecision.Deny("rule_error"); }
            finally { evaluatingGuard = false; }
            if (!decision.Allowed && Rejected != null)
            {
                bool previous = notifying; notifying = true;
                try
                {
                    var rejection = new ManipulationRejection(attempt, decision.Code ?? "denied");
                    foreach (Action<ManipulationRejection> callback in Rejected.GetInvocationList())
                        try { callback(rejection); } catch (Exception error) { Debug.LogException(error); }
                }
                finally { notifying = previous; if (!notifying) Dispatch(); }
            }
            return decision.Allowed;
        }
        void Emit(ManipulationPhase phase)
        {
            notices.Enqueue(new ManipulationNotice(active, session.Ticket, phase, point, camera));
            Dispatch();
        }
        void Dispatch()
        {
            if (notifying) return;
            notifying = true;
            try
            {
                while (notices.Count > 0)
                {
                    var notice = notices.Dequeue();
                    if (notice.Target) notice.Target.Deliver(notice);
                    if (Changed != null) foreach (Action<ManipulationNotice> callback in Changed.GetInvocationList())
                        try { callback(notice); } catch (Exception error) { Debug.LogException(error); }
                }
            }
            finally { notifying = false; }
        }
        void Update() { if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Cancel(); }
        void OnApplicationFocus(bool focus) { if (!focus) Cancel(); }
        void OnDisable() { Cancel(); }
    }
}
