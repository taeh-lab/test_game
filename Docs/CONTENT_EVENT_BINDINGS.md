# 표현 이벤트 연결 규격

2026-12-11. ShopCueImporter.SupportedEvents가 허용 목록의 코드 기준이다. feedback.csv의 event 문자열을 임의로 추가한다고 이벤트가 발생하지 않는다. 현재 ShopSignal과 기존 Core.DomainEvent는 자동 변환되지 않는다.

| 이벤트 | id / value | 발생 경계 |
|---|---|---|
| item.appraised | 상품 인스턴스 / 판매가 | 첫 감정 성공 |
| interaction.stored/retrieved | 상품 인스턴스 / 0 | 실제 슬롯 보관/꺼내기 변경 |
| visitor.arrived | 손님 정의 ID / 0 | 방문 시작 |
| identity.notice_read | 전단 ID / 0 | 첫 읽기 |
| identity.examined | 방문 키 / 0 | 첫 관찰 |
| identity.entry_allowed/refused | 방문 키 / 0 | 입장 판정 확정 |
| trade.purchased/sold | 상품 인스턴스 / 실제 가격 | 거래 상태 확정 |
| trade.declined | null / 0 | 거래 거절 확정 |
| day.settled | 런 ID / 납부액 | 마감 확정 |
| day.started | 런 ID / 날짜 | 다음 날 시작 |
| progression.purchased/equipped/unequipped | 노드 ID / 남은 P | CommitProgression의 프로필 저장 성공 후 |

게임 세션 알림은 서비스 상태 확정 후 발생하며 디스크 저장 성공 알림과는 다르다. 계승 메뉴는 세션이 없으므로 `ShopApplication.ProfileCommitted`를 구독한다. 로드/단순 새로고침/거부된 구매/저장 실패는 계승 성공음을 내지 않는다. 호출자는 CommitProgression에 정확한 결과 이벤트와 노드 ID를 전달한다. 구독자 예외는 성공한 구매를 되돌리지 않는다.

CueFeedbackPresenter는 활성 상태에서 구독하고 세션 교체/비활성화 시 해제한다. eventId는 새 GUID이며 최근256개만 중복 억제한다. 영속 재전송 보장은 없다. cue+대상별 cooldown이 있으며 여러 cue가 같은 이벤트에 대응할 수 있다. 단발 AudioSource 한 채널은 새 소리로 교체하므로 같은 이벤트의 여러 clip을 합성하는 용도로 쓰지 않는다. 독립 ShopFeedback/자료팩 FeedbackPlayer에 같은 음원을 이중 연결하지 않는다.

clip 경로는 `Assets/Merchant/Audio/` 또는 기존 `Assets/ThirdParty/Kenney/UIPack/Sounds/` 아래 AudioClip이다. `..`를 허용하지 않는다. 펄스는 실제 ItemObject에 FeedbackTarget이 있을 때만 보이며, 대상이 없어도 음향은 재생할 수 있다.

현재 시트 예제는 기존 감정음에 매입·판매·전단·계승 구매를 추가했다. 환경음/BGM/랜덤 변형/동시 레이어/페이드/믹서 정책은 별도 상태 기반 재생기 작업이다. AudioCatalog ID와 SynthesisLab 레시피는 자동 읽지 않는다. 파일이 존재하고 컴파일돼도 실제 청취·Play 확인 완료와는 다르다.
