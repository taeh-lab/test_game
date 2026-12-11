using System;
using LastForge.Foundation;
namespace LastForge.Game
{
    public static class DayManager
    {
        public static GameManager Sleep(GameManager state)
        {
            var settlement = SurvivalManager.Calculate(state.Gold, state.Food);
            bool fed = settlement.Fed;
            int paid = settlement.Paid;
            int reward = settlement.Reward;
            string meal = fed ? "식량 −1" : "식량 부족";
            string fee = paid == 100 ? "유지비 −100G" : $"유지비 부족 · {paid}G 납부";
            string sword = state.Level < 0 ? "기본 검 +0 지급" : $"검 +{state.Level} 유지";
            var n = state.Next($"{state.Day}일 정산 · {meal} / {fee} / 보상 +{reward}G / {sword}");
            n.Gold = checked(state.Gold - paid + reward);
            n.Food = settlement.Food;
            n.Level = Math.Max(0, state.Level);
            n.Day = checked(state.Day + 1);
            n.Jobs = 0;
            n.Delivered = false;
            return n;
        }
    }
}
