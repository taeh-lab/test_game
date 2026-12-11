# P5-01 하루 진행 현재 상태

2026-12-11 KST. 루트 상태/다음 작업 문서는 이전 기록이며 이번 최신 상태는 이 문서다. 기존 파일 덮어쓰기 금지 규칙에 따라 별도 작성했다.

- 사용자 확인: P4 구성 분리 후 기본 거래와 설정 변경 확인 완료.
- 이번 범위: 하루 종료, 비용 정산, 다음 날, 보유 상품/서랍 유지. 저장·이어하기·계승은 미구현이다.
- 씬: Assets/Merchant/Scenes/Integration/P5_DailyShop.unity. 기존 P1~P4 씬과 기존 코드/데이터/프리팹은 변경하지 않았다.
- 설정: Assets/Merchant/Data/DayCycle/DefaultRun.asset. 시작 100G, 생활비 15G, 보유 제한 6개, 기존 P4 TradeScenario를 하루 템플릿으로 사용하며 마지막 날 반복.
- 코드: Assets/Merchant/Features/DayCycle/Runtime 및 Editor. DailyShopSession이 P5 거래/정산 잔액을 관리하며 기존 InteractionState·상품 카드·손님 표시기를 재사용한다. P5 패널에서는 기존 TradeWorkbench는 UI 참조로만 사용하고 컨트롤러를 비활성화했다. P4 런타임 클래스의 private 상태를 수정하거나 리플렉션으로 우회하지 않는다.
- 새 프리팹: Assets/Merchant/Prefabs/DayCycle/DailyTradingPanel.prefab. 기존 거래 패널의 변형이며 원본은 보존한다.
- 정산 계약: Trading→Settlement→다음 날 Trading. 손님 응대·드래그·조사 중 마감 불가. 예상 날짜/현재 상태 검사로 정산 중복 처리 방지. 당일 거래 누계는 다음 날 초기화, 생활비는 한 번 전액 차감. 부족 시 차감 없이 Ended(unpaid_living_cost). 마지막 날 반복 해제 시 최종 정산 후 Ended(schedule_complete).
- 새 물건은 런/날짜/원본 stock ID로 식별한다. 기존 Player 소유 상품과 서랍 칸은 보존하며, 새 날 슬롯 복원 시 interaction.stored를 다시 발행하지 않는다. 보유품 가격은 입고 시 복사한다.
- 이벤트: DomainEvent v1. 기존 trade.* payload 필드에 runId/day 추가. day.settled 필드: runId/day/openingGold/purchases/sales/requiredCost/paidCost/goldBefore/goldAfter/outcome. day.started는 새 날짜/시작 잔액을 알린다. 성공 정산·다음 날 전환 후 발행하며 실패 요청은 발행하지 않는다.
- 실제 확인: Unity 6000.6.12f1, 로컬 Unity-MCP. 컴파일 실패 없음, 설정 오류 없음, missing script 0, 정산/다음 날 버튼과 손님 표시기 연결 확인. 자동 Play·테스트·캡처·빌드·스냅샷은 미실행이다.
- 연결 복구: 설치된 기존 MCP 서버가 종료되어 있었고 기존 포트·인증 방식으로 재실행했다. 인증 정보·프로젝트 설정은 변경하지 않았다.

다음: Features/DayCycle/README.md의 수동 순서로 정산·보관 유지·다음 날 판매·생활비 부족을 확인한다. 사용자 확인 후 저장/복원할 상태 규격을 정한다. 계승 포인트와 해금으로 자동 확장하지 않는다.
