# 표현 연결 계약 v1

게임 상태와 표현을 분리한다. 참조는 Inspector 또는 호스트가 명시적으로 주입한다. 자동 Find, 전역 singleton, 공용 저장 파일을 사용하지 않는다.

## 드롭

`ObjectWorkbench.demoAutoResolve=false`로 설정한다. 샘플은 true이며 거절/성공을 즉시 시연한다.

```csharp
// Host component lifecycle. Store the same delegate if using lambdas.
void OnEnable() { view.DropRequested += OnDrop; }
void OnDisable() { view.DropRequested -= OnDrop; }
void OnDrop(int requestId, DraggableView item, DropZoneView zone)
{
    // Decide using the host's game rules, then return the result.
    bool allowed = CanMove(item.viewId, zone.zoneId);
    view.ResolveDrop(requestId, item, zone, allowed);
}
```

요청마다 세션 내 증가하는 int ID를 부여한다. 응답 대기 중 새 드래그는 막는다. Esc·비활성화는 요청을 취소하고 원래 부모/위치/회전을 복원한다. 취소 이후의 지연 응답은 false로 거절한다. 응답이 없으면 대기 상태를 유지하므로 호스트가 반드시 승인·거절하거나 사용자가 취소할 수 있게 해야 한다.
이 API가 표현 이동을 확정하며 실제 인벤토리·소유권은 갱신하지 않는다. 게임 상태 저장 성공 후 승인하는 순서는 호스트가 관리한다.
서랍 singleItem은 UI 배치 충돌 방지용이며 게임 인벤토리 모델이 아니다. allowDrag·acceptsInput은 호스트가 조절한다.

## 도구·조합·피드백

- `ToolRequested(string toolId, DraggableView target)`는 도구 사용 의도다.
- `CombinationRequested(DraggableView a, DraggableView b)`는 두 트레이에 놓인 표시 객체의 조합 의도다. 자체 레시피·소모·결과 생성을 하지 않는다.
- 성공/실패 표현은 대상 `FeedbackPlayer.PlaySuccess/PlayFailure` 또는 선택 대상에 대한 `ObjectWorkbench.PresentResult(bool)`로 호출한다.
- `DraggableView.viewId`, `DropZoneView.zoneId`는 표시용 식별자다. 호스트 도메인의 ID로 자동 변환되지 않는다.

## 환경·캐릭터

- `WeatherView.Apply(profile)`는 시각·환경음 설정을 교체한다. WeatherProfile을 런타임에서 직접 수정하지 않는다.
- `LayerParallax.pointerEnabled/reducedMotion`, `BackdropView.SetVariant(index)`로 배경을 제어한다.
- `CharacterView.SetSpeaking(bool)`, `SetExpression(index)`, `Enter`, `Exit`로 표시를 제어한다. 대사·방문·퀘스트 진행은 하지 않는다.
- `PasserbyView.SpawnCue(cueId, appearanceIndex, rightward)`는 즉시 연출 요청이다. 풀에 빈 공간이 없으면 false를 반환한다. 날짜·조건 판정·예약 실행은 외부에서 한다.
- `LayerLightView.SetTime(0..1)`은 낮→밤의 조명 보간 값이다. 게임 시간이나 시계를 진행하지 않는다.

## 표현 신호

`PresentationSignal.Published`와 Inspector `onSignal`로 동일한 문자열을 제공한다. 구독은 OnEnable/OnDisable에서 대칭 해제한다. 이 신호는 프로젝트 Core DomainEvent와 별개이며 자동 연결되지 않는다.

| 문자열 | 시점 |
|---|---|
| object.selected/id | 선택 변경 |
| object.pickup/id | 드래그 시작 |
| object.drop.requested/id/zone | 드롭 응답 요청 |
| object.drop.accepted/id/zone | 표현 배치 승인 |
| object.drop.cancelled/id | 잘못된 드롭·거절·Esc·비활성화 복귀 |
| object.flipped/id | 앞뒷면 전환 |
| inspection.opened/id, inspection.closed | 조사 열림/닫힘 |
| document.opened, document.page/index | 문서 열림/페이지 전환 |
| tool.requested/tool/id, combination.requested/a/b | 도구·조합 시도 |
| weather.applied/profileName | 날씨 설정 반영 |
| character.expression/index, character.entered, character.exited | 캐릭터 표시 변경 |
| passerby.started/cue, passerby.finished/cue | 행인 시작/퇴장 |
| lighting.time/value | 조명 보간 요청 |

신호 문자열의 구분자는 `/`다. 식별자에 `/`를 넣지 않는다. 문자열은 표시·효과 연결용이며 구조화된 드롭 응답은 위 C# 이벤트를 사용한다. 취소는 오류 사유나 게임 거래 실패를 뜻하지 않는다.
