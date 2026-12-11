using System.Collections.Generic;

namespace LastForge.Foundation
{
    public static class LanguageTable
    {
        private static readonly Dictionary<string, string[]> Rows = new Dictionary<string, string[]>
        {
            {"gold", new[]{"골드", "Gold"}}, {"food", new[]{"식량", "Food"}},
            {"add", new[]{"식량 추가", "Add food"}}, {"use", new[]{"식량 사용", "Use food"}},
            {"sword", new[]{"검 슬롯", "Sword slot"}}, {"empty", new[]{"비어 있음", "Empty"}},
            {"equipped", new[]{"연습용 검", "Practice sword"}}, {"equip", new[]{"검 장착", "Equip sword"}},
            {"remove", new[]{"검 해제", "Unequip sword"}}, {"show", new[]{"골드 표시", "Show gold"}},
            {"save", new[]{"진행 저장", "Save progress"}}, {"load", new[]{"진행 불러오기", "Load progress"}},
            {"saved", new[]{"진행을 저장했습니다.", "Progress saved."}},
            {"loaded", new[]{"진행을 불러왔습니다.", "Progress loaded."}},
            {"error", new[]{"작업 실패", "Operation failed"}}
        };

        public static string Get(string key, string language) => Rows[key][language == "en" ? 1 : 0];
    }
}