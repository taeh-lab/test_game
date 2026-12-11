# 다음 작업 — P4 통합 씬 사용자 확인

P3 독립 조작은 사용자 확인까지 완료했다. 사용자 요청에 따라 P1 상점·P2 환경·P3 물건 조작과 손님·최소 거래를 별도 P4 통합 씬으로 연결했다.

- 씬: Assets/Merchant/Scenes/Integration/P4_ShopTrading.unity
- 안내: Assets/Merchant/Features/Trading/README.md
- 현재 단계: 세팅·컴파일 확인 완료. Play는 실행하지 않았으며 사용자 확인 대기.
- 확인 흐름: 손님 호출 → 조사 → 30G 매입(100→70G) → 보관/꺼내기 → 구매 손님 호출 → 선택/판매(70→115G) → 거절 확인.
- 이후 작업은 사용자의 확인 결과에 맞춰 정한다. 자동 Play·회귀 테스트·캡처·스냅샷 갱신은 요청 시 수행한다.
- 흥정·상세 감정·정산·저장·계승은 이번 범위에서 제외했다.

작업 전 AGENTS.md, CONTRACTS.md, PROJECT_STATE.md와 해당 기능 README를 읽는다. 기존 씬·저장 형식은 보존한다.