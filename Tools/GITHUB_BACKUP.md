# GitHub 백업 사용 안내

저장소: https://github.com/taeh-lab/test_game (공개). 규격 적용 전 태그: `backup-pre-spec-2026-12-11`, 원본 커밋: `b766893d2b4b779442ad89a1603bf204d88d6b3f`. 후속 규격 변경은 main의 별도 커밋으로 기록하며 태그는 유지한다.

현재 원본 Unity 폴더는 Git 저장소가 아니다. 별도 수집본을 만들고 업로드했으며 기존 .gitignore는 보존했다. 문서/Tools/.agents는 수집본에서 명시적으로 추적했다. 일상 개발용 Git 도입과 ignore 변경은 별도 작업이다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Prepare-GitHubBackup.ps1
```

이 스크립트는 Tools/Backups의 새 폴더에 수집본·해시·검사 결과를 만든다. Git 초기화/커밋/업로드는 수행하지 않는다. Assets의 기존 의존 파일과 라이선스는 프로젝트 복원을 위해 포함한다. 캐시·Library·Temp·인증·사용자 저장·로컬 연결 설정·과거 ZIP·원본 보고서 백업은 제외한다. 비밀 패턴 검사는 임의 비밀/권리 문제를 완전히 보장하지 않는다.

복구는 별도 폴더에 clone하고 원하는 커밋/태그를 선택해 Unity 6000.6.12f1로 연다. 기존 프로젝트 위에 압축 해제하거나 Library를 복사하지 않는다. Unity가 패키지와 Library를 재구성한다. MCP 인증과 개인 저장 데이터는 복원 대상이 아니다.

BACKUP_MANIFEST.json은 최초 태그의 원본 수집 시점 기록이다. 후속 main 상태는 해당 커밋의 변경 보고서/해시를 함께 확인한다. 과거 manifest를 현재 파일 전체의 동일성 증명으로 해석하지 않는다.
