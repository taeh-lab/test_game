# 뼈대와 데이터 소유권

2026-12-11. 현재 상점 모듈 기준. 프로젝트에는 이전 구현도 보존돼 있으므로 같은 이름의 옛 기능을 함께 수정하지 않는다.

| 층 | 경로·대표 파일 | 책임 |
|---|---|---|
| 공통 선언 | Assets/Merchant/Core/ | 기존 공통 DTO/인터페이스. Features 참조 금지 |
| 원본 정의 | Data/Shop/Sheets/*.csv | 상품·방문·기본 수치·난이도·유물·효과·트리·표현 바인딩 |
| Editor 변환 | Features/ShopFoundation/Editor/ShopCsvImporter.cs | 헤더·참조·범위와 실제 리소스 검사, Generated 갱신 |
| 생성 결과 | Data/Shop/Generated/ | ShopCatalog, FeedbackCues, ProgressionTree 등. 규칙 원본으로 직접 편집하지 않음 |
| 기본값/사본 | Features/ShopFoundation/Domain/ShopData.cs, ShopState.cs | 정의 DTO와 프로필/런 DTO. 원본 정의와 런 상태 분리 |
| 수치 합성 | Domain/StatEvaluation.cs, ActiveEffects.cs, NumberRules | base+조건+유물 레벨+활성 효과의 순수 계산. Trace로 출처 확인 |
| 판정/확정 | Domain/InventoryAndVisitors.cs, TradeAndDays.cs, ProgressionRules.cs | 소유권·재화·방문·감정·거래·마감·계승 구매/장착 |
| 조립/저장 경계 | Runtime/ShopApplication.cs, ShopSaveStore.cs | 서비스 연결, 안전 지점 저장, 프로필 사본 저장 성공 후 교체 |
| 실제 물체/입력 | Runtime/TableSurface.cs, TableActor/TableTool, MagnifierObject | 클릭/드래그/돋보기 요청. 계산 규칙을 소유하지 않음 |
| 상점 UI | Runtime/ShopMenuView.cs, TradePanelView.cs, IdentityPanelView.cs | 요청과 상태 표시. 돈/판정 직접 변경 금지 |
| 계승 UI | Features/Progression/Runtime/ | 트리 표시·선택, Domain 서비스 어댑터. 자체 지갑/저장소 없음 |
| 성공 표현 | Runtime/CueFeedbackPresenter.cs | 결과 이벤트의 단발 음향·펄스. 도메인 결과 변경 금지 |
| 디자인/사운드 원본 | Art/ 및 Audio/ | 리소스와 출처. ArtTestPacks·SynthesisLab 전체 프리팹은 독립 시연물 |
| 테스트 | Tests/ 및 각 기능의 테스트 경로 | 변경한 규칙의 의미 있는 경계 검증. 예전 샘플 통과가 현재 상점 통과를 뜻하지 않음 |

CSV는 SQL 데이터베이스가 아니라 콘텐츠 정의다. C# Domain은 동작·계산 규칙이고, 저장 DTO는 진행 상태다. PNG/WAV/프리팹은 표현 자산이다. 새 런은 정의 사본과 활성 source/레벨을 캡처하며 최종 계산값을 원본 시트에 덮어쓰지 않는다.

날씨/배경/캐릭터/효과는 표현 프리셋과 게임 규칙을 분리한다. 현재 WeatherView 등 자료팩 표현은 존재하지만 실제 방문·날짜 이벤트를 연결하는 어댑터 전체가 완성된 것은 아니다. 게임 데이터 소유권을 표현 팩으로 넘기지 않는다.
