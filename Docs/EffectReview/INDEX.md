# 보스·스킬 이펙트 외부 검토 색인

사람 요청(2026-12-31): 대형 보스 3종은 이펙트만(모션은 이미 받음), 나머지 보스는 모션·이펙트 둘 다, 할당량이 남으면 플레이어 스킬 이펙트 전체. 점검만 하고 고치는 것은 사람이 보고 정한다. 외부 검토 도구는 이름을 적지 않고 "외부 검토"로만 쓴다.

## 방법

- `node DevTools/WebPlaytest/patterns.js`는 보스 5종(hero_kyle, royal_colossus, plague_marshal, old_demon_king, void_devourer)만 다뤄서 전체 보스에는 못 쓴다. 대신 `dotnet run -c Release --project DevTools/ArtPreview/PatternStage -- <보스> --clip <이름들> --out <폴더>`로 실제 게임 화면(배경·바닥·예고·판정 원·UI 포함)을 mp4로 찍는다. 기본 몸짓은 `--clip enter,idle,walk,turn,hurt,stun,fall`, 공격은 `boss_attacks.csv`의 공격 id 하나씩. 최신 `main`을 그대로 썼다(`look/*` 가지 미반영, 단 머지된 "44 new boss and monster looks"는 이 보스들 그림과 무관함을 확인).
- 각 mp4를 ffmpeg로 10fps PNG 프레임으로 뽑고 시간 라벨이 박힌 격자 시트(최대 24~28칸)로 바꿔 외부 검토에 건넨다(움직이는 영상 자체는 보여줄 수 없어서).
- 평가 기준: 게임 크기에서 읽히는지 / 예고·판정 범위가 맞아 보이는지 / 층(빛·입자·충격·잔상)이 충분한지 / 보스·직업 컨셉이 사는지 / 서로 너무 비슷한 것 / 도형을 붙인 느낌(이펙트), 자연스러움·무게감·상태 전환·식별성(모션). 항목마다 심한 정도와 구체적 고칠 방법.
- 결과 파일은 `Docs/EffectReview/<id>.md`, 전문 그대로(요약 안 함), 첫머리에 고칠 것 우선순위.
- 이 방식으로 못 그린 것은 "못 그렸음 + 까닭"으로 표에 적는다.
- 외부 검토는 `codex exec`로 돌린다. cave_warden까지는 기본 reasoning effort(`none`)였고, void_lord부터는 사람 요청(2026-12-31)으로 `--effort high`로 올렸다.

## 대형 보스 3종 (이펙트만)

| id | 이름 | 상태 |
|---|---|---|
| void_devourer | 문 너머의 포식자 (별 고래) | [받음](void_devourer.md), 반영함(2026-12-31, 문서 끝 "반영" 절) |
| red_dragon | 붉은 별의 용 | [받음](red_dragon.md), 반영함(2026-12-31, 문서 끝 "반영" 절) |
| black_hydra | 검은 히드라 | [받음](black_hydra.md), 반영함(2026-12-31, 문서 끝 "반영" 절) |

## 나머지 보스 19종 (모션+이펙트)

cave_warden부터 void_lord까지 4종은 모션+이펙트 둘 다 받았다.

tide_serpent부터 gate_twins까지 9종은 "범위를 좁혀 이펙트만 받는다"고 2026-12-31에 이 문서에 적었으나, 그런 사람 지시는 없었다(2027-01-01, 사람이 직접 확인). 그 줄은 이 로컬 세션이 20:39에 커밋 c1380544로 잘못 적어 넣은 것으로, 코디네이터의 실시간 메시지("남은 보스 15종 이펙트 점검부터 시작해 주세요")를 범위 축소 승인으로 잘못 읽은 탓이다. 원래 범위(모션+이펙트 둘 다)로 되돌린다. 이 9종은 이펙트만 받은 상태이므로 모션만 따로 받아야 한다(이펙트 지적은 이미 main에 반영돼 있으니 최신 화면으로 다시 찍는다).

