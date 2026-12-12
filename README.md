# Unity Starter Kit · 1.0 RC

Unity 6000.6.12f1 · URP 17.6.0 2D · Input System 1.20.1 · uGUI 2.6.0

첫 씬은 [StarterDemo](Assets/Samples/StarterDemo.unity)다. 카메라의 StarterDemo가 Play 시작 시 UI와 보석을 생성한다. 편집 화면에 카메라와 조명만 있는 것은 정상이다.

## 3분 확인

1. Play 후 보석 또는 Collect를 두 번 누른다. 같은 종류의 두 물건을 선택하면 하단 ID가 다르다. 가방 안에서 드래그하고 고정·정렬·되돌리기를 확인한다.
2. Claim once를 두 번 누르면 두 번째는 claimed다. X로 가방을 닫고 Inventory로 다시 열어도 물건이 남는다.
3. Boost → Pause → Save 후 3D를 누른다. 새 씬은 마지막 저장을 자동으로 불러온다. 회전하는 보석을 클릭해 추가하고 칸을 옮긴 뒤 Save → 2D로 돌아가 위치와 ID를 확인한다. 화면 전환은 저장하지 않은 변경을 버린다.
4. 언어와 음량을 바꾸고 다시 실행한다. Workbench의 코인 버튼은 별도 구매 예제로 12에서 3씩 줄며 0에서 추가 구매가 거절된다. 이 잔액은 저장하지 않는다.
5. 백업 복구는 두 번째 저장부터 가능하다. Recover backup 후 Load로 이전 저장을 읽는다. 실제 게임 저장과 공유하지 않는다.

## 개발 시작

복제본에서 [폴더와 계약](CONTRACTS.md), [콘텐츠 입력](Docs/Content.md), [검증 기록](Docs/Validation.md), [환경과 권리](Docs/Distribution.md)를 확인한다. 게임 구현은 Assets/Game에 추가한다. 빌드 시작 씬과 제품 식별자, 저장 경로를 게임별로 정한다. 데모를 제외할 때는 [의존 관계](Docs/Architecture.md)를 먼저 확인한다.
