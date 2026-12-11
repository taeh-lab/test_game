# P6-02 수배서·위장 손님 기본형

씬: `Assets/Merchant/Scenes/Integration/P6_IdentityShop.unity`.
메뉴: `Tools/Merchant/P6/Open or Create Identity Shop`.
기존 P5/P6 감정 씬·코드·저장은 보존한다. 이번 씬은 MerchantIdentity-v1 별도 저장을 사용하며 이전 진행/계승을 자동 이관하지 않는다. 음량 설정은 공유한다.

## 직접 확인

1. Play → NEW GAME → NEXT CUSTOMER. ELIAS라는 이름을 대는 손님과 신원 확인 화면이 나와야 한다. 아직 매입/판매는 할 수 없다.
2. VIEW WANTED POSTER: 수배 대상 THE ASH COURIER와 왼쪽 눈(화면에서 왼쪽)의 사선 흉터를 확인한다. CLOSE / ESC로 돌아온다.
3. EXAMINE VISITOR: 손님 확대 얼굴에도 같은 흉터가 있고 관찰 문구가 표시돼야 한다. ALLOW TRADE/REFUSE ENTRY가 활성화된다. 순서는 열람/외형 확인 어느 쪽이 먼저여도 된다.
4. REFUSE ENTRY: 손님과 제시 물건이 사라지고 골드는 100G 그대로다. WANTED POSTER에서 examined 1 / allowed 0 / refused 1인지 확인한다.
5. MENU에서 저장 후 타이틀 → CONTINUE. 수배서의 열람/확인/거절 수가 유지되고, NEXT CUSTOMER는 방금 거절한 방문을 되풀이하지 않아야 한다.
6. 다음 손님은 흉터가 없는 일반 구매자다. EXAMINE VISITOR → ALLOW TRADE로 기존 거래 화면을 연다. 보유품이 없으면 상품 거래의 REJECT / SEND AWAY로 보낸다. 다음 일반 판매자에게는 기존 돋보기 감정·매입/보관/판매를 확인할 수 있다.

위험한 손님에게도 ALLOW TRADE를 선택할 수 있다. 자동 정답 선택·즉시 보상/벌금은 없으며 선택에 따라 거래 접근/거절만 처리한다. 입장 거절과, 입장 허용 후 상품 제안을 거절하는 것은 다른 기록이다.

## 설정 위치

| 설정 | 위치 |
|---|---|
| 수배 대상 이름·문구·식별 특징 | Data/Identity/WantedNotice.asset |
| 제시 이름·외형 관찰 문구·흉터·수배 연결 | Data/Identity/Visitors/Suspect.asset 및 Visitor_*.asset |
| 손님 외형·역할·방문 순서 | Data/Identity/Customers, Scenarios |
| 신원 확인 필수 조건 | Data/Identity/IdentityCatalog.asset |
| 흉터 표시가 있는 손님 프리팹 | Prefabs/Identity/SuspectCustomer.prefab |
| 비교 초상·수배서·선택 버튼 | Prefabs/Identity/IdentityPanel.prefab |

방문 데이터의 customerId/displayName과 신원 프로필의 ID/이름은 일치해야 한다. 프로필의 흉터 여부는 프리팹 VisitorIdentityAppearance의 실제 표시와 일치해야 한다. 다르면 시작 시 설정 오류로 중단한다. 기본 설정은 런당 수배서 열람 1회, 방문마다 외형 확인 1회 후 입장 선택이다. 설정 변경은 Play 밖에서 하며 진행 관련 설정 변경 후에는 새 런을 시작한다.

## 저장·연결 규격

수배서 열람 여부와 날짜/방문 번호/customerId별 관찰·허용·거절 기록을 상품 감정/진행과 동일한 원자적 체크포인트에 기록한다. 방문 중 관찰/허용은 응대를 마칠 때 저장한다. 입장 거절은 손님 퇴장 후 곧바로 저장한다. 응대 중 Play를 종료하면 마지막 안전 저장 이후 선택은 복원하지 않는다.

이어하기는 실제 방문 기록에 대응하는 신원 기록인지 검증하고 거래에 입장 허용 기록이 있는지도 검사한다. 복원 중 신원 이벤트/효과를 재발행하지 않는다. 같은 방문의 중복 선택은 거부한다. 다음 날의 재방문은 새로운 방문이므로 다시 외형을 확인하며, 이 단계는 영구 출입금지 명단이 아니다.

DomainEvent v1: identity.notice_read, identity.examined, identity.entry_allowed, identity.entry_refused. 방문 이벤트 payload는 noticeId/customerId/visitKey/decision/matchesNotice다. matchesNotice는 후속 시스템을 위한 데이터이며 화면에서 플레이어 판단을 대신하지 않는다. 열람 이벤트에는 noticeId만 의미가 있다. 상태 변경 성공 후 발행하며 실패/중복에는 발행하지 않는다.

기존 자료의 'Check the left eye' 문구와 disguised/check_identity 태그를 바탕으로 별도 설정을 추가했다. 기존 CSV/상태/저장 모델은 수정하지 않았다. 기존 공개 하루 진행·감정·저장 도구를 재사용하며 파일 보존 규칙에 따라 Identity 전용 어댑터와 변형 프리팹으로 연결했다.

수배서 1장·위장 손님 유형 1개·일반 비교 손님이 고정된 샘플이다. 체포·전투·보상/벌금·호감도·무작위 신원·다중 수배서는 미구현이다. 컴파일/설정/참조만 확인했으며 자동 Play·신원/저장 입출력·회귀 테스트·캡처·빌드·스냅샷은 미실행이다.
