# P4 통합 상점 — 최소 손님·거래

씬: `Assets/Merchant/Scenes/Integration/P4_ShopTrading.unity`.
메뉴: `Tools/Merchant/P4/Open or Create Integrated Shop`.

P2 씬의 사본에 P3의 InteractionState/ItemInteractionView와 새 거래 컨트롤러를 연결했다. P1 상점·카메라, P2 날씨·낮밤·행인·환경음은 유지한다. 기존 P1/P2/P3 씬과 소스·저장 모델은 수정하지 않았다. 통합 씬에서는 이전 미리보기 Canvas만 비활성화하고 환경 버튼을 새 UI로 연결했다.

## 직접 확인할 순서

1. Play → Game 화면 클릭. 시작 골드 100G. 상단 RAIN/NIGHT/WALKERS/SOUND 등으로 기존 환경을 확인한다.
2. NEXT CUSTOMER: 임시 판매자 등장, VISITOR GOODS에 열쇠 표시. 클릭하면 조사되고 Esc로 닫힌다. 매입 전 드래그는 거부된다.
3. BUY / PAY: 손님 퇴장, 70G, 열쇠가 YOUR COUNTER로 이동한다. 같은 거래를 연속 클릭해도 추가 결제되지 않아야 한다.
4. 열쇠를 빈 서랍에 보관한 뒤 카운터로 꺼낸다. 잘못된 드롭·Esc 취소는 원위치로 복귀한다.
5. NEXT CUSTOMER: 구매자 등장. 열쇠 클릭 → Esc로 조사 닫기 → SELL SELECTED. 손님과 열쇠가 사라지고 115G가 되어야 한다. 서랍 속 상품은 꺼내야 판매 버튼이 활성화된다.
6. 다음 판매자에서 REJECT / SEND AWAY: 상품과 손님이 사라지고 골드가 유지되어야 한다. 구매자를 거절해도 보유 상품은 유지된다.
7. 총 판매자 3명·구매자 3명 후 DEMO COMPLETE. Play를 종료하고 다시 시작하면 초기화된다. 점유 슬롯 거부는 여러 상품을 매입한 상태에서 확인할 수 있다.

가격은 테스트값이다. 열쇠 매입/판매 30/45G, 부적 40/60G, 편지 20/35G. 모두 순서대로 매입·판매하면 100→70→115→75→135→115→150G다. 잔액이 부족하면 BUY가 비활성화된다.

## 밑단과 확장 지점

- Runtime/TradeSession: 골드·Stock/Visitor/Player/Departed 소유권·방문 번호·거래 확정. 방문당 거래 1회, 잔액·소유권·드래그 상태를 검사한 뒤 금액과 소유권을 함께 변경한다.
- Runtime/TradeWorkbench: 명시적 Inspector 참조, 새 Input System 입력, 물건 표시와 조사·선택 UI. 물건 위치는 기존 InteractionState를 사용하며 소유권 검사를 먼저 수행한다. 미소유 물건의 위치 정보는 보관 권한을 뜻하지 않는다.
- Editor/BuildTradingIntegration: P2를 새 경로에 복사해 생성한다. 기존 통합 씬은 열기만 하며 덮어쓰지 않는다. 손님은 CustomerAnchor의 교체 가능한 임시 도형이다.
- 데이터: 기존 P3 ItemDefinition/ItemState 표시 데이터 재사용. 거래 가격은 TradeWorkbench.catalog에 분리했다. 기존 ItemDefinition.baseValue와 기존 저장 잔액은 바꾸지 않는다.
- 효과는 Workbench.Published에 구독/해제한다. interaction.*는 기존 v1, trade.purchased/trade.sold는 CONTRACTS.md의 거래 v1을 따른다. 효과에서 골드·소유권을 재변경하지 않는다.

단계: 씬 세팅·컴파일 확인까지만 수행. 자동 Play/회귀 테스트·화면 검수는 수행하지 않았으며 사용자 확인 대기다. 흥정·숨은 속성 감정·하루 정산·저장·계승·손님 이동 애니메이션은 미구현. Play 종료 시 골드와 소유권은 사라진다.
