# 음악 모델 비교 (2026-12-27 LOCAL_TASKS.md)

게임의 음악 파일은 바꾸지 않았다. 이 폴더(audio-compare/music)만 `audio/local-compare` 가지에 올라간다.

## 모델과 라이선스

- **A 지금 쓰는 모델: ACE-Step 1.5 turbo** (`ace_step_1.5_turbo_aio.safetensors`, 이미 있던 것)
- **B Stable Audio 3 Medium** (효과음 비교와 같은 체크포인트, category를 음악 쪽 프롬프트로만 썼다). 라이선스는
  위 효과음 쪽과 같다(Stability AI Community License, 연 매출 100만 달러 기준).
- **C ACE-Step 1.5 XL turbo로 대체.** 원래 LOCAL_TASKS.md가 1순위로 적어 둔 ACE Music V1 Flash는 이
  ComfyUI(2026-12 설치분)의 번들 템플릿 목록에 없었다(2026-12-11 공개라 버전이 못 따라간 것으로 보인다) —
  docs.comfy.org 영문판은 "상업 이용 가능"이라 하고 일본어판은 "연 매출 50만 달러를 넘으면 30일 안에 서면
  통지"라는 조항을 추가로 적어 출처마다 말이 달라, 공식 번들 템플릿도 없는 상태로 그 조건을 그대로 믿고
  쓰기보다 작업 지침이 적어 둔 대체재(ACE-Step 1.5 XL, MIT, 상업 이용 제한 없음)를 썼다.

같은 영어 프롬프트(및 ACE 계열은 같은 bpm·조성)를 세 모델에 그대로 썼다. B도 효과음과 같이 리프롬프트 단계는
건너뛰었다. 곡 길이는 셋 다 75초(60~90초 범위 가운데), 음량만 ffmpeg loudnorm(-16 LUFS)으로 맞췄다.

## 곡별 기록

### 01 boss

- 프롬프트: `electric guitar and double bass kick drums, 170 bpm, intense driving instrumental boss battle theme, no vocals, instrumental`
- bpm 170, 조성 E minor, 길이 75.0초

- `A_1.ogg`: seed 2011, 28.0초 만에 생성
- `A_2.ogg`: seed 2012, 7.7초 만에 생성
- `A_3.ogg`: seed 2013, 7.6초 만에 생성
- `B_1.ogg`: seed 2011, 20.0초 만에 생성
- `B_2.ogg`: seed 2012, 5.6초 만에 생성
- `B_3.ogg`: seed 2013, 6.1초 만에 생성
- `C_1.ogg`: seed 2011, 50.1초 만에 생성
- `C_2.ogg`: seed 2012, 30.8초 만에 생성
- `C_3.ogg`: seed 2013, 30.1초 만에 생성
### 02 village

- 프롬프트: `warm calm folk instruments, peaceful village theme, gentle and cozy, instrumental, no vocals`
- bpm 95, 조성 D major, 길이 75.0초

- `A_1.ogg`: seed 2021, 27.9초 만에 생성
- `A_2.ogg`: seed 2022, 7.6초 만에 생성
- `A_3.ogg`: seed 2023, 7.6초 만에 생성
- `B_1.ogg`: seed 2021, 20.9초 만에 생성
- `B_2.ogg`: seed 2022, 5.6초 만에 생성
- `B_3.ogg`: seed 2023, 5.9초 만에 생성
- `C_1.ogg`: seed 2021, 50.0초 만에 생성
- `C_2.ogg`: seed 2022, 29.7초 만에 생성
- `C_3.ogg`: seed 2023, 29.8초 만에 생성
### 03 cave

- 프롬프트: `dark quiet exploration theme, low strings and dripping water-like percussion, tense and sparse, instrumental, no vocals`
- bpm 70, 조성 C minor, 길이 75.0초

- `A_1.ogg`: seed 2031, 27.7초 만에 생성
- `A_2.ogg`: seed 2032, 7.6초 만에 생성
- `A_3.ogg`: seed 2033, 7.5초 만에 생성
- `B_1.ogg`: seed 2031, 21.0초 만에 생성
- `B_2.ogg`: seed 2032, 5.6초 만에 생성
- `B_3.ogg`: seed 2033, 5.6초 만에 생성
- `C_1.ogg`: seed 2031, 50.1초 만에 생성
- `C_2.ogg`: seed 2032, 29.9초 만에 생성
- `C_3.ogg`: seed 2033, 30.0초 만에 생성
### 04 title

- 프롬프트: `grand but lyrical main theme melody, epic orchestral instrumental title screen music, no vocals`
- bpm 85, 조성 G major, 길이 75.0초

- `A_1.ogg`: seed 2041, 28.2초 만에 생성
- `A_2.ogg`: seed 2042, 7.6초 만에 생성
- `A_3.ogg`: seed 2043, 8.0초 만에 생성
- `B_1.ogg`: seed 2041, 20.7초 만에 생성
- `B_2.ogg`: seed 2042, 5.8초 만에 생성
- `B_3.ogg`: seed 2043, 5.6초 만에 생성
- `C_1.ogg`: seed 2041, 49.9초 만에 생성
- `C_2.ogg`: seed 2042, 29.8초 만에 생성
- `C_3.ogg`: seed 2043, 29.7초 만에 생성
### bosses/cave_warden

- 프롬프트: `stone golem boss battle, pounding tom drums and huge kick, low grinding cello ostinato, deep brass stabs, stone percussion, dark cavern, heavy and relentless, instrumental, no vocals`
- bpm 120, 조성 A minor, 길이 72.0초

- `A_1.ogg`: seed 221011, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 221012, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 221013, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 221011, 3.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 121012, 3.8초 만에 생성
- `B_3.ogg`: seed 221013, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 21011, 48.1초 만에 생성
- `C_2.ogg`: seed 221012, 31.2초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 21013, 30.0초 만에 생성
### bosses/crystal_queen

- 프롬프트: `crystal spider queen boss battle, glittering sixteenth note glass bells and celesta, harpsichord, tense pizzicato strings, crisp electronic drums, harmonic minor, elegant and venomous, instrumental, no vocals`
- bpm 132, 조성 C# minor, 길이 72.7초

- `A_1.ogg`: seed 221021, 5.8초 만에 생성
- `A_2.ogg`: seed 221022, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 221023, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 21021, 18.8초 만에 생성
- `B_2.ogg`: seed 21022, 3.8초 만에 생성
- `B_3.ogg`: seed 121023, 3.8초 만에 생성
- `C_1.ogg`: seed 121021, 30.0초 만에 생성
- `C_2.ogg`: seed 121022, 29.1초 만에 생성
- `C_3.ogg`: seed 21023, 28.0초 만에 생성
### bosses/lava_titan

- 프롬프트: `lava giant boss battle, distorted sub bass growl, massive slow taiko hits, down tuned metal guitar riffs, anvil hits, phrygian mode, molten, crushing and hot, instrumental, no vocals`
- bpm 108, 조성 E minor, 길이 71.1초

- `A_1.ogg`: seed 221031, 5.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 221032, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 221033, 5.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 21031, 19.0초 만에 생성
- `B_2.ogg`: seed 21032, 3.7초 만에 생성
- `B_3.ogg`: seed 21033, 3.8초 만에 생성
- `C_1.ogg`: seed 21031, 47.1초 만에 생성
- `C_2.ogg`: seed 21032, 28.0초 만에 생성
- `C_3.ogg`: seed 21033, 27.2초 만에 생성
### bosses/cave_warden

- 프롬프트: `stone golem boss battle, pounding tom drums and huge kick, low grinding cello ostinato, deep brass stabs, stone percussion, dark cavern, heavy and relentless, instrumental, no vocals`
- bpm 120, 조성 A minor, 길이 72.0초

- `A_1.ogg`: seed 221011, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 221012, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 221013, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 221011, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_3.ogg`: seed 221013, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_2.ogg`: seed 221012, 30.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
### bosses/crystal_queen

- 프롬프트: `crystal spider queen boss battle, glittering sixteenth note glass bells and celesta, harpsichord, tense pizzicato strings, crisp electronic drums, harmonic minor, elegant and venomous, instrumental, no vocals`
- bpm 132, 조성 C# minor, 길이 72.7초

- `A_2.ogg`: seed 221022, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 221023, 5.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
### bosses/lava_titan

