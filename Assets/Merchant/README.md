# Merchant 폴더 안내

| 폴더 | 찾을 내용 |
|---|---|
| Core | 공통 데이터 타입·인터페이스 |
| Features | C# 로직: ShopPresentation, Atmosphere, ItemInteraction, MerchantSandbox, Modules, LegacyForge, InputCompatibility |
| Data | 고정 콘텐츠 CSV(Content), 예시 CSV(Samples), P3 정의 에셋(ItemInteraction) |
| Art | 상점(Shop), 상인 UI(MerchantUI), 날씨 머티리얼(WeatherMaterials) |
| Audio/Ambience | 현재 P2에서 사용하는 환경음 WAV 5개 |
| Scenes/Shop | P1_EmptyShop.unity |
| Scenes/Atmosphere | P2_Atmosphere.unity |
| Sandbox | ItemInteraction/P3_ItemInteraction.unity, 상인 샌드박스, 이전 게임 씬, 샘플팩, 이전 설명서 |
| Prefabs | 향후 프리팹. 현재 비어 있음 |
| Tests/SetupSmoke | 기존 테스트 코드·시험용 씬·시험용 런타임 어셈블리 |

외부 팩은 Assets/ThirdParty, 외부 DLL은 Assets/Plugins, 기존 로딩 이미지는 Assets/Resources, 렌더링·입력 설정은 Assets/Settings에 있다.

LegacyForge와 Sandbox 안의 코드도 컴파일된다. 폴더 정리로 비활성화하거나 새 게임과 통합한 것이 아니다. 기존 클래스·네임스페이스·저장 형식을 유지한다. 상세 분류와 출처는 프로젝트 루트 Docs/ASSET_CATALOG.md를 따른다.
