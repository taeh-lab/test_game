# ShopFoundation

공용 상점 구현. 씬: `Assets/Merchant/Scenes/Shop/MerchantShop.unity`.

- `Domain/`: Unity 비의존 데이터·상태·규칙 서비스.
- `Runtime/`: 저장·씬 조립·물체별 조작·표시. Presentation 어셈블리는 Domain을 참조한다.
- `Editor/`: CSV 검사/가져오기, 새 씬·프리팹 생성. 기존 출력이 있으면 생성기는 재생성을 거부한다.
- 원본 데이터: `Assets/Merchant/Data/Shop/Sheets/*.csv`. `Tools > Merchant > Foundation > Import CSV`로 가져온 뒤 새 런에 적용한다.
- 연결 규격: `Docs/SHOP_FOUNDATION_CONTRACTS.md`. 현재 상태·수동 확인: `Docs/SHOP_FOUNDATION_STATE.md`.

이전 단계별 검증본은 유지한 상태다. 기존 씬/저장과 자동 연동하지 않는다. 프로젝트 내부 신규 코드이며 외부 코드·패키지를 추가하지 않았다. 그림·배경·소리는 기존 프로젝트 자산을 참조하며 그 자산의 기존 라이선스를 따른다.
