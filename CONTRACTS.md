# 스타터팩 연결 계약

| 기능 | 시작점 | 보장과 호출자 책임 |
|---|---|---|
| 데이터 | StarterKit.Data.Catalog | 전체 CSV 두 개를 검증해 생성한다. 실패한 후보를 현재 카탈로그와 교체하지 않는다 |
| 개체 | InstanceRegistry.Create / Transfer / Remove / Restore | 정의와 개체를 구분한다. 이전 시 예상 소유자와 revision을 확인한다. 복원에는 폐기 ID 이력도 포함한다 |
| 가방 | GridInventory.AddAuto / Move / Fork | 소유권·재화를 알지 못한다. 데모는 개체 ID를 배치 키로 매핑한다 |
| 효과 | EffectRegistry.Register / Advance / Evaluate | 외부 논리 초와 정책을 사용한다. 상태 조회만으로 시간이 흐르지 않는다 |
| 저장 | SaveSession<T> + SavePipeline<T> + AtomicSaveFile | 저장 대상 전체에 대한 codec과 검증을 제공한다. 새 세션은 기존 파일을 Load한 뒤 저장한다 |
| 구매 | PurchaseService.Quote / Buy | 견적 후 확정 시 잔액과 조건을 다시 확인한다. 같은 요청 ID는 재차 차감하지 않는다 |
| 입력과 창 | ManipulableObject.Bind → OverlayClickBinding.Bind → OpenableOverlay | 명시적 ManipulationContext를 공유한다. 닫기는 모델 삭제가 아니다 |
| 조건과 진행 | RequirementFacts, TransitionMachine, WeightedSelection | 조건 조회와 상태 확정을 분리한다. 난수 상태가 필요하면 호출자가 후보에 포함한다 |

## 상태 변경

입력 → 현재 버전·권한·공간 확인 → 분리된 후보 → 일괄 확정 → 관찰 알림. UI는 가격·소유권을 직접 결정하지 않는다. 상태 확정에 필요한 지급을 알림 구독자에 숨기지 않는다. 오류는 안정된 코드로 분기한다.

게임별 획득 조건은 Assets/Game의 세션에서 검사한다. 예를 들어 보상 ID를 확인하고 InstanceRegistry.Fork와 GridInventory.Fork로 후보를 만든다. 빈칸이 없으면 bag_full로 후보를 폐기한다. 성공 시에만 수령 기록과 함께 확정한다. 정상·중복·공간 부족·재시도를 검사한다.

## 저장 형식

예제 전용 StarterDemo-v1/checkpoint.sav, 문서 starter-demo, schema 1, 카탈로그 starter-catalog-v1. BinaryWriter 순서는 카탈로그 키, 보상 여부, 개체 버전, 발급 이력, 현재 개체와 배치, 효과 잔여 초와 활성 ID다. 지원 범위는 player 한 명, 5×3 가방, boost 하나다. 마우스·창 위치·카메라·견적은 저장하지 않는다. 효과 타이머는 세션 이동 후 남은 시간부터 진행한다.

전체 후보를 해독·검증 후 한 번에 교체한다. 손상이나 충돌 때 원본을 자동 초기화하지 않는다. 복구는 명시적으로 요청하고 다시 Load한다. 필드 변경 시 schema와 단계별 이관, 이전 파일 검증을 추가한다. 예제 세션은 단일 스레드의 동기 호출용이다. 별도 게임은 전용 슬롯과 타입 키를 지정한다.