- 프롬프트: `lava giant boss battle, distorted sub bass growl, massive slow taiko hits, down tuned metal guitar riffs, anvil hits, phrygian mode, molten, crushing and hot, instrumental, no vocals`
- bpm 108, 조성 E minor, 길이 71.1초

- `A_1.ogg`: seed 221031, 5.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 221032, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 221033, 5.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
### bosses/void_lord

- 프롬프트: `void lord boss battle, vast dark choir pads, cold pure sine lead melody, reversed swells, deep sub pulses, sparse industrial drums, phrygian mode, cosmic horror and emptiness, instrumental, no vocals`
- bpm 100, 조성 B minor, 길이 76.8초

- `A_1.ogg`: seed 222041, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 222042, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 222043, 5.9초 만에 생성
- `B_1.ogg`: seed 222041, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 222042, 4.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_3.ogg`: seed 22043, 3.9초 만에 생성
- `C_1.ogg`: seed 222041, 29.2초 만에 생성
- `C_2.ogg`: seed 122042, 28.1초 만에 생성
- `C_3.ogg`: seed 222043, 28.0초 만에 생성
### bosses/tide_serpent

- 프롬프트: `sea serpent boss battle, rolling triplet harp and marimba arpeggios like waves, surging strings, ocean drums, french horns, dorian mode, stormy sea adventure, fluid and swelling, instrumental, no vocals`
- bpm 126, 조성 C minor, 길이 76.2초

- `A_1.ogg`: seed 222051, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 122052, 5.9초 만에 생성
- `A_3.ogg`: seed 222053, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 22051, 19.1초 만에 생성
- `B_2.ogg`: seed 122052, 3.8초 만에 생성
- `B_3.ogg`: seed 222053, 3.8초 만에 생성
- `C_1.ogg`: seed 222051, 28.0초 만에 생성
- `C_2.ogg`: seed 222052, 28.1초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 222053, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
### bosses/antlion

- 프롬프트: `desert antlion boss battle, fast darbuka and frame drums, oud and ney flute melody, hijaz phrygian dominant scale, low string drone, dusty whirling sand, frantic, instrumental, no vocals`
- bpm 138, 조성 A major, 길이 76.5초

- `A_1.ogg`: seed 222061, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 222062, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 222063, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 222061, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 22062, 3.9초 만에 생성
- `B_3.ogg`: seed 122063, 3.9초 만에 생성
- `C_1.ogg`: seed 22061, 48.1초 만에 생성
- `C_2.ogg`: seed 222062, 28.1초 만에 생성
- `C_3.ogg`: seed 22063, 28.1초 만에 생성
### bosses/mad_general

- 프롬프트: `mad warlord boss battle, military snare and war drums, burning distorted sawtooth synth lead, low trombones, marching army on fire, phrygian mode, furious and unhinged, instrumental, no vocals`
- bpm 116, 조성 G minor, 길이 74.5초

- `A_1.ogg`: seed 223071, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 223072, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 123073, 5.9초 만에 생성
- `B_1.ogg`: seed 223071, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 123072, 3.9초 만에 생성
- `B_3.ogg`: seed 223073, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 123071, 29.1초 만에 생성
- `C_2.ogg`: seed 223072, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 223073, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
### bosses/crown_wraith

- 프롬프트: `ghost king boss battle, drowned ballroom waltz in 3/4 time, music box and tubular bells, icy synth pads, wet reverb strings, harmonic minor, eerie, graceful and haunted, instrumental, no vocals`
- bpm 112, 조성 B minor, 길이 77.1초

- `A_1.ogg`: seed 123081, 5.9초 만에 생성
- `A_2.ogg`: seed 223082, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 223083, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 223081, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 223082, 4.0초 만에 생성
- `B_3.ogg`: seed 23083, 3.9초 만에 생성
- `C_1.ogg`: seed 223081, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_2.ogg`: seed 223082, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 23083, 28.1초 만에 생성
### bosses/vein_eater

- 프롬프트: `mining monster boss battle, miners work song groove, walking upright bass, off beat anvil and pickaxe percussion, gritty blues guitar, foot stomps, dorian mode, swaggering and dirty, instrumental, no vocals`
- bpm 122, 조성 F minor, 길이 78.7초

- `A_1.ogg`: seed 223091, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 223092, 6.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 223093, 6.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 23091, 19.0초 만에 생성
- `B_2.ogg`: seed 23092, 4.0초 만에 생성
- `B_3.ogg`: seed 23093, 3.9초 만에 생성
- `C_1.ogg`: seed 23091, 48.4초 만에 생성
- `C_2.ogg`: seed 223092, 28.1초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 123093, 28.1초 만에 생성
### bosses/shrine_samurai

- 프롬프트: `samurai duel boss battle, koto and shamisen plucks, shakuhachi flute, taiko drums, long dramatic pauses, japanese in scale, falling cherry blossoms, razor sharp tension, instrumental, no vocals`
- bpm 104, 조성 A minor, 길이 73.8초

- `A_1.ogg`: seed 224101, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 224102, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 224103, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 224101, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 224102, 3.8초 만에 생성
- `B_3.ogg`: seed 24103, 3.8초 만에 생성
- `C_1.ogg`: seed 124101, 29.0초 만에 생성
- `C_2.ogg`: seed 124102, 28.0초 만에 생성
- `C_3.ogg`: seed 124103, 28.0초 만에 생성
### bosses/gate_twins

- 프롬프트: `twin gatekeepers boss battle, call and response between icy bells and burning distorted bass, driving march drums, staccato strings, harmonic minor, fire versus ice, symmetrical and proud, instrumental, no vocals`
- bpm 132, 조성 G minor, 길이 72.7초

- `A_1.ogg`: seed 224111, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 124112, 5.8초 만에 생성
- `A_3.ogg`: seed 124113, 5.8초 만에 생성
- `B_1.ogg`: seed 24111, 18.9초 만에 생성
- `B_2.ogg`: seed 224112, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_3.ogg`: seed 224113, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 224111, 28.0초 만에 생성
- `C_2.ogg`: seed 124112, 28.0초 만에 생성
- `C_3.ogg`: seed 24113, 28.0초 만에 생성
### bosses/royal_colossus

- 프롬프트: `clockwork colossus boss battle, giant music box melody, ticking clock percussion, ratchets and anvils, pompous royal brass, mechanical ostinato strings, harmonic minor, grand and mechanical, instrumental, no vocals`
- bpm 120, 조성 E minor, 길이 72.0초

- `A_1.ogg`: seed 224121, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 224122, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 224123, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 224121, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 124122, 3.8초 만에 생성
- `B_3.ogg`: seed 124123, 3.7초 만에 생성
- `C_1.ogg`: seed 224121, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_2.ogg`: seed 224122, 27.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 24123, 27.2초 만에 생성
### bosses/hero_kyle

- 프롬프트: `tragic fallen hero duel, slow solo cello playing a sad folk melody, soft heartbeat kick drum, warm string quartet, distant acoustic guitar, sorrowful, intimate and noble, instrumental, no vocals`
- bpm 76, 조성 C minor, 길이 75.8초

- `A_1.ogg`: seed 225131, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 125132, 5.8초 만에 생성
- `A_3.ogg`: seed 225133, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 225131, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 225132, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_3.ogg`: seed 225133, 4.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 125131, 29.0초 만에 생성
- `C_2.ogg`: seed 225132, 28.0초 만에 생성
- `C_3.ogg`: seed 25133, 28.0초 만에 생성
### bosses/void_devourer

- 프롬프트: `cosmic star whale boss battle, open fifth synth pads, whale song like glissando lead, echoing bells, giant heartbeat drums, deep space orchestra, awe inspiring, immense and floating, instrumental, no vocals`
- bpm 92, 조성 C minor, 길이 73.0초

- `A_1.ogg`: seed 225141, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 225142, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 225143, 5.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 125141, 3.8초 만에 생성
- `B_2.ogg`: seed 25142, 3.8초 만에 생성
- `B_3.ogg`: seed 225143, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 225141, 28.0초 만에 생성
- `C_2.ogg`: seed 25142, 27.9초 만에 생성
- `C_3.ogg`: seed 225143, 28.1초 만에 생성
### bosses/plague_marshal

- 프롬프트: `plague commander boss battle, crooked limping march, detuned low strings, bassoon and muted trumpet, scratching skittering percussion like rats, sick accordion, phrygian mode, grotesque, instrumental, no vocals`
- bpm 112, 조성 D minor, 길이 77.1초

- `A_1.ogg`: seed 225151, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 225152, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 125153, 5.9초 만에 생성
- `B_1.ogg`: seed 25151, 19.1초 만에 생성
- `B_2.ogg`: seed 125152, 3.9초 만에 생성
- `B_3.ogg`: seed 25153, 4.0초 만에 생성
- `C_1.ogg`: seed 225151, 28.1초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_2.ogg`: seed 25152, 25.6초 만에 생성
- `C_3.ogg`: seed 25153, 28.0초 만에 생성
### bosses/fallen_apostle

