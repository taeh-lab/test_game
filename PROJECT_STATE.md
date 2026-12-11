# 프로젝트 상태

## 현재 작업 기준 (2026-12-11)

- 활성 개발 대상: `Assets/Merchant/Scenes/Shop/MerchantShop.unity`, `Features/ShopFoundation`과 `Features/Progression`. 데이터/서비스/저장/오브젝트/표현 층이 분리돼 있으며 [현재 콘텐츠 안내](Docs/CONTENT_GUIDE_INDEX.md)에서 확장 절차를 찾는다.
- 기존 구현 기록: [계승 상태](Docs/PROGRESSION_STATE.md), [평가·표현 상태](Docs/EVALUATION_SLICE_STATE.md). 아래 P3/P4 기록은 당시 이력이며 현재 미구현 목록으로 해석하지 않는다.
- 이번 세팅: 유물 Sprite 바인딩, lucky_coin 예제, 기존 게임 결과와 계승 저장 성공의 단발 음원 매핑. 검증 결과와 미완료는 [콘텐츠 상태](Docs/CONTENT_SPEC_STATUS.md)에 기록한다.
- 환경은 Unity 6000.6.12f1 / URP 2D / 새 Input System을 유지했다. 패키지·프로젝트 설정·기존 GUID 변경 없음. 제공 UI/오디오팩의 전체 게임 통합은 아직 완료하지 않았다.
- GitHub 초기 백업: `taeh-lab/test_game`, commit `b766893d2b4b779442ad89a1603bf204d88d6b3f`, tag `backup-pre-spec-2026-12-11`. 원본 폴더는 Git 저장소로 전환하지 않았으며 별도 수집본을 업로드했다. 캐시·인증·사용자 저장은 제외했다.

## 이전 단계 기록 (보존)

기준: 2026-12-11 KST, 로컬 설정·관련 소스 점검. 자동 상세 추출은 `Tools/Reports/<실행ID>/state.json`에 생성한다.

| 항목 | 확인 결과 |
|---|---|
| Unity | ProjectVersion.txt: 6000.6.12f1 (ab2f669eaf9f), 같은 버전 Editor 설치 확인 |
| 렌더링 | URP 17.6.0; QualitySettings의 모든 품질 단계가 UniversalRP.asset → Renderer2D.asset 참조. GraphicsSettings 전역 파이프라인은 null |
| 입력 | activeInputHandler=1: 새 Input System, 패키지 1.20.1 |
| 테스트 | Test Framework 1.8.0; P3 EditMode 11개·PlayMode 6개, 기존 회귀 EditMode 10개·PlayMode 5개 통과. 전체 테스트는 미실행 |
| 빌드 씬 | EditorBuildSettings: Assets/Merchant/Sandbox/LegacyScenes/SampleScene.unity 활성 |
| 연동 | com.ivanmurzak.unity.mcp 2.0.1 등록; 세션 도구 직접 노출 없이 로컬 MCP 연결 스크립트로 사용 |
| 실행 상태 | P4 통합 씬 P4_ShopTrading을 Edit Mode로 열어둠. 신규 거래 플레이는 사용자 확인 대기 |
| 컴파일 | P4 추가 후 scriptCompilationFailed=false. 기존 P3 단계 관련 테스트 32개 통과; 신규 거래 테스트는 미실행 |

주요 직접 패키지: 2D Animation 16.0.1, Aseprite 6.0.0, PSD Importer 15.0.1, SpriteShape 16.0.0, Tilemap Extras 9.0.1, Timeline 6.6.0, uGUI 2.6.0, Visual Scripting 1.9.13, AI Assistant 2.23.0-pre.1, AI Inference 2.6.1. 전체 요청/해결 목록은 Packages/manifest.json과 packages-lock.json이 기준이다.

## 실제 존재하는 코드
- 기존 자체 제작/프로젝트 소스: 기존 58개에 P3 소스·테스트 추가(정확한 목록은 추출 state.json 참조). 저작권 이력은 자동 판별 불가; 전달 전 출처 확인 대상이다.
- MerchantFramework: 샌드박스 UI, 상태·보상 규칙·JSON 저장 코드.
- MerchantModules: 물체 상호작용, 아이템/조합, 가구, 효과, CSV 행 읽기 코드.
- LastForge.Game/Foundation: 게임 상태·상점·강화·생존·날짜·저장·메뉴 관련 코드. 전체 동작과 씬 연결은 미검증.
- LastForgeP1/P2: 공간·카메라·분위기 소스와 씬. 06~10 샘플 및 SetupSmoke 테스트 코드 존재.

