# 이전 검증본 보관 제안 — 미실행

현재 AGENTS.md는 기존 파일 이동을 금지한다. 이번에는 새 공용 구조만 추가했으며 아래 전환은 승인 후 수행한다. 기존 루트 문서 교체도 수행하지 않았다.

## 정확한 범위

- `Assets/Merchant/Features/{Trading,DayCycle,GameFlow,Appraisal,Identity}`
- `Assets/Merchant/Data/{Trading,DayCycle,GameFlow,Appraisal,Identity}`
- `Assets/Merchant/Prefabs/{Trading,DayCycle,GameFlow,Appraisal,Identity}`
- `Assets/Merchant/Scenes/Integration`

위 16개 폴더 및 각각의 폴더 .meta, 내부 파일을 원래 상대 경로 그대로 `Docs/Archive/ValidatedPrototypes/BeforeSharedShop/` 아래로 보관한다. 삭제·GUID 재발급 없이 Assets 밖으로 옮겨 단계별 중복 코드를 활성 컴파일에서 제외하는 제안이다.

파일 239개, C# 39개, 총 7,587,390바이트. 정확한 파일별 SHA-256과 경로는 `Tools/Reports/FOUNDATION-REFACTOR-1796956766171/archive-plan.json`.

## 사전 확인

- 해당 범위 바깥의 Merchant C#/asmdef에서 이전 5개 기능 네임스페이스 참조 없음.
- 해당 범위의 GUID를 참조하는 Merchant 씬/프리팹/자산/asmdef가 범위 바깥에서 발견되지 않음.
- 작업 시작 시 기록한 이전 기능·통합 씬 파일 해시 변화 없음.
- 새 공용 씬은 이전 단계별 기능을 참조하지 않으며 P1/P2 공간·분위기는 계속 사용한다.

적용 시 파일 해시·목적지 부재를 다시 확인하고, Unity Edit 모드에서 공용 씬을 연 상태로 이동한 뒤 컴파일/참조를 재확인해야 한다. 보관 자료를 다시 사용할 때는 상위 폴더 .meta까지 원래 경로로 복원한다. 다른 샌드박스·LegacyForge·Modules·ItemInteraction·P1/P2·공용 Core는 이번 보관 범위가 아니다.

외부 도구의 하드코딩 경로까지 입증한 검사는 아니며, 과거 단계의 문서/메뉴에 적힌 경로는 보관 경로로 바뀐다. 보관 승인 전에는 전체 코드 정리 완료로 취급하지 않는다.