- 프롬프트: `fallen angel boss battle, slow dark hymn, low wordless choir pads, cathedral bells, solemn strings, almost no drums, harmonic minor, sacred, mournful and merciless, instrumental, no vocals`
- bpm 88, 조성 D minor, 길이 76.4초

- `A_1.ogg`: seed 226161, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 126162, 5.9초 만에 생성
- `A_3.ogg`: seed 226163, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 226161, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 126162, 3.8초 만에 생성
- `B_3.ogg`: seed 226163, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 226161, 28.1초 만에 생성
- `C_2.ogg`: seed 226162, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 226163, 28.1초 만에 생성 (점검에 걸림: 중간 빈 곳)
### bosses/red_dragon

- 프롬프트: `gigantic red dragon boss battle, epic full orchestra, two note war horn motif, thunderous drums, racing low strings, high star like bells, phrygian mode, blazing, legendary and overwhelming, instrumental, no vocals`
- bpm 132, 조성 C minor, 길이 72.7초

- `A_1.ogg`: seed 226171, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 226172, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 226173, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 226171, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 26172, 3.8초 만에 생성
- `B_3.ogg`: seed 226173, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 126171, 28.0초 만에 생성
- `C_2.ogg`: seed 26172, 27.9초 만에 생성
- `C_3.ogg`: seed 226173, 28.1초 만에 생성
### bosses/black_hydra

- 프롬프트: `three headed swamp hydra boss battle, three voice canon of bass clarinet, low synth and cello, three against four polyrhythm, wet tribal drums, murky and slithering, fast and disorienting, instrumental, no vocals`
- bpm 144, 조성 C# minor, 길이 73.3초

- `A_1.ogg`: seed 226181, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 226182, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 226183, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 226181, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 226182, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_3.ogg`: seed 26183, 3.8초 만에 생성
- `C_1.ogg`: seed 226181, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_2.ogg`: seed 126182, 28.0초 만에 생성
- `C_3.ogg`: seed 226183, 27.1초 만에 생성
### bosses/old_demon_king

- 프롬프트: `ancient demon king final boss, childlike music box lullaby broken by silence, enormous gothic pipe organ, deep timpani, dark strings, harmonic minor, tragic, regal and terrifying, instrumental, no vocals`
- bpm 84, 조성 A minor, 길이 80.0초

- `A_1.ogg`: seed 227191, 6.1초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 227192, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 227193, 6.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 227191, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 227192, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_3.ogg`: seed 227193, 4.1초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 27191, 48.4초 만에 생성
- `C_2.ogg`: seed 227192, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 227193, 28.1초 만에 생성 (점검에 걸림: 중간 빈 곳)
### bosses/black_knight

- 프롬프트: `black iron knight boss battle, slow heavy doom march, warhammer drum hits with long rests, reed organ pad, low male brass, chains and armor percussion, stoic, grim and weighty, instrumental, no vocals`
- bpm 84, 조성 D minor, 길이 80.0초

- `A_1.ogg`: seed 227201, 6.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 227202, 5.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 227203, 6.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 227201, 4.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 227202, 4.1초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_3.ogg`: seed 227203, 3.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 27201, 48.3초 만에 생성
- `C_2.ogg`: seed 27202, 29.2초 만에 생성
- `C_3.ogg`: seed 227203, 28.3초 만에 생성
### bosses/silk_mother

- 프롬프트: `spider mother boss battle, creeping plucked string pulse, thin high harmonics and tiny bells, col legno ticking, low dissonant drone, sparse skittering drums, locrian mode, claustrophobic horror, instrumental, no vocals`
- bpm 132, 조성 E minor, 길이 72.7초

- `A_1.ogg`: seed 127211, 5.8초 만에 생성
- `A_2.ogg`: seed 127212, 5.8초 만에 생성
- `A_3.ogg`: seed 227213, 5.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 227211, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 227212, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_3.ogg`: seed 227213, 3.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 227211, 28.0초 만에 생성
- `C_2.ogg`: seed 127212, 28.0초 만에 생성
- `C_3.ogg`: seed 227213, 28.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
### fields/cave/calm

- 프롬프트: `home cave ambient loop, slow mellow triangle wave melody with gentle delay, soft held pad, sparse plucked bass, natural minor scale, calm and homely, cozy underground atmosphere, instrumental, no vocals, seamless loop`
- bpm 70, 조성 A minor, 길이 27.4초

- `A_1.ogg`: seed 128011, 2.8초 만에 생성
- `A_2.ogg`: seed 28012, 2.8초 만에 생성
- `A_3.ogg`: seed 28013, 2.8초 만에 생성
- `B_1.ogg`: seed 28011, 17.9초 만에 생성
- `B_2.ogg`: seed 28012, 1.8초 만에 생성
- `B_3.ogg`: seed 28013, 1.8초 만에 생성
- `C_1.ogg`: seed 28011, 43.1초 만에 생성
- `C_2.ogg`: seed 128012, 23.0초 만에 생성
- `C_3.ogg`: seed 28013, 23.0초 만에 생성
### fields/cave/battle

- 프롬프트: `cave battle loop, driving distorted sawtooth bass, urgent square wave lead melody, fast arpeggio, light percussion, natural minor scale, tense and quick, same tempo and length as the calm cave theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 70, 조성 A minor, 길이 27.4초

- `A_1.ogg`: seed 28021, 23.1초 만에 생성
- `A_2.ogg`: seed 28022, 2.8초 만에 생성
- `A_3.ogg`: seed 28023, 2.8초 만에 생성
- `B_1.ogg`: seed 28021, 17.9초 만에 생성
- `B_2.ogg`: seed 28022, 1.8초 만에 생성
- `B_3.ogg`: seed 28023, 1.8초 만에 생성
- `C_1.ogg`: seed 28021, 43.1초 만에 생성
- `C_2.ogg`: seed 28022, 24.0초 만에 생성
- `C_3.ogg`: seed 28023, 23.0초 만에 생성
### fields/cave/night

- 프롬프트: `cave at night ambient loop, slow hushed tempo, no drums, soft sine melody, held pad, very quiet and sparse, natural minor scale, sleepy and still, instrumental, no vocals, seamless loop`
- bpm 59.5, 조성 A minor, 길이 32.3초

- `A_1.ogg`: seed 228031, 2.9초 만에 생성
- `A_2.ogg`: seed 28032, 2.9초 만에 생성
- `A_3.ogg`: seed 28033, 2.9초 만에 생성
- `B_1.ogg`: seed 28031, 18.0초 만에 생성
- `B_2.ogg`: seed 28032, 1.9초 만에 생성
- `B_3.ogg`: seed 28033, 1.9초 만에 생성
- `C_1.ogg`: seed 228031, 24.0초 만에 생성
- `C_2.ogg`: seed 228032, 24.0초 만에 생성
- `C_3.ogg`: seed 228033, 24.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
### fields/mushroom/calm

- 프롬프트: `whimsical mushroom forest ambient loop, bouncy triangle wave melody, hopping pulse bass, light woodblock tick, dorian mode, playful and bouncing, damp forest atmosphere, instrumental, no vocals, seamless loop`
- bpm 84, 조성 D minor, 길이 22.9초

- `A_1.ogg`: seed 28041, 22.8초 만에 생성
- `A_2.ogg`: seed 28042, 2.7초 만에 생성
- `A_3.ogg`: seed 228043, 2.6초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 28041, 17.8초 만에 생성
- `B_2.ogg`: seed 28042, 1.7초 만에 생성
- `B_3.ogg`: seed 28043, 1.7초 만에 생성
- `C_1.ogg`: seed 28041, 43.0초 만에 생성
- `C_2.ogg`: seed 28042, 22.8초 만에 생성
- `C_3.ogg`: seed 28043, 22.9초 만에 생성
### fields/mushroom/battle

