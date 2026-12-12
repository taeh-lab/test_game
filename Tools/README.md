# 스타터팩 검사 도구

- Unity에서 Tools > Starter Kit > Check demo references로 활성 데모의 시작 컴포넌트와 스크립트, 카탈로그를 확인한다. 현재 편집 씬은 저장하지 않는다.
- Windows PowerShell에서 프로젝트 루트를 기준으로 powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Verify.ps1 을 실행한다. Microsoft .NET SDK 11과 NETStandard.Library.Ref 2.1, Unity 6000.6.12f1 및 한 번의 Unity 임포트가 기준이다. 경로가 다르면 -UnityManaged와 -UnityAssemblies를 지정한다.
- -LogicOnly는 Unity 참조 없이 순수 어셈블리를 검사한다. 구매 모듈을 제외한 복제본은 -NoPurchase를 추가한다. Unity Editor에서 실행되는 테스트와 이 스크립트의 로직 검사를 구분한다.
- 검사는 매번 고유한 시스템 임시 폴더에 컴파일한다. 임시 DLL이나 테스트 저장은 배포하지 않는다. Verify.ps1은 폴더당 한 asmdef와 같은 위치에 있는 소스를 대상으로 하며 Unity Editor 컴파일을 대체하지 않는다.
