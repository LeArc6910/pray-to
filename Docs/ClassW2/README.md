# 클래스 개편 W2 스킬 문서 (2026-12-02 시작)

`Docs/ClassOverhaul.md` 7절 W2. 사람 결정(2026-12-02): W2·W2b를 차례로, 문서 확인을 기다리지 않고 "문서 그대로 구현"(W1과 같은 방식). 클래스마다 이 폴더에 스킬 문서를 먼저 쓰고 바로 만든다. 틀(12칸, 필살기 칸, 갈림길 5단계, 결정 허용, 필살기 단계, 고유 장치 바이트)은 `Docs/ClassW1/README.md`와 `Docs/ClassW0.md`를 따른다. 이름과 하는 일은 `Docs/ClassSkills.md`.

| 클래스 | 문서 | 역할 | 고유 장치(화면) | 옮겨 오는 지금 스킬 | 상태 |
|---|---|---|---|---|---|
| 도적 | [rogue.md](rogue.md) | 딜(폭발) | 은신 남은 시간(보라 막대), 숨은 몸은 반투명 | 없음(새 클래스) | 됨(2026-12-02) |
| 사무라이 | [samurai.md](samurai.md) | 딜(근접 단일) | 납도 0~5(벚꽃 점 5) | 없음(새 클래스) | 됨(2026-12-02) |
| 네크로맨서 | [necromancer.md](necromancer.md) | 딜·소환(시체) | 영혼 0~10(옅은 초록 점 10) | 없음(새 클래스) | 됨(2026-12-02) |
| 드루이드 | [druid.md](druid.md) | 지원(약)·변신 | 형태(사람·늑대·곰·나무 정령·용, 초록 칸 넷과 이름, 몸 빛깔) | 없음(새 클래스) | 됨(2026-12-02) |
| 무도가 | [monk.md](monk.md) | 탱(회피) | 기 0~10(주황 점 열, 5부터 밝음) | 없음(새 클래스), 새 무기 건틀릿 | 됨(2026-12-02) |
| 결계술사 | [warden.md](warden.md) | 탱(마법, 결계) | 결계 내구 0~100(하늘색 막대, 결계 수 점은 아직) | 없음(새 클래스) | 됨(2026-12-02) |
| 음유시인 | [bard.md](bard.md) | 지원(버프·약화) | 박자 0~4(연보라 점 넷, 박자 순간 어두운 점이 밝아짐) | 없음(새 클래스), 새 무기 류트 | 됨(2026-12-03) |
| 시간술사 | [chronomancer.md](chronomancer.md) | 지원(시간) | 시간 모래 0~100(호박빛 막대, 15 아래 흐림) | 없음(새 클래스), 무기 오브 | 됨(2026-12-03) |

## 진행

