// Derived from xdariko/unity-grid-skilltree-editor, MIT, Copyright (c) 2026 Daria Romanko.
// Modified for Merchant integration; see THIRD_PARTY.md and LICENSE.txt.
namespace Merchant.Features.Progression
{
    public enum CostFormulaType
    {
        Constant,
        Linear,
        Exponential
    }

    public enum GrowthFormulaType
    {
        Constant,
        Linear,
        PercentLinear,
        Exponential
    }

    public enum SkillValueMode
    {
        Additive,
        Percent,
        Set,
        Unlock
    }

    public enum SkillNodeVisualState
    {
        Locked,
        Available,
        Maxed
    }
}
