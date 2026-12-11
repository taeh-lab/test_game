using Merchant.Features.ShopFoundation.Domain;
using UnityEngine;

namespace Merchant.Features.ShopFoundation
{
    // Development-only control surface, not part of the player's menus or save schema.
    public sealed class EffectWorkbench : MonoBehaviour
    {
        public ShopApplication app;
        public MagnifierObject tool;
        public string effectId = "lens_focus", sourceId = "workbench.focus";
        public bool CanChange => Application.isPlaying && app && tool && app.TableEnabled && app.Session.Inventory.Dragging == null;

        public void Register()
        {
            if (CanChange) app.Execute(() => app.Session.Effects.Register(effectId, sourceId, tool.toolId));
        }

        public void Remove()
        {
            if (CanChange) app.Execute(() => app.Session.Effects.Remove(effectId, sourceId, tool.toolId));
        }

        public StatEvaluation Trace()
        {
            if (!app || !tool || app.Session == null) return null;
            return app.Session.Appraisal.Preview(tool.toolId, app.Session.Inventory.Visible(app.Session.Inventory.Find(app.Selected)) ? app.Selected : null);
        }
    }
}
