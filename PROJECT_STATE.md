# 현재 상태 · 2026-12-12

개인용 Unity Starter Kit 1.0 RC. 실제 게임 코드는 비어 있다. 기존 상점·진행·과거 프로토타입은 복구본에 격리했다. 더 이상 이전 Merchant용 작업 지침과 씬 메뉴를 적용하지 않는다.

진입점은 Assets/Samples/Runtime/StarterDemo.cs, 상태는 Assets/Samples/Domain/Expedition.cs다. StarterDemo, Demo2D, Demo3D가 같은 데이터와 파일을 사용한다. 구매는 Workbench의 독립 예제다. 선택 모듈이나 데모는 게임 초기화에 필수적이지 않다.

현재 판정과 제한은 [검증 기록](Docs/Validation.md)에 있다. 수동 조작 확인 후 안정판 태그 여부를 정한다.
