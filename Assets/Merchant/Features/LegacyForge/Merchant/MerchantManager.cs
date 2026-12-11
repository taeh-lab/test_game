using System;
using LastForge.Foundation;
namespace LastForge.Game
{
    public static class MerchantManager
    {
        public static GameManager Purchase(GameManager state, int id)
        {
            if (id < 0 || id >= ArtifactData.Prices.Count || state.Owns(id) || state.Gold < ArtifactData.Prices[id])
                throw new InvalidOperationException("유물을 구매할 수 없습니다.");
            var n = state.Next($"{ArtifactData.RelicNames[id]} 구입 · −{ArtifactData.Prices[id]}G");
            n.Relics |= 1 << id;
            n.Gold -= ArtifactData.Prices[id];
            return n;
        }

        public static GameManager CompleteJob(GameManager state, int id)
        {
            if (id < 0 || id >= ArtifactData.Rewards.Count || state.Completed(id)) throw new InvalidOperationException("오늘의 의뢰를 이미 마쳤습니다.");
            var n = state.Next($"{ArtifactData.JobNames[id]} 완료 · +{ArtifactData.Rewards[id]}G");
            n.Gold = checked(state.Gold + ArtifactData.Rewards[id]);
            n.Jobs |= 1 << id;
            n.Delivered = n.Completed(0);
            return n;
        }

        public static GameManager Buy(GameManager state)
        {
            if (state.Gold < 50) throw new InvalidOperationException("식량 구매에 50G가 필요합니다.");
            var stock = new InventoryManager(state.Gold, state.Food, state.Level >= 0);
            stock.AddFood();
            var n = state.Next("식량 구매 · 식량 +1 / −50G");
            n.Gold -= 50;
            n.Food = stock.Food;
            return n;
        }
    }
}
