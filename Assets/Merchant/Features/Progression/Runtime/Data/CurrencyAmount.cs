// Derived from xdariko/unity-grid-skilltree-editor, MIT, Copyright (c) 2026 Daria Romanko.
// Modified for Merchant integration; see THIRD_PARTY.md and LICENSE.txt.
using System;

namespace Merchant.Features.Progression
{
    [Serializable]
    public class CurrencyAmount
    {
        public CurrencyDefinition currency;
        public int amount = 1;
    }
}
