# 에셋 정리 기록

2026-12-11 KST. Unity MCP의 AssetDatabase.MoveAsset으로 기존 코드·데이터·리소스·씬을 역할별로 이동했다. 네임스페이스·asmdef 이름·저장 모델을 바꾸거나 게임 기능을 추가하지 않았다.

| 기존 묶음 | 현재 위치 |
|---|---|
| LastForgeP1 Runtime·Editor | Merchant/Features/ShopPresentation |
| LastForgeP2 Runtime·Editor | Merchant/Features/Atmosphere |
| MerchantFramework Runtime·Editor | Merchant/Features/MerchantSandbox |
| MerchantModules | Merchant/Features/Modules |
| Scripts | Merchant/Features/LegacyForge |
| P0Compatibility | Merchant/Features/InputCompatibility |
| P1 기본 도형·P2 머티리얼·샌드박스 아트 | Merchant/Art/Shop·WeatherMaterials·MerchantUI |
| P2 Audio | Merchant/Audio/Ambience |
| 모듈 콘텐츠 CSV·예시 CSV | Merchant/Data/Content·Samples |
| 기존 빈 ScriptableObjects | Merchant/Data/Definitions |
| P1·P2 씬 | Merchant/Scenes/Shop·Atmosphere |
| 기존 Scenes·LastForge 설명서·06~10 샘플팩 | Merchant/Sandbox/LegacyScenes·LegacyNotes·SamplePacks |
| MerchantSandbox.unity | Merchant/Sandbox/MerchantSandbox.unity |
| SetupSmoke | Merchant/Tests/SetupSmoke |
| 기존 빈 Materials·Models·Prefabs | Merchant/Art/Materials·Models, Merchant/Prefabs |
| Welcome | ThirdParty/Unity/Welcome |

표는 Assets/ 기준이다. 외부 ThirdParty/Kenney·Plugins·Resources·Settings는 원래 위치를 유지한다.

## 검증과 보존

- 기존 .meta GUID 258개 보존. 경로 수정 전 이동 파일의 내용 해시가 모두 일치했다.
- C# 13개 파일에서 경로 문자열만 수정했다. 빌드 씬 목록의 활성 여부는 유지하고 새 경로를 저장했다.
- Welcome 이미지 1개의 .meta에는 Unity 재임포트가 Android·VisionOS·WebGL 기본값 블록을 추가했다. 모두 overridden=0이며 그 외 내용과 GUID가 동일함을 비교했다.
- 관련 EditMode 10개와 PlayMode 5개 통과. P1/P2 로딩·카메라·이미지 교체·기존 데이터 규칙·날씨·행인·낮밤·음소거를 확인했다.
- ScenePersistenceTests는 기존 시험 씬을 저장하므로 제외했다. 전체 테스트·빌드·기능팩 전체 플레이 검증은 수행하지 않았다.
- 이전 게임과 기능팩은 새 위치에서도 컴파일된다. Legacy·Sandbox라는 이름으로 코드가 비활성화되는 것은 아니다.

## 남은 빈 폴더

Assets/MerchantFramework 전체 이동에서 Windows의 사용 중 오류가 두 차례 발생했다. 사용자가 Unity 창을 Cancel로 닫은 뒤 Runtime·Editor만 나눠 이동했다. 원래 폴더는 내용이 없는 상태로 기존 GUID와 함께 유지한다. 파일을 사용하는 프로그램을 강제 종료하거나 원래 폴더를 삭제하지 않았다.

## 복구 자료

[검증 결과와 경로별 기록](../Tools/ASSET_ORGANIZATION.json)에 이동 전후 경로와 GUID 검증 결과를 기록한다. 전체 사전 이동표·441파일 백업·진행 기록·문서 이전 사본은 Tools/Reports/assets-organization-1796926396565에 있다. assets-before.zip은 로컬 복구용이며 외부 전달 스냅샷에 넣지 않는다.

최신 외부 전달본은 Tools/Artifacts/Snapshots/PROJECT_SNAPSHOT_ASSETS_v1.zip이다. 이전 스냅샷은 변경하지 않는다.
