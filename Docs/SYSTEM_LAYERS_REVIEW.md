# 계층 설계 점검 — 로컬 근거

2026-12-11. 인터넷·외부 게임 조사·하위 에이전트 없이 관련 로컬 소스와 문서만 확인했다. 상용 게임의 내부 구조를 조사한 결과가 아니다. Unity 조작·코드 변경·파일 이동·테스트는 수행하지 않았다.

이번 작업의 읽는 순서: 이 점검 → `SYSTEM_LAYERS_SPEC_v1.md` → 기존 `SHOP_FOUNDATION_CONTRACTS.md`. 새 명칭은 설계 계약이며 기존 타입의 구현 완료를 뜻하지 않는다. 루트 PROJECT_STATE/NEXT_TASK의 과거 기록은 그대로 보존했다.

| 로컬 근거 | 실제 확인 | 설계에 반영할 차이 |
|---|---|---|
| Features/ShopFoundation/Domain/ShopData.cs | NumberRules가 원본+활성 source로 수치 계산 | 현재 stat 5종, 조건/수명/중첩/계산 내역 없음. 확률·데미지 미지원 |
| Features/ShopFoundation/Domain/TradeAndDays.cs | 런 시작 시 난이도·장착 유물 source 고정, 서비스별 규칙 분리 | 런 중 효과 인스턴스·해제·재계산 체계 추가 필요 |
| Features/ShopFoundation/Runtime/MagnifierObject.cs | TableTool로 조작 분리, 첫 appraise 도구의 zoom 직접 사용 | 배율 합성·계산 결과 바인딩 필요; 다중 도구 자동 지원 아님 |
| Features/ShopFoundation/Runtime/ShopFeedback.cs | 성공 이벤트 4종을 UnityEvent로 전달, 세션별 구독 해제 | cue 데이터·이벤트 중복 처리·동시 재생 정책 없음 |
| Features/Atmosphere/Runtime/P2Atmosphere.cs | 날씨 조합·낮밤·조명·입자·루프 믹싱 동작을 한 컴포넌트가 담당 | 상태/규칙/배경/음원 어댑터로 단계적 분리 필요 |
| Features/Modules/04_GameJuice/Runtime/JuicePlayer.cs | Pulse/Shake/Fade/PlaySound/Burst 출력 기능, 비활성 시 자세 복원 | 출력 어댑터 재사용 후보. .2초 등 수치 하드코딩; 기존 드래그 루트와 충돌 주의 |
| Data/Samples/GameJuice/presets.csv | event/effect/duration 예시 데이터 존재 | JuicePlayer가 이 CSV를 읽는 연결 없음. 파일 존재를 데이터 구동 완료로 취급 금지 |
| Features/Modules/03_WorldFurniture/Runtime/ToggleFurniture.cs | 가구 상태와 열고 닫는 애니메이션·UnityEvent 결합 | 물체 상태/표현 구분 설계의 비교 사례. 자동 통합하지 않음 |
| Audio/README.md, Docs/ASSET_CATALOG.md | P2 환경음5개·외부 UI효과음6개 경로 기록 | 출처/라이선스 보존. 모든 동작용 음원이 준비됐다고 판단할 근거 없음 |

위 상대 경로는 `Assets/Merchant/` 기준이다(명시된 Docs 제외). 원문 파일을 변경하지 않았다. 외부 코드·패키지·리소스 추가 없음. 프로젝트 구조 검토에서 작성한 문서이며 특정 게임 설계의 복제나 외부 자료 인용이 아니다.

## 다음 실제 작업

1. 수치 계층만 먼저: stat 단위·읽기 전용 Context·활성 효과·계산 내역 계약을 추가하는 변경안 작성.
2. 기존 가격 계산 결과를 보존하며, 가격과 돋보기 배율 두 사례를 연결. 데미지/확률 예시는 계산 정책 검증용이며 전투 기능을 구현하지 않음.
3. 날씨 상태와 출력 어댑터 분리. 그 후 cue 바인딩으로 효과음·VFX·주스 연결.
4. 각 단계 세팅·컴파일·수동 확인 항목만 보고. 자동 Play/광범위 테스트/스냅샷 생성은 별도 요청 시 수행.

현재 전달 상태는 **설계 정리 완료, 새 계층 구현 대기**다. 기존 보관 계획의 파일 해시 목록은 실제 전환 전에 다시 검사해야 한다.