- 프롬프트: `mushroom forest battle loop, dorian mode, driving distorted bass, urgent square wave lead, fast double-time arpeggio, playful but tense, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 84, 조성 D minor, 길이 22.9초

- `A_1.ogg`: seed 28051, 22.9초 만에 생성
- `A_2.ogg`: seed 28052, 2.7초 만에 생성
- `A_3.ogg`: seed 128053, 2.7초 만에 생성
- `B_1.ogg`: seed 28051, 17.8초 만에 생성
- `B_2.ogg`: seed 28052, 1.7초 만에 생성
- `B_3.ogg`: seed 28053, 1.7초 만에 생성
- `C_1.ogg`: seed 28051, 42.1초 만에 생성
- `C_2.ogg`: seed 128052, 22.8초 만에 생성
- `C_3.ogg`: seed 28053, 22.8초 만에 생성
### fields/mushroom/night

- 프롬프트: `mushroom forest at night ambient loop, dorian mode, slow hushed tempo, no drums, soft triangle melody, quiet and sparse, damp and still, instrumental, no vocals, seamless loop`
- bpm 71.4, 조성 D minor, 길이 26.9초

- `A_1.ogg`: seed 28061, 22.9초 만에 생성
- `A_2.ogg`: seed 28062, 2.8초 만에 생성
- `A_3.ogg`: seed 28063, 2.8초 만에 생성
- `B_1.ogg`: seed 28061, 17.9초 만에 생성
- `B_2.ogg`: seed 128062, 1.8초 만에 생성
- `B_3.ogg`: seed 28063, 1.8초 만에 생성
- `C_1.ogg`: seed 28061, 42.9초 만에 생성
- `C_2.ogg`: seed 128062, 22.9초 만에 생성
- `C_3.ogg`: seed 28063, 22.9초 만에 생성
### fields/ice/calm

- 프롬프트: `ice cave music box ambient loop, bright lydian bells high melody, held sustained bass, glassy sine pad, wide echo, crystalline and cold, fairy tale music box feel, instrumental, no vocals, seamless loop`
- bpm 66, 조성 E major, 길이 29.1초

- `A_1.ogg`: seed 28071, 23.0초 만에 생성
- `A_2.ogg`: seed 228072, 2.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 228073, 2.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 28071, 17.9초 만에 생성
- `B_2.ogg`: seed 28072, 1.8초 만에 생성
- `B_3.ogg`: seed 28073, 1.8초 만에 생성
- `C_1.ogg`: seed 28071, 43.1초 만에 생성
- `C_2.ogg`: seed 28072, 23.1초 만에 생성
- `C_3.ogg`: seed 228073, 23.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
### fields/ice/battle

- 프롬프트: `ice cave battle loop, lydian mode, driving distorted bass, urgent square wave lead, fast arpeggio, cold and sharp, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 66, 조성 E major, 길이 29.1초

- `A_1.ogg`: seed 28081, 23.0초 만에 생성
- `A_2.ogg`: seed 28082, 2.8초 만에 생성
- `A_3.ogg`: seed 28083, 2.8초 만에 생성
- `B_1.ogg`: seed 28081, 17.9초 만에 생성
- `B_2.ogg`: seed 28082, 1.8초 만에 생성
- `B_3.ogg`: seed 28083, 1.9초 만에 생성
- `C_1.ogg`: seed 28081, 43.1초 만에 생성
- `C_2.ogg`: seed 228082, 23.0초 만에 생성
- `C_3.ogg`: seed 28083, 23.0초 만에 생성
### fields/ice/night

- 프롬프트: `ice cave at night ambient loop, lydian mode, slow hushed tempo, no drums, soft glassy bell melody, very quiet, frozen stillness, instrumental, no vocals, seamless loop`
- bpm 56.1, 조성 E major, 길이 34.2초

- `A_1.ogg`: seed 28091, 23.3초 만에 생성
- `A_2.ogg`: seed 28092, 2.9초 만에 생성
- `A_3.ogg`: seed 28093, 2.9초 만에 생성
- `B_1.ogg`: seed 28091, 18.2초 만에 생성
- `B_2.ogg`: seed 28092, 1.9초 만에 생성
- `B_3.ogg`: seed 28093, 1.9초 만에 생성
- `C_1.ogg`: seed 128091, 24.1초 만에 생성
- `C_2.ogg`: seed 28092, 23.3초 만에 생성
- `C_3.ogg`: seed 28093, 23.2초 만에 생성
### fields/crystal/calm

- 프롬프트: `glittering crystal cave ambient loop, harmonic minor bell arpeggios running in fast sixteenth notes, pulse wave melody, faint shimmering hi-hat, sparkling and clear, instrumental, no vocals, seamless loop`
- bpm 76, 조성 C# minor, 길이 25.3초

- `A_1.ogg`: seed 228101, 2.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 228102, 2.7초 만에 생성
- `A_3.ogg`: seed 28103, 2.7초 만에 생성
- `B_1.ogg`: seed 28101, 17.9초 만에 생성
- `B_2.ogg`: seed 28102, 1.7초 만에 생성
- `B_3.ogg`: seed 28103, 1.7초 만에 생성
- `C_1.ogg`: seed 28101, 43.0초 만에 생성
- `C_2.ogg`: seed 128102, 22.9초 만에 생성
- `C_3.ogg`: seed 228103, 22.8초 만에 생성
### fields/crystal/battle

- 프롬프트: `crystal cave battle loop, harmonic minor scale, driving distorted bass, urgent square wave lead, fast sixteenth note bell arpeggio, glittering but tense, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 76, 조성 C# minor, 길이 25.3초

- `A_1.ogg`: seed 128111, 2.7초 만에 생성
- `A_2.ogg`: seed 28112, 2.7초 만에 생성
- `A_3.ogg`: seed 28113, 2.7초 만에 생성
- `B_1.ogg`: seed 28111, 17.8초 만에 생성
- `B_2.ogg`: seed 28112, 1.7초 만에 생성
- `B_3.ogg`: seed 28113, 1.7초 만에 생성
- `C_1.ogg`: seed 128111, 22.8초 만에 생성
- `C_2.ogg`: seed 28112, 22.0초 만에 생성
- `C_3.ogg`: seed 128113, 21.1초 만에 생성
### fields/crystal/night

- 프롬프트: `crystal cave at night ambient loop, harmonic minor scale, slow hushed tempo, no drums, soft bell melody, very quiet and sparse, instrumental, no vocals, seamless loop`
- bpm 64.6, 조성 C# minor, 길이 29.7초

- `A_1.ogg`: seed 128121, 2.8초 만에 생성
- `A_2.ogg`: seed 228122, 3.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 28123, 2.8초 만에 생성
- `B_1.ogg`: seed 28121, 19.0초 만에 생성
- `B_2.ogg`: seed 28122, 1.8초 만에 생성
- `B_3.ogg`: seed 28123, 1.8초 만에 생성
- `C_1.ogg`: seed 128121, 23.2초 만에 생성
- `C_2.ogg`: seed 28122, 22.9초 만에 생성
- `C_3.ogg`: seed 28123, 22.9초 만에 생성
### fields/lava/calm

- 프롬프트: `hot lava zone ambient loop, phrygian mode, driving distorted sawtooth bass, rolling toms under the beat, square wave lead, heavy and searing, molten underground atmosphere, instrumental, no vocals, seamless loop`
- bpm 92, 조성 E minor, 길이 20.9초

- `A_1.ogg`: seed 28131, 22.8초 만에 생성
- `A_2.ogg`: seed 28132, 2.6초 만에 생성
- `A_3.ogg`: seed 28133, 2.6초 만에 생성
- `B_1.ogg`: seed 28131, 17.8초 만에 생성
- `B_2.ogg`: seed 28132, 1.6초 만에 생성
- `B_3.ogg`: seed 28133, 1.7초 만에 생성
- `C_1.ogg`: seed 28131, 41.9초 만에 생성
- `C_2.ogg`: seed 28132, 22.8초 만에 생성
- `C_3.ogg`: seed 28133, 21.8초 만에 생성
### fields/lava/battle

- 프롬프트: `lava zone battle loop, phrygian mode, even heavier distorted sawtooth bass, fast double-time arpeggio, urgent square wave lead, rolling toms, scorching and relentless, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 92, 조성 E minor, 길이 20.9초

