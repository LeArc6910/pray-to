# 일반 몬스터의 경고 표시

2026-11-29 사람 요청: 일반 몬스터의 공격까지 범위 표시(워닝 사인)가 너무 많다. 몸짓으로만 전조를 보이고, 보스를 뺀 몬스터는 **아주 큰 공격**만 범위를 보인다. 예: 슬라임은 멀리서 뛰어올라 플레이어 자리로 내려찍는 공격만 표시를 남긴다.

## 무엇이 바뀌었나

- `monster_attacks.csv`의 `warn`: 비우면 **범위 표시 없음**(몸짓만), `mark`는 바닥에 범위, `strong`은 범위와 경고 표지(전과 같다). 전에는 빈칸이 범위 표시였다
- 범위 표시 없음: 바닥 그림, 부채 사격의 조준선, 한 발짜리 탄의 조준선, 착지 그림자, 점멸이 나올 자리의 고리를 그리지 않는다. 던진 것이 날아가는 모습과 떨어지는 덩어리, 점멸이 나올 자리의 연기 한 줌은 보인다(움직임이고, 점멸 중에는 몸이 없어서)
- 몸짓: 원래 있던 것(그림의 웅크린 자세와 화난 눈, 예고 색 빛, 예고 조각, 소리)에 더해, 범위를 안 보이는 공격은 예고 동안 몸이 낮아지고 바라보는 반대쪽으로 2픽셀까지 물러난다(`WorldView.WindBack`). 도약은 원래의 웅크렸다 뛰기(`Hop`), 점멸은 원래의 흩어지기
- 게임 규칙은 그대로: 호스트는 장판을 똑같이 놓고 같은 때 같은 피해로 터진다. 통신으로 가는 장판에 경고 단계만 `Hidden`으로 붙는다. 봇·시뮬레이션 결과가 같다(`--hour 60 1..8`, `--hits` 바뀌기 전과 같은 출력)
- 그대로 둔 것: 보스의 경고(`boss_attacks.csv`), 정예 우두머리의 큰 공격(`strong`, `World.WarningOf`), **보스가 부른 몬스터**(`Enemy.FromBoss`: 빈칸이어도 전처럼 범위를 보인다. 통신은 `World.EliteField`의 `EliteFromBossBit`). 정예·몬스터가 부른 졸개는 보통 몬스터처럼 바뀐다

## 기준 (`MonsterWarningTests.Big`이 시트와 맞는지 본다)

아래 중 하나면 `mark`, 아니면 빈칸. 애매하면 빈칸(사람 요청: 보수적으로 끈다).

| 모양 | 범위를 보이는 때 | 왜 |
|---|---|---|
| `leap`, `burrow`, `ambush` | 반지름 0.9 이상 | 멀리서·땅속에서 플레이어 자리로 떨어진다. 몸이 그 자리에 없어 몸짓만으로 어디인지 알 수 없다(슬라임 덮치기) |
| `slam`, `nova`, `pull` | 반지름 2 이상 | 걸어서 빠져나가야 할 만큼 넓다 |
| `beam`, `charge`, `push` | 길이 7 이상 | 화면 절반을 긋는다 |
| `explode` | 피해 150% 이상 | 한 방에 크게 깎인다 |
| `mine` | 늘 | 표시가 곧 덫이다(보이지 않는 덫은 규칙이 바뀌는 셈) |

그 밖(물기·베기·찌르기·짧은 돌진·급강하·부채·튕기는 탄·돌아오는 탄·물결·던지기·고드름 비·점멸·치유·버프·부르기)은 범위를 보이지 않는다. 던지기(`lob`)는 여러 발이어도 날아오는 것이 보여 빈칸이다.

## 범위를 보이는 공격 (전체 140개 중 45개: `mark` 38, `strong` 7)

