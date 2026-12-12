# 복원 및 권리 기록

Unity 6000.6.12f1 (ab2f669eaf9f), URP 17.6.0, Input System 1.20.1, uGUI 2.6.0. 세부 버전은 ProjectSettings/ProjectVersion.txt, Packages/manifest.json, packages-lock.json이 기준이다.

1. ZIP의 SHA-256을 인접 해시 파일과 대조한 후 비어 있는 경로에 푼다. 원본 프로젝트 위에 덮어쓰지 않는다.
2. 압축 해제한 루트에서 patch.json의 files별 SHA-256을 대조한다. 이것은 복원 검사용 목록이다. 예전 Merchant 추가 패치 도구에 넣지 않는다.
3. Unity Hub에서 Assets, Packages, ProjectSettings가 있는 루트를 연다. 첫 실행은 Unity 패키지 캐시 또는 레지스트리 접근이 필요하다. 프로젝트 설정을 별도로 덮어쓰지 않는다.
4. Assets/Samples/StarterDemo.unity를 열고 Tools > Starter Kit > Check demo references를 실행한다. 사용자 확인은 README를 따른다.
5. 게임별 복제본은 회사명·제품명·플랫폼 식별자·저장 폴더·옵션 키를 분리한다. 원본은 새 게임의 사용자 저장을 읽지 않는다.

## 포함 범위

기존 작업 폴더에는 Unity MCP 2.0.1과 이에 필요한 로컬 Plugins가 유지된다. 복제용 배포본은 이 선택 도구와 해당 NuGet DLL, MCP 전용 레지스트리 설정을 제외한다. 인증 자료·사용자 설정·Library·Temp·외부 라이브러리 사본·과거 복구본도 제외한다. Git 사용 시 문서·Tools와 루트 규격이 실제 추적되는지 확인한다.

## 라이선스

- 기존 프로젝트에서 선별한 C#과 신규 코드·합성음·절차 생성 보석은 이 프로젝트의 개발 자료다. 제3자에게 새 라이선스를 부여하지 않는다. 기존 소스 권리의 최종 확인은 상업 배포 전에 수행한다.
- Unity 엔진과 관련 패키지의 이용 조건은 해당 제공자 약관과 각 패키지 LICENSE 및 Third Party Notices를 확인한다. 직접·간접 버전 목록은 Packages/packages-lock.json에 있다.
- 이전 Kenney 자료·환생 트리·테스트 아트팩·오디오팩은 배포본에서 제외한다. OS 글꼴은 런타임 조회만 하며 글꼴 파일을 포함하지 않는다.
- 패키지별 로컬 라이선스 파일 위치는 PackageNotices.csv를 참조한다. 누락된 표시는 재배포 허가로 간주하지 않는다.