- `A_1.ogg`: seed 28141, 22.8초 만에 생성
- `A_2.ogg`: seed 28142, 2.6초 만에 생성
- `A_3.ogg`: seed 28143, 2.7초 만에 생성
- `B_1.ogg`: seed 28141, 17.7초 만에 생성
- `B_2.ogg`: seed 28142, 1.7초 만에 생성
- `B_3.ogg`: seed 28143, 1.6초 만에 생성
- `C_1.ogg`: seed 128141, 22.8초 만에 생성
- `C_2.ogg`: seed 28142, 21.7초 만에 생성
- `C_3.ogg`: seed 128143, 21.8초 만에 생성
### fields/lava/night

- 프롬프트: `lava zone at night ambient loop, phrygian mode, slow hushed tempo, no drums, distant sawtooth drone, quiet residual heat, instrumental, no vocals, seamless loop`
- bpm 78.2, 조성 E minor, 길이 24.6초

- `A_1.ogg`: seed 28151, 22.9초 만에 생성
- `A_2.ogg`: seed 28152, 2.7초 만에 생성
- `A_3.ogg`: seed 28153, 2.7초 만에 생성
- `B_1.ogg`: seed 28151, 17.8초 만에 생성
- `B_2.ogg`: seed 28152, 1.7초 만에 생성
- `B_3.ogg`: seed 28153, 1.7초 만에 생성
- `C_1.ogg`: seed 28151, 42.3초 만에 생성
- `C_2.ogg`: seed 28152, 22.9초 만에 생성
- `C_3.ogg`: seed 128153, 4.7초 만에 생성
### fields/abyss/calm

- 프롬프트: `cold abyss ambient loop, phrygian mode, high sine melody over a dark saw drone, slow and vast, distant and desolate, deep subterranean void, instrumental, no vocals, seamless loop`
- bpm 60, 조성 B minor, 길이 32.0초

- `A_1.ogg`: seed 29161, 38.3초 만에 생성
- `A_2.ogg`: seed 29162, 2.9초 만에 생성
- `A_3.ogg`: seed 29163, 2.9초 만에 생성
- `B_1.ogg`: seed 29161, 18.0초 만에 생성
- `B_2.ogg`: seed 29162, 1.9초 만에 생성
- `B_3.ogg`: seed 29163, 1.9초 만에 생성
- `C_1.ogg`: seed 29161, 43.6초 만에 생성
- `C_2.ogg`: seed 29162, 24.3초 만에 생성
- `C_3.ogg`: seed 29163, 23.3초 만에 생성
### fields/abyss/battle

- 프롬프트: `abyss battle loop, phrygian mode, driving distorted bass, urgent square wave lead, fast arpeggio over the dark drone, vast but tense, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 60, 조성 B minor, 길이 32.0초

- `A_1.ogg`: seed 29171, 23.1초 만에 생성
- `A_2.ogg`: seed 129172, 3.0초 만에 생성
- `A_3.ogg`: seed 129173, 2.9초 만에 생성
- `B_1.ogg`: seed 29171, 18.0초 만에 생성
- `B_2.ogg`: seed 29172, 1.9초 만에 생성
- `B_3.ogg`: seed 29173, 1.9초 만에 생성
- `C_1.ogg`: seed 29171, 43.3초 만에 생성
- `C_2.ogg`: seed 29172, 24.1초 만에 생성
- `C_3.ogg`: seed 229173, 24.0초 만에 생성
### fields/abyss/night

- 프롬프트: `abyss at night ambient loop, phrygian mode, very slow hushed tempo, no drums, faint sine melody over a barely audible drone, empty and still, instrumental, no vocals, seamless loop`
- bpm 51, 조성 B minor, 길이 37.6초

- `A_1.ogg`: seed 229181, 4.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 29182, 3.1초 만에 생성
- `A_3.ogg`: seed 29183, 4.1초 만에 생성
- `B_1.ogg`: seed 29181, 18.2초 만에 생성
- `B_2.ogg`: seed 29182, 2.0초 만에 생성
- `B_3.ogg`: seed 29183, 2.0초 만에 생성
- `C_1.ogg`: seed 229181, 7.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_2.ogg`: seed 229182, 24.2초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 229183, 7.0초 만에 생성
### fields/lake/calm

- 프롬프트: `gently rocking lake ambient loop, dorian mode, warm sine melody, rippling triangle arpeggios, slow soft bass, calm water atmosphere, long echo, instrumental, no vocals, seamless loop`
- bpm 72, 조성 C minor, 길이 26.7초

- `A_1.ogg`: seed 229191, 2.8초 만에 생성
- `A_2.ogg`: seed 229192, 2.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 129193, 2.7초 만에 생성
- `B_1.ogg`: seed 29191, 17.9초 만에 생성
- `B_2.ogg`: seed 29192, 1.8초 만에 생성
- `B_3.ogg`: seed 29193, 1.8초 만에 생성
- `C_1.ogg`: seed 229191, 22.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_2.ogg`: seed 229192, 22.9초 만에 생성
- `C_3.ogg`: seed 29193, 22.9초 만에 생성
### fields/lake/battle

- 프롬프트: `lake battle loop, dorian mode, driving distorted bass, urgent square wave lead, fast rippling arpeggio, choppy water tension, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 72, 조성 C minor, 길이 26.7초

- `A_1.ogg`: seed 29201, 22.9초 만에 생성
- `A_2.ogg`: seed 29202, 2.8초 만에 생성
- `A_3.ogg`: seed 29203, 2.8초 만에 생성
- `B_1.ogg`: seed 29201, 17.9초 만에 생성
- `B_2.ogg`: seed 29202, 1.8초 만에 생성
- `B_3.ogg`: seed 29203, 1.8초 만에 생성
- `C_1.ogg`: seed 29201, 43.1초 만에 생성
- `C_2.ogg`: seed 29202, 22.9초 만에 생성
- `C_3.ogg`: seed 29203, 22.9초 만에 생성
### fields/lake/night

- 프롬프트: `lake at night ambient loop, dorian mode, slow hushed tempo, no drums, soft sine melody, gentle ripples, still water at night, instrumental, no vocals, seamless loop`
- bpm 61.2, 조성 C minor, 길이 31.4초

- `A_1.ogg`: seed 29211, 23.1초 만에 생성
- `A_2.ogg`: seed 29212, 2.9초 만에 생성
- `A_3.ogg`: seed 29213, 2.9초 만에 생성
- `B_1.ogg`: seed 29211, 18.0초 만에 생성
- `B_2.ogg`: seed 29212, 1.9초 만에 생성
- `B_3.ogg`: seed 29213, 1.9초 만에 생성
- `C_1.ogg`: seed 29211, 43.2초 만에 생성
- `C_2.ogg`: seed 229212, 24.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 129213, 23.1초 만에 생성
### fields/sand/calm

- 프롬프트: `desert sand cave ambient loop, hijaz scale, swaying pulse melody over plucked bass, hand drum doum and tek pattern, dry and arid, short echo, instrumental, no vocals, seamless loop`
- bpm 96, 조성 A major, 길이 20.0초

- `A_1.ogg`: seed 229221, 2.6초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 229222, 2.6초 만에 생성
- `A_3.ogg`: seed 229223, 2.6초 만에 생성
- `B_1.ogg`: seed 29221, 17.7초 만에 생성
- `B_2.ogg`: seed 29222, 1.6초 만에 생성
- `B_3.ogg`: seed 29223, 1.6초 만에 생성
- `C_1.ogg`: seed 129221, 22.7초 만에 생성
- `C_2.ogg`: seed 29222, 21.9초 만에 생성
- `C_3.ogg`: seed 129223, 21.8초 만에 생성
### fields/sand/battle

