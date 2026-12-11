# P3 물건 조작 기본형

씬: `Assets/Merchant/Sandbox/ItemInteraction/P3_ItemInteraction.unity`.
메뉴 `Tools/Merchant/P3/Open or Create Interaction Sandbox`로 열고 Play한다. 생성기는 기존 씬·데이터를 덮어쓰지 않는다.

- 열쇠·부적·편지 3종, 서랍 6칸. 기존 MerchantUI 이미지를 재사용한다.
- 클릭: 조사/확대. Close 또는 Esc: 닫기.
- 드래그: 카운터 이동, 빈 칸 보관, 꺼내기, 슬롯 사이 이동.
- 점유 칸·영역 밖 드롭, Esc·포커스 상실·비활성화: 원래 위치 복원. 물건의 소유 위치는 하나다.

## 구성과 연결

| 위치 | 역할 |
|---|---|
| Runtime/InteractionState.cs | 화면과 분리한 위치·슬롯·취소 규칙 |
| Runtime/ItemInteractionWorkbench.cs | 새 Input System 입력, 표시, 이벤트 전달 |
| Runtime/ItemInteractionView.cs | 개별 물건의 ID·이름·설명·Image |
| Integration/LegacyItemBinding.cs | 기존 ItemDefinition/ItemState 명시적 연결 |
| Editor/BuildItemInteractionSandbox.cs | 독립 씬·샘플 데이터 생성/열기 |
| Assets/Merchant/Data/ItemInteraction/ | 샘플 정의 3개 |
| Assets/Merchant/Tests/ItemInteraction/ | 상태 11개·플레이 6개 테스트 |

Screen Space Overlay Canvas의 직접 자식 RectTransform 좌표를 사용한다. World Space/3D 물체 조작은 미지원이다. 다른 씬에서는 Canvas, 카운터, 슬롯 배열, 물건 배열, 조사 패널 참조를 명시적으로 연결한다. instanceId는 물건별 고유 값, definitionId는 ItemDefinition.id와 일치해야 한다. 이미지는 ItemDefinition.icon 또는 View.icon.sprite에서 교체한다.

상태 변경은 Workbench 입력 API로 진행하고 State는 조회 기준으로 사용한다. Transform만 바꿔 소유권을 변경하지 않는다. 조사 이미지는 표시용이며 새 물건을 만들지 않는다. 상태는 Play 종료 시 사라진다.

효과·음향은 `ItemInteractionWorkbench.Published`를 OnEnable에서 구독하고 OnDisable에서 해제한다. 이벤트는 `interaction.stored`, `interaction.retrieved`, `interaction.inspected`. DomainEvent v1 payload의 문자열 필드는 `instanceId`, `definitionId`, `from`, `to`다. 위치는 `counter` 또는 0부터 시작하는 `slot/0` 형식이다. 성공 후 발행하며 실패·취소·같은 칸 반환에는 보관 이벤트가 없다. 구독자는 소유권을 변경하지 않는다. 조사는 감정 완료를 의미하지 않는다.

Core/Runtime을 asmdef로 분리했다. 기존 ItemRules가 Assembly-CSharp에 있어 LegacyItemBinding은 Runtime 어셈블리 밖에서 연결한다. 기존 3D InteractionController/FurnitureSlots·P1/P2 씬·거래·조합·저장·계승·효과 시스템은 미연결이다. 전체 테스트·독립 실행 빌드는 미검증이다.
