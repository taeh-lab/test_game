// Derived from xdariko/unity-grid-skilltree-editor, MIT, Copyright (c) 2026 Daria Romanko.
// Modified for Merchant integration; see THIRD_PARTY.md and LICENSE.txt.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Merchant.Features.Progression
{
    [Serializable]
    public class SkillNodeData
    {
        [Header("Identity")]
        public string id;
        public string title;

        [TextArea(3, 8)]
        public string description;

        [Header("Grid")]
        public Vector2Int gridPosition;

        [Header("Visual")]
        public Sprite icon;
        public Color iconColor = Color.white;

        [Header("Connections")]
        public List<string> previousNodeIds = new();

        [Header("Levels")]
        [Min(1)] public int maxLevel = 1;

        [Header("Cost")]
        public List<SkillCost> costs = new();

        [Header("Effects")]
        public List<SkillEffect> effects = new();
    }
}
