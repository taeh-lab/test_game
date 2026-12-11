using System;
using System.Runtime.Serialization;
using LastForge.Foundation;

namespace LastForge.Game
{
    [DataContract]
    public sealed class GameManager
    {
        [DataMember(IsRequired=true)] public int Version { get; internal set; } = 2;
        [DataMember(IsRequired=true)] public int Revision { get; internal set; }
        [DataMember(IsRequired=true)] public int Day { get; internal set; } = 1;
        [DataMember(IsRequired=true)] public int Gold { get; internal set; } = 500;
        [DataMember(IsRequired=true)] public int Food { get; internal set; } = 3;
        [DataMember(IsRequired=true)] public int Level { get; internal set; }
        [DataMember(IsRequired=true)] public bool Delivered { get; internal set; }
        [DataMember(IsRequired=true)] public string Log { get; internal set; } = "첫날의 화로에 불이 붙었다.";
        [DataMember] public int Relics { get; internal set; }
        [DataMember] public int Jobs { get; internal set; }
        [DataMember] public int Successes { get; internal set; }
        [DataMember] public int Breaks { get; internal set; }
        [DataMember] public int Best { get; internal set; }

        public bool Owns(int id) => (Relics & (1 << id)) != 0;
        public bool Completed(int id) => (Jobs & (1 << id)) != 0;
        public int Attack => Level < 0 ? 0 : (10 + Level * 5) * (Owns(2) ? 110 : 100) / 100;

        [OnDeserialized]
        private void Migrate(StreamingContext context)
        {
            if (Version != 1) return;
            Best = Math.Max(0, Level);
            Jobs = Delivered ? 1 : 0;
            Version = 2;
        }

        public bool CanTemper => Level >= 0 && Level < EnhancementData.Costs.Length && Gold >= Cost;
        public int Cost => Level >= 0 && Level < EnhancementData.Costs.Length ? Math.Max(1,(EnhancementData.Costs[Level] * (Owns(1) ? 90 : 100) + 50) / 100) : 0;
        public int Chance => Level >= 0 && Level < EnhancementData.Odds.Length ? Math.Min(95, EnhancementData.Odds[Level] + (Owns(0) ? 3 : 0) + (Level >= 5 && Owns(3) ? 5 : 0)) : 0;

        public void Validate()
        {
            if (Version != 2 || Relics < 0 || Relics > 15 || Jobs < 0 || Jobs > 7 || Delivered != Completed(0) || Successes < 0 || Breaks < 0 || Best < Math.Max(0, Level) || Best > 10 || Revision < 0 || Day < 1 || Gold < 0 || Food < 0 || Level < -1 || Level > EnhancementData.Costs.Length || Log == null)
                throw new SerializationException("지원하지 않는 저장 데이터입니다.");
        }

        // Commands build a candidate. Only publish it after the save succeeds.
        internal GameManager Next(string message)
        {
            var next = (GameManager)MemberwiseClone();
            next.Revision = checked(Revision + 1);
            next.Log = message;
            return next;
        }





        public GameManager Deliver() => CompleteJob(0);






        public GameManager Temper(int roll) => EnhancementManager.Temper(this, roll);
        public GameManager Purchase(int id) => MerchantManager.Purchase(this, id);
        public GameManager CompleteJob(int id) => MerchantManager.CompleteJob(this, id);
        public GameManager Buy() => MerchantManager.Buy(this);
        public GameManager Sleep() => DayManager.Sleep(this);
    }
}