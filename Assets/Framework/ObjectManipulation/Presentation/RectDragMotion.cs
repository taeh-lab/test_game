using UnityEngine;

namespace StarterKit.Features.ObjectManipulation
{
    // Optional visual follower. It neither accepts drops nor changes gameplay state.
    [RequireComponent(typeof(ManipulableObject), typeof(CanvasGroup))]
    public sealed class RectDragMotion : MonoBehaviour
    {
        ManipulableObject input;
        RectTransform rect, parent;
        CanvasGroup group;
        Vector2 origin, pressLocal;
        int sibling;
        bool tracking, previousRaycasts;
        void OnEnable()
        {
            input = GetComponent<ManipulableObject>(); rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>(); input.Changed += Receive;
        }
        void OnDisable()
        {
            if (input) { input.context?.Cancel(input); input.Changed -= Receive; }
            Restore(true);
        }
        void Receive(ManipulationNotice n)
        {
            switch (n.Phase)
            {
                case ManipulationPhase.Pressed:
                    parent = rect.parent as RectTransform;
                    if (!parent) return;
                    origin = rect.anchoredPosition; sibling = rect.GetSiblingIndex();
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, n.ScreenPoint, n.Camera, out pressLocal);
                    previousRaycasts = group.blocksRaycasts; tracking = true; break;
                case ManipulationPhase.DragStarted:
                    if (tracking) { rect.SetAsLastSibling(); group.blocksRaycasts = false; Follow(n); } break;
                case ManipulationPhase.Dragged:
                case ManipulationPhase.DropRequested: Follow(n); break;
                case ManipulationPhase.Clicked:
                case ManipulationPhase.DropAccepted: Restore(false); break;
                case ManipulationPhase.Cancelled: Restore(true); break;
            }
        }
        void Follow(ManipulationNotice n)
        {
            if (!tracking || !parent) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, n.ScreenPoint, n.Camera, out var local))
                rect.anchoredPosition = origin + local - pressLocal;
        }
        void Restore(bool rollback)
        {
            if (!tracking) return;
            if (rollback && rect && parent && rect.parent == parent) { rect.anchoredPosition = origin; rect.SetSiblingIndex(sibling); }
            if (group) group.blocksRaycasts = previousRaycasts;
            tracking = false;
        }
    }
}