- 프롬프트: `sand cave battle loop, hijaz scale, driving distorted bass, urgent square wave lead, fast arpeggio, frantic hand drum pattern, dusty and tense, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 96, 조성 A major, 길이 20.0초

- `A_1.ogg`: seed 29231, 22.8초 만에 생성
- `A_2.ogg`: seed 129232, 2.6초 만에 생성
- `A_3.ogg`: seed 29233, 2.6초 만에 생성
- `B_1.ogg`: seed 29231, 17.7초 만에 생성
- `B_2.ogg`: seed 29232, 1.6초 만에 생성
- `B_3.ogg`: seed 29233, 1.6초 만에 생성
- `C_1.ogg`: seed 29231, 41.9초 만에 생성
- `C_2.ogg`: seed 229232, 21.8초 만에 생성
- `C_3.ogg`: seed 129233, 21.9초 만에 생성
### fields/sand/night

- 프롬프트: `desert sand cave at night ambient loop, hijaz scale, slow hushed tempo, no drums, soft plucked melody, quiet dunes at night, instrumental, no vocals, seamless loop`
- bpm 81.6, 조성 A major, 길이 23.5초

- `A_1.ogg`: seed 129241, 2.7초 만에 생성
- `A_2.ogg`: seed 229242, 2.7초 만에 생성
- `A_3.ogg`: seed 29243, 2.7초 만에 생성
- `B_1.ogg`: seed 29241, 17.8초 만에 생성
- `B_2.ogg`: seed 29242, 1.7초 만에 생성
- `B_3.ogg`: seed 29243, 1.7초 만에 생성
- `C_1.ogg`: seed 29241, 43.0초 만에 생성
- `C_2.ogg`: seed 29242, 22.8초 만에 생성
- `C_3.ogg`: seed 29243, 22.8초 만에 생성
### fields/village/calm

- 프롬프트: `warm village theme ambient loop, major key folk tune, triangle wave melody, plucked bass, light shaker percussion, hearth after the war feeling, cozy and hopeful, instrumental, no vocals, seamless loop`
- bpm 88, 조성 C major, 길이 21.8초

- `A_1.ogg`: seed 29251, 22.8초 만에 생성
- `A_2.ogg`: seed 29252, 2.7초 만에 생성
- `A_3.ogg`: seed 129253, 2.6초 만에 생성
- `B_1.ogg`: seed 29251, 17.9초 만에 생성
- `B_2.ogg`: seed 29252, 1.6초 만에 생성
- `B_3.ogg`: seed 29253, 1.7초 만에 생성
- `C_1.ogg`: seed 29251, 42.1초 만에 생성
- `C_2.ogg`: seed 29252, 22.8초 만에 생성
- `C_3.ogg`: seed 129253, 21.8초 만에 생성
### fields/village/battle

- 프롬프트: `village battle loop, major key, driving distorted bass, urgent square wave lead, fast arpeggio, folk tune turned urgent, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 88, 조성 C major, 길이 21.8초

- `A_1.ogg`: seed 29261, 22.8초 만에 생성
- `A_2.ogg`: seed 29262, 2.7초 만에 생성
- `A_3.ogg`: seed 29263, 2.7초 만에 생성
- `B_1.ogg`: seed 29261, 17.8초 만에 생성
- `B_2.ogg`: seed 29262, 1.7초 만에 생성
- `B_3.ogg`: seed 29263, 1.7초 만에 생성
- `C_1.ogg`: seed 29261, 43.9초 만에 생성
- `C_2.ogg`: seed 29262, 22.8초 만에 생성
- `C_3.ogg`: seed 29263, 21.9초 만에 생성
### fields/village/night

- 프롬프트: `village at night ambient loop, major key, slow hushed tempo, no drums, soft triangle melody, quiet sleeping village, instrumental, no vocals, seamless loop`
- bpm 74.8, 조성 C major, 길이 25.7초

- `A_1.ogg`: seed 29271, 22.9초 만에 생성
- `A_2.ogg`: seed 229272, 2.7초 만에 생성
- `A_3.ogg`: seed 229273, 2.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 29271, 17.9초 만에 생성
- `B_2.ogg`: seed 29272, 1.8초 만에 생성
- `B_3.ogg`: seed 29273, 1.8초 만에 생성
- `C_1.ogg`: seed 29271, 43.0초 만에 생성
- `C_2.ogg`: seed 29272, 22.9초 만에 생성
- `C_3.ogg`: seed 29273, 21.9초 만에 생성
### fields/kingdom/calm

- 프롬프트: `stately royal kingdom theme ambient loop, major key fanfare, square wave lead melody, marching snare, full triangle pad, grand and ceremonial, instrumental, no vocals, seamless loop`
- bpm 96, 조성 D major, 길이 20.0초

- `A_1.ogg`: seed 229281, 2.6초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 229282, 2.6초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 229283, 2.6초 만에 생성
- `B_1.ogg`: seed 29281, 17.7초 만에 생성
- `B_2.ogg`: seed 29282, 1.6초 만에 생성
- `B_3.ogg`: seed 29283, 1.6초 만에 생성
- `C_1.ogg`: seed 129281, 22.7초 만에 생성
- `C_2.ogg`: seed 29282, 20.7초 만에 생성
- `C_3.ogg`: seed 29283, 4.6초 만에 생성
### fields/kingdom/battle

- 프롬프트: `kingdom battle loop, major key, driving distorted bass, urgent doubled square wave lead, fast marching percussion, grand but tense, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 96, 조성 D major, 길이 20.0초

- `A_1.ogg`: seed 29291, 22.8초 만에 생성
- `A_2.ogg`: seed 229292, 2.6초 만에 생성
- `A_3.ogg`: seed 229293, 2.6초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 29291, 17.7초 만에 생성
- `B_2.ogg`: seed 29292, 1.6초 만에 생성
- `B_3.ogg`: seed 29293, 1.6초 만에 생성
- `C_1.ogg`: seed 29291, 42.0초 만에 생성
- `C_2.ogg`: seed 29292, 22.8초 만에 생성
- `C_3.ogg`: seed 229293, 4.6초 만에 생성 (점검에 걸림: 중간 빈 곳)
### fields/kingdom/night

- 프롬프트: `royal kingdom at night ambient loop, major key, slow hushed tempo, no drums, soft square wave melody, quiet palace at night, instrumental, no vocals, seamless loop`
- bpm 81.6, 조성 D major, 길이 23.5초

- `A_1.ogg`: seed 29301, 22.8초 만에 생성
- `A_2.ogg`: seed 29302, 2.7초 만에 생성
- `A_3.ogg`: seed 29303, 2.7초 만에 생성
- `B_1.ogg`: seed 29301, 17.9초 만에 생성
- `B_2.ogg`: seed 29302, 1.7초 만에 생성
- `B_3.ogg`: seed 229303, 1.7초 만에 생성
- `C_1.ogg`: seed 29301, 42.1초 만에 생성
- `C_2.ogg`: seed 29302, 22.8초 만에 생성
- `C_3.ogg`: seed 29303, 20.9초 만에 생성
### fields/hut/calm

- 프롬프트: `quiet lonely hut theme ambient loop, dorian mode, sine wave melody over a held bass, soft triangle pad, long echo, intimate and solitary, instrumental, no vocals, seamless loop`
- bpm 64, 조성 A minor, 길이 30.0초

- `A_1.ogg`: seed 130311, 2.8초 만에 생성
- `A_2.ogg`: seed 30312, 2.8초 만에 생성
- `A_3.ogg`: seed 130313, 2.9초 만에 생성
- `B_1.ogg`: seed 30311, 18.0초 만에 생성
- `B_2.ogg`: seed 30312, 1.9초 만에 생성
- `B_3.ogg`: seed 30313, 1.8초 만에 생성
- `C_1.ogg`: seed 30311, 43.5초 만에 생성
- `C_2.ogg`: seed 30312, 25.0초 만에 생성
- `C_3.ogg`: seed 30313, 24.0초 만에 생성
### fields/hut/battle

- 프롬프트: `hut battle loop, dorian mode, driving distorted bass, urgent square wave lead, fast arpeggio, lonely tension turned urgent, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 64, 조성 A minor, 길이 30.0초

- `A_1.ogg`: seed 30321, 23.0초 만에 생성
- `A_2.ogg`: seed 30322, 2.8초 만에 생성
- `A_3.ogg`: seed 230323, 2.8초 만에 생성
- `B_1.ogg`: seed 30321, 18.0초 만에 생성
- `B_2.ogg`: seed 30322, 1.8초 만에 생성
- `B_3.ogg`: seed 30323, 1.8초 만에 생성
- `C_1.ogg`: seed 30321, 43.1초 만에 생성
- `C_2.ogg`: seed 30322, 24.1초 만에 생성
- `C_3.ogg`: seed 30323, 24.0초 만에 생성
### fields/hut/night

- 프롬프트: `hut at night ambient loop, dorian mode, very slow hushed tempo, no drums, faint sine melody, deep solitude, instrumental, no vocals, seamless loop`
- bpm 54.4, 조성 A minor, 길이 35.3초

