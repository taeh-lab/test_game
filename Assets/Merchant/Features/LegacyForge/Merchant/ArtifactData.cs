using System;
namespace LastForge.Game
{
    public static class ArtifactData
    {
        public static readonly System.Collections.ObjectModel.ReadOnlyCollection<string> RelicNames =
            Array.AsReadOnly(new[]{"행운의 부적","대장장이 망치","불꽃의 정수","고대의 파편"});
        public static readonly System.Collections.ObjectModel.ReadOnlyCollection<string> Effects =
            Array.AsReadOnly(new[]{"성공률 +3%p","강화비 −10%","공격력 +10%","+5 이상 성공률 +5%p"});
        public static readonly System.Collections.ObjectModel.ReadOnlyCollection<int> Prices =
            Array.AsReadOnly(new[]{1000,1500,2000,2500});
        public static readonly System.Collections.ObjectModel.ReadOnlyCollection<string> JobNames =
            Array.AsReadOnly(new[]{"숯 배달","풀무 수리","광석 분류"});
        public static readonly System.Collections.ObjectModel.ReadOnlyCollection<int> Rewards =
            Array.AsReadOnly(new[]{120,150,100});

    }
}