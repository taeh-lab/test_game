# 계층 구조 조사와 적용 판단

조사일: 2026-12-11 KST. 사용자 허용으로 인터넷 조사 진행. 첨부 조사문의 원문 링크와 개발자 인터뷰·엔진 공식 문서를 우선 확인했다. 코드·에셋·패키지를 내려받거나 실행하지 않았다. 아래에서 **공개 자료의 사실**, **현재 프로젝트 상태**, **우리 설계 제안**을 구분한다.

이 문서는 `SYSTEM_LAYERS_SPEC_v1.md`의 보충 제안이다. 기존 규격·저장 형식을 교체하거나 새 계약의 구현 완료를 선언하지 않는다.

## 1. 판단

우리에게 필요한 구조는 **데이터 기반 구성 + 수치/효과 평가 파이프라인 + 기능별 상태 변경 + 이벤트 기반 표현 + 컴포넌트 조립**이다. 하나의 공통 계산기가 소리·날씨·거래까지 처리하게 만들 필요는 없다. 수치 규칙과 표현 부품은 별도 확장 지점을 가진다.

배경의 먼/가까운 레이어는 렌더링 순서다. 데이터/판정/출력의 계층은 소프트웨어 책임 구분이다. 둘은 함께 사용할 수 있지만 같은 개념은 아니다.

완성 목표는 '새 기능마다 스크립트가 전혀 필요 없음'이 아니다. **지원하는 행동과 연산 안에서 새 콘텐츠는 데이터로 추가하고, 새로운 행동은 명시된 인터페이스로 확장**하는 것이다. 폴더 수나 코드 줄 수보다 의존성·변경 소유권·독립 교체 가능성으로 평가한다.

## 2. 게임 자료에서 실제 확인한 것

| 자료 | 공개 자료에서 확인 | 우리 쪽 적용 판단 |
|---|---|---|
| Coffee Talk 개발진 회고 | 비 강도, 종족별 행인, 자동차 빛·젖은 길 반사와 소리를 환경에 추가 | 창밖 장식의 상태와 출력 분리; 등장 비율로 도시 상황을 보여주는 것은 우리 설계 제안 |
| Tails of Iron Unity 기술 사례 | 자체 조명/레이어 도구, 깊이에 따른 스프라이트 정렬·조명 대상 설정, 안개·낙하 비·바닥 물튀김 분리 | 배경 깊이·가림·조명·입자를 조립 가능한 출력으로 취급 |
| VA-11 HALL-A 개발자 인터뷰 | 제한된 배경으로 아트 작업량을 줄이고 입·깜빡임·몸짓에 투자 | 손님 전체 동작보다 작은 부위별 표현을 우선. 구체적 파츠 구조는 우리 설계 |
| Strange Horticulture 개발자 회고 | 서랍에서 꺼내는 지도, 이동·접기 동작과 종이 소리로 촉감 있는 UI 구현 | 도구·책·문서를 물건처럼 조작하되 판정은 서비스에 위임 |
| Strange Antiquities 인터뷰 | 보드게임 같은 촉감과 게임 안에 통합한 UI를 의도했다고 설명 | 물리적인 UI 방향의 보강 근거. 특정 내부 클래스 구조는 공개되지 않음 |
| Do Not Feed the Monkeys 개발자 인터뷰 | Unity와 자체 서사 도구 사용, 초기 100화면 구상에서 범위 축소 | 분위기용 행인과 사건용 인물을 구분하는 것은 우리 설계; 이 게임의 실제 NPC 구조라고 주장하지 않음 |

