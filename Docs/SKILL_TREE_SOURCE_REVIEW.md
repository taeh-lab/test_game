# 스킬 트리 오픈소스 수령·적용안

2026-12-11 KST. 이번 작업은 외부 소스 수령과 정적 검토다. Unity 가져오기·컴파일·Play·패키지 설치·기존 코드 변경은 하지 않았다. 원본은 Assets 밖 `Tools/Reviews/SkillTree-Graph-b8e0090ce4b64293b0fd78ac7ea32c8c/`에 있다. 이 문서의 어댑터/수정은 아직 구현하지 않았다.

## 실제 수령 결과

| 후보 | 실제 확인 | 판단 |
|---|---|---|
| kanbarudesu/SkillTree-Graph | 공개 API404, 인증 없는 clone 실패. 앞서 본 README는 현재 배포 가능성을 입증하지 못함 | 현재 적용 후보 제외. 원본 수령 완료로 기록하지 않음 |
| ahmedAwedni/Unity-Modular-Skill-Tree-System | main 커밋 `7b94fcf1926ba47458ff6d0d70dcc9eecfb6b773`; C#3개·README·MIT LICENSE 수령 | 작은 예시. ISaveable 정의 누락, 전역 Singleton/이벤트, 별도 포인트 소유. 원하는 화면/편집기를 제공하는 완제품으로 부적합 |
| xdariko/unity-grid-skilltree-editor | 커밋 `03aec43320ae8b29ce8a2d0884e92fac1b59e60c`; C#24개·README·LICENSE·설정 텍스트2개 수령 | 수정 후 채택 우선 후보. 노드 UI·연결선·스크롤·툴팁·편집기·비용 데이터 재사용 가치 있음 |

