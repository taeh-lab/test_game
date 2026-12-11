// Derived from xdariko/unity-grid-skilltree-editor, MIT, Copyright (c) 2026 Daria Romanko.
// Modified for Merchant integration; see THIRD_PARTY.md and LICENSE.txt.
using UnityEngine;

namespace Merchant.Features.Progression
{
    [CreateAssetMenu(menuName = "Grid Skill Tree/UI Config")]
    public class SkillTreeUIConfig : ScriptableObject
    {
        public SkillTreeLayout layout;
        [Header("Prefabs")]
        public SkillNodeButton nodeButtonPrefab;
        public SkillTreeConnectionLine connectionLinePrefab;

        [Header("Connections")]
        public float connectionThickness = 6f;

        [Header("Layout")]
        public Vector2 cellSize = new(120f, 120f);
        public Vector2 spacing = new(30f, 30f);

        [Header("State Colors")]
        public Color lockedColor = new Color32(42, 42, 55, 255);
        public Color availableColor = new Color32(105, 76, 180, 255);
        public Color maxedColor = new Color32(192, 154, 74, 255);
    }
}
