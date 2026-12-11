# 데이터·프리팹 기반 거래 세팅

씬: `Assets/Merchant/Scenes/Integration/P4_ConfigurableShop.unity`.
메뉴: `Tools/Merchant/P4/Open or Create Configurable Shop`.
기존 P1/P2/P3/P4 씬은 보존했다. 기존 P4 통합 흐름은 사용자 확인 완료이며 새 구성은 컴파일·참조 확인까지만 수행했다.

## 설정할 곳

| 변경할 내용 | 에셋/필드 |
|---|---|
| 시작 골드·상품 인스턴스·방문 순서 | Assets/Merchant/Data/Trading/DefaultScenario.asset의 Starting Gold / Stock / Visits |
| 상품 이름·이미지·매입/판매 가격 | Data/Trading/Products/Key, Charm, Letter.asset |
| 손님 이름·역할·외형·옷 색 | Data/Trading/Customers/Seller, Buyer.asset |
| 구매자가 원하는 상품 | Buyer의 Accepted Product. 비우면 보유 상품 모두 허용 |
| 상품 카드 모양 | Assets/Merchant/Prefabs/Trading/TradeItem.prefab |
| 손님 외형 | Prefabs/Trading/Customer.prefab. 루트 CustomerAppearance와 Coat 참조 유지 |
| 거래 화면 | Prefabs/Trading/TradingPanel.prefab |
| 매입/판매/조사 효과 | TradingPanel의 TradeEventRelay: Purchased / Sold / Inspected |

데이터는 Play 시작 때 읽는다. 설정 변경은 Play를 종료한 뒤 한다. 상품 정의는 기존 P3 ItemDefinition을 바탕으로 별도 생성했으며 이후 양쪽 설정은 자동 동기화하지 않는다. Inspector의 Configuration valid 표시는 데이터 연결 검사 결과이며 플레이 통과 결과가 아니다.

## 직접 확인 순서

1. 기본값으로 Play. 기존처럼 NEXT CUSTOMER → 열쇠 조사/Esc → BUY: 100→70G. 보관/꺼내기 → NEXT CUSTOMER → 열쇠 조사/Esc → SELL: 115G.
2. Play 종료. Products/Key.asset의 Purchase Price를 30→10으로 변경. 다시 Play하여 첫 매입 후 90G인지 확인. 확인 후 30으로 복원한다.
3. Play 종료. DefaultScenario의 Visits에서 첫 판매자/구매자 행 순서를 바꾼다. 각 행 전체를 이동해 Offered Instance Id가 손님과 함께 이동하도록 한다. Play하면 구매자가 먼저 와야 한다. 확인 후 원래 순서로 복원한다.
4. Seller.asset의 Display Name/Coat Tint를 바꾸고 다시 Play해 표시를 확인한다. 원래 값이 필요하면 변경 전에 적어둔다.
5. Buyer의 Accepted Product를 지정하면 해당 상품만 판매할 수 있어야 한다. 비우면 기존처럼 모두 허용한다.

## 추가·조합 규칙

- Project의 Create → Merchant → Trading에서 Product/Customer/Scenario를 생성할 수 있다.
- 새 상품은 Stock에 고유 instanceId와 Product를 추가한다. 판매자 방문의 Offered Instance Id는 그 값과 정확히 일치해야 한다. 동일 물건을 두 판매자가 다시 제시할 수 없다. 같은 상품 여러 개는 Stock에서 서로 다른 instanceId를 사용한다.
- Visits 순서가 방문 순서다. Buyer 행의 Offered Instance Id는 비운다. 배열 순서·길이는 코드에 고정되지 않는다.
- 현재 카운터 크기에 상품 카드가 들어갈 수 있어야 한다. 공간이 부족하면 시작 시 명시적 오류로 중단한다. 카운터/카드 크기는 프리팹에서 조정한다.
- 거래 UI 프리팹을 새 씬에 놓을 때 Customer Presenter는 씬의 CustomerAnchor에 명시적으로 연결한다. 에셋 프리팹은 씬의 앵커를 직접 저장하지 않는다.
- 효과는 TradeEventRelay UnityEvent에 AudioSource.Play/파티클 등의 함수를 연결한다. 기본 효과 구독은 비어 있다. 골드·소유권 변경을 효과에서 다시 수행하지 않는다.

## 기술 상태와 제한

TradeSession은 방문 계획을 입력받고 금액·소유권 규칙을 유지한다. TradeWorkbench는 설정을 읽어 카드 프리팹을 생성하고 UI/입력을 연결한다. CustomerPresenter는 손님 프리팹을 표시하며 TradeEventRelay는 효과 연결만 맡는다. 기존 P4 씬은 Scenario가 비어 있는 호환 경로로 유지한다.

이것은 데이터/컴포넌트/프리팹 조합 구조다. 모든 로직을 임의 노드로 편집하는 도구는 아니다. 기존 저장 모델·세이브·흥정·상세 감정은 연결하지 않았다. 자동 Play·회귀 테스트·캡처·빌드·스냅샷 갱신은 수행하지 않았다.
