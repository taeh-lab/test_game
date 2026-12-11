# THE LAST FORGE Foundation

Unity 메뉴 **Tools → Last Forge → Foundation**을 연다. Play 모드나 씬 전환 없이 동작하는 에디터 전용 창이다.

## 수동 확인

1. 첫 세션의 골드 10, 식량 0, 빈 검 슬롯을 확인한다. 식량이 0이면 사용 버튼이 비활성이다.
2. 식량 두 개를 추가하고 하나를 사용한다. 검을 장착하고 진행을 저장한다.
3. 식량을 다시 추가하고 검을 해제한다. 진행 불러오기를 누르면 식량 1과 연습용 검이 복원된다.
4. English와 골드 표시 옵션을 바꾼다. 창을 닫았다 열어 설정이 유지되는지 확인한다. 진행은 명시적으로 불러온다.
5. 저장 전 불러오기, 저장소 접근 실패, 손상되었거나 지원하지 않는 버전은 창에 오류가 표시된다.

## 교체 지점

Inventory.cs는 Unity 참조 없이 골드와 식량 수량, 단일 검 슬롯 규칙을 관리한다. FoundationStore.cs는 JSON 형식과 파일 입출력을 담당한다. LanguageTable.cs의 동일 키에 한국어와 영어 문구를 둔다. Editor/FoundationWindow.cs는 입력과 표시만 연결하며 이후 게임 화면으로 교체할 수 있다.

## 저장 경계

Application.persistentDataPath 아래 LastForgeFoundationPrototype-v1 전용 폴더에 version 1의 progress.json과 settings.json을 분리한다. 언어 및 표시 설정은 변경 즉시, 진행은 저장 버튼으로 기록한다. 같은 디렉터리의 임시 파일을 플러시한 뒤 이동 또는 교체하며 직전 파일은 .bak으로 남는다. .lock 파일은 동시 기록 방지용이다. 기존 파일 검증에 실패하면 덮어쓰지 않는다. 자동 복구나 버전 마이그레이션은 구현하지 않았다. 검은 한 종류이며 전투·강화·의뢰·생존 규칙은 이 기반의 범위 밖이다.