- 2026-12-02: 도적·사무라이 묶음 시작(순서 도적 → 사무라이).
- 2026-12-02: 도적 구현(규칙·시험 13·통신 0.143.0·화면 반투명 보라·보라 은신 막대·Playtest `scene rogue`·웹 점검 `rogue`). 아이콘·효과·소리는 자리 것.
- 2026-12-02: 도적 웹 점검에서 연막탄이 붙어 치던 슬라임을 못 막은 것을 고침(쫓기·숨 고르기·쉬기 모두 표적을 잃음). 점검 스크립트는 그림자 걸음 뒤 몸을 돌려 암습을 겨눈다.
- 2026-12-02: 사무라이 구현(규칙·시험 11·통신 0.144.0·벚꽃 점 다섯·Playtest `scene samuraiclass`·웹 점검 `samuraiclass`). 아이콘·효과·소리는 자리 것.
- 2026-12-02: 사무라이 웹 점검 `samuraiclass` 통과(pc·phone-small). 도적 연막탄은 덮치던(`Charge`) 슬라임을 놓쳐 다시 고침(0.145.0, 가만히 있지 않던 몬스터 모두). 0.146.0: 눈 가림 범위를 친 범위(도적 몸 포함)와 맞춤. 웹 점검은 연기 안에 있던 몬스터마다 가려졌는지 본다(`monstersNear`). 도적 웹 점검 `rogue` 통과 20·실패 0(pc·phone-small, 6846089).
- 2026-12-02: 네크로맨서 구현(규칙·시험 16·통신 0.147.0·영혼 점 열·Playtest `scene necromancer`·웹 점검 `necromancer`). 아이콘·효과·소리는 자리 것.
- 2026-12-02: 드루이드 구현(규칙·시험 12·통신 0.148.0, 형태가 칸을 바꿈(`KitMessage`에 사람 칸 순서 `HomeOrder`), 형태 칸·이름·몸 빛깔, Playtest `scene druid`, 웹 점검 `druid`). 아이콘·효과·소리는 자리 것이다.
- 2026-12-02: 웹 점검 `necromancer` 통과 20·실패 0(f7a91e84 이후 배포), `druid` 통과 16·실패 0(dd047e69, pc·phone-small). 형태 칸·이름·몸 빛깔이 사진에 보인다. 곰·나무 정령·용 빛깔은 잘 보이고, 늑대의 푸른 잿빛은 옅어 사람 몸과 거의 같다(몸 그림이 생기면 풀린다).
- W2 묶음 2(네크로맨서·드루이드) 끝. 다음은 W2b(`Docs/ClassOverhaul.md` 7절).
- 2026-12-02: W2b 묶음 1(무도가 → 결계술사) 시작. 무도가 구현(규칙·시험 14·통신 0.149.0, 새 무기 건틀릿과 무기 기술 질풍 연타, 기 점 열, Playtest `scene monk`, 웹 점검 `monk`). 아이콘·효과·소리·건틀릿 동작은 자리 것이다.
- 2026-12-02: 웹 점검 `monk` 통과 12·실패 0(77b4286d 배포, pc·phone-small). 기 점 열(주황), 건틀릿 기술 칸의 대기, 자리 아이콘이 사진에 보인다. 질풍 연타 효과는 사진 한 장으로는 잘 안 보인다(자리 효과).
- 2026-12-02: 결계술사 문서(`warden.md`: 스킬 12·갈림길·필살기 둘·결계 내구·결계가 동료·몬스터·보스에 하는 일·보스 땅 장판과 겹칠 때) 씀. **이어 할 것(인수인계)**: 컨텍스트 한도로 구현은 새 세션에서 한다. `warden.md` 끝의 "구현 순서" 1~5를 그대로 따른다(무도가 커밋 77b4286d가 시트·장치·시험·자리 그림·Playtest·웹 점검의 본보기). 통신은 푸시 때 최신(지금 0.149.0)에서 올린다.
- 2026-12-02: 결계술사 구현(규칙·시험 11·통신 0.150.0, 스냅숏에 결계 목록 `Wards`, 벽이 몸·투사체를 막고 반사막이 되돌림, 땅 장판은 성역 무적만 막음, 하늘색 내구 막대, 결계 자리 그림(벽 막대·진 원·인 고리), Playtest `scene warden`, 웹 점검 `wardenclass`). 아이콘·효과·소리·결계 그림은 자리 것이다. 다음은 음유시인·시간술사(다음 세션).
- 2026-12-03: 결계술사 웹 점검 `--only wardenclass`(ef5df67) 통과 22·실패 0(pc·phone-small). 사진으로 벽 막대·인 고리·봉인 진·성역 금빛·천라지망 보랏빛이 보이는 것과, 바닥을 비운 장면에서 수정 가시 버섯의 가시가 벽에 막히는 것을 확인했다. 장면은 동쪽 8칸까지 5칸 폭을 바닥으로 비운다(지도 바위 턱 위의 버섯이 쏘지 않던 탓). 던지는(lob) 공격은 벽을 넘는다(의도).

