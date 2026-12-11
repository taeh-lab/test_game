# 콘텐츠 확장 규격 — 시작점

2026-12-11. 새 디자인·데이터를 받은 AI가 수정 위치와 절차를 찾아 실제 게임에 연결하기 위한 시작점이다. 현재 대상은 `Scenes/Shop/MerchantShop.unity`와 ShopFoundation/Progression이다. 이전 P단계 샘플은 보존된 자료이며 새 기능을 중복 구현하는 기준으로 삼지 않는다.

| 작업 | 읽을 문서 |
|---|---|
| 시스템 경계와 데이터 소유권 | SYSTEM_LAYERS_SPEC_v1.md, SHOP_FOUNDATION_CONTRACTS.md |
| 실제 파일 위치와 책임 | CONTENT_SYSTEM_MAP.md |
| 유물/계승 특성 추가 | CONTENT_ADD_RELIC.md |
| UI·오디오·표현 리소스 연결 | CONTENT_ADD_PRESENTATION.md |
| 이번 자료팩 검토 결과 | ART_AUDIO_PACK_REVIEW.md |
| 실제 구현·수동 확인 상태 | PROGRESSION_STATE.md, EVALUATION_SLICE_STATE.md |
| CSV 헤더·단위·제한·적용 시점 | CONTENT_DATA_SCHEMA.md |
| 수치·골드 로직·새 행동·저장 변경 | CONTENT_CHANGE_PLAYBOOK.md |
| 실제 이벤트와 음향 재생 계약 | CONTENT_EVENT_BINDINGS.md |
| 이번 수정 범위·보존 정책 | CONTENT_SPEC_CHANGE_PLAN.md |
| 새 자료를 줄 때 사용할 양식 | CONTENT_HANDOFF_TEMPLATE.md |

## 확장 가능 범위

- 현재 가능: 기존 지원 stat의 유물 수치·계승 노드·명시적 Sprite 바인딩 추가, 상품 정의와 단일 아이콘 경로 추가, 허용 게임 이벤트의 단발 음향 연결, 트리 위치 편집.
- 연결 보완 필요: ArtTestPacks 표시 객체와 실제 도메인 ID 연결, 자료팩 UI의 실제 상점 교체, 환경음/BGM 상태 제어.
- 새 기능 구현 필요: 지원되지 않는 효과 행동·기간 효과·새 판정·시설 해금 등. 새 CSV 행만으로 동작한다고 기록하지 않는다.

## 공통 전달 항목

1. 안정된 콘텐츠 ID(권장 lower_snake_case), 이름·설명, 용도, 기존 콘텐츠와의 관계.
2. 이미지/음원 원본과 출처·이용 조건. Sprite는 전체 이미지/시트 여부와 sprite 이름, 크기·여백·pivot 정보를 함께 준다. 음원은 단발/반복 여부·변형·원하는 재생 시점을 준다.
3. 규칙 수치는 CSV, Unity 리소스 참조는 명시적 바인딩, 진행 상태는 기존 저장소에 둔다. Generated 자산을 직접 수정해 영구 설정으로 삼지 않는다.
4. 기존 ID·파일·GUID는 유지하고 추가를 우선한다. 기존 수정이 필요하면 변경 범위·백업·호환성을 별도 제안한다.
5. 적용 기록: 추가/수정 파일·SHA-256, 가져오기 결과, 컴파일, 참조 연결, 사람이 확인할 순서. 실행하지 않은 검사를 완료로 쓰지 않는다.

## 적용 순서와 완료 구분

요청 분류 → 현재 계약 확인 → 신규 ID/파일과 기존 변경안 작성 → 원본 보존 → 데이터/바인딩 적용 → Import CSV → 컴파일/참조 확인 → 사용자 Play 확인 → 기록. 새 지원 stat이나 저장 필드는 데이터 추가와 구분해 먼저 설계한다.

이번 예제는 lucky_coin(시작금+15, 비용2P, 용량1)과 제공 자료팩 coin_0 Sprite, 대표 거래/전단/계승 구매 음원이다. 설정·검사 결과는 CONTENT_SPEC_STATUS.md를 따른다. 실제 화면·청취·구매/장착·새 런/이어하기 수동 확인까지 끝나야 동작 검증 완료다. 오늘은 문서와 연결 세팅을 제공하며 사용자가 Play를 확인한다. 다음 정리는 사용 여부와 참조를 조사해 별도 승인 범위에서 진행한다.
