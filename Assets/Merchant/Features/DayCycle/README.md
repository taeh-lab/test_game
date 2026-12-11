# P5-01 하루 진행·정산

씬: `Assets/Merchant/Scenes/Integration/P5_DailyShop.unity`.
생성/열기 메뉴: `Tools/Merchant/P5/Open or Create Daily Shop`.
설정: `Assets/Merchant/Data/DayCycle/DefaultRun.asset`.

이번 범위는 하루 종료·비용 정산·다음 날 연결이다. 저장/이어하기·계승·식량/체력은 구현하지 않았다. Play를 종료하면 상태가 사라진다.

## 규칙과 설정

- Starting Gold: 런 시작 골드. Day Templates에 지정한 TradeScenario의 Starting Gold는 사용하지 않는다.
- Daily Living Cost: 하루 생활비. 기본 15G. 전액 지불 가능하면 한 번 차감하고 정산 화면으로 간다. 부족하면 추가 차감 없이 런이 종료된다. 부채·일부 납부·보너스 지급은 없다.
- Day Templates: 날짜 순서대로 사용할 기존 P4 방문/상품 설정. Repeat Last Day가 켜져 있으면 마지막 템플릿을 이후 날짜에도 반복한다. 꺼져 있으면 마지막 날 정산 후 일정 종료 상태가 된다.
- Max Owned Items: 보유 제한, 기본 6개. 카운터는 보유 제한+가장 많은 하루 신규 상품 수만큼 카드를 배치할 수 있어야 한다. 기본 패널은 10개 공간에 6+3개로 구성한다.
- END DAY는 응대 중인 손님과 드래그/조사 화면이 없을 때 가능하다. 모든 손님을 부르기 전 조기 마감도 가능하다. 미매입·거절·판매 완료 상품은 다음 날 보유 상품으로 넘어가지 않는다.
- 정산은 별도 화면에서 멈춘다. NEXT DAY로 날짜가 증가하고 당일 매입/매출 누계가 초기화된다. 보유 상품의 소유권·가격·서랍 칸과 카운터 표시 위치는 유지한다.
- 새 입고 물건 ID는 run/day/stock으로 구분한다. 같은 상품이 다음 날 다시 입고돼도 이전 보유 상품과 별개다. 보유품은 입고 당시 가격을 유지한다.

## 직접 확인 순서 (기본 가격 기준)

1. Play → 첫 손님에게 열쇠 매입: 100→70G. 열쇠를 서랍 1번 칸에 보관한다.
2. 손님이 없는 상태에서 END DAY: 매입 30G, 매출 0G, 생활비 15G, 잔액 55G가 보여야 한다. 정산 중 다시 생활비가 차감되지 않아야 한다.
3. NEXT DAY: DAY 2, 잔액 55G, 같은 서랍에 열쇠가 남아 있어야 한다. 새 상품은 NEXT CUSTOMER로 제시된다.
4. 새 판매자를 거절하고 구매자를 부른다. 기존 열쇠를 꺼내 클릭/조사 닫기 후 판매: 55→100G. END DAY 후 잔액은 85G다. DAY 2의 매입 0G·매출 45G인지 확인한다.
5. 손님이 있거나 드래그/조사 중에는 END DAY가 비활성화돼야 한다. 점유 칸/영역 밖 드롭과 Esc 취소도 기존처럼 확인한다.
6. 실패 조건: Play 종료 후 Daily Living Cost를 200으로 설정하고 다시 Play → 곧바로 END DAY. 잔액 100G는 유지되고 unpaid_living_cost로 런 종료, NEXT DAY는 비활성화돼야 한다. 확인 후 15로 복원한다.

상품 가격/시작 골드를 변경했다면 표시된 설정을 기준으로 잔액을 계산한다. 설정 변경은 Play 밖에서 한다.

## 연결 구조와 계약

- DailyRunSettings: 하루 목록·런 시작 골드·생활비·보유 제한 데이터 에셋.
- DailyShopSession: 런/날짜별 거래와 소유권·정산 상태. 기존 InteractionState를 사용해 보관·취소와 슬롯 복원을 처리한다.
- DailyShopWorkbench: 기존 P4 패널의 명시적 UI 참조/카드 프리팹/CustomerPresenter를 재사용하는 P5 컨트롤러. P5 변형 프리팹에서 기존 TradeWorkbench·TradeEventRelay는 비활성화한다. 골드의 기준은 DailyShopSession 하나다.
- 기존 P1~P4 씬·기존 소스·프리팹은 변경하지 않는다. P5 씬과 DailyTradingPanel 변형 프리팹을 별도로 생성한다.
- Published: 기존 interaction.* v1. trade.purchased/sold는 기존 필드에 runId/day를 추가한다. day.settled는 runId/day/openingGold/purchases/sales/requiredCost/paidCost/goldBefore/goldAfter/outcome(paid/unpaid). day.started는 새 날짜와 시작 잔액을 알린다. 정산/다음 날 요청은 예상 날짜와 현재 상태를 검사한다.
- 슬롯 복원은 다음 날 준비 중 처리하며 사용자 보관 성공 이벤트를 다시 발행하지 않는다. 구매/판매/정산 효과는 DailyShopWorkbench의 Purchased/Sold/Day Settled UnityEvent에 붙일 수 있다. 기본 효과 연결은 비어 있다.

수동 확인용 단계다. 자동 Play·회귀 테스트·캡처·빌드·스냅샷 갱신은 수행하지 않는다. 컴파일/씬 생성의 실제 결과는 최신 Tools/Reports/P5-DAY-SETUP-*/setup.json을 따른다. 생성기는 기존 결과물을 덮어쓰지 않는다.