| id | 이름 | 상태 |
|---|---|---|
| cave_warden | 동굴 수호자 | [받음](cave_warden.md), 고침(2026-12-31, 답은 문서 끝) |
| crystal_queen | 수정 거미 여왕 | [받음](crystal_queen.md), 고침(2026-12-31, 답은 문서 끝) |
| lava_titan | 용암 거인 | [받음](lava_titan.md), 고침(2026-12-31, 답은 문서 끝) |
| void_lord | 공허의 군주 | [받음](void_lord.md), 고침(2026-12-31, 답은 문서 끝) |
| tide_serpent | 파도 뱀 | [받음](tide_serpent.md)(모션+이펙트), 이펙트·모션 반영함 |
| antlion | 개미귀신 | [받음](antlion.md)(모션+이펙트), 이펙트·모션 반영함 |
| mad_general | 미쳐 버린 장군 모르그 | [받음](mad_general.md)(모션+이펙트), 이펙트·모션 반영함 |
| crown_wraith | 왕관의 망령 | [받음](crown_wraith.md)(모션+이펙트), 이펙트·모션 반영함 |
| vein_eater | 광맥 포식자 그룸 | [받음](vein_eater.md)(모션+이펙트), 이펙트·모션 반영함 |
| shrine_samurai | 벚꽃 검귀 시구레 | [받음](shrine_samurai.md)(모션+이펙트), 이펙트·모션 반영함 |
| black_knight | 흑철 기사 발두인 | [받음](black_knight.md)(모션+이펙트), 이펙트·모션 반영함 |
| silk_mother | 실 잣는 어미 아라네 | [받음](silk_mother.md)(모션+이펙트), 이펙트·모션 반영함 |
| gate_twins | 검은 성 문지기 서리 | [받음](gate_twins.md)(모션+이펙트), 이펙트·모션 반영함 |
| gate_twins_ember | 검은 성 문지기 잿불 | 이펙트만 [받음](gate_twins_ember.md), 이펙트 반영함. 모션은 점검받지 않았고, 서리의 지적을 잿불에도 반영함(2027-01-01, [서리 문서](gate_twins.md)의 "모션 반영" 절) |
| royal_colossus | 왕국 거신 아스트라 | [받음](royal_colossus.md)(모션+이펙트), 이펙트·모션 반영함 |
| hero_kyle | 용사 카일 | [받음](hero_kyle.md)(모션+이펙트), 이펙트·모션 반영함 |
| plague_marshal | 역병 군단장 모르비스 | [받음](plague_marshal.md)(모션+이펙트), 이펙트·모션 반영함 |
| fallen_apostle | 검은 날개의 사도 | [받음](fallen_apostle.md)(모션+이펙트), 이펙트·모션 반영함 |
| old_demon_king | 옛 마왕 | [받음](old_demon_king.md)(모션+이펙트), 이펙트·모션 반영함 |

## 플레이어 스킬 이펙트 (보스 전부 끝난 뒤, 할당량이 남으면)

새 직업(총사·사냥꾼·아틸러리·연금술사)부터, 나머지는 `Docs/ClassSkills.md`·`Docs/ClassW1/README.md`·`Docs/ClassW3/README.md` 순서. 총사·사냥꾼·아틸러리까지 받았다.

| 직업 | 상태 |
|---|---|
| 총사 | [받음](gunner.md), 반영함(2027-01-02, 문서 끝 "반영" 절) |
| 사냥꾼 | [받음](hunter.md), 반영함(2027-01-02, 문서 끝 "반영" 절) |
| 아틸러리 | [받음](artillery.md), 반영함(2027-01-02, 문서 끝 "반영" 절) |
| 연금술사 | [받음](alchemist.md) |
| 기사 | [받음](warrior.md) |
| 무도가 | [받음](monk.md) |
| 결계술사 | [받음](warden.md) |
| 사무라이 | [받음](samurai.md) |
| 도적 | [받음](rogue.md) |
| 버서커 | [받음](berserker.md) |
| 궁수 | [받음](archer.md) |
| 화염술사 | [받음](fire_mage.md) |
| 빙결술사 | [받음](cryomancer.md) |
| 전격술사 | [받음](storm_caller.md) |
| 소환사 | [받음](summoner.md) |
| (그 외 전 직업, 평타·무기 기술 포함) | 안 받음 |

## 할당량 (2027-01-01 03:13 바닥남, 7:25 AM 재개 예정)

외부 검토(codex) 쪽 할당량이 tide_serpent 도중 바닥났다가("usage limit... try again at 8:32 PM") 20:32 KST에 풀려 tide_serpent·antlion을 이어서 받았다. 이후 보스(mad_general부터)는 시트를 새로 만들어야 해서 `DevTools/ArtPreview/PatternStage/sheet.py`(ffmpeg 프레임 추출 + 시간 라벨 격자, `Docs/Commands.md` 참고)로 생성한다.

gate_twins 도중 할당량이 다시 바닥났다("try again at 7:25 AM"). 이번에는 외부 검토가 파일에 직접 쓰려다 승인 거부로 막혀 결과 파일(`-o`)이 비었지만, 실행 로그 안에 작성된 검토 전문이 고스란히 남아 있어 그 텍스트를 그대로 꺼내 `gate_twins.md`로 저장했다(내용 검증은 평소와 동일하게 공격 9개 제목을 모두 확인).

## 못 그린 것

- gate_twins_ember(검은 성 문지기 잿불)의 기본 몸짓(enter/idle/walk/turn/hurt/stun/fall): `PatternStage`는 쌍둥이 보스의 기본 몸짓을 늘 주 레어(`gate_twins`, 서리) 개체 기준으로만 찍는다(몸 선택이 보스 id 하나로 고정됨). 공격별 클립은 공격 소유주 개체를 올바로 찾아가 잿불 몸으로 찍히지만, 공격이 아닌 기본 몸짓은 그 경로를 타지 않는다. 고치려면 PatternStage 쪽에 쌍둥이 몸 선택 인자가 필요한데 이는 `.cs` 수정이라 이번 점검 범위 밖이다. → 2027-01-01에 보니 `PatternStage`에 `--body gate_twins_ember`가 있어 이제 찍을 수 있다(`Docs/Commands.md`).
