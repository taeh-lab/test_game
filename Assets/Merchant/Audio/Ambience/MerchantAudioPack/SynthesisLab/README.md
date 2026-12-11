# Merchant Audio Synthesis Lab

기존 MerchantAudioPack을 보존하고 추가한 독립형 합성 효과음 테스트 팩.
Unity 6000.6.12f1 / uGUI / 새 Input System. 게임 거래·아이템·저장 코드에 의존하지 않는다.

## 실행

`Generated/Scenes/AudioSynthesisLab.unity`를 열고 Play.

- 왼쪽: COIN DROP / WOOD FRICTION / DRAWER OPEN / COIN POUCH 선택.
- PLAY BAKED: FFmpeg로 합성한 완성 WAV 재생.
- PLAY LAYERS: 같은 레시피의 가공된 소리 부품을 DSP 시간에 맞춰 겹쳐 재생.
- 레이어 버튼: 개별 레이어 끄기/켜기. 꺼진 레이어는 다음 레이어 재생에서도 제외한다. 재생 도중 켠 레이어가 이미 끝났다면 다시 PLAY LAYERS.
- NEXT VARIATION: 2개 변형 중 선택. 선택 이후 재생 버튼을 누른다.
- NEXT SOURCE / PLAY SOURCE: 기본 파형·재질 부품 12개를 순서대로 듣는다.
- STOP: 예약 재생까지 모두 취소. MUTE / VOLUME: 이 시연의 소리만 제어.
- 아래 막대는 출력 레벨과 재생 진행률이다. 최종 음색·자연스러움은 사람이 청취 검수한다.

## 구성

| 경로 | 내용 |
|---|---|
| Generated/Primitives | 사인·삼각·사각·톱니파, 백색·핑크·갈색 노이즈, 충격·금속 울림·나무 마찰·천 스침·나무 두드림: 12개 |
| Recipes | 효과별 JSON 레시피 4개 |
| Generated/Layers | 레시피의 피치·필터·음량·페이드를 적용한 레이어 WAV 40개 |
| Generated/Effects | 효과 4종 × 변형 2개 = 완성 WAV 8개 |
| Generated/Cues | 완성음·각 레이어·시작 시간을 연결한 AudioCue 에셋 4개 |
| Generated/Scenes, Prefabs | 독립 시연 씬과 프리팹 |
| Editor | 자체 소리 재료 생성기, FFmpeg 합성기, 씬 생성기 |
| Runtime | 시연 재생기·연결 자료형·수동 실행 가능한 자동 점검기 |

모든 WAV는 44.1kHz / 16bit PCM / 모노. Unity에서는 새 음원만 DecompressOnLoad / PCM으로 가져온다. 12개의 AudioSource를 재사용하며 기존 AudioListener·전역 오디오 설정을 바꾸지 않는다.
완성 WAV에는 출력 리미터가 있고, 레이어 시연은 가공된 레이어를 그대로 더한다. 리미터가 개입하는 레시피는 두 방식이 완전히 같게 들리지 않을 수 있다. 기본 음량은 낮게 설정했다.

## 레시피

- `source`: Primitives의 이름. 제공한 12개 식별자 중 선택.
- `delay`: 시작 지연, 초. 결과는 밀리초 단위로 저장된다.
- `gain`: 레이어 음량 배율.
- `pitch`: 재생 비율. 높이면 음이 높아지고 길이는 짧아진다.
- `highpass`, `lowpass`: 저음·고음을 깎는 필터의 주파수 Hz.
- `duration`: 원본에서 사용할 길이, 0이면 전체 사용.
- `seconds`: 완성 파일 길이. 뒤쪽 소리가 이 길이를 넘으면 잘린다.
- `variants`, `seed`, `pitchVariation`, `timingVariation`: 고정 시드의 재현 가능한 미세 변형.

가공 순서: 원본 길이 선택 → 피치/샘플레이트 변환 → 필터 → 짧은 앞뒤 페이드 → 레이어 음량 → 지연 → 합산 → 길이 정리 → 피크 제한.
원재료는 직접 작성한 수치 합성 코드로 만들고, 변형과 조합은 설치된 FFmpeg를 사용한다. FFmpeg를 Unity 플레이어에 포함하지 않는다. 미리 생성된 WAV를 재생할 때는 FFmpeg가 필요 없다.

## 새로 생성

메뉴 `Tools > Merchant > Audio Synthesis Lab`:

1. Bake New Audio: 아직 없는 초기 출력 생성. FFmpeg가 PATH 또는 WinGet 실행 링크에 있어야 한다. 자동 설치 없음.
2. Build New Preview Scene: 초기 생성 음원을 연결한 새 씬·프리팹 생성.
3. Open Preview Scene: 미저장 씬이 없을 때 시연 열기.

기존 파일은 덮어쓰지 않는다. 레시피를 수정해 다시 실험할 때는 `AudioRecipeBaker.BakeRevision(ffmpegPath, "v02")`로 **새 이름**의 RenderedVersions 폴더에 출력한다. 새 Cues 에셋을 시연 AudioLab.cues에 연결하면 된다. 기존 리비전 이름은 거부한다. 초기 출력 재사용 명령은 변경된 레시피를 기존 출력에 반영하지 않는다.

## 게임 연결

`AudioCue.variations[].baked`를 기존 게임의 AudioSource에 넘기거나, `.layers[]`의 clip과 delay를 호스트 재생기에 연결한다. 이 자료형에는 가격·소유권·게임 진행·세이브 상태가 없다.
AudioLab과 AudioLabSmokeProbe는 독립 시연·검증용이다. 프리팹에는 Preview Camera / AudioListener / EventSystem이 들어 있으므로 기존 게임에 시연 루트 전체를 중복 배치하지 않는다.

## 권리·검증

이번 폴더의 음원은 신규 수치 합성물이며 기존 팩의 음원·외부 녹음·샘플을 재사용하지 않았다. 원본 생성 코드를 함께 제공한다. 외부 FFmpeg 실행 파일·라이브러리·내장 Unity 폰트는 전달물에 포함하지 않는다. 실제 재질 녹음과 동일한 음색을 보증하지 않는 테스트 자산이다.
검증 결과는 VERIFICATION.md와 verification.json에 기록한다. 기존 팩의 README·라이선스·카탈로그·음원은 변경하지 않는다.
