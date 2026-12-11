# 유물/계승 특성 추가 매뉴얼 — 현재 지원 범위

2026-12-11. 데이터만 추가하는 경로와 아직 없는 이미지 연결 경로를 구분한다. 아래 예시는 설명용이며 실제 CSV/파일을 변경하지 않았다. 기본 규칙은 CONTENT_GUIDE_INDEX.md를 따른다.

## 1. 전달받을 것

ID `lucky_coin`, 표시 이름, 설명, 아이콘 PNG와 Sprite 이름/단일 이미지 여부, 효과 `시작금+15`, 구매 비용2P, 장착 용량1, 최대 레벨1, 선행 노드 `legacy_root`. 파일은 신규 경로 `Assets/Merchant/Art/Relics/lucky_coin.png`를 제안한다(아직 생성되지 않음).

기존 지원 stat: starting_gold/living_cost/owned_capacity/buy_price/sell_price는 modifiers.csv, tool_zoom은 effects.csv. 무료 감정 횟수·새 손님 출현 같은 행동은 별도 구현이 필요하다.

## 2. 규칙 데이터 추가

경로: `Assets/Merchant/Data/Shop/Sheets/`. 기존 헤더를 보존하고 아래 행을 추가하는 변경안을 만든다.

relics.csv (`id,name,cost`):
```csv
lucky_coin,LUCKY COIN,2
```

progression.csv (`id,name,description,relic,prerequisites,max_level,cost,capacity,x,y`):
```csv
lucky_coin,LUCKY COIN,Start with 15 extra gold when equipped.,lucky_coin,legacy_root,1,2,1,2,-1
```

modifiers.csv (`id,source,stat,operation,value`):
```csv
coin_start,relic.lucky_coin,starting_gold,flat,15
```

progression.cost는 트리의 실제 구매 비용이며 다음 레벨 비용은 cost×(현재 레벨+1)이다. relics.cost는 기존 호환 목록의 값이다. 혼동 방지를 위해 첫 비용을 맞춘다. 장착 중인 유물만 새 런 source에 들어간다.

돋보기 효과라면 modifiers 행 대신 effects.csv에 다음 형태를 사용한다:
```csv
coin_lens,relic.lucky_coin,tool_zoom,multiply,1.1,lens,,appraise,unique,1,run
```
위 두 예시는 서로 다른 효과 선택지다. 의도 없이 둘 다 넣지 않는다. max_level을 늘리면 기존 수치 연산이 레벨 수만큼 적용된다. flat/percent는 합산, multiply는 반복 곱이며 최종 정책을 따른다.

## 3. 가져오기와 화면 확인

Unity `Tools > Merchant > Foundation > Import CSV`를 사용한다. 중복 ID·없는 참조·순환·범위 오류를 해결한 뒤 새 런에서 확인한다. 생성 자산을 직접 고치지 않는다.

트리 위치는 `Data/Shop/Generated/ProgressionLayout.asset`에서 조정한다. x/y는 새 노드의 초기 위치이고 재가져오기가 기존 Layout 위치를 덮어쓰지 않는다. 화면을 닫고 다시 열어 배치를 갱신한다.

**현재는 이 단계로 이름·설명·비용·선행 조건·장착·수치 효과가 추가되지만 새 아이콘은 자동 연결되지 않는다.** ProgressionAssets.Sync가 node.icon을 설정하지 않으며 progression.csv/relics.csv에도 이미지 열이 없다. Generated/ProgressionTree를 수동 편집하는 우회 방법은 재가져오기 때 사라지므로 사용하지 않는다.

## 4. 이미지 연결 보완안 — 미구현

별도 리소스 바인딩에서 relic ID→Sprite 경로+sprite 이름을 연결하고 Sync가 node.icon으로 반영하도록 보완해야 한다. 한 이미지의 Sprite가 여러 개면 명시한 이름을 사용하며, 전체 이미지를 원하는데 분할돼 있으면 원본을 유지한 새 리소스로 구성한다. 기존 .meta/서브 Sprite ID를 무작정 바꾸지 않는다.

보완 전에는 '디자인까지 가져오면 문서만으로 추가 완료'라고 보고하지 않는다. 새 이미지를 요구하는 작업은 이 연결 보완을 선행 항목으로 표시한다.

## 5. 확인·저장·유지

- 포인트 부족/선행 조건/최대 레벨/용량 제한을 확인하고 구매와 장착을 구분한다. 새 포인트를 임의 지급하지 않는다.
- 이 예제만 장착한 일반 새 런의 시작금은 기본100+15=115G다. 다른 장착/난이도/레벨이 있으면 계산 내역을 기준으로 본다.
- 기존 런은 저장된 정의·source·레벨을 유지한다. 새 유물을 추가했다고 진행 중 런에 소급 적용하지 않는다.
- ID를 바꾸지 않으며, 보유/장착/레벨 기록을 초기화하지 않는다. 저장 파일 직접 편집은 추가 절차에 포함하지 않는다.
- 실제 이미지 표시, 효과, 새 런/이어하기를 확인한 뒤 파일·해시·검증 상태를 기록한다. 이 문서 예제는 아직 적용/Play 검증되지 않았다.
