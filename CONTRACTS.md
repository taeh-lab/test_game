# 공통 계약 v1

## 현재 상점과 콘텐츠 계약 (2026-12-11)

현재 작업은 `Merchant.Features.ShopFoundation`의 Domain/Presentation과 `Merchant.Features.Progression`을 사용한다. [콘텐츠 안내](Docs/CONTENT_GUIDE_INDEX.md), [상점 계약](Docs/SHOP_FOUNDATION_CONTRACTS.md), [층별 규격](Docs/SYSTEM_LAYERS_SPEC_v1.md), [CSV 규격](Docs/CONTENT_DATA_SCHEMA.md), [표현 이벤트](Docs/CONTENT_EVENT_BINDINGS.md)를 함께 따른다.

CSV 원본 → 런 정의 사본 → 조건/유물/레벨 합성 → 서비스 확정 → 표시·단발 음향으로 나눈다. ShopSignal의 eventId/name/id/value와 기존 Core.DomainEvent는 서로 다른 계약이며 전역 버스가 자동 연결되지 않는다. 프로필 계승 결과는 저장 성공 후 ProfileCommitted로 전달한다. UI/음향은 재화·소유권을 변경하지 않는다.

ShopDocument version=1과 기존 저장 필드를 보존한다. 이번 추가 유물 시각 바인딩은 런 저장 DTO 밖에서 생성 트리에 연결한다. 지원하지 않는 stat/기간/행동은 행 추가로 구현되지 않는다. 아래는 공통 선언 및 이전 P단계의 계약으로 보존하며 현재 상점 내부 규격을 대체하지 않는다.

## 경로와 의존성
- `Merchant.Core`: 공통 DTO·인터페이스만. UnityEngine 또는 System만 참조하며 Features를 참조하지 않는다.
- 새 기능: `Merchant.Features.<Feature>` / `Assets/Merchant/Features/<Feature>/`.
- 에디터 코드는 `Editor/`에 분리한다. 테스트는 `Tests/Editor`, `Tests/PlayMode`로 분리하고 테스트 어셈블리 설정을 갖춘 뒤 추가한다.
- Art·Audio는 리소스와 출처/라이선스 설명을 함께 전달한다. 이름 충돌·.meta GUID 중복을 피한다.
- 기존 `Merchant.Rules`, `Merchant.Interaction`, `Merchant.Furniture`, `Merchant.Juice`, `Merchant.Content`, `MerchantFramework`, `LastForge.*`, `Shop2D`는 유지한다. 신규 계약으로 자동 연결되지 않는다.

## 새 공통 타입 — 선언만 추가됨
- `OperationResult`: `Success`, `Code`, `Message`. 성공 Code는 `ok`; 실패는 안정된 영문 코드. Message로 분기하지 않는다.
- `DomainEvent`: `SchemaVersion=1`, `EventId`, `Name`, `SourceId`, `PayloadJson`. EventId는 발행자가 부여한 고유 ID, Name은 `<feature>.<action>` 소문자 형식이다. Payload 스키마는 기능별로 먼저 문서화한다.
- `IDomainEventSource.Published`: `Action<DomainEvent>` 이벤트. Unity 메인 스레드에서 상태 변경 성공 후 발행, 구독자는 OnEnable/OnDisable 또는 명시적 수명주기로 해제한다. 버스·재전송·영속성 구현은 없다.
- `IStateStore<T>.TryLoad(out T state)`, `Save(T state)`: OperationResult 반환. 실패 시 로드 결과는 default, 기존 저장 상태 보존. 구현체·저장 경로·마이그레이션은 아직 없다.
- 이 규칙은 구현체가 따라야 할 계약이다. 인터페이스가 동작을 강제하거나 기존 시스템을 대체하지 않는다.

