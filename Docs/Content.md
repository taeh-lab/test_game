# 콘텐츠 입력 및 표현 교체

데모는 Assets/Samples/Resources/Starter의 UTF-8 CSV를 시작 시 읽는다. CSV 입력은 단순 쉼표 분리 형식이다. 셀 내부 쉼표·인용 부호·줄바꿈과 앞뒤 공백은 허용하지 않는다. 헤더와 ID는 대소문자를 구분한다.

| 입력 | 계약 |
|---|---|
| items.csv | id,name_key,view_key,width,height. id는 고유한 영문 소문자·숫자·밑줄, name_key는 번역 키, view_key는 표현 키, 크기는 양의 정수 |
| labels.csv | key와 언어 코드 열. 첫 언어가 기본값이다. 기본 번역은 필수이며 나머지 빈칸은 기본값으로 대체한다 |
| 데모 제한 | 가방 가로 5, 세로 3. 시작 방향에서 이를 넘으면 oversize다 |

## 코드 수정 없이 아이템 하나 추가하기

items.csv 마지막에 아래 한 행을 추가한다.

```csv
river_stone,item.river_stone,jade,1,1
```

labels.csv 마지막에 아래 한 행을 추가한다.

```csv
item.river_stone,River stone,강돌
```

Play를 다시 시작하고 Next item으로 강돌을 선택해 획득한다. 기존 저장에 등장하는 정의 ID나 크기를 변경하면 이전 파일을 읽지 못할 수 있다. 삭제·변경에는 별도 이관이 필요하다.

## 표시와 소리

StarterDemo.Tint가 amber·jade·cobalt를 색상으로 바꾸며 미등록 값은 호박색이다. 새 외형은 표시 해석기에 추가한다. 2D는 정면 보석과 PolygonCollider2D, 3D는 회전 메시와 MeshCollider다. 두 화면 모두 Collect 명령을 사용한다. 스프라이트·모델을 교체해도 definitionId, instanceId와 논리 칸을 유지한다.

PlayerOptions는 범위별 언어·음량 값을 유지한다. AudioChannels는 서로 다른 BGM·효과음 소스를 받아 Loop와 Play를 제공한다. 예제에는 합성 확인음만 포함했다. 배경음과 풀스크린 적용은 게임에서 명시적으로 호출한다. 번역은 예제 주요 동작과 아이템을 포함한다. 인벤토리 도구막대, 상태 코드 등 개발자 표시 일부는 영문이다.