- 2026-12-03: W2b 묶음 2(음유시인 → 시간술사) 시작. 음유시인 구현(규칙·시험 11·통신 0.151.0, 새 무기 류트와 무기 기술 공명, 노래 켜고 끄기·박자 배율·불협화음·자장가·메아리·발라드·대합창·진혼곡, 연보라 박자 점, Playtest `scene bard`, 웹 점검 `bardclass`). 아이콘·효과·소리·류트 그림은 자리 것이다.
- 2026-12-03: 음유시인 웹 점검 `--only bardclass`(07f93f2) 통과 14·실패 0(pc·phone-small). 박자 점(연보라), 노래 켬 표시, 진혼곡 둘레 7칸 고리와 피해 숫자가 사진에 보인다. 효과는 빌린 것이라 노래마다 구별은 잘 안 된다(자리 효과).
- 2026-12-03: 시간술사 구현(규칙·시험 19·통신 0.152.0, 모래 차오름·스킬별 모래값, 호스트만 아는 10초 기억(저장 안 함, 시간술사가 있을 때만), 시간 느려짐(`SkipsTick`)·받는 피해 증가, 감속장·가속장, 잔상 재타격, 예지 회피, 되감기·회귀, 호박빛 모래 막대, Playtest `scene chrono`, 웹 점검 `chronoclass`). 아이콘·효과·소리는 자리 것이다. W2b 묶음 2 끝. 웹 점검 `--only chronoclass`(d307bcc1): 12 통과·실패 0, 사진 확인(모래 막대·휴대폰 세로 배치·시간 정지 이름표 정상, 장판 바닥 그림은 남은 것).

## 남은 것

- 그림·소리(Fable): 새 스킬의 아이콘은 자리 그림, 효과는 비슷한 스킬 것을 빌려 쓴다. 빌린 목록은 각 문서의 구현 상태 절.
  - 도적: 아이콘 13은 제 그림(2026-12-03)·효과 13(`SkillFx.Rogue.cs` `Borrowed`)·소리 13은 자리 것, 연기 장판 바닥 그림 없음, 숨은 몸의 무기·이름표는 반투명이 아니다
  - 사무라이: 아이콘 13은 제 그림(2026-12-03)·효과 13(`SkillFx.Samurai.cs` `SamuraiBorrowed`)·소리 13은 자리 것, 일섬·천본앵 컷신 없음
  - 네크로맨서: 아이콘 13은 제 그림(2026-12-03)·효과 13(`SkillFx.Necromancer.cs` `NecromancerBorrowed`)·소리 13은 자리 것. 시체 그림 없음(호스트만 안다), 해골·해골 마법사·군단 해골은 정령 몸을 뼈 빛(`CreatureArt.BoneWhite`)으로 칠해 쓴다, 영혼이 날아드는 효과 없음
  - 드루이드: 아이콘 13은 제 그림(2026-12-03)·효과 13(`SkillFx.Druid.cs` `DruidBorrowed`)·소리 13은 자리 것. 늑대·곰·나무 정령·용 몸 그림이 없어 사람 몸에 빛깔만 입힌다(`WorldView.FormLook`: 늑대 푸른 잿빛, 곰 갈색, 나무 정령 초록, 용 붉음). 변신 소리와 무리 사냥 늑대의 제 몸도 없다(늑대는 마수 몸에 `CreatureArt.BeastBrown`).
  - 드루이드 타협(코드): 변신 중 스킬을 배우거나 칸을 바꾸면 사람으로 돌아온다. 형태가 바뀌면 클라이언트는 칸의 재사용 대기 표시를 처음부터 다시 받는다(호스트 값은 그대로).
  - 무도가: 아이콘 13(`KiRamp`)·효과 13(`SkillFx.Monk.cs` `MonkBorrowed`)·소리 13 모두 자리 것. 건틀릿 제 동작이 없어 단검 동작을 빌린다(`HeroArt.StyleOf`). 건틀릿 무기·아이템 그림과 질풍 연타 효과는 자리 그림. 회피 순간(흘려보내기·무영보) 잔상 효과 없음.
  - 결계술사: 아이콘 13(`WardRamp`)·효과 13(`SkillFx.Warden.cs` `WardenBorrowed`)·소리 13 모두 자리 것. 결계 그림은 매끈한 도형(`WorldView.Wards.cs`: 벽은 하늘색 막대와 흰 심, 진은 원과 테, 인은 발밑 고리, 성역 금빛, 천라지망 보랏빛)이다. 결계 수 점, 결계가 깨지는 조각 효과, 인 받은 몸 빛이 없다.
  - 음유시인: 아이콘 13(`SongRamp`)·효과 13(`SkillFx.Bard.cs` `BardBorrowed`)·소리 13(뜯는 현) 모두 자리 것. 류트 제 동작이 없어 지팡이 동작을 빌린다(`HeroArt.MotionOf`). 류트 무기·아이템 그림과 공명 효과(신성 폭발 빌림)는 자리 그림. 노래가 켜진 동안 머리 위 음표·둘레 물결, 박자 맞춘 순간의 반짝임 효과, 잠든 몬스터 표시(Zz)가 없다.
  - 시간술사: 아이콘 13(`SandRamp`)·효과 13(`SkillFx.Chrono.cs` `ChronoBorrowed`)·소리 13(째깍·모래 한숨) 모두 자리 것. 감속장·가속장의 바닥 그림, 느려진 몬스터 표시, 잔상 그림자, 예지 표시, 되감기·시간 도약의 지나온 길, 시간 정지의 화면 빛이 없다.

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

