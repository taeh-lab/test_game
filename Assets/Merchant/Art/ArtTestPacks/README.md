# Merchant Art Test Packs

독립형 UI·UX 표현 팩 06~10. 위치: `Assets/Merchant/Art/ArtTestPacks`.
기존 게임 씬·거래·인벤토리·소유권·세이브 시스템에 의존하지 않는다.
Unity 6000.6.12f1 / URP 2D / 새 Input System / uGUI 기준. 패키지·프로젝트 설정 자동 변경 없음.

## 시작

1. `Generated/Scenes/10_AssembledShowcase.unity`를 열고 Play한다.
2. 개별 검수 순서: `09_ObjectUi` → `06_LayerSpace` → `07_Weather` → `08_Characters` → `10_AssembledShowcase`.
3. 실제 SpriteRenderer와 Light2D 조명은 추가 씬 `07B_UrpLighting`에서 DAY / NIGHT / FLICKER로 확인한다.
4. 에셋이 아직 생성되지 않았다면 `Tools > Merchant > Art Test Packs > 1 - Build New Samples`.
5. 통합 예제 열기: 같은 메뉴 `2 - Open Assembled Showcase`. 미저장 씬이 있으면 열기를 거부한다.

생성기는 존재하는 이미지·프로필·프리팹·씬을 덮어쓰지 않는다. 생성 이후 수동 조정한 에셋을 보존한다. 소스 변경만으로 기존 생성 씬이 재생성되지는 않는다. 새 버전이 필요하면 별도 경로로 제작해야 한다.

## 구성

| 경로 | 구성 |
|---|---|
| Runtime/Common | 표현 신호, 반복 이동·호흡·흔들림, 피드백·효과음, 마우스 도움말 |
| Runtime/Pack09 | 선택·드래그·드롭 요청/응답·회전·정렬·취소·앞뒷면, 집기 그림자·착지 탄성, 조사·확대·원형 돋보기, 문서·서랍, 도구·조합 요청 |
| Runtime/Pack06 | 다중 레이어 시차, 이동 범위, 배경 교체, 반복 스트립. 가림과 마스킹은 샘플 계층으로 제공 |
| Runtime/Pack07 | 비·눈·안개·먼지·연기·불씨·물 튀김·창문 물줄기·번개, 색 전환, 환경음 크로스페이드, 날씨 프리셋 |
| Runtime/Pack08 | 몸 호흡·눈 깜빡임·입 움직임·표정 교체·등장·퇴장, 풀링 행인·지정 행인 신호 |
| Runtime/Pack10 | 전체 팩 조립과 시연 버튼. 실제 게임에서 사용하지 않아도 되는 샘플 전용 조정기 |
| RuntimeURP | 실제 Light2D 색·밝기·낮/밤 보간·램프 흔들림. 일반 UI 코드와 별도 어셈블리 |
| Generated/Art | 자체 생성한 PNG 46개, 합성 WAV 6개. 원본 생성 코드는 Editor/OriginalSampleArt.cs |
| Generated/Profiles | 날씨·분위기 프로필 10개 |
| Generated/Scenes, Prefabs | 팩별 5개 + 실제 URP 조명 예제 1개씩 |

PNG는 최종 일러스트가 아닌 투명 배경의 도형 테스트 리소스다. 오디오는 낮은 볼륨의 합성 시연음이며 환경음은 SOUND ON/OFF로 켠다. 눈·입·표정 파츠는 옵션이며 실제 캐릭터에 맞춰 이미지·위치·크기를 교체한다.

## 직접 검수 순서

- 물건 클릭 → 우클릭 조사 → 휠 확대 → 마우스를 움직여 원형 돋보기 → Esc 복귀.
- 물건 드래그 → 다른 위치와 서랍으로 놓기 → 빈 곳에 드롭하면 복귀 → 끄는 도중 Esc 취소.
- REJECT DROP을 누른 후 유효한 영역에 놓기 → 원래 위치 복귀. 차 있는 서랍 칸에도 중복 배치되지 않는지 확인.
- 선택 후 ROTATE/R, FLIP/F. 편지·병은 실제 앞뒷면 이미지가 다르며 다른 샘플은 같은 이미지를 지정했다.
- 물건을 A와 B에 놓고 COMBINE A+B → 요청과 피드백 확인. 물건 소모·생성은 없다.
- DRAWER 열기/닫기, JOURNAL 펼치기/페이지 전환/Esc 닫기. 닫힌 서랍에는 드롭되지 않아야 한다.
- SUCCESS / FAILURE / USE TOOL로 색·크기·효과음 피드백 확인.
- PARALLAX, BACKGROUND, NEXT WEATHER, SOUND ON/OFF로 시차·날씨·밝기·소리 확인. 폭풍 프리셋에는 간헐적 번개가 있다.
- EXPRESSION, TALK ON/OFF, ENTER, EXIT, CUE WALKER, AMBIENT NPC 확인.
- REDUCED MOTION으로 시차·호흡·기울기·착지·램프 움직임과 번개가 줄어드는지 확인. 행인의 이동과 눈 깜빡임·입 움직임은 유지한다.
- 비활성화/재활성화, 반복 클릭, 다른 화면 비율에서 확인. 결과는 사람이 검수한다.

## 이미지와 설정 교체

- 물건: DraggableView의 front/back, artwork의 Sprite와 RectTransform 크기. 앞뒷면은 여백·pivot을 맞춘다.
- 캐릭터: CharacterView의 얼굴 배열·눈·입 Sprite와 각 RectTransform 위치. 호흡은 별도 coat에 적용되어 등장 이동과 충돌하지 않는다.
- 배경: BackdropView의 variants와 LayerParallax.layers. 반복 스트립은 repeatWidth와 타일 간격을 맞추고 양쪽 복사본을 둔다.
- 날씨: WeatherProfile의 density/speed/wind/sky/tint/particle/ambience, WeatherView의 sprite·bounds·poolSize.
- UI 마스크는 RectMask2D/Mask를 사용한다. Sprite Mask와 Canvas UI Mask는 서로 다른 시스템이다.
- 런타임 풀링 오브젝트와 그리기 순서는 각 샘플 루트 안에서 관리한다. 기존 프로젝트의 Sorting Layer나 Input 설정을 추가하지 않는다.
- 폰트는 Unity 내장 LegacyRuntime.ttf 참조다. 시연 UI는 영문이며 한국어 적용 시 해당 글리프를 지원하는 자체 폰트로 교체한다. 폰트 파일은 포함하지 않는다.

## 연결과 제한

상세 연결 계약은 `INTEGRATION.md`, 출처·권리는 `SOURCES_AND_LICENSE.md`, 검증 상태는 `VERIFICATION.md`.
프리팹은 독립 시연용 전체 루트이며 Preview Camera와 Preview Input이 포함되어 있다. 기존 게임에 연결할 때는 필요한 표현 하위 계층·컴포넌트만 사용하고 기존 Camera/EventSystem/Canvas와 연결한다. 여러 시연 루트를 동시에 활성화하지 않는다.
모든 팩은 공통 런타임 어셈블리를 공유하지만 게임 어셈블리를 참조하지 않는다. URP 확장은 별도 어셈블리다. 각 폴더만 복사하는 방식보다 전달물 전체를 가져온 뒤 필요한 프리팹·컴포넌트를 선택하는 방식이다.

고급 리깅·실제 유체·게임 규칙·저장·상태 이관은 포함하지 않는다. 목재/금속 등 최종 재질 일러스트, 자연 녹음 환경음, 접근성 인증, 모바일·게임패드 조작은 이번 시연 범위에 포함되지 않는다.
