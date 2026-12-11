# P6-02 수배서·위장 손님 현재 상태

2026-12-11 KST. 이전 상태 문서는 보존하며 이번 최신 상태를 별도 기록한다.

- 범위: 수배서 1장, 위장 손님 1유형, 단서 비교와 거래 허용/입장 거절, 처리 기록 저장.
- 기존 자료: 시제품 수배서의 'Check the left eye' 문구, CSV의 disguised/check_identity 태그. 현재 게임 신원 판단 연결은 없었다.
- 새 씬: Assets/Merchant/Scenes/Integration/P6_IdentityShop.unity. 기존 P6 감정 씬·소스·데이터는 변경하지 않았다.
- 샘플: 첫 손님은 ELIAS라는 제시 이름과 왼쪽 눈 사선 흉터, 수배서는 THE ASH COURIER와 같은 특징. 이후 일반 판매자/구매자는 흉터가 없다. 플레이어가 비교하며 자동 정답/보상은 없다.
- 설정: Data/Identity/WantedNotice, Visitors, Customers, Scenarios, IdentityCatalog. 프리팹은 Prefabs/Identity. 수배서/외형 확인 뒤 선택하도록 기본 조건을 설정했다.
- 저장: MerchantIdentity-v1에 별도 저장, 이전 P5/P6 저장/계승 자동 이관 없음. 열람 여부·방문별 관찰/허용/거절을 진행/감정과 같은 원자적 파일에 저장한다. 방문 중 변경은 응대 완료 후 확정한다. 복원 시 실제 방문/입장 허용 기록을 검증하며 이벤트를 재발행하지 않는다.
- 기존 파일 보존을 위해 Identity 전용 메뉴/입력/저장 어댑터를 추가하고 공개 모델/저장 도구를 재사용했다. private 모델 상태는 변경하지 않는다. 기존 컨트롤러는 새 변형 프리팹에서만 비활성화했다.
- 실제 확인: Unity 6000.6.12f1, 로컬 Unity-MCP. 컴파일 실패 없음, 신원/감정 설정 오류 없음, 수배서 1장·프로필 3개·수배 연결 1개, 손님/초상/수배서 흉터 일치, 선택 버튼/메뉴 참조, missing script 0. 자동 Play/신원·저장 검증/회귀/캡처/빌드/스냅샷은 미실행이다.
- 다음: Features/Identity/README.md의 거절→저장/복원→일반 손님 허용 흐름을 사용자가 확인한다. 체포/보상/벌금/복잡한 사건으로 자동 확장하지 않는다.