### 드루이드 빌림 대조표

| 스킬 | 효과를 빌린 스킬 | 아이콘(자리) | 소리(자리) |
|---|---|---|---|
| thorn_vine 가시 덩굴 | ice_field | 가시 줄기 | 잎 바스락+나무 두드림(높이 0) |
| wolf_form 늑대 변신 | berserk_whirl | 늑대 머리 | 〃(1) |
| bear_form 곰 변신 | taunt | 곰 머리 | 〃(2) |
| regrowth_rain 재생의 비 | life_spring | 구름과 빗방울 | 〃(3) |
| claw 할퀴기 | counter_strike | 잎 초록 자리 그림 | 〃(4) |
| maul 내려찍기 | ground_slam | 잎 초록 자리 그림 | 〃(5) |
| entangling_roots 얽매는 뿌리 | rime_ring | 잎 초록 자리 그림 | 〃(6) |
| pack_howl 무리의 울음 | war_cry | 잎 초록 자리 그림 | 〃(7) |
| pack_hunt 무리 사냥 | beast_call | 잎 초록 자리 그림 | 〃(8) |
| thick_hide 두꺼운 가죽 | iron_skin | 잎 초록 자리 그림 | 〃(9) |
| nature_wrath 자연의 분노 | thunderfall | 잎 초록 자리 그림 | 〃(10) |
| ancient_treant 고대 나무 정령 | bulwark | 잎 초록 자리 그림 | 〃(11) |
| dragon_awakening 용의 각성 | phoenix_descent | 잎 초록 자리 그림 | 〃(12) |

### 무도가 빌림 대조표

| 스킬 | 효과를 빌린 스킬 | 아이콘(자리) | 소리(자리) |
|---|---|---|---|
| flurry_fist 연환권 | counter_strike | 주먹 셋 | 둔탁한 타격+숨(높이 0) |
| deflect 흘려보내기 | iron_skin | 비낀 손 | 〃(1) |
| beckon 도발의 손짓 | taunt | 손짓 | 〃(2) |
| afterimage_step 잔영 걸음 | charge | 잔상 셋 | 〃(3) |
| redirect 받아넘기기 | frenzy | 굽은 화살 | 〃(4) |
| iron_mountain 철산고 | leap_strike | 어깨 | 〃(5) |
| whirlwind_kick 선풍각 | berserk_whirl | 고리 | 〃(6) |
| collapse_fist 붕권 | crush | 큰 주먹 | 〃(7) |
| ki_wave 기공파 | power_shot | 기 줄기 | 〃(8) |
| flow_stance 연격 자세 | war_cry | 물결 | 〃(9) |
| ki_burst 기 폭발 | ground_slam | 터짐 | 〃(10) |
| hundred_fists 백열권 | blade_storm | 주먹 여럿 | 〃(11) |
| shadowless_step 무영보 | thunderclap | 그림자 발 | 〃(12) |