## 기존 데이터·연결
- `Merchant.Rules.ItemDefinition`: ScriptableObject; id/displayName/baseValue/icon/visualPrefab.
- `ItemState`: instanceId/definitionId/quantity/durability/appraised/traits. Recipe.TryApply는 두 입력을 검사하고 성공 시 소모량을 변경한다.
- `MerchantFramework.MerchantState`와 `LastForge.Game.GameManager`는 별도 저장 모델이다. 임의 통합 금지. GameManager의 Version=2·Revision·Validate 및 SaveManager.Commit 규칙을 보존한다.
- ItemDefinition.id ↔ ItemState.definitionId 연결은 존재하나, WorldItem.itemId와의 자동 변환 계약은 없다.
- InteractionController는 3D Physics.Raycast, WorldItem은 Rigidbody를 사용한다. URP 2D라는 이유로 Physics2D로 변경하지 않는다.
- 기존 UnityEvent: ItemSocket.onPlaced, InteractionController.onInspect(string), ToggleFurniture.onOpen/onClose, BookPages.onPage(string). 새 Published 이벤트와 연결되어 있지 않다.
- 시스템 연결은 명시적 참조/생성자/Inspector 연결을 우선한다. 새 전역 singleton·암묵적 Find 의존성·저장 파일 공유를 추가하지 않는다.

## 호환성
- 직렬화된 필드·enum 값·네임스페이스·클래스 이름·GUID를 바꾸지 않는다.
- 새 계약 변경은 버전과 영향 범위를 명시한다. 기존 세이브/이벤트 payload 호환성을 별도 검증한다.

## P3 물건 조작 v1 — 독립 샌드박스 구현
- InteractionState는 물건별 단일 위치(Counter/Dragging/Slot), 슬롯당 1개, 동시 드래그 1개를 보장한다. 잘못된 드롭/취소는 원래 위치를 복원한다.
- ItemInteractionWorkbench.Published: 보관/슬롯 이동은 `interaction.stored`, 슬롯→카운터는 `interaction.retrieved`, 조사는 `interaction.inspected`. 카운터 내 이동·실패·취소·동일 슬롯 복귀에는 보관/꺼내기 이벤트가 없다.
- DomainEvent SchemaVersion=1. PayloadJson: `instanceId`, `definitionId`, `from`, `to` 문자열. 위치는 `counter` 또는 `slot/<0 기반 인덱스>`. 조사는 from=to. SourceId는 Workbench 이름, EventId는 발행마다 새 GUID다.
- LegacyItemBinding이 기존 ItemDefinition/ItemState의 ID·표시 데이터를 명시적으로 연결한다. 가격·수량·감정·저장 상태는 변경하지 않는다. 기존 3D 모듈·P1/P2와 자동 연결하지 않는다.
- Core/ItemInteraction Runtime asmdef 추가. 연결 제약: `Assets/Merchant/Features/ItemInteraction/README.md`.

## P4 최소 거래 v1 — 통합 씬 세팅
- `Merchant.Features.Trading.TradeSession`: 위치와 별도로 Stock/Visitor/Player/Departed 소유권을 관리한다. Visitor 물건은 조사만 가능하며 매입 후 이동·보관할 수 있다. 판매는 Player 소유이며 Counter에 놓인 물건만 가능하다.
- 방문 번호를 거래 요청에 포함한다. 방문 종류·소유권·잔액·드래그 여부를 검사하고 골드와 소유권을 함께 확정한다. 처리한 방문 재요청은 stale_offer, 부족 잔액은 insufficient_gold, 서랍 속 판매는 retrieve_first로 거부한다. 실패 시 금액·소유권은 보존한다.
- `trade.purchased`/`trade.sold`: DomainEvent v1, SourceId=Workbench 이름, EventId=새 GUID. PayloadJson의 정수 필드는 visitId/price/goldBefore/goldAfter, 문자열은 instanceId/definitionId/fromOwner/toOwner다. 소유자는 visitor/player이며 매입은 visitor→player, 판매는 player→visitor다. 성공 확정 후 발행한다. 거절은 거래 성공 이벤트를 발행하지 않는다.
- 기존 interaction.* 계약은 유지한다. 전역 버스·기존 잔액·저장 파일과 연결하지 않는다. 자동 플레이 검증 없이 사용자 확인 대기 상태다.
