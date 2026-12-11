---
name: project-handoff
description: Unity 협업 상태와 외부 전달 스냅샷을 갱신한다.
---
1. 루트 AGENTS.md와 CONTRACTS.md를 읽고 관련 변경만 확인한다.
2. `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode Check`를 실행한다. Bypass는 해당 프로세스에만 적용하며 시스템 정책은 바꾸지 않는다.
3. `-Mode State`로 설정·패키지·컴파일 오류 패턴을 추출한다. 기존 로그와 현재 컴파일 검증을 구분한다.
4. 문서 수정은 기존 파일 변경이 허용된 별도 작업에서만 한다. 구현/연결/테스트 상태를 구분한다.
5. `-Mode Snapshot -Output <아직 없는 ZIP 경로>`를 실행한다. 자체 소스 후보 출처와 제외 목록을 확인한다.
6. 생성된 ZIP의 manifest/제외 항목과 보고서를 확인한다. 게임 기능을 추가하지 않는다.
