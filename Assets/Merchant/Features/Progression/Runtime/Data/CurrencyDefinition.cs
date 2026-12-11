// Derived from xdariko/unity-grid-skilltree-editor, MIT, Copyright (c) 2026 Daria Romanko.
// Modified for Merchant integration; see THIRD_PARTY.md and LICENSE.txt.
using UnityEngine;

namespace Merchant.Features.Progression
{
    [CreateAssetMenu(menuName = "Grid Skill Tree/Currency Definition")]
    public class CurrencyDefinition : ScriptableObject
    {
        [Tooltip("Stable id used for saving. Do not rename it after release.")]
        public string id = "currency";

        public string displayName = "Currency";
        public Sprite icon;
        public Color color = Color.white;
    }
}
