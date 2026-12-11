# P4 구성 분리 현재 상태

2026-12-11 KST. 이번 상태는 루트 PROJECT_STATE/NEXT_TASK 문서보다 최신이다. 기존 문서 덮어쓰기 금지 지침에 따라 별도 기록한다.

- 사용자가 기존 P4 통합 거래 흐름 확인을 완료했다.
- 새 씬: Assets/Merchant/Scenes/Integration/P4_ConfigurableShop.unity. 데이터·프리팹 기반 구성으로 분리했다.
- 설정: Assets/Merchant/Data/Trading/DefaultScenario.asset, Products 3개, Customers 2개.
- 프리팹: Assets/Merchant/Prefabs/Trading/TradingPanel, TradeItem, Customer.
- 추가 코드: TradeProductDefinition/CustomerDefinition/TradeScenario, CustomerAppearance/CustomerPresenter, TradeEventRelay, 새 생성기/Inspector.
- 분리 요청에 따라 기존 TradeSession/TradeWorkbench를 확장했으며 작업 전 원본을 Tools/Reports/P4-MODULAR-*/before에 보관했다. 기존 직렬화 필드·GUID·기존 씬의 호환 경로는 유지한다. 이후 재전달된 덮어쓰기 금지 지침에 따라 기존 문서는 수정하지 않았다.
- 공통 계약 확장: TradeSession은 TradeVisitSpec[] 방문 계획을 받는다. 데이터는 Play 시작 시 복사한다. 기존 trade.* / interaction.* v1 payload는 유지한다. Buyer의 acceptedDefinitionId가 있으면 해당 상품만 허용하며 실패는 product_not_requested다. 손님 역할·제시 물건·외형·방문 순서는 에셋으로 지정한다.
- 확인: Unity 6000.6.12f1, 로컬 Unity-MCP 사용. 컴파일 실패 없음, 설정 오류 없음, missing script 0, 상품 프리팹/손님 표시기/효과 Relay/환경 버튼 연결 확인. 기존 P1/P2/P3/P4 씬 해시 보존.
- 자동 Play/테스트/캡처/빌드/스냅샷 갱신은 미실행. 새 구성은 사용자 직접 확인 대기.
- 다음 작업: Assets/Merchant/Features/Trading/CONFIGURABLE_SETUP.md의 기본 거래·가격 변경·방문 순서 변경을 직접 확인하고 결과에 따라 수정한다. 새 게임 기능으로 자동 확장하지 않는다.

루트 문서 반영 제안: PROJECT_STATE/NEXT_TASK의 현재 씬을 ConfigurableShop으로 변경하고, 기존 P4는 사용자 확인 완료·신규 구성은 수동 확인 대기로 구분한다. 본 작업에서는 해당 기존 문서를 변경하지 않았다.
