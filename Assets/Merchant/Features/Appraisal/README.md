# P6-01 돋보기 감정 기본형

씬: `Assets/Merchant/Scenes/Integration/P6_AppraisalShop.unity`.
메뉴: `Tools/Merchant/P6/Open or Create Appraisal Shop`.
기존 P5 씬·소스·저장은 보존한다. P6 저장은 persistentDataPath/MerchantAppraisal-v1에 별도로 둔다. P5 진행/계승을 자동 이관하지 않는다. 전체 음량 설정만 기존 키를 공유한다.

## 직접 확인

1. Play → NEW GAME → NEXT CUSTOMER → 열쇠 클릭. Claim 45G / True value UNVERIFIED가 보여야 한다.
2. USE MAGNIFYING LENS: COUNTERFEIT, 얕은 각인/값싼 합금 단서, 확인된 판매가 5G가 표시돼야 한다. 도구는 무료이며 반복 사용으로 추가 이득이 없다.
3. Esc로 닫고 REJECT하면 골드는 100G 그대로다. 감정만으로 골드나 소유권이 바뀌지 않는다.
4. 보관/저장 확인은 NEW GAME으로 다시 시작한다. 열쇠를 30G에 먼저 매입(70G) → 클릭/돋보기 감정 → 닫기 → 서랍 1번 칸 보관 → MENU에서 타이틀 복귀 → CONTINUE. 같은 열쇠의 FAKE 표시·5G 결과·서랍·70G가 유지돼야 한다.
5. 구매 손님을 부르고 열쇠를 꺼내 판매하면 5G만 받아 75G가 된다. 미감정 상품은 판매 버튼이 비활성화된다. 부적/편지는 돋보기 사용 시 AUTHENTIC으로 판정되고 각각 60/35G다.
6. 감정한 상품을 보유한 채 다음 날로 가면 그 상품은 결과를 유지한다. 새로 제시되는 열쇠는 별개 인스턴스이므로 다시 UNVERIFIED여야 한다.

위 잔액은 시작 100G·특전 없음 기준이다. 이미 P6 특전을 구매했다면 시작 골드 차이를 반영한다. 손님이 있는 상태의 감정은 메모리에 기록하고 매입/거절 등 응대를 끝내면 기존 안전 시점 저장에 함께 포함한다. 도구 사용 직후 응대 중 Play를 종료하면 마지막 저장 이후 결과는 복원되지 않는다.

## 설정 위치

| 설정 | 위치 |
|---|---|
| 가짜 여부·표면상 가치·확인 가치·단서 | Data/Appraisal/AppraisalCatalog.asset |
| 도구 ID·버튼 이름·설명 | Data/Appraisal/MagnifyingLens.asset |
| 실제 거래 가격·이미지·상품 이름 | Data/Appraisal/Products/Key.asset 등 |
| 손님·방문 순서 | Data/Appraisal/Customers 및 Scenarios |
| 하루 진행·계승 테스트값 | Data/Appraisal/GameRun.asset, Progression.asset |
| 감정 화면·버튼 | Prefabs/Appraisal/AppraisalPanel.prefab |

Confirmed Value는 해당 Product의 Sale Price와 같아야 한다. 서로 다르면 시작 시 설정 오류로 중단한다. 변경은 Play 밖에서 하고 새 런을 시작한다. 진행/감정 설정 해시가 달라진 저장은 이어하기를 거부한다. 기본은 모든 상품 판매 전 감정 필수다. Require Appraisal Before Sale을 끄면 이 제한을 해제하지만 거래는 항상 실제 가격을 따른다.

## 연결과 범위

기존 자료에는 ItemState.appraised/Reveal과 fake 태그가 있었고 도구·단서·현재 거래 연결은 없었다. 이 단계는 새 AppraisalCatalog와 물건별 감정 기록을 추가했다. 기존 ItemState·CSV·저장 모델은 수정하지 않는다.

가짜는 현재 열쇠 상품 유형 하나로 고정하며, 다른 두 상품은 진품이다. 무작위 진위·감정 성공률·도구 소모·수리/저주·위장/수배 손님은 미구현이다. 돋보기는 데이터에 정의된 단서를 확정적으로 보여준다. 화면의 Claim은 보장 가격이 아니며, 실제 가격은 입고 시 모델에 고정된다. 감정은 그 사실을 공개하고 판매 가능 여부를 결정한다.

AppraisalGame은 기존 P5 공개 동작/LocalGameStore/DailyShopSession을 재사용하는 확장 어댑터다. 감정 기록을 모델 체크포인트와 같은 원자적 저장 파일 안에 넣는다. 물건별 상대 키로 기록해 이어하기와 다음 날 보유품을 식별하고, 새로운 입고품에는 결과를 넘기지 않는다. 복원 중 도구 효과를 재발행하지 않는다. 기존 파일 변경 금지 규칙에 따라 메뉴/입력/저장 어댑터를 새 Appraisal 영역에 추가하고 P6 변형 프리팹에서 기존 컨트롤러만 비활성화했다.

감정 성공 이벤트는 DomainEvent v1 `item.appraised`. Payload는 instanceId/definitionId/runId/toolId/result(counterfeit/authentic)/confirmedValue다. 반복 감정은 already_appraised로 거부하며 이벤트를 다시 발행하지 않는다. 감정 결과의 가격은 거래 때 반영되고 감정 자체로 골드를 증감하지 않는다.

컴파일·설정·버튼/프리팹 참조만 확인했다. 자동 Play·감정/저장 입출력·회귀 테스트·캡처·빌드·스냅샷은 미실행이다.
