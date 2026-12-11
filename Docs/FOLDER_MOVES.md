# 폴더 이동 기록

2026-12-11 KST. 루트 보관물 1차 정리 완료. 원래 루트의 6묶음·217파일을 보존하며 이동했다. 삭제·덮어쓰기는 없으며 Unity 내부 코드와 에셋은 원래 위치를 유지한다.

| 이전 위치 | 현재 위치 | 파일 수 |
|---|---|---:|
| Merchant_Planning_Handoff_v1/ | Docs/Archive/PlanningInputs/Merchant_Planning_Handoff_v1/ | 4 |
| References/ | Docs/References/ | 3 |
| Screenshots/ | Tools/Artifacts/Screenshots/ | 15 |
| PROJECT_SNAPSHOT/ | Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT/ | 193 |
| PROJECT_SNAPSHOT.zip | Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT.zip | 1 |
| PROJECT_SNAPSHOT_PLANNING_v1.zip | Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT_PLANNING_v1.zip | 1 |

경로는 프로젝트 루트 기준이다. 기획 원본과 이전 스냅샷 내부 문서는 생성 당시 기록 그대로 보존한다. 현재 안내는 루트 README와 Docs 문서를 기준으로 한다.

정리 후 새 전달본: `Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT_ORGANIZED_v1.zip`. 이전 스냅샷을 포함해 다시 압축하지 않으며, 현재 협업 문서·소스·설정을 수집한다.

검증 기록: [경로별 원본 해시와 이동 결과](../Tools/ORGANIZATION.json). 문서·도구 수정 전 사본과 사전 이동표는 `Tools/Reports/organization-559088029caa47eaa0a6229d902310e4/`에 있다.

후속 Assets 내부 정리는 [에셋 정리 기록](ASSET_MIGRATION.md)을 따른다. 기존 Resources.Load 경로는 유지하고 생성기·테스트·스냅샷 수집 경로를 갱신했다.
