# 기능 영역
기존 로직을 역할별로 모았다. ShopPresentation은 상점 카메라·생성기, Atmosphere는 환경 전환, MerchantSandbox는 상인 시제품, Modules는 재사용 기능팩, LegacyForge는 이전 강화 게임, InputCompatibility는 입력 어댑터다.

기존 네임스페이스와 저장 형식은 유지했다. 새 기능은 Merchant.Features.<Feature> 규격으로 별도 추가한다. ItemInteraction은 P3 독립 물건 조작 기본형이다. 사용법·연결 제약은 ItemInteraction/README.md를 따른다. P1/P2와 기존 모듈은 미연결이다.
