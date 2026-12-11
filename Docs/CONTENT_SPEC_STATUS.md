# 콘텐츠 규격 적용 상태

2026-12-11. 보고서: `Tools/Reports/CONTENT-SPEC-a4f56f3623cb47feb38e2e6e186e882d/`. Unity 6000.6.12f1, 기존 로컬 Unity MCP 연결 보조 스크립트 사용.

| 항목 | 실제 결과 |
|---|---|
| 사전 백업 | GitHub main의 b766893d2b4b779442ad89a1603bf204d88d6b3f 및 backup-pre-spec-2026-12-11 태그 확인 |
| 컴파일 | 적용 후 compiling=false, scriptCompilationFailed=false |
| 가져오기 | 상품3·유물5·트리6노드. lucky_coin의 icon=coin_0, cue5개 모두 AudioClip 참조 |
| 계산 확인 | 사용자 저장과 무관한 메모리 프로필로 무료 루트→2P 구매→장착 성공, 잔여0P·용량1·normal 시작금115G. 원본 startingGold=100 보존 |
| 입력 오류 확인 | 없는 서브 Sprite와 미지원 event를 사전 읽기 단계에서 거부 |
| 재가져오기 | sourceHash 동일, lucky_coin 아이콘 바인딩 유지 |
| 씬 참조 확인 | MerchantShop을 별도 PreviewScene으로 읽고 닫음. 앱1·Presenter1·바인딩 정상, 누락 스크립트0·직렬화 참조0 |
| 열린 씬 | AudioSynthesisLab 유지, dirty=false. 기존 Play를 종료했고 자동 Play 시작 안 함 |
| 원본 보존 | 초기 백업과 비교해 예정된21개 파일만 수정. 기존 .meta·씬·프리팹·Art/Audio 원본·설정·패키지 수정 없음 |

직렬화 참조 검사는 Unity 6의 objectReferenceEntityIdValue를 사용했다. 검사 스니펫의 구 API 컴파일 오류를 수정 후 다시 확인한 것이며 프로젝트 소스의 컴파일 오류와 구분한다. 전체 Console 초기화/과거 오류 삭제는 하지 않았다.

실행하지 않은 항목: 실제 Play, 시각/청취 확인, 디스크 구매 저장·재시작/이어하기, 전체 테스트·빌드·스냅샷. 저장 성공 후 계승 이벤트 발행과 구독 해제 경로는 코드 확인이며 런타임 실증 완료가 아니다. 자료팩 전체 UI/날씨/배경 통합도 미완료다.

사용자는 NEXT_TASK.md의 짧은 순서로 확인한다. 규격 문서와 연결 세팅은 제공했으며 실제 하루 데모 완성이나 모든 신규 콘텐츠 동작 보장을 의미하지 않는다. 다음 정리/콘텐츠 제작은 별도 단계다.