| 몬스터 | 공격 | 모양 | 까닭 |
|---|---|---|---|
| slime, ice_slime, mud_slime, star_slime | 덮치기 | leap 0.9~1.1 | 멀리서 내려찍기(사람 예) |
| big_slime | 큰 덮치기 | leap 1.4 | 〃 |
| magma_slime, forge_slime | 분출(forge는 두 번째 분출도) | leap 1.4~1.6 | 〃 |
| crystal_mimic, void_shard | 덮치기 | leap 0.9~1.0 | 〃 |
| void_splitter | 덮치기 | leap 1.2 | 〃 |
| slime_mother | 몸 던지기 | leap 2.0 | `strong` 그대로 |
| lake_crab, great_crab | 진흙·물속 파고들기 | burrow 1.2~1.5 | 땅속에서 솟는다 |
| sand_worm, great_worm | 발밑 물기, 솟구치기 | burrow 1.1~1.6 | 〃 |
| sand_scorpion | 매복 | ambush 1.2 | 〃 |
| frost_wisp, frost_lord | 서리 고리(바깥 고리도) | nova 2.2~2.5 | 넓다 |
| slime_king | 땅 울리기, 슬라임 물결 | slam 2, nova 2.5 | 〃 |
| mycelium_mother | 균사 꽃 | nova 2.4 | 〃 |
| tide_chief | 물살 고리 | nova 2.0 | 〃 |
| gate_warden | 공허 고리 / 끌어당기기 | nova 2.0 / pull 2.6 | 고리 `mark`, 끌기 `strong` |
| frost_mammoth | 발 구르기 / 짓밟으며 돌진 | slam 2.0 / charge 7 | 발 구르기 `mark`, 돌진 `strong` |
| temple_guardian | 주먹 내리치기 / 눈빛 | slam 2.2 / beam 8 | 주먹 `mark`, 눈빛 `strong` |
| geode_golem | 결정 내려찍기 / 프리즘 광선 | slam 2.2 / beam 9 | 내려찍기 `mark`, 광선 `strong` |
| moss_turtle | 등껍질 내리찍기, 해일 | slam 2.2, push 8 | 넓다·길다 |
| forge_keeper | 망치, 쇳물 줄기 | slam 2.2, beam 8 | `strong` 그대로 |
| void_wisp | 중력 우물 | pull 2.5 | 넓고 끈다 |
| crystal_wisp, prism_wisp | 빛줄기 | beam 7 | 길다 |
| void_eye | 공허의 시선 | beam 9 | 〃 |
| big_beetle | 들이받기 | charge 7 | 〃 |
| fire_bat, bomb_scarab, puffball | 자폭, 굴러와 터지기, 터지기 | explode 160~180% | 한 방이 크다 |
| demon_caster | 룬 덫 | mine | 표시가 덫 |

범위를 끈 공격(95개)의 예: 슬라임·쥐·공허 티끌의 물기, 가시 버섯의 포자 주머니·가시 부채, 딱정벌레들의 돌진, 박쥐들의 급강하, 버섯 병정의 포자 강타, 마족 병사의 창, 마족 주술사의 불 벽, 전갈의 집게·독침, 심연·그림자 추적자의 베기·그림자 걸음, 물살 정령의 물결, 수정 사수의 튕기는 가시, 공허 정령의 돌아오는 구슬. 전체는 시트에서 `warn`이 빈 줄이다.

## 사람에게 남은 것

- 보스가 부른 몬스터를 전처럼 둔 것이 맞는지(사람 요청에서 애매하다고 남김)
- 손맛: 몸짓만으로 피할 수 있는지(특히 마족 병사의 창, 딱정벌레 돌진, 가시 버섯의 포자 주머니). 어렵다면 그 줄의 `warn`을 `mark`로 바꾸면 된다
- 그림: 몸이 물러나는 몸짓은 코드로 그린 변형이다. 종마다 전조 프레임을 따로 그리려면 Fable 그림 작업(`LOCAL_TASKS.md`에 적지 않음, 필요하면 `Docs/NextTasks.md`)