### 결계술사 빌림 대조표

| 스킬 | 효과를 빌린 스킬 | 아이콘(자리) | 소리(자리) |
|---|---|---|---|
| ward_bolt 결계탄 | holy_bolt | 하늘색 자리 그림 | 유리 종+낮은 울림(높이 0) |
| protect_sign 보호의 인 | holy_shield | 〃 | 〃(1) |
| raise_barrier 방벽 세우기 | ice_wall | 〃 | 〃(2) |
| recall_wards 결계 거두기 | holy_nova | 〃 | 〃(3) |
| reflect_veil 반사막 | block_stance | 〃 | 〃(4) |
| seal_circle 봉인진 | rime_ring | 〃 | 〃(5) |
| drawing_ward 끌어들이는 결계 | taunt | 〃 | 〃(6) |
| resonance 공명 | faith_aura | 〃 | 〃(7) |
| ward_burst 결계 폭발 | spirit_blast | 〃 | 〃(8) |
| dual_ward 이중 결계(패시브) | faith_aura | 〃 | 〃(12) |
| guardian_circle 수호진 | holy_spring | 〃 | 〃(9) |
| sanctuary 성역 | guardian_angel | 〃 | 〃(10) |
| net_of_heaven 천라지망 | absolute_zero | 〃 | 〃(11) |

### 음유시인 빌림 대조표

| 스킬 | 효과를 빌린 스킬 | 아이콘(자리) | 소리(자리) |
|---|---|---|---|
| sound_note 음표 | holy_bolt | 연보라 자리 그림 | 뜯는 현(높이 0) |
| war_song 전쟁의 노래 | faith_aura | 〃 | 〃(1) |
| guard_song 보호의 노래 | holy_shield | 〃 | 〃(2) |
| discord 불협화음 | spirit_blast | 〃 | 〃(3) |
| lullaby 자장가 | rime_ring | 〃 | 〃(4) |
| gale_song 질풍의 노래 | faith_aura | 〃 | 〃(5) |
| encore 앙코르 | blessing | 〃 | 〃(6) |
| echo 메아리 | purify | 〃 | 〃(7) |
| ballad 영웅의 발라드 | blessing | 〃 | 〃(8) |
| harmony 화음(패시브) | faith_aura | 〃 | 〃(9) |
| calm_song 고요의 노래 | heal | 〃 | 〃(10) |
| grand_chorus 대합창 | guardian_angel | 〃 | 〃(11) |
| requiem 진혼곡 | holy_spring | 〃 | 〃(12) |
| 류트 공명(무기 기술) | holy_nova | 자리 그림(`SkillArt` Resound) | — |

### 시간술사 빌림 대조표

| 스킬 | 효과를 빌린 스킬 | 아이콘(자리) | 소리(자리) |
|---|---|---|---|
| time_bolt 시간 화살 | holy_bolt | 모래빛 자리 그림 | 째깍·모래(높이 0) |
| haste 가속 | blessing | 〃 | 〃(1) |
| rewind 되감기 | heal | 〃 | 〃(2) |
| slow_field 감속장 | rime_ring | 〃 | 〃(3) |
| afterimage 잔상 | faith_aura | 〃 | 〃(4) |
| stasis 정지 | rime_ring | 〃 | 〃(5) |
| time_leap 시간 도약 | charge | 〃 | 〃(6) |
| premonition 예지 | holy_shield | 〃 | 〃(7) |
| aging 노화 | spirit_blast | 〃 | 〃(8) |
| hourglass 모래시계(패시브) | faith_aura | 〃 | 〃(9) |
| haste_field 가속장 | faith_aura | 〃 | 〃(10) |
| time_stop 시간 정지 | guardian_angel | 〃 | 〃(11) |
| regression 회귀 | holy_spring | 〃 | 〃(12) |
