# UI·오디오·표현 콘텐츠 연결 매뉴얼 — 초안

2026-12-11. 자료를 실제 게임에 연결하는 책임을 명시한다. 현재 연결된 경로와 필요한 어댑터를 구분한다. 이번에는 원본/씬/코드를 변경하지 않았다.

## 입력 리소스 규격

- 이미지: 안정된 ID, 역할(상품/유물/배경/문서/캐릭터 파츠), PNG, 크기·투명 여백·pivot, 전체 이미지 또는 SpriteSheet의 sprite 이름, 원본 출처/권리.
- UI 스킨: 프리팹/계층, 교체할 Image/Text 슬롯, 눌림/비활성/선택 상태, 해상도 기준, 쓰는 폰트와 지원 언어. 구조 변경과 단순 Sprite 교체를 구분한다.
- 음향: cue ID, 파일/변형 목록, 단발/반복, 발생 시점, 음량·동시 재생/중단 정책, 출처/권리. 겹쳐 합성할 경우 완성음과 레이어 레시피를 구분한다.

규칙 CSV와 Generated 자산은 다르다. 샘플 생성기를 다시 실행하면 기존 생성물이 갱신된다고 가정하지 않는다.

## 지금 가능한 상품 그림 교체

products.csv의 icon은 `Assets/Merchant/Art/` 아래 Sprite 경로다. Import CSV가 Sprite를 읽어 카탈로그에 연결한다. 다중 Sprite 이미지의 특정 Sprite 이름은 현재 이 CSV에서 지정할 수 없으므로 모호한 시트는 바로 연결하지 않는다. 새 단일 Sprite 리소스나 명시적 바인딩 지원이 필요하다. 기존 파일을 덮어쓰지 않는다.

## 지금 가능한 감정 성공음 교체

`Data/Shop/Sheets/feedback.csv`의 현재 열:
```csv
id,event,clip,volume,duration,pulse,cooldown
```

기존 appraisal.confirm 행의 clip을 검토된 파일로 바꾸는 변경안을 작성한다. 예시로 존재하는 파일은 `Assets/Merchant/Audio/Ambience/MerchantAudioPack/05_Items/sfx_metal_01.wav`이며, 최종 음색은 청취로 선택한다.

- clip은 전체 프로젝트 상대 경로다. MerchantAudioPack/AudioCatalog.csv의 id만 적으면 자동 조회되지 않는다.
- 지원 event는 현재 item.appraised 하나다. 다른 event 이름을 쓰면 Import가 거부한다.
- volume0..1, duration0.05..2초, pulse0..0.5, cooldown0..10초. 출력은 감정 성공 이벤트를 받아 실행하며 같은 물건 재감정은 성공 이벤트를 다시 내보내지 않는다.
- 이벤트가 지원되는 기존 cue의 음원 교체에는 새 재생 코드를 만들지 않는다. UI 클릭/구매/문서/마감/BGM/반복 환경음은 현재 자동 매핑되지 않으므로 별도 연결 작업이다.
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

## 앞으로 보완할 연결 계약 — 미구현

1. relic ID→Sprite 경로+sprite 이름 바인딩.
2. 게임 결과 event→cue ID→자료팩 음원/변형 바인딩. 단발과 상태 기반 반복음을 분리.
3. 기존 Inventory/Appraisal/Visitor 상태와 ArtTestPacks 뷰의 ID·요청/응답 어댑터.
4. 명시적 UI 슬롯 바인딩과 교체 규칙. Generated 씬/자산 수동 수정이 재가져오기에서 사라지지 않도록 역할 분리.

최초 연결은 유물 아이콘1개와 대표 동작1개로 확인한다. 기존 저장/규칙 보존, 누락 리소스 진단, 중복 이벤트/소리 방지, 취소 복귀, 재가져오기 후 연결 유지가 완료 기준이다. 아직 이 전체 매뉴얼의 실행 검증은 완료되지 않았다.
