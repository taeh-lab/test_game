# 구조와 이관 경계

| 경로 | 유지할 책임 | 제외할 책임 |
|---|---|---|
| Assets/Framework | 상태와 계산, Unity 입력·표현 어댑터, 파일 저장, 설정 | 게임별 가격·성장·장면 초기화 |
| Assets/Modules/Purchasing | 복수 비용, 견적, 재검사, 영수증, 메모리 저장소 | 실제 상품 지급의 의미 |
| Assets/Game | 복제 후 만드는 고유 규칙·프리팹·데이터·씬 | 공통 소스의 복제 |
| Assets/Samples | 예제 전용 Expedition, UI, 합성 CSV와 장면 | 게임의 고정 진입점 |
| Assets/Tests | 기능·경계 검사 | 출시 코드 |
| Assets/Editor | Tools > Starter Kit > Check demo references | 런타임 |
| Assets/Settings | 렌더러와 입력, Unity 기본 템플릿 | 콘텐츠 |

조립 방향은 게임 또는 샘플 → 공개 기능 인터페이스 → 순수 상태 순서다. Framework는 Modules, Samples, Game을 참조하지 않는다. asmdef와 namespace는 StarterKit 계열이다. UI를 포함하는 어셈블리만 Unity 의존성을 갖도록 분리한다. 논리 시간은 Data/LogicalClock 타입, 수치 계산은 Effects/Calculation, 진행과 추첨은 CommonTools의 하위 기능이다. 기존 명칭을 가진 전역 매니저나 서비스 검색은 필요 없다.

## 장르 변경

- 기본 획득은 Samples/Domain/Expedition.Collect에서 확인한다. 게임에서는 기획에 맞는 세션을 새로 두고 현재 상태의 유일한 변경 경계를 지정한다.
- 구매 기능은 Modules/Purchasing 한 폴더에 있다. 데모는 Resources/Starter/PurchaseExample이 있을 때만 UI를 붙인다. 제거한 복제본에서는 Tools/Verify.ps1에 -NoPurchase를 전달한다.
- 샘플을 뺄 때는 시작 씬을 게임 씬으로 바꾸고 Samples, Tests/Starter, Editor/StarterAudit, Modules/Purchasing/Demo를 함께 제외한다. 이들 사이에 예제 참조가 있다. 기본 UI를 사용할 때 InventoryWidget.Bind에 조회·명령·표시 해석기를 연결한다.
- 사용하지 않는 기능 제거 전 asmdef.references와 씬·프리팹·Resources 참조를 함께 확인한다. 파일과 해당 meta는 짝으로 보존한다.
- 3D 예제는 동일 URP 2D 프로젝트에서 원근 카메라와 MeshCollider를 사용하는 최소 시연이다. 별도 3D 렌더 파이프라인, 캐릭터, 물리 이동 또는 조명 샘플은 포함하지 않는다.

## 업그레이드

원본 ZIP은 보존한다. 새 게임의 요구가 반복되면 독립 실행 예제와 회귀 검사를 먼저 만들고 승격한다. 호환 수정은 패치 버전, 선택 기능 추가는 마이너 버전으로 관리한다. 저장 변경은 버전과 이관을 먼저 명시한다.
