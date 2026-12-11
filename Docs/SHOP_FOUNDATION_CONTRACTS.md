# 공용 상점 연결 규격

기존 CONTRACTS/네임스페이스/저장 형식은 유지한다. 아래는 새 `Merchant.Features.ShopFoundation` 내부 규격이며 기존 Core 이벤트와 자동 연결되지 않는다.

```mermaid
flowchart TD
  CSV[CSV 원본] --> Import[Editor 검사·가져오기]
  Import --> Catalog[생성 카탈로그]
  Catalog --> Snapshot[새 런 데이터 사본]
  App[ShopApplication 구성·저장 경계] --> Services[도메인 서비스]
  Snapshot --> Services
  Objects[상품·돋보기·수배지·메뉴] --> Services
  Services --> State[상태 DTO]
  Services --> Signals[성공 알림]
  State --> Save[저장소]
  Signals --> Feedback[표시·사운드용 구독]
```

| 담당 | 규칙 |
|---|---|
| Domain 어셈블리 | UnityEngine·화면·저장 파일에 의존하지 않음 |
| Inventory / Wallet | 위치·소유권·슬롯 / 잔액 변경 담당 |
| Visitor / Identity | 방문 순서·거절 / 수배지·관찰·입장 결정 |
| Appraisal / Trade / Day | 감정 / 매입·판매 / 생활비·정산·종료 보상 |
| NumberRules / Relic | 공통 수치 합성 / 구매·장착; 유물별 switch 없음 |
| ShopSession | 서비스 생성·연결만; 화면 제어 없음 |
| ShopApplication | 조립·명령 실행·안전 지점 저장; 가격/감정 계산 없음 |
| TableActor / TableTool | 물체 입력 / 도구 Preview·Apply 확장점 |
| SaveStore | DTO 직접 저장·해시·버전·리비전·원자 교체·백업; 명령 재실행 안 함 |

Domain 상태를 UI/효과 스크립트에서 직접 변경하지 않는다. 새 도구는 TableTool을 구현하고 입력 배열에 연결한다. 기존 동작 수치 변경에는 새 도구 코드가 필요 없다.

## 상태와 이벤트

- `ShopDocument v1` = revision + ProfileState + RunState. RunState는 시작 당시 데이터·활성 난이도/유물 원본을 포함한다.
- 아이템 ID는 런/날짜/방문 주문으로 구분한다. 소유권과 슬롯 위치는 별도다. 드래그는 임시 상태이며 저장하지 않는다.
- 손님이 없고 드래그가 끝난 지점에서 자동 저장한다. 손님 진행 중 수동 저장은 거부한다. 저장 실패 시 후속 동작을 막고 재저장을 안내한다.
- `Signals.Published(Action<ShopSignal>)`: `name`, `id`, `value`. 서비스 성공 후 메인 스레드에서 동기 발행; 구독 오류는 규칙 변경을 되돌리지 않는다. 영속 큐/재전송/전역 버스 아님.
- 거래 이벤트 `trade.purchased/sold`: id=상품 인스턴스, value=실제 가격. `item.appraised`: id=상품, value=감정 후 판매가. `day.settled`: id=런, value=납부액.
- `interaction.stored/retrieved`, `visitor.arrived`, `identity.notice_read/examined/entry_allowed/entry_refused`, `trade.declined`, `day.started`도 발행한다. id 없는 이벤트는 null, 기본 value=0.
- ShopFeedback은 구매·판매·감정·정산 UnityEvent 연결점이다. 구독은 세션 교체/비활성화 시 해제한다. 효과에서 잔액을 다시 변경하지 않는다.

## CSV 편집

Excel에서 UTF-8 CSV로 저장 → Unity `Tools > Merchant > Foundation > Import CSV`. 헤더·ID·참조·숫자 범위를 검사한 뒤 생성 자산에 반영한다. 실패하면 기존 생성 자산을 유지한다. XLSX 직접 읽기는 지원하지 않는다.

| 파일 | 내용 |
|---|---|
| rules | 시작금·생활비·용량·슬롯·장착수·보상·반복/필수 검사 |
| products / customers / visits | 상품 / 손님 / 날짜별 방문 순서 |
| difficulties / relics / modifiers | 난이도·유물 목록 / 효과 수치 |
| tools / notice | 돋보기 배율 / 수배지 |

modifiers.source=`difficulty.<id>` 또는 `relic.<id>`. stat=`starting_gold/living_cost/owned_capacity/buy_price/sell_price`. operation=`flat/percent/multiply`.

계산: `(기본값 + flat 합) × (1 + percent 합/100) × multiply 곱`. 마지막에 반올림(.5는 0에서 먼 정수). `percent=10`은 +10%, `multiply=1.1`은 ×1.1. 음수 결과·오버플로는 거부한다. 장착 유물은 새 런 시작 시 적용한다.

기본 예시: normal 시작100/생활비15, hard 생활비23, frugal 단독 생활비12, starter_purse 시작120. 여러 percent는 합산한다. CSV ID 삭제·저장 스키마 변경은 별도 마이그레이션 작업이다.
