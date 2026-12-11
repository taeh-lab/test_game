# 코드 구조

진입 씬은 Assets/Merchant/Sandbox/LegacyScenes/MainRoom.unity이다. MainUI 컴포넌트의 기존 GUID를 보존했다.

Core/GameManager는 저장되는 게임 상태와 호환성 검증을 보유한다. 명령 진입점에서 EnhancementManager, MerchantManager, DayManager로 위임한다.
Core/SaveManager는 기존 게임 저장 경로 및 JSON 필드를 그대로 사용한다. FoundationStore는 에디터 Foundation 시험 저장을 담당한다.
Enhancement/EnhancementData는 강화 단계별 비용과 확률, EnhancementManager는 강화 전이, EnhancementUI는 작업대 표시를 담당한다.
Merchant/ArtifactData는 유물과 의뢰 데이터 표, MerchantManager는 구매·의뢰 규칙을 담당한다.
Survival/SurvivalManager는 식량·유지비·보상을 계산하고 Core/DayManager가 다음 날 상태를 만든다.
Inventory/InventoryManager는 Foundation과 생존 계산에서 사용하는 기본 식량 규칙이다.
UI/MainUI는 화면 배치와 입력 연결, UI/ResultUI는 기록·상점·의뢰 패널, UI/SettingsUI는 이어하기 상태 갱신을 담당한다.
현재 IMGUI 뷰는 MainUI partial 클래스를 파일별로 나누어 공유한다. 에디터 Foundation 창은 UI/Editor에 있다.
SettingsUI는 현재 이어하기만 담당하며 한영 설정 화면은 기존 Foundation 창에서 제공한다.

ScriptableObjects/Weapons, ScriptableObjects/Artifacts, Prefabs, Materials, Models는 이후 에셋을 넣을 폴더다.
현재 밸런스 데이터는 EnhancementData와 ArtifactData의 읽기 전용 C# 표로 제공한다.