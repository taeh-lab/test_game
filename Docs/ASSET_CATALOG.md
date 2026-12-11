# 리소스와 데이터 목록

기준: 2026-12-11 KST, 에셋 폴더 정리 후 현재 위치. 이동 검증은 [에셋 정리 기록](ASSET_MIGRATION.md)을 따른다.

## 무엇을 찾을 때 어디를 볼까

| 찾는 것 | 현재 위치 | 상태 |
|---|---|---|
| 새 공통 계약 | Assets/Merchant/Core | DTO·인터페이스 선언만 존재 |
| 새 게임 기능 | Assets/Merchant/Features | ItemInteraction: 독립 P3 물건 조작 기본형 검증 완료 |
| 상점 화면 | Assets/Merchant/Features/ShopPresentation | 고정 카메라·상점 씬·리소스·생성기 |
| 날씨·낮밤·행인·환경음 | Assets/Merchant/Features/Atmosphere | P0 최소 실행 확인됨 |
| 상인 샌드박스 | Assets/Merchant/Features/MerchantSandbox | 별도 씬·저장 모델·아트 |
| 물건·조합·가구·효과 기능팩 | Assets/Merchant/Features/Modules | 재사용 후보 코드와 예시 데이터 |
| 이전 강화 게임 | Assets/Merchant/Features/LegacyForge, Assets/Merchant/Sandbox/LegacyScenes | LastForge.Game/Foundation 코드. 새 상인 게임과 미통합 |
| 개별 기능 샘플 | Assets/Merchant/Sandbox/SamplePacks/06_LayerEnvironment ~ 10_SceneTemplate | 코드와 이미지가 섞인 샘플 묶음 |
| 자동 테스트 | Assets/Merchant/Tests/SetupSmoke, ItemInteraction | 기존 회귀·P3 테스트와 시험용 씬 |
| UI 원본팩 | Assets/ThirdParty/Kenney | GameIcons·UIPack 원본과 라이선스 |
| 현재 메뉴용 선택 이미지 | Assets/Resources/UI/Kenney | Resources.Load 경로로 사용 |
| 외부 프로그램 라이브러리 | Assets/Plugins/NuGet | DLL 45개. 아트·사운드팩이 아님 |
| 렌더링·입력 설정 | Assets/Settings, ProjectSettings | 일반 리소스와 구분해서 유지 |
| UI 조사 원본 | Docs/References/UI | UnityScreenNavigator 참고용 ZIP·라이선스·설명 |

Merchant/Art/Materials·Models, Merchant/Prefabs, Merchant/Data/Definitions에는 현재 .meta 외 실파일이 없다. 폴더 존재는 기능이나 데이터 구현 완료를 뜻하지 않는다.

## 사운드와 외부 자료

| 묶음 | 현재 경로 | 내용 | 출처·사용 상태 |
|---|---|---|---|
| P2 환경음 | Assets/Merchant/Audio/Ambience | amb_rain·wind·market_murmur·night·fire.wav, 5개 | P2에서 사용. 원출처·제작 방식은 이번 확인에서 확정하지 못함 |
| Kenney UI 효과음 | Assets/ThirdParty/Kenney/UIPack/Sounds | click·switch·tap 각각 a/b, OGG 6개 | 팩 내 License.txt에 CC0 명시. 실제 사용 여부는 별도 확인 |
| Kenney UI Pack | Assets/ThirdParty/Kenney/UIPack | UI 이미지·벡터·폰트·효과음 | 포함된 원본 라이선스와 함께 유지 |
| Kenney Game Icons | Assets/ThirdParty/Kenney/GameIcons | 아이콘 이미지·벡터·스프라이트시트 | 포함된 license.txt에 CC0 명시 |
| UnityScreenNavigator | Docs/References/UI | 참고용 소스 ZIP와 MIT 라이선스 파일 | 프로젝트 설명상 미설치 참고 자료 |

현재 프로젝트에서 확인한 음원은 11개다. 별도 대형 오디오팩·배경음악팩의 존재는 확인되지 않았다. 기획에서 언급된 팩이 별도 저장소에 있다면 경로·원본 파일을 확인한 뒤 이 목록에 추가한다.

새 팩은 **이름 / 제작자·원본 링크 / 버전 / 라이선스 파일 / 원본 경로 / 실제 사용처 / 미사용·사용 중·후보 상태**를 기록한다. 파일명이나 인터넷 검색 결과만으로 출처를 확정하지 않는다. 원본팩은 묶음으로 유지하며 사용하지 않는다는 이유로 삭제하지 않는다.

## 콘텐츠 데이터

| CSV | 행 수 | 의미 | 현재 성격 |
|---|---:|---|---|
| Merchant/Data/Content/items.csv | 50 | 상품 id·이름·속성·가치 | 후보 콘텐츠 |
| Merchant/Data/Content/customers.csv | 20 | 손님 id·진영·역할·인내 | 후보 콘텐츠 |
| Merchant/Data/Content/events.csv | 20 | 사건 id·조건·효과 | 후보 콘텐츠 |
| Merchant/Data/Samples/ItemRules/recipes.csv | 20 | 조합 입력·출력·소모 여부 | 예시 데이터 |
| Merchant/Data/Samples/ItemRules/traits.csv | 15 | 속성 id·설명 | 예시 데이터 |
| Merchant/Data/Samples/WorldFurniture/furniture.csv | 10 | 가구·컴포넌트 대응 | 예시 데이터 |
| Merchant/Data/Samples/GameJuice/presets.csv | 20 | 사건·효과·길이 | 예시 데이터 |

표의 경로는 Assets/ 기준이며 행 수는 헤더를 제외한다. CSV 7개를 실제 경제·저장 시스템에 연결한 상태로 간주하지 않는다. 기존 DATA_NOTES.md도 가격·사건이 임시이며 ID·번역·모델 연결은 별도 작업이라고 명시한다.

Assets/Merchant/Features/LegacyForge/Enhancement/EnhancementData.cs와 Merchant/ArtifactData.cs에는 기존 게임의 고정 표가 있다. .cs이지만 내용상 데이터 역할도 한다. 별도 .db·.sqlite 파일은 확인되지 않았다. Unity AssetDatabase는 프로젝트 에셋 관리 기능이며 게임용 상품 데이터베이스와 구분한다.

## 코드와 플레이 저장 구분

- **공통 계약:** Merchant.Core. 아직 저장 서비스·이벤트 버스 구현 없음.
- **기존 게임 규칙:** Assets/Merchant/Features/LegacyForge 아래 강화·상점·생존·날짜·UI·저장 코드.
- **기능팩 규칙:** Assets/Merchant/Features/Modules 아래 물체 조작·아이템·가구·효과·CSV 읽기 코드.
- **실행 저장:** MerchantFramework, LastForge.Game, Foundation 계층이 별도 형식·경로를 사용한다. 이 파일 목록을 정리하는 과정에서 저장 형식을 통합하지 않는다.

전체 Assets에는 .meta 제외 파일 1,993개, C# 59개(Welcome 템플릿 포함), 씬 14개가 있다. 기존 1,992파일은 유지했고 Merchant 안내문 1개를 추가했다. Welcome 템플릿은 ThirdParty/Unity/Welcome으로 이동했다. 숫자는 목록 기준이며 사용 여부·품질·소유권 검증을 의미하지 않는다.
