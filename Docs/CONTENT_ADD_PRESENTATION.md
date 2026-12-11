# UI·오디오·표현 콘텐츠 연결 매뉴얼

2026-12-11. 자료를 실제 게임에 연결하는 책임을 명시한다. 유물 아이콘과 단발 이벤트 음향의 연결 코드는 보완했다. 자료팩 원본과 열린 씬은 유지했다. 자료팩 전체 UI 어댑터는 아직 별도 작업이다.

## 입력 리소스 규격

- 이미지: 안정된 ID, 역할(상품/유물/배경/문서/캐릭터 파츠), PNG, 크기·투명 여백·pivot, 전체 이미지 또는 SpriteSheet의 sprite 이름, 원본 출처/권리.
- UI 스킨: 프리팹/계층, 교체할 Image/Text 슬롯, 눌림/비활성/선택 상태, 해상도 기준, 쓰는 폰트와 지원 언어. 구조 변경과 단순 Sprite 교체를 구분한다.
- 음향: cue ID, 파일/변형 목록, 단발/반복, 발생 시점, 음량·동시 재생/중단 정책, 출처/권리. 겹쳐 합성할 경우 완성음과 레이어 레시피를 구분한다.

규칙 CSV와 Generated 자산은 다르다. 샘플 생성기를 다시 실행하면 기존 생성물이 갱신된다고 가정하지 않는다.

## 지금 가능한 상품 그림 교체

products.csv의 icon은 `Assets/Merchant/Art/` 아래 Sprite 경로다. Import CSV가 Sprite를 읽어 카탈로그에 연결한다. 다중 Sprite 이미지의 특정 Sprite 이름은 현재 이 CSV에서 지정할 수 없으므로 모호한 시트는 바로 연결하지 않는다. 새 단일 Sprite 리소스나 명시적 바인딩 지원이 필요하다. 기존 파일을 덮어쓰지 않는다.

유물 아이콘은 relic_visuals.csv의 유물 ID/경로/Sprite 이름을 사용한다(CONTENT_ADD_RELIC.md). 상품 아이콘은 기존 경로 방식이며 같은 서브 Sprite 지정 기능이 자동 확장된 것은 아니다.

## 단발 성공음 연결

`Data/Shop/Sheets/feedback.csv`의 현재 열:
```csv
id,event,clip,volume,duration,pulse,cooldown
```

기존 appraisal.confirm 행의 clip을 검토된 파일로 바꾸는 변경안을 작성한다. 예시로 존재하는 파일은 `Assets/Merchant/Audio/Ambience/MerchantAudioPack/05_Items/sfx_metal_01.wav`이며, 최종 음색은 청취로 선택한다.

- clip은 전체 프로젝트 상대 경로다. MerchantAudioPack/AudioCatalog.csv의 id만 적으면 자동 조회되지 않는다.
- 지원 event와 payload는 CONTENT_EVENT_BINDINGS.md를 따른다. 허용 목록 밖 이벤트는 Import가 거부한다.
- volume0..1, duration0.05..2초, pulse0..0.5, cooldown0..10초. 출력은 감정 성공 이벤트를 받아 실행하며 같은 물건 재감정은 성공 이벤트를 다시 내보내지 않는다.
- 기존 event의 음원 교체/추가는 feedback.csv로 한다. 실제 매입·판매·전단·계승 구매 행을 제공 음원에 연결했다. UI 클릭/BGM/반복 환경음은 별도 작업이다. 마감 등 허용 이벤트도 시트에 대응 행이 있어야 소리가 난다.
- SynthesisLab의 완성음은 `Generated/Effects/*.wav` 또는 AudioCue.variations[].baked로 연결할 수 있다. 레이어·delay·변형은 현재 게임 CueFeedbackPresenter가 자동 재생하지 않는다.

## ArtTestPacks를 실제 게임에 붙일 때

전체 시연 프리팹에는 Preview Camera/Input 등이 있으므로 통째로 겹쳐 넣지 않는다. 표시 하위 계층/컴포넌트만 기존 Canvas/카메라에 연결한다. 같은 물건에 TableInputRouter와 샘플 드래그 입력을 동시에 활성화하지 않는다.

| 자료팩 요청/출력 | 실제 게임 연결 책임 |
|---|---|
| DropRequested(requestId,item,zone) | 명시적 viewId/zoneId→도메인 ID 변환 후 인벤토리 서비스로 판정 |
| ResolveDrop | 승인된 표시 이동. 자체로 소유권/저장이 바뀌지 않음. 실패/취소 후 권위 상태로 재표시 |
| ToolRequested | 도구 ID/대상 변환 후 Appraisal 등 해당 서비스 호출 |
| CombinationRequested | 현재 상점에는 자동 연결된 조합 규칙 없음. 샘플 성공을 실제 소모/생성으로 취급하지 않음 |
| WeatherView.Apply(profile) | 표현 프리셋 적용. 날짜 이벤트 선택/저장/손님 규칙은 외부 책임 |
| CharacterView.Enter/Exit/SetSpeaking | 손님 상태의 결과를 표현. 방문 순서 자체를 변경하지 않음 |
| FeedbackPlayer | 시각/음향 출력. 기존 CueFeedbackPresenter와 같은 행동 소리를 중복 재생하지 않게 하나의 경로 선택 |

샘플 ObjectWorkbench의 demoAutoResolve는 게임 연결 시 false여야 한다. 요청 ID는 샘플 세션의 int이며 영구 거래 ID가 아니다. PresentationSignal은 '/' 구분자를 쓰므로 실제 상품 인스턴스 ID(런/날짜/방문 경로)를 그대로 끼워 넣지 않는다. 안전한 viewId와 별도 매핑을 사용하고 문자열 표현 신호로 거래를 확정하지 않는다.

## 연결 상태와 남은 작업

1. 구현: relic ID→Sprite 경로+sprite 이름 바인딩.
2. 구현: 허용 게임 결과 event→cue→실제 단발 파일. 미구현: 변형/레이어와 상태 기반 반복음.
3. 미구현: 기존 Inventory/Appraisal/Visitor 상태와 ArtTestPacks 뷰의 ID·요청/응답 어댑터.
4. 미구현: 자료팩 UI 전체 교체용 슬롯/레이아웃 어댑터. 기존 제품 UI는 유지한다.

유물 아이콘과 대표 단발 음향은 설정 검사 후 사용자 Play 확인을 받는다. 기존 저장/규칙 보존, 누락 리소스 진단, 중복 이벤트/소리 방지, 취소 복귀, 재가져오기 후 연결 유지가 완료 기준이다. 자료팩 전체 UI의 통합 검증은 완료되지 않았다.
