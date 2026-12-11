# 수치 평가·돋보기 연결 — 구현 상태

2026-12-11 KST. `SYSTEM_LAYERS_SPEC_v1.md` 중 첫 연결 범위의 구현 기록이다. Unity 6000.6.12f1 / URP 2D / 새 Input System 유지. 이전 검증본 이동은 하지 않았다.

## 구현한 경계

- `StatEvaluator`: 순수 C# 계산. 원본/Context를 수정하지 않고 최종값·적용/제외 효과·합산/배수·범위/반올림 내역을 읽기 전용 결과로 반환한다.
- `NumberRules`: 기존 API를 유지하고 평가기에 위임한다. 가격·생활비 공식과 정수 반올림은 유지한다. 시작금·상품 가격의 기존 확정 시점도 바꾸지 않는다.
- `EffectService`: 도구 효과 등록/명시적 중첩/해제와 순수 조회. 같은 정의+출처+대상 재등록은 거부한다. unique는 이 조합당 1개, stack은 명시적 AddStack으로 최대치까지 증가한다. 런당 최대64개. 수치 계산은 캐시하지 않는다.
- `AppraisalService`: Preview는 읽기 전용; Apply 성공 시 평가 결과를 보관하고 감정 상태/성공 이벤트를 한 번 확정한다. `MagnifierObject`는 tool ID와 이 결과를 사용한다.
- `CueFeedbackPresenter`: 감정 성공 알림을 받아 카탈로그의 소리·펄스를 출력한다. 게임 상태를 수정하지 않는다. 기존 ShopFeedback의 UnityEvent 연결점도 유지한다.
- `FeedbackTarget`: 상품의 Visual 자식만 펄스한다. 루트의 드래그·슬롯·소유권은 건드리지 않는다. 기존 Item 프리팹의 icon/label 참조는 유지한다.

## CSV와 정책

`Assets/Merchant/Data/Shop/Sheets/`에서 UTF-8 CSV 편집 → `Tools > Merchant > Foundation > Import CSV` → NEW RUN.

- 기존 modifiers.csv는 그대로다. 기존 가격 공식 `(base+flat합)×(1+percent합/100)×multiply곱`을 공유한다.
- effects.csv: `id,source,stat,operation,value,tool,product,action,stacking,max_stacks,lifetime`.
- 이번 허용 범위: stat=tool_zoom, source=runtime 또는 difficulty.<id>/relic.<id>, operation=flat/percent/multiply, stacking=unique/stack, lifetime=run. tool/product/action은 AND 조건이며 빈 값은 제한 없음이다. 조건 불일치도 계산 내역에 표시한다.
- 예시 `lens_focus`: runtime, lens, appraise, multiply1.25, unique. 자동 활성화되지 않고 아래 개발용 Inspector에서 등록한다. source가 difficulty/relic인 행은 해당 런의 활성 source에 따라 계산에 포함한다.
- tool_zoom 결과는 1..4로 제한하고 실수 유지. probability 평가 정책은 0..1이며 계산 API만 제공한다. 확률 기능·랜덤 추첨·전투는 구현하지 않았다.
- feedback.csv: `id,event,clip,volume,duration,pulse,cooldown`. 이번 event는 item.appraised만 허용한다. 숫자·음원 경로를 검사한 뒤 생성 자산에 반영한다.
- 임시 감정 확인음은 기존 `Assets/ThirdParty/Kenney/UIPack/Sounds/tap-a.ogg` 참조다. CC0 원문은 팩의 License.txt에 유지했다. 외부 코드·음원 원본은 추가/이동하지 않았다.

## 수명과 저장 호환성

