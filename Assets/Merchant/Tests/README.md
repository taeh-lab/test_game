# 테스트 영역
기존 SetupSmoke를 이 폴더로 이동했다. 실제 테스트는 SetupSmoke/Tests/Editor와 PlayMode, 테스트 런타임은 SetupSmoke/Runtime에 있다. 기존 asmdef 이름과 참조를 보존했다.

이동 후 관련 EditMode 10개·PlayMode 5개 통과. ScenePersistenceTests는 기존 시험 씬을 저장하는 테스트이므로 이번 이동 검증에서 제외했다. ItemInteraction/Editor에 상태 규칙 11개, ItemInteraction/PlayMode에 새 입력·드래그·조사·이미지 교체 등 6개 테스트를 추가했고 모두 통과했다. 전체 테스트·독립 실행 빌드는 미검증이다.
