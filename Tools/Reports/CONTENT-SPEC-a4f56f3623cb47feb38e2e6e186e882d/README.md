# 콘텐츠 규격 적용 기록

목적: 문서에서 수정 위치를 찾아 유물·수치·게임 단발 음향을 추가할 수 있도록 최소 연결 보완과 매뉴얼 제공. 변경안은 Docs/CONTENT_SPEC_CHANGE_PLAN.md, 문서 시작점은 Docs/CONTENT_GUIDE_INDEX.md다.

의존성: 현재 ShopFoundation/Progression, Unity 6000.6.12f1 및 기존 uGUI/Input System. 새 패키지·외부 코드 다운로드 없음. 제공 ArtTestPacks coin_0와 MerchantAudioPack 음원은 기존 출처 문서를 유지한다. 새 코드의 별도 오픈소스 라이선스 부여나 전체 리소스 권리 감사는 수행하지 않았다. 기존 Progression MIT 고지는 보존한다.

changes.json은 수정21개·추가12개의 전후 SHA-256 기록이다. before/는 기존 수정 전 사본으로 외부 백업에 다시 포함하지 않는다. patch.json과 files/는 추가 가능한 C# 및 meta 2개만 담는다. CSV와 문서는 현행 추가 패치 도구의 허용 형식/경로 밖이므로 changes.json과 실제 프로젝트 파일로 전달한다. 이 patch 단독으로 전체 변경이 적용되지는 않는다. 기존 파일 수정은 승인된 이번 범위에서 수행했으며 도구의 추가 전용 제한을 우회하지 않았다.

verification.json은 실제 컴파일·메모리 구성 계산·바인딩 사전 거부·재가져오기·PreviewScene 참조 결과다. 사용자 저장은 읽거나 변경하지 않았다. Play/청취/저장 재시작/전체 테스트/빌드/스냅샷은 미실행이며 자료팩 전체 UI·반복음·새 행동 효과는 미완료다.

규격 전 상태는 GitHub backup-pre-spec-2026-12-11 태그에 보존한다. 원본 .gitignore와 비Git 상태는 유지했다. 새 리소스의 GUID만 Unity가 생성했고 기존 GUID/씬/프리팹/Art/Audio/설정/패키지는 보존했다.
