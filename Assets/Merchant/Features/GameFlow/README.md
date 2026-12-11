# 시작 화면·저장·최소 계승

씬: `Assets/Merchant/Scenes/Integration/P5_PlayableShop.unity`.
메뉴: `Tools/Merchant/P5/Open or Create Playable Shop`.
기존 P1~P5 씬·소스·저장 파일은 보존하며 새 씬과 프리팹으로 구성했다.

## 버튼과 확인 순서

1. Play → NEW GAME으로 시작한다. 저장된 런이 있으면 교체 확인 창이 뜬다. 계승 포인트/특전은 유지한다.
2. 열쇠 매입(100→70G), 서랍 1번 칸 보관, END DAY(55G)까지 진행한다.
3. MENU / ESC → SAVE & RETURN TO TITLE → CONTINUE. DAY 1 정산 화면·55G·서랍의 열쇠가 복원되고 생활비가 다시 차감되지 않아야 한다.
4. NEXT DAY 후 MENU → SAVE. Play를 종료하고 다시 Play → CONTINUE로 DAY 2와 같은 물건·잔액이 복원되는지 확인한다.
5. SETTINGS에서 Master Volume을 바꾸고 BACK으로 돌아온다. Play를 다시 시작해도 볼륨 설정이 유지돼야 한다.
6. 거래 없이 END DAY/NEXT DAY를 반복하면 생활비 부족으로 런이 종료된다. 결과 화면에서 NEW RUN 또는 RETURN TO TITLE을 사용할 수 있다.
7. 타이틀의 계승 포인트를 확인한다. BUY STARTER BONUS로 1P를 사용한 뒤 NEW GAME을 시작하면 기본 100G에 20G가 추가된다. 기존 런의 CONTINUE에는 소급 적용하지 않는다. 종료한 런을 다시 이어서 보거나 저장해도 보상이 늘어나면 안 된다.

기본 보상은 생활비를 지불한 날당 1P, 최소 1P다. 금액은 테스트값이며 Data/GameFlow/Progression.asset에서 설정한다. 같은 폴더 GameRun.asset은 런 설정이며 기존 P5 설정의 별도 사본이다. 상품·손님 템플릿은 기존 P4 데이터 에셋을 참조한다.

## 저장과 메뉴 동작

- 매입·판매·거절·이동·정산·다음 날 등의 성공 후, 손님 응대와 드래그가 끝난 안전한 시점에 자동 저장한다. MENU의 SAVE로도 저장한다. 조사/드래그 중 Esc는 먼저 취소하고, 다시 Esc를 누르면 메뉴가 열린다.
- 손님이 있는 동안에는 SAVE와 타이틀 복귀를 막는다. RESUME으로 돌아가 매입/판매/거절을 완료한다. 메뉴가 열린 동안 상품과 거래 입력은 차단하며 환경 연출은 계속된다.
- 저장 대상은 날짜·골드·거래 누계·소유권·상품 가격·서랍/카운터 위치·방문 순서·정산/종료 상태다. 조사 화면·선택·날씨 토글은 저장하지 않는다.
- 런 종료 보상과 지급 완료 runId를 같은 파일에 함께 기록한다. 새 런에서는 진행/물건을 초기화하고 계승 포인트·구매한 시작 골드 특전만 유지한다. 특전은 구매 후 다음 새 런에 자동 적용한다.
- 저장 위치는 persistentDataPath/MerchantPrototype-v1/game.json, 직전 기록은 .bak이다. 기존 merchant_mcp_smoke_v1.json/workshop.json은 읽거나 바꾸지 않는다. 볼륨은 별도 PlayerPrefs 키 MerchantPrototype_v1_MasterVolume을 사용한다.
- 쓰기 실패 시 새 거래를 막고 MENU → SAVE로 재시도를 안내한다. 임시 파일·플러시·원자적 교체·체크섬·Revision 검사를 사용하며, 다른 세션이 저장을 바꿨으면 충돌을 거부한다.
- RESTORE BACKUP은 이전 진행/포인트로 돌아가는 명시적 확인을 받는다. 현재 파일은 별도 .preserved 파일로 남긴다. 손상/지원하지 않는 저장을 자동으로 새 게임으로 덮어쓰지 않는다.

## 연결 구조·한계

PersistentGame은 기존 DailyShopSession의 공개 동작을 기록하고 이어하기 때 재생한 뒤 체크포인트를 비교한다. 저장 물건 ID는 런 내 상대 키로 보존하고 복원 모델에 대응시킨다. 모델 private 상태를 리플렉션으로 변경하지 않는다. 재생 중에는 화면/효과 구독을 붙이지 않아 거래 효과나 보상을 재발행하지 않는다.

LocalGameStore는 단일 슬롯 저장, PersistentShopWorkbench는 상품 입력/표시와 저장 연결, ShopMenus는 타이틀/메뉴/설정을 담당한다. 새 프리팹은 Prefabs/GameFlow의 PlayablePanel과 Menus다. 기존 컨트롤러는 새 씬에서 비활성화하며 기존 원본은 그대로 둔다.

저장 버전은 1이며 진행 관련 설정이 달라지면 CONTINUE를 거부한다. 원래 설정으로 복원하거나 새 런을 명시적으로 시작한다. 무제한 장기 저장/설정 마이그레이션은 미구현이며 런당 동작 2만 개·파일 4MiB 제한이 있다. 설정 화면은 Master Volume만 제공한다. 언어·해상도·키 변경·다중 슬롯·클라우드 저장·전체 계승 트리는 미구현이다.

검증은 컴파일과 씬/프리팹 참조 확인까지만 수행했다. 자동 Play·파일 입출력/재생 검증·회귀 테스트·캡처·빌드·스냅샷은 실행하지 않았다. 위 순서로 직접 확인한다.
