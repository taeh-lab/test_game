# Unity Starter Kit 협업 규칙

- 시작 시 PROJECT_STATE.md, CONTRACTS.md, NEXT_TASK.md를 읽고 해당 작업에 필요한 Docs만 조회한다.
- Unity 6000.6.12f1, URP 2D, 새 Input System을 유지한다. 패키지와 프로젝트 설정 변경은 요청 범위에서만 한다.
- 게임 기능은 Assets/Game, 선택 기능은 Assets/Modules, 공통 코드는 Assets/Framework, 실행 예시는 Assets/Samples, 검사 코드는 Assets/Tests에 둔다. 공통 코드가 예제·게임을 참조하지 않는다.
- 기존 API·데이터 ID·저장·GUID를 보존한다. 기존 파일 교체·이동·삭제는 요청 범위를 확인하고 원본과 변경 근거를 남긴다. 파일과 meta는 함께 관리한다.
- Editor 조작 전 로컬 unity-mcp-workflow 스킬이 있으면 읽는다. 자동 Play·전체 테스트·빌드·스냅샷은 요청이 있을 때만 한다. 사용자 저장을 검사에 쓰지 않는다.
- 코드·리소스 출처와 라이선스를 확인한다. 외부 코드와 Editor 도구는 사람이 검토한 후 적용한다. 비밀키·사용자 데이터·캐시·외부 DLL을 배포하지 않는다.
- 작업 결과에는 구현, 컴파일, 검사, 씬 연결, 미확인 사항을 구분해 기록한다. 검증 기록과 실제 사용자 확인을 혼동하지 않는다.
