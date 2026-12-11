# 프로젝트 폴더 구조

기준: 2026-12-11 KST. 루트 보관물과 Unity 에셋 분류를 적용했다. 실제 이동 내용은 [루트 이동 기록](FOLDER_MOVES.md)과 [에셋 정리 기록](ASSET_MIGRATION.md)을 따른다. Windows 사용 중 잠금이 걸린 MerchantFramework 빈 폴더 1개는 원래 GUID와 함께 유지했다.

## 조사 결론

로그라이크라는 장르만으로 공통 폴더 구조가 정해지지는 않는다. Unity 공식 가이드는 프로젝트에 맞는 일관된 규칙을 문서화하고, 자체 제작물·외부 패키지·실험 영역을 구분하도록 권장한다. 불필요한 빈 폴더를 먼저 늘리지 않는다. [Unity 프로젝트 정리 가이드](https://unity.com/how-to/organizing-your-project)

공개 사례인 Guildmaster Autobattler는 자체 게임을 `Assets/_Project` 아래에 모으고 코드·데이터·씬·테스트·아트를 구분한다. Survivors Roguelike Kit는 ScriptableObject 설정과 모듈화된 기능을 사용하지만 Built-in 렌더링 기반이다. 구조를 비교하는 참고 사례이며 우리 URP 프로젝트에 패키지를 가져오거나 해당 게임의 구조를 그대로 복제하지 않는다. [Guildmaster 구조 설명](https://github.com/Kaliguri/Guildmaster-Autobattler#how-the-code-is-organised), [Survivors Roguelike Kit](https://github.com/Roo-Roo-Roo/survivors-roguelike-kit)

우리 프로젝트는 기존 계약을 유지하면서 `Assets/Merchant`를 자체 제작물의 중심으로 사용한다. 확장자가 같은 파일을 전부 한 폴더에 넣기보다, 바깥에서는 역할을 구분하고 기능 코드 안에서는 기능별로 묶는다.

## 파일을 구분하는 기준

| 구분 | 쉬운 설명 | 예 |
|---|---|---|
| 코드 | 규칙과 동작을 실행한다 | `.cs`: 구매 계산, 드래그 처리, 저장 처리 |
| 고정 데이터 | 게임 제작자가 정하는 내용이다 | 상품 기본 가격, 손님 종류, 사건 조건 |
| 실행 상태 | 플레이하면서 바뀌는 내용이다 | 현재 골드, 상품 소유권, 오늘 날짜, 런 진행 |
| 디자인 리소스 | 화면과 소리를 만든다 | 이미지, 애니메이션, 머티리얼, WAV·OGG |
| 씬·프리팹 | 코드·데이터·리소스를 실제 화면에 연결한다 | `.unity`, `.prefab` |
| 외부 패키지 | 가져온 리소스나 프로그램 라이브러리다 | Kenney 팩, MCP 관련 DLL |

Unity에서 에셋은 이미지뿐 아니라 코드·데이터·씬 등을 포함하는 넓은 말이다. `.asset`도 이미지·렌더링 설정·ScriptableObject 등 여러 종류이므로 확장자만으로 데이터베이스라고 판단하지 않는다.

고정 데이터와 실행 상태는 별개다. 향후 상품 정의를 Data에 두어도 현재 재고나 골드를 같은 원본에 기록하지 않는다. 실제 플레이 저장은 기존 저장 계층의 사용자 저장 경로를 사용한다. CSV를 전부 ScriptableObject로 바꾸거나 데이터베이스를 새로 설치하는 작업은 필요성이 확인될 때 판단한다.

## 현재 자체 제작물 구조

새 기능용 빈 폴더를 늘리지 않고 기존 파일을 아래 역할로 모았다.

```text
Assets/
  Merchant/
    Core/                    공통 데이터 타입과 인터페이스
    Features/                기능별 C# 로직
      ShopPresentation/      기존 P1 카메라·생성기
      Atmosphere/            기존 P2 환경 코드
      MerchantSandbox/       상인 시제품 코드
      Modules/               물체·아이템·가구·효과 기능팩
      LegacyForge/           이전 강화 게임 코드
      InputCompatibility/    기존 포인터 입력 어댑터
    Data/                    고정 콘텐츠와 설정
      Content/  Samples/  Definitions/
    Art/                     자체 제작·가공한 화면 리소스
      MerchantUI/  Shop/  WeatherMaterials/  Materials/  Models/
    Audio/                   자체 제작·가공한 음원
      Ambience/
    Scenes/Shop, Atmosphere/ P1·P2 씬
    Prefabs/                 조립된 재사용 오브젝트
    Sandbox/                 MerchantSandbox.unity·LegacyScenes·LegacyNotes·SamplePacks
    Tests/SetupSmoke/        기존 테스트·시험용 런타임·시험 씬
  ThirdParty/                외부 리소스 팩과 원본 라이선스
  Plugins/                   외부 프로그램 플러그인
  Resources/                 기존 실행 중 로딩 경로 유지
  Settings/                  기존 렌더링·입력 설정 유지
```

`Features`에는 기능별 로직을, `Data`에는 그 기능이 사용하는 콘텐츠를 둔다. 예를 들어 상품 가격표는 Data, 가격에 따라 구매를 처리하는 코드는 Features다. 기능 내부 Editor 도구는 해당 기능의 `Editor/` 하위에 둔다. 새 네임스페이스는 기존 CONTRACTS.md를 따른다. 이번 정리와 네임스페이스 변경·저장 모델 통합·asmdef 재설계는 분리한다.

외부 사운드팩은 `ThirdParty/<제작자>/<팩>/` 구조를 유지한다. 모든 음원을 Audio로 이동하면 원본과 라이선스가 흩어질 수 있다. 사용 여부와 역할은 [리소스 목록](ASSET_CATALOG.md)에 표시하고, 실제 가공본이 생길 때만 Merchant/Audio로 구분한다.

## 루트 정리안

| 위치 | 역할 및 처리 |
|---|---|
| 루트 MD 6종 + README.md | AI 진입점과 핵심 규칙. 현재 도구가 이름을 사용하므로 유지 |
| Docs/ | 구조·리소스 목록. 기획 원본과 참조 자료를 정리할 중심 |
| Tools/ | 스크립트, Reports 검증 결과, Backups 백업 |
| Tools/Artifacts/Snapshots/ | ZIP·압축 해제 스냅샷 보관 |
| Tools/Artifacts/Screenshots/ | 기존 검증 이미지 보관. Reports의 검사별 증거 이미지는 해당 보고서와 함께 유지 |
| Docs/Archive/PlanningInputs/ | 기획 인수인계 원본 보관 |
| Docs/References/ | 조사 자료·참고용 ZIP·출처 문서 보관 |
| Assets·Packages·ProjectSettings | Unity 프로젝트 필수 영역. 루트 유지 |
| .agents·.codex·.ai-game-dev | 스킬·연동 설정. 위치 유지, 인증 정보는 공유 제외 |
| Library·Temp·Logs·UserSettings | 자동 생성·로컬 상태. 이번 정리 대상에서 제외 |
| .csproj·.slnx | IDE 생성물. 수동 이동하면 다시 생길 수 있어 제외 |

Merchant_Planning_Handoff_v1, PROJECT_SNAPSHOT, References, Screenshots 및 기존 루트 ZIP 2개를 위 보관 위치로 이동했다. 원본 파일 217개의 내용 해시를 보존했다. 기획·스냅샷 안의 과거 문서는 당시 기록이므로 내용을 변경하지 않는다.

## 이동 순서와 완료 기준

1. **완료:** 분류와 출처 기록.
2. **완료:** 루트 보관물 이동, 내용 해시 보존, 현재 안내문 링크 갱신. 원본·사본 삭제 없음.
3. **적용:** Unity MCP로 역할별 에셋 이동. 잠긴 빈 MerchantFramework 폴더는 유지하고 내부 코드만 이동했다.
4. **검증:** 기존 GUID 258개 보존, 경로 문자열 수정 후 컴파일 실패 없음, 관련 EditMode 10개·PlayMode 5개 통과. 새 게임 기능은 구현하지 않았다.

Unity 에셋 이동은 MCP를 통해 `AssetDatabase.MoveAsset` 등 Unity API를 사용하고 반환 오류를 확인한다. `.meta`와 GUID를 보존한다. Unity 밖에서 에셋만 이동하면 참조가 끊길 수 있다. [메타데이터와 이동](https://docs.unity3d.com/6000.0/Documentation/Manual/AssetMetadata.html), [MoveAsset API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AssetDatabase.MoveAsset.html)

생성기·테스트의 경로 문자열 13개 파일을 새 이동표에 맞게 수정했다. CommonMenuUI.cs의 `Resources.Load("UI/Kenney/...")` 경로는 그대로 유지한다. 향후 이동도 GUID뿐 아니라 코드의 문자열 경로를 함께 점검한다.

`Editor`, `Resources`, `Plugins`는 Unity 특별 폴더다. 또한 `Legacy`나 `Sandbox`라는 일반 폴더명만으로 코드가 컴파일에서 제외되지는 않는다. [특별 폴더 규칙](https://docs.unity3d.com/6000.0/Documentation/Manual/SpecialFolders.html)

이번 루트 이동은 사용자의 정리 요청 범위에서 수행했다. 향후 Unity 내부 이동도 확정한 묶음과 의존성을 기준으로 진행한다. 스냅샷 도구의 OwnRoots·수집 목록과 문서 경로, 패치 허용 경로도 함께 점검한다. 스냅샷 기본 출력은 Tools/Artifacts/Snapshots이며 README와 Docs 최상위 안내문도 수집한다. `.gitignore`는 여전히 Docs·Tools 등을 제외하므로 버전 관리 도입 시 따로 검토한다.
