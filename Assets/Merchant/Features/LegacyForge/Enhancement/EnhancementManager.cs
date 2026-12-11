using System;
using LastForge.Foundation;
namespace LastForge.Game
{
    public static class EnhancementManager
    {
        public static GameManager Temper(GameManager state, int roll)
        {
            if (!state.CanTemper || roll < 0 || roll >= 100) throw new InvalidOperationException("강화 조건을 확인하세요.");
            bool success = roll < state.Chance;
            var n = state.Next(success ? $"강화 성공! +{state.Level} → +{state.Level+1}  (−{state.Cost}G)" : $"강화 실패 · 검 파괴  (−{state.Cost}G). 내일 기본 검이 지급됩니다.");
            n.Gold -= state.Cost;
            n.Level = success ? state.Level + 1 : -1;
            if (success) n.Successes = checked(state.Successes + 1);
            else n.Breaks = checked(state.Breaks + 1);
            n.Best = Math.Max(state.Best,n.Level);
            return n;
        }
    }
}
