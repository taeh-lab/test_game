# 로컬 확인 및 명령

2026-12-11 KST 확인. 아래 값은 영구 가정이 아니며 작업 시 다시 확인한다.

- 프로젝트: LastForgeMCPTest, Unity 6000.6.12f1, 플러그인 com.ivanmurzak.unity.mcp 2.0.1.
- 서버: 사용자 프로필의 `.ai-game-dev/server/win-x64/gamedev-mcp-server.exe`, 로컬 5140 포트. initialize 응답 버전 9.7.1.0. 서버/플러그인/CLI 버전은 구분한다.
- 설정: `.codex/config.toml`의 ai-game-developer 항목에 프로젝트 라우팅 URL과 Host 헤더가 있으며, UserSettings/AI-Game-Developer-Config.json은 Custom/token 모드다. 값은 읽어서 사용하고 문서에 토큰을 복사하지 않는다.
- 스킬 생성: generateSkillFiles=false, 설정 경로 `.claude/skills`. 해당 폴더에 생성된 스킬은 확인되지 않았다. Codex용 프로젝트 스킬은 `.agents/skills`에 둔다. 자동 생성 설정은 변경하지 않았다.
- CLI: 현재 PATH, npm 전역 설치 위치 및 기본 npx 캐시에서 unity-mcp-cli를 찾지 못했다. 과거 CLI 로그는 있으나 현재 CLI 설치 증거는 아니다. 재설치하지 않았다.
- 검증: 인증된 로컬 MCP initialize와 tools/list HTTP 200, 도구 13개 확인. 보조 스크립트의 rql-schema 호출도 isError=false로 성공했으며 Editor의 scenes/editor/console 등 실제 소스가 반환됐다. 씬/플레이 상태를 변경하지 않았다. 스킬 quick_validate 및 협업 정적 검사도 통과했다.

## 공식 CLI가 확인되었을 때
Windows PowerShell에서는 실행 정책 때문에 `.ps1` 대신 `.cmd` 런처를 사용한다. 명령 옵션은 설치 버전의 help를 기준으로 한다.

```powershell
unity-mcp-cli.cmd --version
unity-mcp-cli.cmd status . --format json
unity-mcp-cli.cmd tools --path . --no-start --format json
unity-mcp-cli.cmd run-tool rql-schema . --no-start --input-file <UTF-8-JSON파일>
unity-mcp-cli.cmd run-tool rql-query . --no-start --input-file <UTF-8-JSON파일>
```

JSON을 쉘 문자열에 중첩하지 말고 고유 임시 파일을 사용한다. 실제 인자는 tools/list의 inputSchema를 기준으로 작성한다. 현재 rql-schema는 선택적 type, rql-query는 필수 query를 받는다.

보조 스크립트도 `-InputFile`로 같은 JSON 파일을 받는다. 기본 Call 인자는 `{}`다. 읽기 전용 기본 허용 목록은 rql-schema/rql-query/unity-tool-list/package-list이며, 나머지는 사전 검토한 입력과 `-AllowMutation`을 명시해야 한다. 스크립트의 제한은 보안 샌드박스가 아니다.

## 문서 출처
- [프로젝트 개요](https://github.com/IvanMurzak/Unity-MCP)
- [공식 CLI 사용법](https://github.com/IvanMurzak/Unity-MCP/blob/main/cli/README.md)
- [CLI 명령·자동 기동·저장 동작](https://github.com/IvanMurzak/Unity-MCP/blob/main/cli/docs/commands.md)
- 설치된 플러그인의 Editor/Scripts/Skills/Skill_InitialSetup.cs 및 Skill_Rql.cs도 확인했다. 최신 웹 문서와 설치 버전의 차이는 help/실제 스키마로 판단한다.
