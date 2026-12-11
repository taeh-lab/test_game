# 검증 상태

기준: 2026-12-11 KST. Unity 6000.6.12f1, 현재 설치된 URP 17.6.0·uGUI·새 Input System 사용.
연결: 세션에 노출된 Unity MCP의 unity-tool-list / rql-schema / rql-query / csharp-exec.

| 항목 | 결과 |
|---|---|
| 신규 소스·Editor 생성기 | 작성 완료 |
| Unity 컴파일 | scriptCompilationFailed=false, isCompiling=false 확인 |
| 독립 샘플 씬 | 06 / 07 / 07B URP / 08 / 09 / 10, 6개 생성 |
| 독립 시연 프리팹 | 위 샘플에 대응하는 6개 생성 |
| 리소스 | 신규 절차적 PNG 46개, 합성 WAV 6개, 환경 프로필 10개 |
| 씬 참조 검사 | 6개 씬에서 missingScripts=0 / missingReferences=0 / brokenButtons=0 / issues=[] |
| 기존 설정·현재 게임 씬 | ProjectSettings·Packages 관련 파일과 MerchantShop 씬 33개 SHA-256 대조로 보존 확인 |
| Play Mode | 실행하지 않음 — 사용자 직접 검수 예정 |
| 자동 플레이·회귀·캡처 | 수행하지 않음 |
| 빌드·모바일·게임패드 | 미검증 |
| 실제 게임 로직 연결 | 수행하지 않음 |

상세 씬 검사 결과는 `verification.json`. 검사기는 Edit Mode에서 각 신규 씬을 임시로 추가 열어 직렬화 참조·컴포넌트·버튼의 연결을 확인한 뒤 닫는다. 런타임 동작·미관·성능을 판정하는 테스트는 아니다.
URP 2D 분리 어셈블리 참조와 Unity 6.6의 EntityId API에 맞춰 컴파일 중 발견한 문제를 수정했다. Console에는 이전 컴파일 오류 이력이 남아 있을 수 있으며 Console 전체 오류 0건을 주장하지 않는다.

## 사람이 확인할 사항

README의 검수 순서에 따라 드래그·취소·확대·문서·서랍·도구·조합 요청, 각 날씨와 환경음, 캐릭터·행인, 실제 URP 조명과 축소 동작을 확인한다. 선택한 앞뒷면 Sprite, 장면 비율, 배치 밀도·애니메이션 강도는 이 검수 후 조정 대상이다.
임시 도형과 합성음의 품질은 최종 아트 검수가 아니다. 기존 게임에서의 연결은 별도 작업이다.