## 이번에 추가한 범위
- 협업 문서·반복 작업 스킬·추가 전용 패치/점검/추출/스냅샷 도구.
- Assets/Merchant에 공통 계약과 기존 코드·리소스·데이터·씬·테스트를 분류했다. 공통 이벤트 버스·공통 저장 구현·시스템 통합은 미구현. P3 독립 기능은 아래 별도 기록을 따른다.
- 도구 실행 결과는 Reports에 별도 기록한다. 스냅샷은 검토용이며 리소스를 제외하므로 실행 가능한 Unity 프로젝트 사본이 아니다.
- 구성 검증: 정적 환경 검사 통과, Core 선언 독립 .NET 컴파일 통과. 임시 독립 프로젝트에서 패치 dry-run/적용 및 덮어쓰기·해시 불일치·경로 이탈·GUID 중복·비밀 패턴·meta 누락 거부 8개 시나리오 통과. Unity 전체 컴파일/테스트 결과는 아니다.

## 후속 확인과 정리

- P0 최소 실행 확인: 현재 컴파일 실패 없음, Console 오류 0건, P1/P2 플레이와 환경 전환 확인. 전체 테스트·빌드는 미실행. 상세: Tools/Reports/P0-VERIFY-1796924909099/verification.json.
- 루트 보관물 6묶음·217파일을 내용 변경 없이 이동했다. Docs/FOLDER_MOVES.md와 Tools/ORGANIZATION.json에 경로·해시를 기록했다. 이후 에셋 정리는 아래 기록을 따른다. 새 게임 기능은 구현하지 않았다.

- 에셋 정리: Docs/ASSET_MIGRATION.md 및 Tools/ASSET_ORGANIZATION.json. 기존 GUID 258개 보존, C# 13파일은 경로 문자열만 수정. MerchantFramework 빈 폴더는 Windows 잠금으로 유지했다.

## P3 기본형 검증

- Sandbox/ItemInteraction/P3_ItemInteraction.unity: 열쇠·부적·편지 3종, 서랍 6칸, 조사/확대, 드래그 보관/꺼내기, 잘못된 드롭·Esc 취소 복귀. 새 Input System 사용.
- Core/Runtime 어셈블리와 기존 ItemDefinition/ItemState 연결 어댑터 추가. 소유권 상태와 표시를 분리하고 성공 이벤트 3종 제공.
- 상태 11개·플레이 6개 및 기존 회귀 15개 통과. 입력 설정 복원, 화면 캡처 검수 완료. 기존 P1/P2 씬·관련 모듈·프로젝트 설정 해시 비교 결과는 Tools/P3_VERIFICATION.json에 기록한다.
- P1/P2 연결, 효과/소리 구독, 거래·감정·조합·저장·계승은 미구현. 전체 테스트·독립 실행 빌드는 미검증.

## P4 최소 거래 세팅

- P3 독립 기본형은 사용자도 조작 확인을 완료했다. 이후 검증은 컴파일 확인과 수동 확인 순서 안내로 축소한다. 자동 플레이·회귀 테스트·캡처·스냅샷 갱신은 요청 시 수행한다.
- `Assets/Merchant/Scenes/Integration/P4_ShopTrading.unity`: P2 상점·환경 사본에 물건 조작과 손님·고정 가격 매입/거절/판매를 연결했다. P1/P2/P3 원본 씬과 기존 런타임 소스는 유지한다.
- 손님 3쌍, 상품 3종, 100G 시작. 소유권/위치 분리, 매입 전 보관 금지, 서랍에서 꺼낸 뒤 판매, 중복 거래·잔액 검사 포함. 새 기능은 Trading/Runtime, 생성기는 Trading/Editor에 있다.
- 씬 구성·컴파일 확인까지 수행하며 신규 플레이·전체 테스트·빌드는 미검증이다. 사용법과 직접 확인 순서는 `Assets/Merchant/Features/Trading/README.md`.
- 기존 P3 검증 32개는 이전 결과이며 신규 거래 검증 결과가 아니다. 흥정·상세 감정·정산·저장·계승은 미구현. 이전 스냅샷에는 이번 P4가 포함되지 않는다.
