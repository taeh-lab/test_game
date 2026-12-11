# AI 협업 규칙

## 현재 콘텐츠 작업 안내 (2026-12-11)

- 콘텐츠 추가·수치·로직·리소스 변경 전에 `Docs/CONTENT_GUIDE_INDEX.md`에서 해당 매뉴얼을 찾는다. CSV 규격은 `Docs/CONTENT_DATA_SCHEMA.md`, 변경 소유권은 `Docs/CONTENT_CHANGE_PLAYBOOK.md`가 기준이다.
- 현재 대상은 `Assets/Merchant/Scenes/Shop/MerchantShop.unity`, ShopFoundation/Progression이다. 아래 규칙과 과거 단계 기록을 무시하거나 프로토타입을 자동 삭제하지 않는다.
- 사용자가 승인한 기존 수정은 변경안을 기록하고 원본을 보존한다. 추가 전용 패치 도구를 기존 파일 갱신에 사용하지 않는다. Generated 데이터는 CSV에서 생성하며 Layout의 시각 위치는 별도다.
- 자동 Play·전체 테스트·빌드·스냅샷 대신 요청 범위의 컴파일·설정·참조 확인을 수행하고 사용자 수동 확인 순서를 알려준다.

- 목적: 외부 AI의 코드·리소스 전달 규격. 게임 기능 구현·기존 구조 이관은 별도 작업이다.
- 작업 전 `PROJECT_STATE.md`, `CONTRACTS.md`, `NEXT_TASK.md`와 해당 경로의 규칙을 읽는다. 필요한 설정·관련 소스만 확인한다.
- Unity Editor 확인·조작 시 `.agents/skills/unity-mcp-workflow/SKILL.md`를 먼저 읽는다. Unity MCP → 기존 CLI → 설정된 로컬 MCP 연결을 확인한 후 화면 조작 필요성을 판단한다. 세션 도구 미노출을 설치 부재로 판단하지 않는다.
- 기존 파일 삭제·덮어쓰기·이동 및 GUID 재발급을 금지한다. 변경이 필요한 제안은 별도 문서로 제출한다.
- Unity 6000.6.12f1 / URP 2D / 새 Input System을 유지한다. 패키지 추가·설정 변경을 자동 수행하지 않는다.
- 새 코드는 `Assets/Merchant/`에 추가한다. Core는 기능 모듈을 참조하지 않는다. 기존 네임스페이스·저장 형식은 보존한다.
- 구현·컴파일·테스트·씬 연결 상태를 구분한다. 파일 존재만으로 완료 처리하지 않는다.
- 외부 코드·Editor 스크립트·리소스는 사람이 검토한 후 적용한다. 패치 검사는 보안 검증이나 Unity 컴파일을 대신하지 않는다.
- 전달물: 추가 파일, 각 SHA-256을 담은 `patch.json`, 변경 목적·의존성·검증·라이선스·미완료 사항을 담은 설명서. Tools/README.md를 따른다.
- 비밀키·사용자 저장 데이터·Library·Temp·캐시·외부 라이브러리를 전달하지 않는다.
- 이번 구성 작업에서는 인터넷·외부 조사·하위 에이전트를 사용하지 않는다.
- 현재 `.gitignore`는 루트 대부분을 제외한다. Git 도입 시 문서·Tools·.agents를 추적하도록 별도 검토한다. 이번 작업에서 수정하지 않는다.