- 기존 ShopDocument/RunState/ShopDatabase의 버전·필드 이름·타입·저장 경로 유지. DB의 선택적 effectRows와 Run의 선택적 activeEffects만 추가했다. 없거나 null이면 빈 목록으로 읽는다.
- 진행 중 런은 저장된 정의 사본을 사용한다. 최신 CSV를 기존 런에 소급 주입하지 않는다. 예전 런에는 lens_focus 정의가 없으므로 예제를 보려면 새 런을 시작한다.
- 등록 효과의 instanceId/definitionId/sourceId/targetId/stacks는 기존 안전 지점 저장에 포함된다. 계산 캐시·Trace·Unity 참조·오디오 상태는 저장하지 않는다. EffectRevision은 세션 내 변경 순번이며 로드 후0부터 시작한다.
- 새 저장을 이전 바이너리에서 열어 추가 효과 상태까지 보존하는 역방향 호환은 보장하지 않는다. 실제 사용자 저장 파일을 읽거나 수정하는 검증은 하지 않았다.
- Signals에 실행 중 eventId 추가; 기존 name/id/value 유지. 재생 중복 억제는 최근256개 event ID 범위다. 감정 자체의 중복 성공은 도메인 상태로 거부한다.
- 소리는 단발/replace 정책(전용 AudioSource 최대1음), 쿨다운은 cue+대상 기준이다. 음원 누락/음소거와 시각 출력은 독립이다. 로드 시 과거 단발음은 재생하지 않는다. Master는 기존 AudioListener 설정을 사용한다. 버스별 Mixer·반복 환경음은 후속 범위다.

## 직접 확인 순서

씬: `Assets/Merchant/Scenes/Shop/MerchantShop.unity`. 세팅 시 Edit 모드에서 `Shop Composition`을 선택해 두었다.

1. Play → NEW RUN. Hierarchy의 Shop Composition → Inspector의 **Effect Workbench**에서 `Apply CSV focus effect`. 돋보기 표기와 계산 내역이 1.80→2.25인지 확인한다. 문서/확대 결과를 닫아야 효과 변경 버튼이 활성화된다.
2. Apply를 다시 누르면 effect_already_registered이고 2.25를 유지해야 한다. Remove는1.80, 다시 Apply는2.25여야 한다. runtime 효과 변경은 실제 런 상태이므로 안전 지점에서 저장된다.
3. NEXT VISITOR → 수배지/손님 확인 → ALLOW TRADE. 돋보기를 상품 위로 드래그해 감정한다. 확대·확인음·아이콘 펄스를 확인한다. 물건을 매입하면 돋보기 위로 가져가는 방향도 확인할 수 있다.
4. 결과를 닫고 같은 상품을 다시 감정하면 새 성공음/펄스가 없어야 한다. 상품 이동·서랍 보관/복귀 위치는 유지돼야 한다. Master 음량0에서도 감정은 성공해야 한다.
5. 손님 거래를 마친 안전 지점에서 SAVE → 제목 → CONTINUE. 배율 보정·상품 감정 상태 유지와 과거 확인음 미재생을 확인한다.

## 확인한 것과 남은 것

확인: 컴파일 실패 없음, 누락 스크립트0, 효과/도구/표현/음원/Visual 참조 연결. 설정 계산: 기본 배율1.8, 보정 배율2.25, 원본1.8 유지; 기존 생활비 normal15/hard23; 확률 계산 예시0.275. 선택적 필드가 없는 DTO의 빈 목록 읽기 확인.

자동 Play·게임 흐름 테스트·실제 사용자 저장 로드·음향 청취·화면 캡처·빌드·스냅샷 생성은 하지 않았다. 이번 작업 시작 때 켜져 있던 Play는 코드 반영을 위해 종료했고 다시 실행하지 않았다. 날씨 분리·기간/횟수 효과·모든 stat의 동적 효과·VFX 풀·다중 도구·Mixer 버스는 미구현이다.

다시 연결할 때는 Edit 모드·미저장 씬 없음 조건에서 `Tools > Merchant > Foundation > Set Up Evaluation Slice`. 최초 공유 씬 생성기도 같은 연결 절차를 호출한다. 기존 .meta GUID는 유지한다. 변경 전 파일/해시와 변경 목록은 `Tools/Reports/EVALUATION-SLICE-49aa8f6e50874501a2fbc83f7e81fbb7/`에 기록한다.
