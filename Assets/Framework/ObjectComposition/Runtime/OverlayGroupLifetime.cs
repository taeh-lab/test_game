using StarterKit.Features.Overlays;
using UnityEngine;

namespace StarterKit.Features.ObjectComposition
{
    // Optional owner scope: hide its windows when their parent workspace is closed.
    public sealed class OverlayGroupLifetime : MonoBehaviour
    {
        public OpenableOverlay[] windows;
        void OnDisable()
        {
            if (windows == null) return;
            foreach (var window in windows) if (window) window.Close();
        }
    }
}
