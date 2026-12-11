---
name: unity-mcp-workflow
description: 현재 Unity 프로젝트의 Editor 상태·Console·씬·플레이·테스트를 IvanMurzak Unity-MCP 또는 unity-mcp-cli로 확인하고 제어한다. Unity 조작을 시작하기 전 연결 방식과 사용 가능한 명령을 확인할 때 사용한다.
---
# Unity MCP 우선 작업

이 프로젝트에서는 IvanMurzak/Unity-MCP를 우선한다. 세션에 Unity 도구가 보이지 않는다는 이유만으로 컴퓨터 유즈로 전환하지 않는다. 프로젝트 규칙과 현재 NEXT_TASK 범위를 먼저 확인한다.

## 연결 선택
1. 세션 도구에서 Unity MCP를 검색한다. 노출되어 있으면 해당 도구를 사용한다.
2. `Get-Command unity-mcp-cli.cmd -ErrorAction SilentlyContinue`, `npm.cmd root -g`로 기존 CLI를 확인하고 발견한 실행 파일의 `--version`, 해당 명령의 `--help`를 읽는다. 플러그인 설치와 CLI 설치는 별개다.
3. CLI가 없으면 아래 프로젝트용 MCP 연결 보조 스크립트로 현재 로컬 서버를 확인한다. 기존 설정의 URL/라우팅/인증을 메모리에서 읽으며 Editor를 실행하거나 설정을 변경하지 않는다.
4. 연결 불가 시 원인과 미검증 범위를 보고한다. 재설치·업데이트·인증 변경·Editor 재시작을 임의 수행하지 않는다. 화면 확인이 꼭 필요할 때만 이유를 설명하고 컴퓨터 유즈를 고려한다. 사용자가 화면 조작을 멈췄다면 명시적 재개 전에는 사용하지 않는다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/unity-mcp-workflow/scripts/Invoke-UnityMcp.ps1 -Mode List
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/unity-mcp-workflow/scripts/Invoke-UnityMcp.ps1 -Mode Call -ToolName rql-schema
```

세부 CLI 예시·실제 확인한 설치 상태는 [references/local-setup.md](references/local-setup.md)를 읽는다. 보조 스크립트는 공식 CLI의 대체 배포판이 아니라, 이 프로젝트의 현재 로컬 MCP 설정을 사용하는 최소 연결 수단이다.

## 조작 원칙
- 먼저 `tools/list`와 `rql-schema`로 실제 도구·소스·멤버를 확인한다. 도구명/씬 변경/플레이 메서드를 추측하지 않는다.
- 상태/Console/씬 목록은 `rql-query`. 씬 열기·플레이 전환 등은 확인한 스키마에 따라 `rql-mutate` 또는 제한된 `csharp-exec`를 사용한다.
- 보조 스크립트에서 읽기 전용 목록 외 호출은 `-AllowMutation`이 필요하다. 이는 사용자 승인을 대신하지 않으며 이미 허용된 작업 범위에서만 사용한다.
- 읽기 전용 쿼리에도 자동 Editor 기동이 가능한 CLI 명령이 있다. 현재 Editor를 확인하는 작업은 지원되는 명령에 `--no-start`를 붙인다. `open`, `close`, `test`를 연결 확인 수단으로 실행하지 않는다.
- `unity-mcp-cli rql`의 set/call은 변경을 디스크에 저장할 수 있다. 씬 불변 작업에서는 사용하지 않고 저장 부작용이 없는 호출을 확인한다. 대상 씬의 기존 dirty 상태와 파일 SHA-256을 전후 비교한다. 미저장 사용자 변경을 버리지 않는다.
- 열린 프로젝트에서 테스트는 MCP `tests-run`을 검토한다. CLI `test`는 별도 batch Editor를 사용하므로 열린 프로젝트를 중복 실행하지 않는다. 테스트·Play Mode는 코드 실행이므로 범위를 확인한다.
- 중지 요청을 받으면 조작을 중단한다. 확인 결과만으로 다음 개발 단계를 자동 실행하지 않는다.
- 토큰·인증 파일·프로세스 전체 CommandLine을 출력하거나 스냅샷에 넣지 않는다. `.codex`, `.ai-game-dev`, UserSettings는 전달 대상에서 제외한다.

## 완료 보고
프로젝트/Unity 버전, 실제 사용한 연결, 컴파일 오류 여부, 실제 실행한 씬/테스트, 미검증 사항과 파일 변경 여부를 구분한다. 서버 연결 성공은 Editor 도구 호출 성공이나 컴파일 성공을 뜻하지 않는다.
