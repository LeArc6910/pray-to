# 클래스 개편 W2 스킬 문서 (2026-12-02 시작)

`Docs/ClassOverhaul.md` 7절 W2. 사람 결정(2026-12-02): W2·W2b를 차례로, 문서 확인을 기다리지 않고 "문서 그대로 구현"(W1과 같은 방식). 클래스마다 이 폴더에 스킬 문서를 먼저 쓰고 바로 만든다. 틀(12칸, 필살기 칸, 갈림길 5단계, 결정 허용, 필살기 단계, 고유 장치 바이트)은 `Docs/ClassW1/README.md`와 `Docs/ClassW0.md`를 따른다. 이름과 하는 일은 `Docs/ClassSkills.md`.

| 클래스 | 문서 | 역할 | 고유 장치(화면) | 옮겨 오는 지금 스킬 | 상태 |
|---|---|---|---|---|---|
| 도적 | [rogue.md](rogue.md) | 딜(폭발) | 은신 남은 시간(보라 막대), 숨은 몸은 반투명 | 없음(새 클래스) | 됨(2026-12-02) |
| 사무라이 | [samurai.md](samurai.md) | 딜(근접 단일) | 납도 0~5(벚꽃 점 5) | 없음(새 클래스) | 됨(2026-12-02) |
| 네크로맨서 | [necromancer.md](necromancer.md) | 딜·소환(시체) | 영혼 0~10(옅은 초록 점 10) | 없음(새 클래스) | 됨(2026-12-02) |
| 드루이드 | - | | | | 다음 세션 |

## 진행

- 2026-12-02: 도적·사무라이 묶음 시작(순서 도적 → 사무라이).
- 2026-12-02: 도적 구현(규칙·시험 13·통신 0.143.0·화면 반투명 보라·보라 은신 막대·Playtest `scene rogue`·웹 점검 `rogue`). 아이콘·효과·소리는 자리 것.
- 2026-12-02: 도적 웹 점검에서 연막탄이 붙어 치던 슬라임을 못 막은 것을 고침(쫓기·숨 고르기·쉬기 모두 표적을 잃음). 점검 스크립트는 그림자 걸음 뒤 몸을 돌려 암습을 겨눈다.
- 2026-12-02: 사무라이 구현(규칙·시험 11·통신 0.144.0·벚꽃 점 다섯·Playtest `scene samuraiclass`·웹 점검 `samuraiclass`). 아이콘·효과·소리는 자리 것.
- 2026-12-02: 사무라이 웹 점검 `samuraiclass` 통과(pc·phone-small). 도적 연막탄은 덮치던(`Charge`) 슬라임을 놓쳐 다시 고침(0.145.0, 가만히 있지 않던 몬스터 모두). 0.146.0: 눈 가림 범위를 친 범위(도적 몸 포함)와 맞춤. 웹 점검은 연기 안에 있던 몬스터마다 가려졌는지 본다(`monstersNear`). 도적 웹 점검 `rogue` 통과 20·실패 0(pc·phone-small, 6846089).
- 2026-12-02: 네크로맨서 구현(규칙·시험 16·통신 0.147.0·영혼 점 열·Playtest `scene necromancer`·웹 점검 `necromancer`). 아이콘·효과·소리는 자리 것.
- 다음: 드루이드. 틀은 도적·사무라이와 같다(`World.<클래스>.cs`, `PerformX`를 `World.Skills.cs`에 걸기, 시험, `SkillFx.<클래스>.cs` 빌림 표, Playtest 장면, sweep 구역).

## 남은 것

- 그림·소리(Fable): 새 스킬의 아이콘은 자리 그림, 효과는 비슷한 스킬 것을 빌려 쓴다. 빌린 목록은 각 문서의 구현 상태 절.
  - 도적: 아이콘 13·효과 13(`SkillFx.Rogue.cs` `Borrowed`)·소리 13 모두 자리 것, 연기 장판 바닥 그림 없음, 숨은 몸의 무기·이름표는 반투명이 아니다
  - 사무라이: 아이콘 13(`BlossomRamp`)·효과 13(`SkillFx.Samurai.cs` `SamuraiBorrowed`)·소리 13 모두 자리 것, 일섬·천본앵 컷신 없음
  - 네크로맨서: 아이콘 13(`SoulRamp`)·효과 13(`SkillFx.Necromancer.cs` `NecromancerBorrowed`)·소리 13 모두 자리 것. 시체 그림 없음(호스트만 안다), 해골·해골 마법사·군단 해골은 정령 몸을 뼈 빛(`CreatureArt.BoneWhite`)으로 칠해 쓴다, 영혼이 날아드는 효과 없음

### 네크로맨서 빌림 대조표

| 스킬 | 효과를 빌린 스킬 | 아이콘(자리) | 소리(자리) |
|---|---|---|---|
| soul_bolt 영혼 화살 | holy_bolt | 초록 화살 | 숨소리+뼈 딸깍(높이 0) |
| soul_drink 영혼 흡수 | heal | 잔 | 〃(높이 1) |
| raise_skeleton 해골 일으키기 | guardian | 해골 | 〃(2) |
| bone_prison 뼈 감옥 | thunderclap | 창살 | 〃(3) |
| curse 저주 | frost_ring | 눈 | 〃(4) |
| corpse_explosion 시체 폭발 | spirit_blast | 터짐 | 〃(5) |
| bone_armor 뼈 갑옷 | holy_shield | 갈비 방패 | 〃(6) |
| life_drain 생명 흡수 | blood_slash | 줄과 핏방울 | 〃(7) |
| skeleton_mage 해골 마법사 | phantom_call | 고깔 해골 | 〃(8) |
| plague 역병 | holy_nova | 방울 | 〃(9) |
| lord_of_dead 망자의 왕 | frenzy | 왕관 해골 | 〃(10) |
| army_of_dead 망자의 군단 | spirit_legion | 해골 셋 | 〃(11) |
| soul_harvest 영혼 수확 | blizzard | 낫 | 〃(12) |
