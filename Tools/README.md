# 협업 도구

Windows PowerShell 5.1+, 추가 설치/네트워크 없음. 루트에서 실행한다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode Install
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode Check
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode State
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Test-Collaboration.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode Snapshot
# 기존 ZIP이 있으면 새 이름을 지정한다.
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode Snapshot -Output Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT_02.zip
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode Patch -PatchRoot C:/review/patch
# 코드·리소스 검토 후, 새 파일만 적용
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode Patch -PatchRoot C:/review/patch -Apply
```

- Install: 폴더와 누락된 Merchant .meta만 생성. 기존 파일 변경 없음. Unity/패키지 설치 없음.
- Check: 필수 파일·버전·입력·렌더러 연결·Core·패키지 확인. Unity 컴파일/테스트를 실행하지 않는다.
- State: 실제 설정, 전체 직접/해결 패키지, 소스 후보, 기존 Editor 로그의 관련 오류만 추출. 전체 로그는 복사하지 않는다.
- Snapshot: 기본 출력은 Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT.zip. 이미 있으면 거부하며 갱신 시 같은 보관 폴더 아래 새 이름을 지정한다.
- 모든 보고서는 Tools/Reports의 고유 실행 폴더에 생성한다. 설치/패치 적용 외에는 프로젝트 원본을 수정하지 않는다.
- Test-Collaboration은 시스템 임시 폴더에 독립 프로젝트를 만들어 dry-run/적용/충돌/해시/경로/GUID/비밀 패턴/meta 누락을 검사한다. 원본 프로젝트에는 패치를 적용하지 않으며 임시 검사 자료는 보존한다.
- 실행 정책 Bypass는 해당 PowerShell 프로세스에만 적용한다. 시스템 실행 정책을 변경하지 않는다.

## 스냅샷 규격
루트 6개 MD(AGENTS, CONTRACTS, PROJECT_STATE, NEXT_TASK, GAME_DESIGN, ROADMAP)와 README, Docs 바로 아래 MD 안내문, Tools 스크립트/README, 정리 기록 ORGANIZATION.json 및 기존 P0 검증 JSON, .agents/skills, ProjectSettings의 텍스트 설정, Packages의 manifest/lock, 명시된 자체 제작 소스 후보(.cs/.asmdef 및 해당 .meta), Assets/Settings의 .asset/.meta, Merchant README/.meta를 포함한다. Docs/Archive·Docs/References의 원본 자료와 이전 스냅샷은 수집하지 않는다. 후보 경로 목록은 스크립트 OwnRoots가 기준이며 Welcome/Plugins/ThirdParty는 제외한다. 소유권은 경로만으로 입증할 수 없다.

기획 문서 원본은 Docs/Archive/PlanningInputs/Merchant_Planning_Handoff_v1에 보존한다. 루트의 GAME_DESIGN.md는 목표, ROADMAP.md는 단계, NEXT_TASK.md는 다음에 수행할 범위다. 문서 설치만으로 P0 검증이나 P3 구현을 수행한 것으로 기록하지 않는다. 기존 백업은 Tools/Backups에, 이번 정리 직전 문서·도구는 Tools/Reports/organization-559088029caa47eaa0a6229d902310e4/before에 보존하며 스냅샷에는 포함하지 않는다.

`.agents/skills`의 MD·PowerShell·YAML 파일은 새로 추가된 스킬도 수집한다. Unity 작업 연결 절차는 unity-mcp-workflow 스킬이 기준이며 인증 설정 파일은 수집하지 않는다.

에셋 정리 후 자체 C# 수집 루트는 Assets/Merchant다. Merchant/Data의 CSV·JSON·MD와 Tools/ASSET_ORGANIZATION.json도 포함한다. 이동 전 에셋 백업 ZIP과 과거 전달본은 포함하지 않는다.

SNAPSHOT/state.json, structure.txt, compile-errors.txt, manifest.json을 포함한다. manifest는 각 항목의 SHA-256과 비밀 패턴으로 제거된 줄 수를 기록한다. 자격 증명 필드/일반적인 토큰 패턴은 줄 단위로 제거한다. 임의 비밀의 완전 탐지는 불가능하므로 manifest의 redactions와 추가 소스 출처를 검토한다. 일반 로그·.codex·.ai-game-dev·UserSettings·Library·Temp·외부 라이브러리·이미지·음원·실행 바이너리는 포함하지 않는다. 단일 파일 2 MiB 초과 시 중단한다. 씬/프리팹 원본은 제외하고 구조에 경로만 기록한다.

## 패치 규격
폴더 `patch.json`, `files/<프로젝트 상대 경로>`, 선택적 설명서로 전달한다.

```json
{"version":1,"files":[{"path":"Assets/Merchant/Features/Example/Example.cs","sha256":"64자리 SHA-256"},{"path":"Assets/Merchant/Features/Example/Example.cs.meta","sha256":"64자리 SHA-256"}]}
```

- 기본은 dry-run. Apply만 쓰기를 수행하며 전체 사전 검사 후 추가한다. 원본 패치 폴더는 프로젝트 밖에 둔다.
- 대상은 Assets/Merchant 하위 .cs/.meta/.md/.json/.asmdef/.asset/.prefab/.unity/.png/.jpg/.jpeg/.wav/.ogg만. Core .cs는 Merchant.Core, Features .cs는 Merchant.Features.*를 선언해야 한다. Editor 전용 API는 Editor 폴더에 둔다.
- 파일당 10 MiB / 총 50 MiB 제한. 상대 경로/링크/중복 경로/덮어쓰기/기존 및 패치 GUID 중복/고아 meta/미제공 meta를 거부한다. 파일 내용은 해시 확인한 바이트를 적용하므로 사후 패치 변경은 실행되지 않는다.
- 추가 파일은 모두 .meta를 함께 제공한다. 폴더 meta는 Install을 다시 실행해 보충한다. 이 도구는 코드 실행·패키지 설치·삭제·기존 파일 교체를 지원하지 않는다.
- Apply 중 실패 시 자동 삭제로 되돌리지 않는다. 보고된 추가 파일만 검토한다. 해당 프로젝트의 Editor는 종료한 상태에서 적용한다. dry-run은 열려 있어도 가능하다.
