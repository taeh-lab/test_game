# 다음 작업 — P0-VERIFY (P3 준비)
목표: 기존 환경을 보존하면서 P3 상품 상호작용 기능팩을 받을 준비를 확인한다. 이 문서의 P3 사양은 다음 작업 후보이며 이번에 구현하지 않는다.

## 이번 작업 범위
1. AGENTS.md, CONTRACTS.md, PROJECT_STATE.md, GAME_DESIGN.md, ROADMAP.md, 이 문서만 먼저 읽는다.
2. 현재 열린 프로젝트가 스냅샷 대상인지 확인한다. Unity 6000.6.12f1, URP 2D, 새 Input System을 유지한다. Tools/Collaboration.ps1 -Mode Check 실행.
3. Unity Console의 현재 컴파일 오류 여부를 확인한다. 기존 P1/P2 씬이 있으면 각각 열어 카메라/상점 및 환경 전환을 최소 확인한다. 씬을 저장하거나 변경하지 않는다. Editor 접근 불가 시 사용자에게 수동 확인을 요청하고 미검증으로 기록한다.
4. 결과만 보고하고 종료한다. 오류가 있으면 로그를 전달하고 임의 수정하지 않는다. 인터넷 조사, 하위 에이전트, 패키지 설치, 기존 파일 변경, 전체 프로젝트 탐색 금지.

## 다음 후보 P3-01 (이번 작업에서 구현 금지)
독립 테스트 씬: 상품 3종(검/보석/문서 등 임시), 6칸 서랍, 클릭 조사 및 확대, 드래그/드롭, 유효 슬롯에만 보관, 잘못된 위치/취소 시 원위치, 중복 보관 금지. 꺼내기 가능. 조합/거래/저장/계승은 제외. 이미지 교체 가능. 새 Input System 사용.
- 입력: 포인터 선택/이동/놓기/취소, 조사, 보관 슬롯 선택.
- 출력: 상품 위치/보관 상태, 조사 표시, 실패 시 원상복귀.
- 데이터: 기존 Merchant.Rules.ItemDefinition/ItemState와 호환되는 명시적 매핑을 검토하되 자동 연결을 가정하지 않는다. 독립 테스트 데이터와 실제 거래 소유권을 분리한다.
- 이벤트 제안: interaction.inspected, interaction.stored, interaction.retrieved (DomainEvent v1; payload는 기능팩 설계 시 확정). 상태 변경 성공 후 발행. 실패는 OperationResult로 반환하는 방향.
- 위치: Assets/Merchant/Features/ItemInteraction/, Merchant.Features.ItemInteraction. Editor 자동 씬 생성 코드는 Editor/에 분리. 기존 3D InteractionController와 DragItem2D는 수정하지 않는다.
- 검증: 컴파일 0 오류, 각 상품 드래그/조사, 빈 슬롯 보관/꺼내기, 점유 슬롯 거부, 취소 복귀, 중복 소유 방지, 스프라이트 교체, 기존 씬 불변. 실제 테스트 미실행은 미검증으로 표시.

P3 기능팩은 외부 ChatGPT가 별도 제작한다. Tools/README.md의 추가 전용 patch.json 및 meta 규격을 사용한다. 기존 파일 교체는 별도 승인 필요.