근거: [Coffee Talk 개발 회고](https://www.gamedeveloper.com/design/deep-dive-making-a-cozy-therapeutic-experience-in-i-coffee-talk-i-), [Tails of Iron 기술 사례](https://unity.com/how-to/use-2d-lights-unity-set-mood), [VA-11 HALL-A 인터뷰](https://80.lv/articles/va-11-hall-a-is-gameplay-necessary), [Strange Horticulture 개발 회고](https://www.gamedeveloper.com/design/deep-dive-strange-horticulture), [Strange Antiquities 인터뷰](https://www.gamegrin.com/articles/developer-interview-strange-antiquities/), [Do Not Feed the Monkeys 인터뷰](https://www.gamedeveloper.com/business/road-to-the-igf-fictiorama-studios-i-do-not-feed-the-monkeys-i-).

Strange 두 기사 일부 재조회는 도구 오류가 있었으나 초기 본문/검색 인용에서 위 제한된 내용을 확인했다. 상용 게임 내부 소스를 검토한 것은 아니다. 스크린샷 링크만으로 엔진 구조를 추정하지 않는다.

## 3. 수치·효과 구조의 직접적인 기술 근거

Epic의 Gameplay Ability System 문서는 변경하지 않는 Gameplay Effect 정의와 런타임 Effect Spec을 구분한다. Modifier, 수명, 중첩 정책을 제공하고, 소리·입자 같은 표현은 Gameplay Cue로 구분한다. 사용자가 말한 원본 → 조건별 합성 → 결과 구조와 밀접한 참고다. 다만 Unreal 전용 구현이며 Unity에 그대로 이식하거나 전체 GAS를 재현하지 않는다. [Epic 공식 Gameplay Effects](https://dev.epicgames.com/documentation/en-us/unreal-engine/gameplay-effects-for-the-gameplay-ability-system-in-unreal-engine)

Unity는 ScriptableObject로 데이터와 로직을 분리하는 방식과 이벤트 채널로 발신자/수신자를 분리하는 방식을 소개한다. 동시에 프로젝트에 필요한 패턴만 선택할 것을 설명한다. 우리 쪽은 CSV가 원본이므로 SO는 생성 카탈로그/리소스 바인딩에 사용하고, 서비스 내부는 순수 C#을 유지하는 판단이다. [Unity 데이터/로직 분리](https://unity.com/how-to/separate-game-data-logic-scriptable-objects), [Unity 이벤트 채널](https://unity.com/how-to/scriptableobjects-event-channels-game-code)

### 용어를 우리 작업에 대응하면

| 용어 | 의미와 우리 예시 |
|---|---|
| Data-driven design | 지원하는 규칙 안에서 CSV로 상품·유물·조건을 추가 |
| Definition / Runtime instance | 기본 정의와 실제 런에서 활성화된 효과·아이템을 구분 |
| Attribute / Stat | 가격·생활비·돋보기 배율 같은 평가 대상 수치 |
| Modifier / Aggregation | 고정 가산·퍼센트·배수 보정을 모으는 단계 |
| Evaluation context | 도구·상품·날짜·날씨·행위자 등 이번 계산 조건 |
| Effect lifecycle / Stacking | 효과 적용·해제·만료와 동일 효과의 중첩 정책 |
| Evaluation pipeline | 조건 선택 → 합성 → 범위/반올림 → 결과·근거 |
| Gameplay cue / Feedback cue | 성공·활성·해제 결과를 소리·입자·주스로 표현하는 요청 |
| Observer / Event channel | 결과 발신자가 소리·UI 수신자의 구현을 몰라도 연결 |
| Composition root | 씬 진입점에서 서비스·입력·표현 참조를 조립하는 곳 |
| Tactile / Diegetic UI | 손으로 다루는 느낌의 UI / 게임 세계 안에 존재하는 UI. 물리 시뮬레이션 필수라는 뜻은 아님 |
| Presentation adapter | 규칙 결과를 AudioSource·UI·입자 등 Unity 출력에 연결 |

용어는 설계 책임을 설명하기 위한 것이다. 모든 용어에 맞춰 별도 매니저·패키지를 생성하지 않는다. GameplayCue라는 API는 Epic의 것이며 현재 Unity 프로젝트에 해당 구현이 있다는 뜻이 아니다.

## 4. 권장하는 실제 흐름

```mermaid
flowchart TD
  CSV[CSV 원본] --> Import[검사·가져오기]
  Import --> Def[정의 카탈로그]
  Def --> Snapshot[런 시작 사본]
  Snapshot --> Eval[조건 선택·Modifier 합성]
  Active[장착·활성 효과·현재 조건] --> Eval
  Eval --> Result[최종값·계산 내역]
  Action[물체 조작·명령] --> Rule[감정·거래 등 기능 판정]
  Result --> Rule
  Rule --> Commit[상태 확정]
  Commit --> Save[안전 지점 저장]
  Commit --> Cue[결과 이벤트·Cue 선택]
  Cue --> Visual[화면·입자·주스]
  Cue --> Audio[단발 효과음]
  Environment[환경 상태] --> Adapters[배경·조명·반복음 어댑터]
```

- 기본값과 잔액은 구분한다. buy_price는 파생 수치이고 gold는 거래가 변경하는 자원 상태다. 모든 상태를 Modifier로 덮어쓰지 않는다.
- 기존 합성식 `(base + flat 합) × (1 + percent 합/100) × multiply 곱`은 유지한다. 난이도와 유물이 각각 곱해지는지 같은 percent 단계에서 합산되는지는 게임 규칙이며, 외부 엔진이 대신 결정하지 않는다.
- 기존 정수 가격은 마지막 반올림을 유지한다. 확률/배율은 실수 stat 정책을 별도로 둔다. 확률 평가와 실제 추첨을 분리하고 Preview는 추첨/상태 변경을 하지 않는다.
- 계산 내역에는 기본값·출처·대상·조건으로 제외된 효과·중간값·최종값을 남긴다. UI 숫자와 실제 판정이 같은 평가 결과를 사용하게 한다.
- 활성 보정은 원본을 수정하지 않고 등록/해제한다. 초기에는 필요 시 재계산하며, 의존성 캐시는 실제 성능 필요가 생긴 뒤 도입한다.
- 영속 상태 DTO의 공개 필드를 화면에서 직접 수정하지 못하게 변경 경계를 좁혀야 한다. 현재 사본 생성만으로 불변성이 타입 수준에서 강제되는 것은 아니다.

### 돋보기 한 개로 끝까지 확인할 예시

`lens 기본 배율1.8 → 해당 도구에 적용되는 효과×1.25 → 최종2.25+계산 내역 → 감정 판정 → 감정 완료 결과 → 확대 화면+감정 소리+Visual 펄스`.

돋보기는 대상을 전달하고 표시한다. 감정 서비스가 성공을 결정하고 수치 평가기가 배율을 제공한다. 반복 Hover는 단발 감정 소리를 재생하지 않는다. 애니메이션은 드래그 루트가 아닌 Visual 자식에 적용한다. 같은 패턴을 가격·생활비에도 적용하며 전투 기능을 새로 만들지 않는다.

## 5. 환경·음향 출력의 구체적 판단

환경 상태 스냅샷(비/눈/안개 강도·밤·바람·사건 태그)을 배경·조명·입자·환경음이 각각 읽는다. 표현을 끄더라도 게임의 환경 상태는 유지한다. 장식용 행인은 분위기 출력이며 사건 인물의 출현/방문 여부는 게임 상태가 관리한다.

Audio Mixer는 그룹으로 음원을 라우팅하고 Snapshot 전환 및 Ducking을 지원한다. 향후 Master 아래 Music/Ambience/SFX/UI를 두고, 환경 전환과 대화 시 음량 조절을 맡기는 것이 적절하다. 오디오 Snapshot과 게임 저장 Snapshot은 서로 다른 개념이다. 이번 조사에서 Mixer를 생성하거나 설정을 변경하지 않았다. [Unity 6000.6 Audio Mixer](https://docs.unity.com/en-us/engine/6000.6/manual/audio/mixer/mixer)

표현은 `cue ID → 재생 계획 → Unity 리소스 바인딩 → 출력`으로 연결한다. CSV에는 cue ID·강도·길이·쿨다운·동시 재생 제한을, 바인딩 자산에는 AudioClip/Prefab 참조를 둔다. 오디오 엔진의 볼륨 수식에 게임 가격 합성식을 억지로 공유하지 않는다. 단발음은 이벤트로, 반복음은 상태 진입/갱신/종료로 다룬다. 저장 성공 소리는 저장소가 성공한 뒤에만 내보낸다.

현재 상품 UI는 uGUI Image와 ScreenSpaceOverlay Canvas를 사용한다. Sprite Mask는 SpriteRenderer에만 작용하므로 지금 돋보기 UI에 그대로 붙이는 방법은 맞지 않는다. UI용 마스킹/별도 확대 뷰 중 목적에 맞는 방법을 선택하고, 조명을 받는 월드 상품으로 전환할지는 별도 렌더링 결정으로 남긴다. [Unity 6000.6 Sprite Mask 적용 대상](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/sprite/mask/hide-reveal-parts-sprite-mask)

## 6. 외부 기술 채택 판단

- Lost Crypt는 조명·셰이더·2D 도구 조합 참고로 적합하다. 무료 배포를 오픈소스/자유 재배포와 동일시하지 않는다. Asset Store에는 Standard EULA가 표시되어 있다. 전체 프로젝트를 가져오지 않고 필요한 구현 원리를 참고한다. 현재 페이지의 Unity 지원 표가 우리 6000.6.12f1에서 검증됐다는 뜻은 아니다. [공식 소개](https://unity.com/blog/games/download-new-2d-sample-project-lost-crypt), [배포 페이지](https://assetstore.unity.com/packages/templates/packs/lost-crypt-2d-sample-project-158673)
- 첨부된 `Unity-Technologies/2d-animation-samples`는 README가 Unity 2018.1과 Preview 기능을 설명하고 배포용 사용을 경고한다. 이 저장소를 현재 프로젝트의 기본 의존성으로 채택하지 않는다. 현재 설치된 2D Animation 16.0.1의 범위에서 별도 검토한다. [저장소 README](https://github.com/Unity-Technologies/2d-animation-samples)
- Simple2DParallax는 원리 참고 후보로만 둔다. 기존 프로젝트의 LayerMotion과 중복 여부가 먼저다. 이 조사에서는 코드를 가져오거나 라이선스 전체/호환성을 감사하지 않았다. [저장소](https://github.com/m039/Simple2DParallax)
- Unity Tech Art 문서는 정렬·카메라·URP 기술 참고다. 해당 문서의 신규 프로젝트 생성/버전 권장 사항을 현재 프로젝트 설정 변경 지시로 사용하지 않는다. [Unity Tech Art Essentials](https://learn.unity.com/article/2d-in-unity-tech-art-essentials)

## 7. 현재 코드와 차이

| 현재 파일/영역 | 재사용할 것 | 필요한 후속 변경 |
|---|---|---|
| ShopFoundation/Domain/ShopData.cs | NumberRules의 원본 보존 합성식 | 실수 stat·Context·효과 수명·계산 내역 |
| ShopFoundation/Runtime/MagnifierObject.cs | 도구별 입력 분리 | 첫 도구 직접 선택 대신 도구 ID 바인딩, 배율 평가 결과 사용 |
| ShopFoundation/Runtime/ShopFeedback.cs | 세션 수명 구독 | typed 결과/Cue 바인딩·중복/겹침 정책 |
| Atmosphere/Runtime/P2Atmosphere.cs | 기존 환경 파라미터·씬 참조 | 환경 상태/조명/입자/음향 출력 소유자 분리 |
| Sandbox/SamplePacks/06~09 | LayerMotion, WeatherRig, WalkerMotion, DragItem2D 후보 | 샘플과 실제 서비스 경계 확인 후 필요한 어댑터만 작성 |
| Modules/04_GameJuice | Pulse/Shake/Fade/PlaySound/Burst 출력 후보 | 하드코딩 길이·강도와 Visual 수명 제어, CSV 연결 |

파일 경로는 `Assets/Merchant/Features/` 기준이며 Sandbox는 `Assets/Merchant/` 기준이다. 기존 팩이 있다는 사실은 전체 목록 기능이 완성/연결됐다는 뜻이 아니다. 전체 파일을 읽지 않고 관련 소스만 확인했다.

## 8. 다음 구현 범위

1. **계약과 수치 평가:** stat 단위·Context·ActiveEffect·Trace를 작은 범위로 추가. 기존 가격 결과를 보존하고 배율을 지원한다. 저장 DTO 변경은 별도 호환성 제안에 명시한다.
2. **세로로 연결한 작은 예제:** 가격 보정과 돋보기 하나를 CSV→평가→판정→화면까지 연결. 등록/해제/중복 등록/반복 조회 시 원본 불변과 동일 결과를 확인한다.
3. **표현 확장:** 감정 결과 한 종류를 소리+Visual 펄스에 연결. 표현 누락/음소거가 규칙에 영향을 주지 않고 Preview가 단발음을 반복하지 않아야 한다.
4. **환경 분리:** 비 상태 하나로 배경·입자·환경음 독립 출력을 연결한 뒤 기존 눈/안개/낮밤으로 넓힌다. 공유 상태·게임 시계·표현 시계·씬 종료 정리 규칙을 적용한다.
5. **마지막 정리:** 사용자 수동 확인 후 중복 검증본 보관 및 루트 문서 반영을 별도 승인 범위로 처리한다. 기존 파일 이동은 계속 보류한다.

첫 범위에서 새 전투·대규모 NPC AI·전체 팩 제작·외부 프레임워크 도입·모든 타입의 이벤트 버스 전환을 하지 않는다. 외부 코드 도입 없이 기존 순수 C# 도메인과 Unity 어댑터를 유지하는 것이 현재 프로젝트 규모에 맞는 판단이다.

## 9. 이번 전달 상태

조사·설계 판단만 완료. 기존 문서/코드/씬/데이터/설정 변경 없음. 새 보고서와 해시 목록만 추가한다. Unity 조작·컴파일·Play·테스트·빌드·스냅샷 생성은 수행하지 않았다. 이전 컴파일 결과를 이번 설계의 검증 결과로 사용하지 않는다. 외부 원문·스크린샷·소스코드는 복사하지 않았으며 요약과 출처 링크만 기록했다.
