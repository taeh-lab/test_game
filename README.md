# THE LAST MERCHANT 프로젝트 안내

현재 확인할 씬: `Assets/Merchant/Scenes/Integration/P4_ShopTrading.unity`. 상점·환경·물건 조작에 손님·최소 거래를 연결했다. [직접 확인 순서](Assets/Merchant/Features/Trading/README.md)를 따른다. 신규 플레이는 사용자 확인 대기이며 기존 스냅샷은 P4 이전 내용이다.

고정 시점 2D/2.5D 판타지 상점 경영 로그라이트 프로젝트다. 먼저 아래 두 문서로 파일 위치와 역할을 확인한다.

| 찾는 내용 | 문서 |
|---|---|
| 폴더 역할과 앞으로의 정리 순서 | [프로젝트 구조](Docs/PROJECT_STRUCTURE.md) |
| 이미지·사운드·상품 데이터·외부 라이브러리 위치 | [리소스와 데이터 목록](Docs/ASSET_CATALOG.md) |
| 정리 후 실제 경로와 이동 기록 | [폴더 이동 기록](Docs/FOLDER_MOVES.md) |
| Unity 에셋 이동과 검증 결과 | [에셋 정리 기록](Docs/ASSET_MIGRATION.md) |
| 게임의 목표 | [GAME_DESIGN.md](GAME_DESIGN.md) |
| 개발 단계 | [ROADMAP.md](ROADMAP.md) |
| 현재 등록된 작업 범위 | [NEXT_TASK.md](NEXT_TASK.md) |
| 실제 설정과 구현 상태 | [PROJECT_STATE.md](PROJECT_STATE.md) |
| 공통 기술 계약과 AI 작업 규칙 | [CONTRACTS.md](CONTRACTS.md), [AGENTS.md](AGENTS.md) |
| 검사·패치·스냅샷 사용법 | [Tools/README.md](Tools/README.md) |

새 개발 기준 폴더는 `Assets/Merchant/`다. 코드·데이터·아트·환경음·씬·테스트를 역할별로 모았다. 기존 시제품의 네임스페이스와 저장 모델은 유지하며 기능을 자동 통합하지 않았다. Unity 안에서는 `Assets/Merchant/README.md`를 먼저 보면 된다.

P3 물건 조작 기본형은 `Assets/Merchant/Sandbox/ItemInteraction/P3_ItemInteraction.unity`에서 Play한다. [조작·연결 안내](Assets/Merchant/Features/ItemInteraction/README.md), [검증 결과](Tools/P3_VERIFICATION.json)를 참고한다. P3 독립 17개와 기존 회귀 15개 테스트가 통과했다. P1/P2 통합·거래·저장은 후속 범위다.

보관 위치: 기획 원본은 `Docs/Archive/PlanningInputs/`, 참고 자료는 `Docs/References/`, 스냅샷은 `Tools/Artifacts/Snapshots/`, 기존 스크린샷은 `Tools/Artifacts/Screenshots/`다. 최신 전달본은 [PROJECT_SNAPSHOT_P3_v1.zip](Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT_P3_v1.zip)이다. 이전 ZIP은 생성 당시 내용 그대로 보존한다.
