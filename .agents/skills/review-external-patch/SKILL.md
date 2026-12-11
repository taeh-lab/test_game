---
name: review-external-patch
description: 외부 AI 추가 파일 패치를 검사하고 검토 후 적용한다.
---
1. AGENTS.md, CONTRACTS.md, PROJECT_STATE.md와 패치 설명서를 읽는다.
2. ZIP은 실행하거나 자동 해제하지 않는다. patch.json과 files 디렉터리를 가진 검토용 폴더를 사용한다.
3. `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Collaboration.ps1 -Mode Patch -PatchRoot <폴더>`로 추가 전용 경로·충돌·SHA-256·GUID·비밀 패턴을 검사한다.
4. Editor 코드의 파일/네트워크/프로세스 접근, 런타임 의존성, 라이선스, 리소스 크기를 직접 검토한다. 검사 통과는 안전성 보증이 아니다.
5. 세션에서 적용이 허용된 검토 결과만 같은 명령에 `-Apply`를 붙여 적용한다. 기존 파일 수정은 이 도구가 지원하지 않는다.
6. Unity에서 실제 컴파일과 관련 테스트·씬 연결을 확인한다. 수행하지 못한 검증은 미검증으로 남긴다.