- `A_1.ogg`: seed 230331, 3.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 30332, 3.0초 만에 생성
- `A_3.ogg`: seed 30333, 3.1초 만에 생성
- `B_1.ogg`: seed 30331, 18.1초 만에 생성
- `B_2.ogg`: seed 30332, 2.0초 만에 생성
- `B_3.ogg`: seed 30333, 1.9초 만에 생성
- `C_1.ogg`: seed 130331, 24.1초 만에 생성
- `C_2.ogg`: seed 30332, 24.2초 만에 생성
- `C_3.ogg`: seed 130333, 24.1초 만에 생성
### fields/nest/calm

- 프롬프트: `uneasy demon nest theme ambient loop, harmonic minor scale, dark pulse melody, low sawtooth drone, slow hand drum tom, ominous and low, instrumental, no vocals, seamless loop`
- bpm 70, 조성 F# minor, 길이 27.4초

- `A_1.ogg`: seed 130341, 2.7초 만에 생성
- `A_2.ogg`: seed 30342, 2.8초 만에 생성
- `A_3.ogg`: seed 30343, 2.8초 만에 생성
- `B_1.ogg`: seed 30341, 17.9초 만에 생성
- `B_2.ogg`: seed 30342, 1.8초 만에 생성
- `B_3.ogg`: seed 30343, 1.8초 만에 생성
- `C_1.ogg`: seed 30341, 43.0초 만에 생성
- `C_2.ogg`: seed 130342, 23.0초 만에 생성
- `C_3.ogg`: seed 30343, 22.9초 만에 생성
### fields/nest/battle

- 프롬프트: `demon nest battle loop, harmonic minor scale, driving distorted bass, urgent square wave lead, fast arpeggio over the low drone, menacing and tense, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 70, 조성 F# minor, 길이 27.4초

- `A_1.ogg`: seed 230351, 2.8초 만에 생성
- `A_2.ogg`: seed 30352, 2.8초 만에 생성
- `A_3.ogg`: seed 30353, 2.8초 만에 생성
- `B_1.ogg`: seed 30351, 17.9초 만에 생성
- `B_2.ogg`: seed 30352, 1.8초 만에 생성
- `B_3.ogg`: seed 30353, 1.8초 만에 생성
- `C_1.ogg`: seed 30351, 43.1초 만에 생성
- `C_2.ogg`: seed 30352, 22.9초 만에 생성
- `C_3.ogg`: seed 30353, 23.0초 만에 생성
### fields/nest/night

- 프롬프트: `demon nest at night ambient loop, harmonic minor scale, slow hushed tempo, no drums, faint pulse melody over a quiet drone, unsettling stillness, instrumental, no vocals, seamless loop`
- bpm 59.5, 조성 F# minor, 길이 32.3초

- `A_1.ogg`: seed 30361, 23.1초 만에 생성
- `A_2.ogg`: seed 230362, 2.9초 만에 생성
- `A_3.ogg`: seed 30363, 2.9초 만에 생성
- `B_1.ogg`: seed 30361, 18.0초 만에 생성
- `B_2.ogg`: seed 30362, 1.9초 만에 생성
- `B_3.ogg`: seed 30363, 1.9초 만에 생성
- `C_1.ogg`: seed 230361, 24.0초 만에 생성
- `C_2.ogg`: seed 230362, 24.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 230363, 24.0초 만에 생성
### fields/harbor/calm

- 프롬프트: `misty harbor theme ambient loop, mixolydian mode, lilting triangle melody, arpeggios rolling in triplets like water, slow rocking bass, soft sine pad, foggy seaside atmosphere, instrumental, no vocals, seamless loop`
- bpm 80, 조성 B major, 길이 24.0초

- `A_1.ogg`: seed 30371, 22.9초 만에 생성
- `A_2.ogg`: seed 30372, 2.7초 만에 생성
- `A_3.ogg`: seed 30373, 2.7초 만에 생성
- `B_1.ogg`: seed 30371, 17.8초 만에 생성
- `B_2.ogg`: seed 30372, 1.7초 만에 생성
- `B_3.ogg`: seed 30373, 1.7초 만에 생성
- `C_1.ogg`: seed 30371, 42.9초 만에 생성
- `C_2.ogg`: seed 230372, 22.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 30373, 22.8초 만에 생성
### fields/harbor/battle

- 프롬프트: `harbor battle loop, mixolydian mode, driving distorted bass, urgent square wave lead, fast rolling triplet arpeggio, stormy tension, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 80, 조성 B major, 길이 24.0초

- `A_1.ogg`: seed 30381, 22.8초 만에 생성
- `A_2.ogg`: seed 130382, 2.7초 만에 생성
- `A_3.ogg`: seed 30383, 2.7초 만에 생성
- `B_1.ogg`: seed 30381, 17.8초 만에 생성
- `B_2.ogg`: seed 30382, 1.7초 만에 생성
- `B_3.ogg`: seed 30383, 1.7초 만에 생성
- `C_1.ogg`: seed 230381, 22.9초 만에 생성
- `C_2.ogg`: seed 30382, 22.9초 만에 생성
- `C_3.ogg`: seed 130383, 22.9초 만에 생성
### fields/harbor/night

- 프롬프트: `harbor at night ambient loop, mixolydian mode, slow hushed tempo, no drums, soft triangle melody, quiet foggy pier at night, instrumental, no vocals, seamless loop`
- bpm 68, 조성 B major, 길이 28.2초

- `A_1.ogg`: seed 30391, 23.0초 만에 생성
- `A_2.ogg`: seed 230392, 2.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 30393, 2.8초 만에 생성
- `B_1.ogg`: seed 30391, 17.9초 만에 생성
- `B_2.ogg`: seed 30392, 1.8초 만에 생성
- `B_3.ogg`: seed 30393, 1.8초 만에 생성
- `C_1.ogg`: seed 30391, 43.1초 만에 생성
- `C_2.ogg`: seed 30392, 23.0초 만에 생성
- `C_3.ogg`: seed 30393, 23.0초 만에 생성
### fields/ruins/calm

- 프롬프트: `forgotten temple ruins theme ambient loop, lydian mode, very slow tempo, bell melody over a held sine bass, wide cavernous echo, ancient and solemn, instrumental, no vocals, seamless loop`
- bpm 58, 조성 D major, 길이 33.1초

- `A_1.ogg`: seed 30401, 23.1초 만에 생성
- `A_2.ogg`: seed 230402, 2.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 230403, 2.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 30401, 18.0초 만에 생성
- `B_2.ogg`: seed 30402, 1.9초 만에 생성
- `B_3.ogg`: seed 30403, 1.9초 만에 생성
- `C_1.ogg`: seed 30401, 43.2초 만에 생성
- `C_2.ogg`: seed 30402, 24.0초 만에 생성
- `C_3.ogg`: seed 130403, 23.1초 만에 생성
### fields/ruins/battle