출처: [Modular Skill Tree](https://github.com/ahmedAwedni/Unity-Modular-Skill-Tree-System), [Grid Skill Tree](https://github.com/xdariko/unity-grid-skilltree-editor). 각 고정 커밋의 원본 LICENSE를 함께 보존했다. Grid 원문 저작권자는 Daria Romanko이며 MIT 라이선스다. 수정본에도 해당 고지와 변경 이력을 보존한다. 전체 법률 검토를 수행한 것은 아니다.

Grid 원본 경로는 위 검토 폴더의 `grid-source/`이며, 해시는 `grid-provenance.json`에 있다. Modular는 `modular-source/`, 해시는 `provenance.json`이다. 원본 코드/README는 편집하지 않았다. 이미지·음원·외부 라이브러리·TMP 예제·씬·프리팹은 내려받지 않았다. 상대 폴더 이름에 Assets가 있어도 실제 위치는 프로젝트의 Assets 밖이므로 Unity가 컴파일하지 않는다.

## 실제 코드에서 확인한 주의점

Grid 소스 상대 경로는 `Assets/GridSkillTree/` 기준이다. 아래는 정적 검토 결과이며 동작을 실행해 재현한 테스트가 아니다.

1. `Runtime/Logic/SkillTreeRuntime.cs`: 구매와 레벨·이벤트·PlayerPrefs 저장이 결합돼 있다. 지갑 저장과 노드 저장은 한 트랜잭션이 아니다. 기존 ShopSaveStore를 우회해 그대로 붙이면 안 된다.
2. `Runtime/Logic/CurrencyWallet.cs`: 기본값에서 Awake→ResetToStartingBalances→SaveBalances 후 LoadBalances 순서다. 저장 잔액을 읽기 전에 초기값으로 덮어쓸 수 있는 경로가 있다. 이 저장/초기화 경로는 사용하지 않는다.
3. 같은 지갑은 비용 행을 재화별 합산하지 않고 각 행을 검사한다. 잔액15에 같은 재화10+10이면 개별 검사가 통과하고 차감 중0으로 제한될 수 있다. 통화별 비용 합산·범위 검사·원자적 결제가 필요하다.
4. `Runtime/Data/SkillTreeValidator.cs`: 중복 ID/셀·자기 참조·없는 선행 ID는 검사하지만 여러 노드의 순환은 검사하지 않는다. nodes=null 오류를 기록한 뒤 연결 검사에서 다시 순회하는 경로도 보강해야 한다.
5. Runtime Buy는 주어진 노드가 현재 트리에 속하는지 명시적으로 확인하지 않는다. 노드 ID를 기준으로 카탈로그에서 정본을 찾는 구매 경계를 둬야 한다.
6. 원본은 구매한 노드의 효과를 자체 집계한다. Percent 처리와 Set 연산은 현재 우리 합성 규격과 같지 않다. 원본 효과 수치와 우리 평가기를 중복 적용하지 않는다.
7. 원본 `SkillTreeScrollRect`는 ScrollRect의 Awake/OnEnable 수명 처리와 null content, 줌 범위를 보강할 필요가 있다. 구매 UI는 Runtime.Buy를 직접 호출하므로 저장 결과를 반영하는 경계로 연결을 바꾼다.
8. 원본 프로젝트 설정은 Unity6000.3.14f1. UI는 uGUI/TMP, 스크롤은 새 Input System을 사용한다. 우리6000.6.12f1에서의 실제 컴파일/씬 연결은 미검증이다. 원본 ProjectSettings/Packages를 우리 프로젝트에 복사하지 않는다.

전 소스를 보안 감사한 결과가 아니다. 관련 구매·저장·데이터·검사·UI 연결 코드를 중심으로 확인했다.

## 가져올 것과 교체할 것

| 영역 | 처리 |
|---|---|
| 노드/선행 연결/비용·레벨 데이터 구조 | 원본을 기반으로 재사용, ID와 범위 검증 보강 |
| 노드 버튼·연결선·툴팁·UI 배치 | 원본을 기반으로 재사용; 기존 메뉴 Canvas/Input System에 연결 |
| 그리드 편집기 | 위치/연결 표시 코드 재사용; CSV 원본과 이중 편집되지 않게 역할 제한 |
| 통화 잔액·노드 구매 | 외부 지갑 대신 기존 프로필 포인트를 사용하는 구매 어댑터 |
| PlayerPrefs 저장/초기화 | 제외; 기존 저장 문서의 복사본에 포인트/노드 레벨을 함께 변경하고 한 번 저장 |
| 자체 효과 집계·데모 효과 핸들러 | 게임 계산에는 사용하지 않음; 기존 NumberRules/EffectService로 연결 |
| 샘플 씬·전체 ProjectSettings·TMP 예제 | 가져오지 않음 |

원본의 순수 복사로 재화 이름만 바꾸는 작업으로 끝나지는 않는다. UI와 트리 부품은 재사용하고, 우리 저장·효과·CSV 규격과 충돌하는 경계를 리팩토링하는 방식이다.

## 우리 시스템에 연결할 구체적 규격

- CSV 원본: 노드 ID·이름·설명·최대 레벨·선행 ID·레벨별 비용/효과 참조. 생성 SO는 런타임 카탈로그다. 시각적 위치는 별도 Layout 자산에서 편집하며, 노드/비용/효과를 Inspector에서 따로 바꾸지 않는다. 연결 편집기를 쓰려면 CSV로 반영하는 명시적 경로가 있어야 한다.
- 통화 ID: 첫 범위는 inheritance 하나. 잔액의 유일한 원본은 ProfileState.points다. 원본 CurrencyWallet에 같은 잔액을 별도로 저장하지 않는다.
- 구매: 노드 ID/현재 레벨/선행 조건/재화 합계 확인 → ShopDocument 복사본에서 포인트 차감+레벨 증가 → ShopSaveStore.Save → 성공 시 현재 문서와 UI 교체. 실패 시 기존 포인트/해금/UI 보존. 구매 완료 소리도 저장 성공 이후다.
- 저장: 프로필에 선택적 노드 레벨 목록 추가가 필요하다. 기존 ownedRelics/equippedRelics/claimedRuns를 보존하고, 기존 유물 ID를 매핑하는 이관안을 작성한다. 이 필드 추가/이관은 아직 적용하지 않았다.
- 구매와 장착 분리: 구매는 해금이다. 장착/런 시작에서만 활성 효과로 전환한다. 첫 범위는 장착 비용 합계 제한을 도입하고 중복 장착/해제 후 누적을 막는다. 런 도중 프로필 장착을 바꿔도 기존 런을 소급 변경하지 않는다.
- 효과 연결: 노드 효과 참조 → 기존 수치 합성 source/도구 Effect 정의. 시작금·생활비는 초기 런 생성 전에 계산하고, 도구는 해당 런의 활성 효과로 구성한다. 현재 지원 source/stat 범위를 넓히는 작은 변경안이 필요하다. 아직 모든 효과를 데이터만 추가해 지원하는 상태가 아니다.
- 클래스/어셈블리: 수정본은 Merchant.Features 계열의 격리된 모듈에 두고 원본 커밋·라이선스·파일별 변경 이력을 함께 둔다. 원본은 검토 폴더에 남긴다. Core가 이 모듈을 참조하지 않는다. 새로운 패키지 의존성은 자동 설치하지 않는다.

## 다음 적용 범위와 수동 확인

첫 적용은 작은 트리(시작 노드와 분기 몇 개), 계승 포인트 하나, 장착 용량, 기존 세 가지 효과(시작금/생활비/돋보기)를 목표로 한다. 12개 퍽·업적·시설·랜덤 카드·상인 출신을 한 번에 만들지 않는다.

외부 UI/데이터 부품을 분리해 적용 → 구매/저장 어댑터 → CSV 생성과 레벨/장착 저장 → 기존 런 생성에 연결 순서다. 컴파일/참조 확인 이후 사용자가 포인트 부족·선행 조건·중복 구매·장착 용량·새 런/이어하기를 확인한다. 외부 코드의 사람이 검토한 후 적용 규칙에 따라 실제 Assets 도입은 이번에 수행하지 않았다.
