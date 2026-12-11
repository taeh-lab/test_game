# 공용 상점 구조 — 현재 상태

2026-12-11 KST. 이번 리팩토링의 기준 문서다. 루트 PROJECT_STATE/NEXT_TASK의 과거 P4 기록을 수정하지 않고 보충한다.

- 환경 유지: Unity 6000.6.12f1, URP 2D, 새 Input System. 패키지·빌드 설정 변경 없음.
- 진입 씬: `Assets/Merchant/Scenes/Shop/MerchantShop.unity`.
- 기존 P1/P2 공간·분위기를 복사한 씬에 공용 상점 계층을 연결했다. 이전 P4~P6 원본은 보존했다.
- 구현: 상품 이동/보관, 손님 방문/거래, 일일 정산, 저장/계승/유물, 신원 확인, 물리 돋보기 감정, 시작/설정/일시정지 화면.
- CSV 원본: `Assets/Merchant/Data/Shop/Sheets/`. 생성 카탈로그 Inspector는 읽기 전용이다.
- Unity MCP로 컴파일 및 씬 참조를 확인했다. 자동 Play·게임 동작 테스트·빌드·스냅샷 갱신은 수행하지 않았다. 수동 확인 대기.
- 기존 저장을 읽거나 바꾸지 않는다. 새 저장은 persistentDataPath의 `MerchantUnified-v1/shop.json`; 자동 이관 없음.
- 이전 단계별 구현은 아직 Assets에 남아 컴파일된다. 전체 코드 축소/기존 구조 전환 완료로 기록하지 않는다. 보관 제안은 `SHOP_FOUNDATION_ARCHIVE_PLAN.md`.

## 다음 확인

1. 공용 씬에서 Play → NEW RUN → NEXT VISITOR. 수배지 확인 → EXAMINE VISITOR → 입장 허용 또는 거부.
2. 돋보기를 손님 상품 위로 드래그해 감정한다. 허용했다면 BUY → 서랍 보관/꺼내기 → 구매 손님에게 SELL.
3. 소유한 물건을 돋보기 위로 가져가도 감정된다. 잘못된 드롭과 Esc는 원래 위치로 돌아가야 한다.
4. 방문 종료 후 END DAY → NEXT DAY. MENU에서 SAVE → 제목 → CONTINUE. 소유권·보관·감정 상태 확인.
5. 런 종료 후 RELICS에서 구매/장착 → 새 런. 기존 런의 수치가 소급 변경되지 않는지 확인.
6. CSV의 생활비/가격/유물 퍼센트 수정 → Import CSV → 새 런에서 반영 확인.

한계: 마우스 입력, 상품 1개 단위 거래, 고정 방문 순서, 수배지 1장, 감정 도구 1종이다. 새 효과의 수치는 CSV로 추가할 수 있으나 새로운 행동 유형은 서비스/도구 구현이 필요하다. 효과음·애니메이션 UnityEvent 연결은 비워 두었다.