- 프롬프트: `temple ruins battle loop, lydian mode, driving distorted bass, urgent square wave lead, fast arpeggio under the wide echo, ancient dread turned urgent, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 58, 조성 D major, 길이 33.1초

- `A_1.ogg`: seed 230411, 3.0초 만에 생성
- `A_2.ogg`: seed 130412, 3.0초 만에 생성
- `A_3.ogg`: seed 130413, 2.9초 만에 생성
- `B_1.ogg`: seed 30411, 18.0초 만에 생성
- `B_2.ogg`: seed 30412, 2.0초 만에 생성
- `B_3.ogg`: seed 30413, 1.9초 만에 생성
- `C_1.ogg`: seed 30411, 43.2초 만에 생성
- `C_2.ogg`: seed 30412, 24.0초 만에 생성
- `C_3.ogg`: seed 30413, 24.1초 만에 생성
### fields/ruins/night

- 프롬프트: `temple ruins at night ambient loop, lydian mode, extremely slow hushed tempo, no drums, faint bell melody, vast silent ruins, instrumental, no vocals, seamless loop`
- bpm 49.3, 조성 D major, 길이 38.9초

- `A_1.ogg`: seed 230421, 4.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 230422, 4.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 230423, 4.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 30421, 18.1초 만에 생성
- `B_2.ogg`: seed 30422, 2.1초 만에 생성
- `B_3.ogg`: seed 30423, 2.0초 만에 생성
- `C_1.ogg`: seed 130421, 24.1초 만에 생성
- `C_2.ogg`: seed 230422, 23.4초 만에 생성
- `C_3.ogg`: seed 130423, 23.4초 만에 생성
### fields/mine/calm

- 프롬프트: `mining work song theme ambient loop, dorian mode, pulse wave melody, walking bass, hammer tek percussion on the beat, sturdy and rhythmic, instrumental, no vocals, seamless loop`
- bpm 100, 조성 G minor, 길이 19.2초

- `A_1.ogg`: seed 30431, 22.7초 만에 생성
- `A_2.ogg`: seed 30432, 2.6초 만에 생성
- `A_3.ogg`: seed 130433, 2.6초 만에 생성
- `B_1.ogg`: seed 30431, 17.8초 만에 생성
- `B_2.ogg`: seed 30432, 1.6초 만에 생성
- `B_3.ogg`: seed 30433, 1.6초 만에 생성
- `C_1.ogg`: seed 130431, 22.7초 만에 생성
- `C_2.ogg`: seed 30432, 20.9초 만에 생성
- `C_3.ogg`: seed 30433, 4.6초 만에 생성
### fields/mine/battle

- 프롬프트: `mine battle loop, dorian mode, driving distorted bass, urgent square wave lead, fast arpeggio, work song turned frantic, same tempo and length as the calm theme for a seamless crossfade, instrumental, no vocals, seamless loop`
- bpm 100, 조성 G minor, 길이 19.2초

- `A_1.ogg`: seed 30441, 22.8초 만에 생성
- `A_2.ogg`: seed 130442, 2.6초 만에 생성
- `A_3.ogg`: seed 30443, 2.6초 만에 생성
- `B_1.ogg`: seed 30441, 17.7초 만에 생성
- `B_2.ogg`: seed 30442, 1.6초 만에 생성
- `B_3.ogg`: seed 30443, 1.6초 만에 생성
- `C_1.ogg`: seed 30441, 41.8초 만에 생성
- `C_2.ogg`: seed 30442, 22.8초 만에 생성
- `C_3.ogg`: seed 30443, 20.8초 만에 생성
### fields/mine/night

- 프롬프트: `mine at night ambient loop, dorian mode, slow hushed tempo, no drums, soft pulse melody, quiet empty shaft at night, instrumental, no vocals, seamless loop`
- bpm 85, 조성 G minor, 길이 22.6초

- `A_1.ogg`: seed 30451, 23.1초 만에 생성
- `A_2.ogg`: seed 30452, 2.7초 만에 생성
- `A_3.ogg`: seed 30453, 2.7초 만에 생성
- `B_1.ogg`: seed 30451, 17.8초 만에 생성
- `B_2.ogg`: seed 30452, 1.7초 만에 생성
- `B_3.ogg`: seed 30453, 1.7초 만에 생성
- `C_1.ogg`: seed 30451, 43.0초 만에 생성
- `C_2.ogg`: seed 30452, 22.8초 만에 생성
- `C_3.ogg`: seed 30453, 21.8초 만에 생성
### endings/dawn

- 프롬프트: `hopeful dawn ending theme, major key, triangle wave melody, pulse arpeggio, soft pad swelling underneath, light percussion, uplifting and bright, the village's morning opened wide, instrumental, no vocals, loop`
- bpm 84, 조성 C major, 길이 22.9초

- `A_1.ogg`: seed 131461, 2.7초 만에 생성
- `A_2.ogg`: seed 231462, 2.7초 만에 생성
- `A_3.ogg`: seed 31463, 2.7초 만에 생성
- `B_1.ogg`: seed 231461, 1.7초 만에 생성
- `B_2.ogg`: seed 231462, 1.7초 만에 생성
- `B_3.ogg`: seed 231463, 1.7초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 231461, 22.8초 만에 생성
- `C_2.ogg`: seed 231462, 22.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 231463, 22.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
### endings/king

- 프롬프트: `solemn returning king ending theme, dorian mode, music box bell melody over held organ chords, slow watcher's drum, stately and quiet, instrumental, no vocals, loop`
- bpm 72, 조성 A minor, 길이 26.7초

- `A_1.ogg`: seed 231471, 2.8초 만에 생성
- `A_2.ogg`: seed 31472, 2.7초 만에 생성
- `A_3.ogg`: seed 231473, 2.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_1.ogg`: seed 31471, 17.9초 만에 생성
- `B_2.ogg`: seed 31472, 1.8초 만에 생성
- `B_3.ogg`: seed 31473, 1.8초 만에 생성
- `C_1.ogg`: seed 231471, 23.0초 만에 생성
- `C_2.ogg`: seed 131472, 22.9초 만에 생성
- `C_3.ogg`: seed 131473, 22.9초 만에 생성
### endings/blade

- 프롬프트: `bleak final blade ending theme, natural minor key, single lone sine melody, long wide echo, very sparse and tragic, almost nothing else, instrumental, no vocals, loop`
- bpm 60, 조성 A minor, 길이 32.0초

- `A_1.ogg`: seed 131481, 2.8초 만에 생성
- `A_2.ogg`: seed 31482, 2.8초 만에 생성
- `A_3.ogg`: seed 31483, 2.9초 만에 생성
- `B_1.ogg`: seed 231481, 1.9초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `B_2.ogg`: seed 31482, 1.9초 만에 생성
- `B_3.ogg`: seed 131483, 1.9초 만에 생성
- `C_1.ogg`: seed 131481, 23.2초 만에 생성
- `C_2.ogg`: seed 31482, 24.0초 만에 생성
- `C_3.ogg`: seed 231483, 24.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
### endings/iron

- 프롬프트: `cold iron peace ending theme, natural minor key, square wave lead, relentless snare that never lets up, grim and marching, instrumental, no vocals, loop`
- bpm 80, 조성 G minor, 길이 24.0초

- `A_1.ogg`: seed 31491, 23.0초 만에 생성
- `A_2.ogg`: seed 31492, 2.7초 만에 생성
- `A_3.ogg`: seed 131493, 2.7초 만에 생성
- `B_1.ogg`: seed 31491, 17.8초 만에 생성
- `B_2.ogg`: seed 31492, 1.7초 만에 생성
- `B_3.ogg`: seed 31493, 1.7초 만에 생성
- `C_1.ogg`: seed 231491, 22.8초 만에 생성
- `C_2.ogg`: seed 31492, 22.8초 만에 생성
- `C_3.ogg`: seed 31493, 22.9초 만에 생성
### scenes/title

- 프롬프트: `main menu title theme, variation on a dark home cave melody, natural minor scale, inviting but mysterious, soft triangle melody, gentle pad, instrumental, no vocals, loop`
- bpm 70, 조성 A minor, 길이 27.4초

- `A_1.ogg`: seed 31501, 22.9초 만에 생성
- `A_2.ogg`: seed 31502, 2.8초 만에 생성
- `A_3.ogg`: seed 131503, 2.8초 만에 생성
- `B_1.ogg`: seed 131501, 1.8초 만에 생성
- `B_2.ogg`: seed 31502, 1.8초 만에 생성
- `B_3.ogg`: seed 31503, 1.8초 만에 생성
- `C_1.ogg`: seed 31501, 43.1초 만에 생성
- `C_2.ogg`: seed 31502, 22.9초 만에 생성
- `C_3.ogg`: seed 31503, 23.0초 만에 생성
### scenes/dungeon

- 프롬프트: `underground dungeon ambient loop, tense and mysterious, slow pulsing dark bass, distant echoing bell, minor key, claustrophobic focus, instrumental, no vocals, seamless loop`
- bpm (없음, 자유 작곡), 조성 (없음), 길이 30.0초

- `B_1.ogg`: seed 31511, 31.7초 만에 생성
- `B_2.ogg`: seed 31512, 1.8초 만에 생성
- `B_3.ogg`: seed 31513, 1.8초 만에 생성
### scenes/dungeon

- 프롬프트: `underground dungeon ambient loop, tense and mysterious, slow pulsing dark bass, distant echoing bell, minor key, claustrophobic focus, instrumental, no vocals, seamless loop`
- bpm 90, 조성 D minor, 길이 30.0초

- `A_1.ogg`: seed 231511, 2.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_2.ogg`: seed 231512, 2.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `A_3.ogg`: seed 231513, 2.8초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_1.ogg`: seed 231511, 23.2초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_2.ogg`: seed 231512, 23.0초 만에 생성 (점검에 걸림: 중간 빈 곳)
- `C_3.ogg`: seed 231513, 23.2초 만에 생성
