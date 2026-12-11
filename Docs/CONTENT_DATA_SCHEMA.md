# CSV 데이터 규격

2026-12-11. 기준: ShopCsvImporter / ShopData / ActiveEffects / ProgressionRules. 원본은 `Assets/Merchant/Data/Shop/Sheets/`, 출력은 `Generated/`. UTF-8 CSV, 소수점은 `.`, 정수는 소수점 없이, bool은 true/false/1/0. 헤더 이름과 순서를 그대로 유지한다. XLSX는 직접 읽지 않는다. ID는 대소문자를 구분하며 공백 없는 lower_snake_case를 권장한다. 쉼표/줄바꿈 포함 셀은 CSV 인용 규칙을 따른다.

| 파일: 정확한 헤더 | 필드 의미·제한 |
|---|---|
| rules: `key,value` | 아래 11개 키를 각각 한 번 포함 |
| products: `id,name,icon,buy,sell,claimed,fake,finding` | 고유 ID/표시명/Art 아래 Sprite 경로/매입 G/진품 판매 G/미감정 주장 G/위조 bool/조사 문구. 금액은 0 이상 int. name/finding 필수 |
| customers: `id,name,role,scar,feature,notice,product_filter` | role=seller/buyer. scar bool, feature 관찰 문구 필수. notice는 빈칸 또는 notice.id. product_filter는 빈칸 또는 상품 ID |
| visits: `day,order,customer,product` | day와 각 날짜 order는 1부터 연속. customer 참조. seller는 product 필수, buyer는 빈칸 |
| difficulties: `id,name` | 고유 ID/표시명. rules.default_difficulty가 존재해야 함 |
| relics: `id,name,cost` | 고유 ID/표시명/기존 호환 구매 비용(0 이상 P). 트리 구매 비용은 progression.cost |
| modifiers: `id,source,stat,operation,value` | source=difficulty.ID 또는 relic.ID. stat=starting_gold/living_cost/owned_capacity/buy_price/sell_price. operation=flat/percent/multiply. value 유한 실수, 절댓값≤100000, multiply≥0 |
| tools: `id,name,action,zoom` | 현재 action=appraise만 지원. 기본 zoom 1..4 실수 |
| notice: `id,name,text,mark,scar` | 정확히 한 행. scar bool. 다른 자료의 notice 참조 대상 |
| progression: `id,name,description,relic,prerequisites,max_level,cost,capacity,x,y` | 선택 파일. relic은 빈칸 또는 유물 ID(1:1). 선행 노드 ID는 `|`로 구분, 모두 구매 레벨≥1 필요. 순환/중복 불가. max_level=1..16, cost≥0 P, capacity=0..8(유물 노드는≥1), x/y=-8..8 초기 좌표 |
| effects: `id,source,stat,operation,value,tool,product,action,stacking,max_stacks,lifetime` | 선택 파일. 현재 stat=tool_zoom, lifetime=run만. source=runtime/difficulty.ID/relic.ID. 연산·값 제한은 modifiers와 같음. tool/product는 빈칸 또는 기존 ID, action은 빈칸/appraise. 조건은 AND. stacking=unique/stack, max_stacks=1..16(unique는1) |
| relic_visuals: `relic,sprite,sprite_name` | 선택 파일. 유물당 최대 한 행, 존재하는 유물 ID. sprite는 Merchant/Art 아래 경로. sprite_name은 정확한 서브 Sprite 이름. 빈칸이면 해당 파일의 Sprite가 정확히 하나여야 함. 누락 행은 기본 표시 |
| feedback: `id,event,clip,volume,duration,pulse,cooldown` | 선택 파일. 고유 cue ID/허용 이벤트/AudioClip 전체 경로/음량0..1/시각 효과 길이0.05..2초/펄스0..0.5/쿨다운0..10초. duration은 음원 자르기 길이가 아님. clip 빈칸은 무음 |

rules 키: starting_gold≥0 G, living_cost≥0 G/일, owned_capacity=1..32개, slots=1..32칸, equip_limit=0..8 용량, points_per_day≥0 P/생존 일, minimum_reward≥0 P/런 보상 하한, repeat_last_day/identity_required/appraisal_required bool, default_difficulty ID. 정수는 int 범위다. 장착 용량은 개수가 아니라 각 장착 노드 capacity의 합이다.

## 계산과 적용 시점

`(base + flat 합) × (1 + percent 합/100) × multiply 곱`. percent=10은 +10%, multiply=1.1은 1.1배. 레벨/스택은 flat·percent에 반복 합산, multiply에 반복 곱. 마지막에 정수 stat은 .5를 0에서 먼 쪽으로 반올림하고 음수/오버플로를 거부한다. tool_zoom은 1..4로 제한한다. probability 정책이 코드에 있어도 확률 CSV/게임 판정이 연결된 것은 아니다.

Import CSV는 현재 카탈로그·트리·표현 바인딩을 갱신한다. 새 런은 데이터와 난이도·장착 유물 레벨을 사본으로 캡처한다. 이어하기는 저장된 런 사본을 사용한다. 원본 CSV에 런 계산 결과를 쓰지 않는다. 현재 구매 화면 규칙/표현 리소스는 런 스냅샷과 별개이며 이미지·음원 자체는 저장에 복제하지 않는다.

기본 범위 검사는 모든 유물 조합의 유효성을 증명하지 않는다. 사용할 조합의 최종 금액/용량도 확인한다. 사전 검사 실패 때 Import를 중단하지만 디스크 오류까지 롤백하는 다중 자산 트랜잭션은 아니다.
