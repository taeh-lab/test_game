using System;
using LastForge.Foundation;
namespace LastForge.Game
{
    public static class SurvivalManager
    {
        public readonly struct Settlement
        {
            public readonly bool Fed;
            public readonly int Paid, Reward, Food;
            public Settlement(bool fed, int paid, int reward, int food)
            { Fed = fed; Paid = paid; Reward = reward; Food = food; }
        }
        public static Settlement Calculate(int gold, int food)
        {
            var stock = new InventoryManager(gold, food);
            bool fed = stock.UseFood();
            int paid = Math.Min(100, gold);
            return new Settlement(fed, paid, fed && paid == 100 ? 200 : 0, stock.Food);
        }
    }
}