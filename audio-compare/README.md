# 효과음 모델 비교 (2026-12-27 LOCAL_TASKS.md)

게임의 소리 파일은 바꾸지 않았다. 이 폴더만 `audio/local-compare` 가지에 올라간다.

## 모델과 라이선스

- **A 지금 쓰는 모델: Stable Audio Open 1.0** (체크포인트 `stable-audio-open-1.0.safetensors`, 이미 있던 것)
- **B Stable Audio 3 Medium** (`stable_audio_3_medium.safetensors`, Comfy-Org 리패키징). Stability AI Community
  License: 연 매출 100만 달러 미만이면 상업적 이용 무료(재배포·파인튜닝·2차 저작물 포함), 결과물 소유권은 만든
  사람에게 있다. 100만 달러를 넘으면 Stability AI의 Enterprise 라이선스가 따로 필요하다. 원문: stability.ai/license
- **C MOSS-SoundEffect v2.0 — 건너뜀.** 모델 가중치 자체는 Apache-2.0(상업 이용 자유)이지만 이 ComfyUI에
  공식으로 들어있는 노드가 없고, 찾은 것은 검토되지 않은 서드파티 커스텀노드(Linchwe/ComfyUI-MOSS-SFX,
  HuizhiXu/comfyui-moss-soundeffect-v2)뿐이었다. 그래픽카드가 있는 이 PC에 낯선 깃허브 코드를 설치하는
  위험을 지지 않기로 하고, 지침이 허락한 대로("ComfyUI에서 안 돌면 건너뛴다") 건너뛰었다.
- **D Stable Audio 3 Small SFX** (`stable_audio_3_small_sfx.safetensors`). B와 같은 Stability AI Community
  License(연 매출 100만 달러 기준)를 쓴다.

같은 영어 프롬프트를 세 모델에 그대로 썼다(공식 템플릿의 Qwen 리프롬프트 단계는 건너뛰었다 — 그걸 쓰면 모델마다
프롬프트가 달라져 비교가 안 된다). B·D는 공식 8스텝 LCM 샘플러 기본값, A는 Stable Audio Open 공식 템플릿의
50스텝 dpmpp_3m_sde_gpu 기본값을 그대로 썼다. 가공은 셋을 같게: 앞뒤 무음을 자르고(ffmpeg silenceremove),
피크 -6dBFS로 맞추고, 모노 44100Hz로 뽑았다.

## 소리별 기록

### 01 samuraicutair

- 프롬프트: `a single fast sharp sword slash cutting through air, quick clean whoosh, no metallic ring, dry transient, short`
- 길이: 0.3초

- `A_1.wav`: seed 1011, 14.2초 만에 생성
- `A_2.wav`: seed 1012, 2.1초 만에 생성
- `A_3.wav`: seed 1013, 3.1초 만에 생성
- `A_4.wav`: seed 1014, 3.2초 만에 생성
- `B_1.wav`: seed 1011, 17.2초 만에 생성
- `B_2.wav`: seed 1012, 1.1초 만에 생성
- `B_3.wav`: seed 1013, 1.1초 만에 생성
- `B_4.wav`: seed 1014, 1.1초 만에 생성
- `D_1.wav`: seed 1011, 5.2초 만에 생성
- `D_2.wav`: seed 1012, 1.1초 만에 생성
- `D_3.wav`: seed 1013, 1.1초 만에 생성
- `D_4.wav`: seed 1014, 1.1초 만에 생성
### 02 bossswing

- 프롬프트: `a huge heavy weapon swinging through the air, massive powerful whoosh, deep and weighty`
- 길이: 0.45초

- `A_1.wav`: seed 1021, 3.1초 만에 생성
- `A_2.wav`: seed 1022, 3.1초 만에 생성
- `A_3.wav`: seed 1023, 3.1초 만에 생성
- `A_4.wav`: seed 1024, 2.1초 만에 생성
- `B_1.wav`: seed 1021, 2.2초 만에 생성
- `B_2.wav`: seed 1022, 1.1초 만에 생성
- `B_3.wav`: seed 1023, 1.1초 만에 생성
- `B_4.wav`: seed 1024, 1.1초 만에 생성
- `D_1.wav`: seed 1021, 1.1초 만에 생성
- `D_2.wav`: seed 1022, 1.1초 만에 생성
- `D_3.wav`: seed 1023, 1.1초 만에 생성
- `D_4.wav`: seed 1024, 1.1초 만에 생성
### 03 kylesheathe

- 프롬프트: `a sword sliding into its sheath, metal against leather, soft click at the very end`
- 길이: 0.45초

- `A_1.wav`: seed 1031, 4.2초 만에 생성
- `A_2.wav`: seed 1032, 3.1초 만에 생성
- `A_3.wav`: seed 1033, 2.3초 만에 생성
- `A_4.wav`: seed 1034, 3.1초 만에 생성
- `B_1.wav`: seed 1031, 3.1초 만에 생성
- `B_2.wav`: seed 1032, 1.1초 만에 생성
- `B_3.wav`: seed 1033, 1.1초 만에 생성
- `B_4.wav`: seed 1034, 1.1초 만에 생성
- `D_1.wav`: seed 1031, 2.1초 만에 생성
- `D_2.wav`: seed 1032, 1.1초 만에 생성
- `D_3.wav`: seed 1033, 1.1초 만에 생성
- `D_4.wav`: seed 1034, 1.1초 만에 생성
### 04 apostleparry

- 프롬프트: `a short hard metal clash, a sword parrying a blow, no long ringing tail afterward`
- 길이: 0.3초

- `A_1.wav`: seed 1041, 3.1초 만에 생성
- `A_2.wav`: seed 1042, 3.3초 만에 생성
- `A_3.wav`: seed 1043, 2.1초 만에 생성
- `A_4.wav`: seed 1044, 2.1초 만에 생성
- `B_1.wav`: seed 1041, 2.1초 만에 생성
- `B_2.wav`: seed 1042, 1.1초 만에 생성
- `B_3.wav`: seed 1043, 1.1초 만에 생성
- `B_4.wav`: seed 1044, 1.1초 만에 생성
- `D_1.wav`: seed 1041, 1.4초 만에 생성
- `D_2.wav`: seed 1042, 1.1초 만에 생성
- `D_3.wav`: seed 1043, 1.1초 만에 생성
- `D_4.wav`: seed 1044, 1.1초 만에 생성
### 05 dash

- 프롬프트: `a fast whoosh of a body dashing past, quick air movement, short gust`
- 길이: 0.3초

- `A_1.wav`: seed 1051, 3.1초 만에 생성
- `A_2.wav`: seed 1052, 2.1초 만에 생성
- `A_3.wav`: seed 1053, 2.3초 만에 생성
- `A_4.wav`: seed 1054, 3.2초 만에 생성
- `B_1.wav`: seed 1051, 2.1초 만에 생성
- `B_2.wav`: seed 1052, 1.1초 만에 생성
- `B_3.wav`: seed 1053, 1.1초 만에 생성
- `B_4.wav`: seed 1054, 1.1초 만에 생성
- `D_1.wav`: seed 1051, 2.1초 만에 생성
- `D_2.wav`: seed 1052, 1.1초 만에 생성
- `D_3.wav`: seed 1053, 1.1초 만에 생성
- `D_4.wav`: seed 1054, 1.1초 만에 생성
### 06 dragonroar

- 프롬프트: `a huge dragon roar, deep guttural monstrous bellow`
- 길이: 2.0초

- `A_1.wav`: seed 1061, 3.2초 만에 생성
- `A_2.wav`: seed 1062, 2.2초 만에 생성
- `A_3.wav`: seed 1063, 2.3초 만에 생성
- `A_4.wav`: seed 1064, 3.1초 만에 생성
- `B_1.wav`: seed 1061, 3.1초 만에 생성
- `B_2.wav`: seed 1062, 1.1초 만에 생성
- `B_3.wav`: seed 1063, 1.1초 만에 생성
- `B_4.wav`: seed 1064, 1.1초 만에 생성
- `D_1.wav`: seed 1061, 2.1초 만에 생성
- `D_2.wav`: seed 1062, 1.1초 만에 생성
- `D_3.wav`: seed 1063, 1.1초 만에 생성
- `D_4.wav`: seed 1064, 1.1초 만에 생성
### 07 colossusslam

- 프롬프트: `a massive heavy slam into the ground, deep impact with rock debris scattering`
- 길이: 0.9초

- `A_1.wav`: seed 1071, 3.1초 만에 생성
- `A_2.wav`: seed 1072, 2.1초 만에 생성
- `A_3.wav`: seed 1073, 2.1초 만에 생성
- `A_4.wav`: seed 1074, 2.1초 만에 생성
- `B_1.wav`: seed 1071, 2.1초 만에 생성
- `B_2.wav`: seed 1072, 1.1초 만에 생성
- `B_3.wav`: seed 1073, 1.1초 만에 생성
- `B_4.wav`: seed 1074, 1.1초 만에 생성
- `D_1.wav`: seed 1071, 1.1초 만에 생성
- `D_2.wav`: seed 1072, 1.1초 만에 생성
- `D_3.wav`: seed 1073, 1.1초 만에 생성
- `D_4.wav`: seed 1074, 1.1초 만에 생성
### 08 icebreak

- 프롬프트: `thick ice cracking and shattering apart into pieces`
- 길이: 0.6초

- `A_1.wav`: seed 1081, 4.2초 만에 생성
- `A_2.wav`: seed 1082, 3.1초 만에 생성
- `A_3.wav`: seed 1083, 3.1초 만에 생성
- `A_4.wav`: seed 1084, 2.1초 만에 생성
- `B_1.wav`: seed 1081, 2.1초 만에 생성
- `B_2.wav`: seed 1082, 1.1초 만에 생성
- `B_3.wav`: seed 1083, 1.1초 만에 생성
- `B_4.wav`: seed 1084, 1.1초 만에 생성
- `D_1.wav`: seed 1081, 2.1초 만에 생성
- `D_2.wav`: seed 1082, 1.1초 만에 생성
- `D_3.wav`: seed 1083, 1.2초 만에 생성
- `D_4.wav`: seed 1084, 1.1초 만에 생성
### 09 thunder

- 프롬프트: `a close lightning strike, sharp crack immediately followed by booming thunder`
- 길이: 0.9초

- `A_1.wav`: seed 1091, 4.1초 만에 생성
- `A_2.wav`: seed 1092, 2.1초 만에 생성
- `A_3.wav`: seed 1093, 2.3초 만에 생성
- `A_4.wav`: seed 1094, 3.1초 만에 생성
- `B_1.wav`: seed 1091, 2.1초 만에 생성
- `B_2.wav`: seed 1092, 1.1초 만에 생성
- `B_3.wav`: seed 1093, 1.1초 만에 생성
- `B_4.wav`: seed 1094, 1.1초 만에 생성
- `D_1.wav`: seed 1091, 1.1초 만에 생성
- `D_2.wav`: seed 1092, 1.3초 만에 생성
- `D_3.wav`: seed 1093, 1.1초 만에 생성
- `D_4.wav`: seed 1094, 1.1초 만에 생성
### 10 heal

- 프롬프트: `a soft gentle healing light, warm rising magical shimmer, short chime without a long bell tail`
- 길이: 0.8초

- `A_1.wav`: seed 1101, 4.2초 만에 생성
- `A_2.wav`: seed 1102, 3.1초 만에 생성
- `A_3.wav`: seed 1103, 3.1초 만에 생성
- `A_4.wav`: seed 1104, 4.2초 만에 생성
- `B_1.wav`: seed 1101, 3.1초 만에 생성
- `B_2.wav`: seed 1102, 1.1초 만에 생성
- `B_3.wav`: seed 1103, 1.1초 만에 생성
- `B_4.wav`: seed 1104, 1.1초 만에 생성
- `D_1.wav`: seed 1101, 1.1초 만에 생성
- `D_2.wav`: seed 1102, 1.1초 만에 생성
- `D_3.wav`: seed 1103, 1.1초 만에 생성
- `D_4.wav`: seed 1104, 1.1초 만에 생성

## C MOSS-SoundEffect v2.0 추가 (2026-12-28)

지난번(2026-12-27)에 ComfyUI 공식 노드가 없어 건너뛴 C를 공식 파이썬 패키지(ComfyUI 밖, 새 가상환경)로 채웠다. 설치 전 코드를 훑었고(요청한 패턴 검색) 밖으로 보내는 코드나 까닭 모를 실행은 없었다. 스텝 100, cfg 4.0, 48kHz로 모델 카드 예제 그대로 만들었다.

### 01_samuraicutair S00 후보

- `C_1.wav`: seed 1011, 41.9초 만에 생성
- `C_2.wav`: seed 1012, 14.7초 만에 생성
- `C_3.wav`: seed 101013, 14.6초 만에 생성
- `C_4.wav`: seed 101014, 14.7초 만에 생성

### 02_bossswing S00 후보

- `C_1.wav`: seed 1021, 14.7초 만에 생성
- `C_2.wav`: seed 1022, 14.6초 만에 생성
- `C_3.wav`: seed 1023, 14.7초 만에 생성
- `C_4.wav`: seed 1024, 14.7초 만에 생성

### 03_kylesheathe S00 후보

- `C_1.wav`: seed 1031, 14.6초 만에 생성
- `C_2.wav`: seed 1032, 14.6초 만에 생성
- `C_3.wav`: seed 1033, 14.7초 만에 생성
- `C_4.wav`: seed 101034, 14.7초 만에 생성

### 04_apostleparry S00 후보

- `C_1.wav`: seed 1041, 14.7초 만에 생성
- `C_2.wav`: seed 1042, 14.7초 만에 생성
- `C_3.wav`: seed 1043, 14.7초 만에 생성
- `C_4.wav`: seed 1044, 14.7초 만에 생성

### 05_dash S00 후보

- `C_1.wav`: seed 1051, 14.6초 만에 생성
- `C_2.wav`: seed 1052, 14.7초 만에 생성
- `C_3.wav`: seed 101053, 14.6초 만에 생성
- `C_4.wav`: seed 1054, 14.7초 만에 생성

### 06_dragonroar S00 후보

- `C_1.wav`: seed 1061, 14.7초 만에 생성
- `C_2.wav`: seed 1062, 14.7초 만에 생성
- `C_3.wav`: seed 1063, 14.7초 만에 생성
- `C_4.wav`: seed 1064, 14.7초 만에 생성

### 07_colossusslam S00 후보

- `C_1.wav`: seed 1071, 14.7초 만에 생성
- `C_2.wav`: seed 1072, 14.7초 만에 생성
- `C_3.wav`: seed 1073, 14.7초 만에 생성
- `C_4.wav`: seed 1074, 14.7초 만에 생성

### 08_icebreak S00 후보

- `C_1.wav`: seed 1081, 14.7초 만에 생성
- `C_2.wav`: seed 1082, 14.7초 만에 생성
- `C_3.wav`: seed 1083, 14.7초 만에 생성
- `C_4.wav`: seed 1084, 14.7초 만에 생성

### 09_thunder S00 후보

- `C_1.wav`: seed 1091, 14.7초 만에 생성
- `C_2.wav`: seed 1092, 14.7초 만에 생성
- `C_3.wav`: seed 1093, 14.7초 만에 생성
- `C_4.wav`: seed 1094, 14.7초 만에 생성

### 10_heal S00 후보

- `C_1.wav`: seed 1101, 14.7초 만에 생성
- `C_2.wav`: seed 1102, 14.7초 만에 생성
- `C_3.wav`: seed 1103, 14.7초 만에 생성
- `C_4.wav`: seed 1104, 14.7초 만에 생성

### sfx/Dig S01 후보

- `C_3.wav`: seed 202013, 14.6초 만에 생성
- `C_4.wav`: seed 202014, 14.6초 만에 생성 (점검에 걸림: 길이 미달(0.06s < 0.15s))
- `D_1.wav`: seed 202011, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.05s < 0.15s))
- `D_2.wav`: seed 102012, 1.3초 만에 생성
- `D_3.wav`: seed 202013, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.05s < 0.15s))
- `D_4.wav`: seed 202014, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.08s < 0.15s))

### sfx/Break S01 후보

- `A_1.wav`: seed 2021, 16.4초 만에 생성
- `A_2.wav`: seed 2022, 5.3초 만에 생성
- `A_3.wav`: seed 2023, 5.3초 만에 생성
- `A_4.wav`: seed 2024, 5.4초 만에 생성
- `B_1.wav`: seed 2021, 16.6초 만에 생성
- `B_2.wav`: seed 2022, 2.4초 만에 생성
- `B_3.wav`: seed 2023, 2.3초 만에 생성
- `B_4.wav`: seed 2024, 2.3초 만에 생성
- `C_1.wav`: seed 2021, 15.5초 만에 생성
- `C_2.wav`: seed 2022, 15.2초 만에 생성
- `C_3.wav`: seed 2023, 15.2초 만에 생성
- `C_4.wav`: seed 2024, 15.2초 만에 생성
- `D_1.wav`: seed 2021, 6.3초 만에 생성
- `D_2.wav`: seed 2022, 1.3초 만에 생성
- `D_3.wav`: seed 2023, 1.3초 만에 생성
- `D_4.wav`: seed 2024, 1.3초 만에 생성

### sfx/Pickup S01 후보

- `A_1.wav`: seed 102031, 5.4초 만에 생성
- `A_2.wav`: seed 2032, 5.4초 만에 생성
- `A_3.wav`: seed 2033, 5.4초 만에 생성
- `A_4.wav`: seed 2034, 5.4초 만에 생성
- `B_1.wav`: seed 202031, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.01s < 0.15s))
- `B_2.wav`: seed 202032, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.02s < 0.15s))
- `B_3.wav`: seed 202033, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `B_4.wav`: seed 202034, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `C_1.wav`: seed 202031, 15.2초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `C_2.wav`: seed 202032, 15.2초 만에 생성 (점검에 걸림: 길이 미달(0.04s < 0.15s))
- `C_3.wav`: seed 202033, 15.2초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `C_4.wav`: seed 2034, 15.2초 만에 생성
- `D_1.wav`: seed 202031, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_2.wav`: seed 202032, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_3.wav`: seed 202033, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_4.wav`: seed 202034, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))

### sfx/Place S01 후보

- `A_1.wav`: seed 2041, 14.4초 만에 생성
- `A_2.wav`: seed 2042, 5.4초 만에 생성
- `A_3.wav`: seed 2043, 5.3초 만에 생성
- `A_4.wav`: seed 2044, 5.3초 만에 생성
- `B_1.wav`: seed 2041, 14.5초 만에 생성
- `B_2.wav`: seed 202042, 2.3초 만에 생성
- `B_3.wav`: seed 2043, 2.3초 만에 생성
- `B_4.wav`: seed 102044, 2.3초 만에 생성
- `C_1.wav`: seed 102041, 15.0초 만에 생성
- `C_2.wav`: seed 2042, 15.1초 만에 생성
- `C_3.wav`: seed 2043, 15.1초 만에 생성
- `C_4.wav`: seed 2044, 15.1초 만에 생성
- `D_1.wav`: seed 202041, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.06s < 0.15s))
- `D_2.wav`: seed 202042, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.06s < 0.15s))
- `D_3.wav`: seed 202043, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.06s < 0.15s))
- `D_4.wav`: seed 202044, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.06s < 0.15s))

### sfx/Craft S01 후보

- `A_1.wav`: seed 102051, 5.4초 만에 생성
- `A_2.wav`: seed 2052, 5.4초 만에 생성
- `A_3.wav`: seed 2053, 5.3초 만에 생성
- `A_4.wav`: seed 102054, 5.3초 만에 생성
- `B_1.wav`: seed 2051, 15.4초 만에 생성
- `B_2.wav`: seed 2052, 2.3초 만에 생성
- `B_3.wav`: seed 2053, 2.3초 만에 생성
- `B_4.wav`: seed 2054, 2.3초 만에 생성
- `C_1.wav`: seed 2051, 15.4초 만에 생성
- `C_2.wav`: seed 2052, 15.1초 만에 생성
- `C_3.wav`: seed 2053, 15.1초 만에 생성
- `C_4.wav`: seed 2054, 15.1초 만에 생성
- `D_1.wav`: seed 2051, 5.5초 만에 생성
- `D_2.wav`: seed 2052, 1.3초 만에 생성
- `D_3.wav`: seed 2053, 1.3초 만에 생성
- `D_4.wav`: seed 2054, 1.3초 만에 생성

### sfx/Click S01 후보

- `A_1.wav`: seed 202061, 5.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `A_2.wav`: seed 102062, 5.3초 만에 생성
- `A_3.wav`: seed 2063, 5.4초 만에 생성
- `A_4.wav`: seed 102064, 5.4초 만에 생성
- `B_1.wav`: seed 202061, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `B_2.wav`: seed 202062, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `B_3.wav`: seed 202063, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `B_4.wav`: seed 202064, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.01s < 0.15s))
- `C_1.wav`: seed 202061, 15.2초 만에 생성 (점검에 걸림: 길이 미달(0.02s < 0.15s))
- `C_2.wav`: seed 2062, 15.2초 만에 생성
- `C_3.wav`: seed 202063, 15.1초 만에 생성 (점검에 걸림: 길이 미달(0.01s < 0.15s))
- `C_4.wav`: seed 202064, 15.2초 만에 생성 (점검에 걸림: 길이 미달(0.06s < 0.15s))
- `D_1.wav`: seed 202061, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_2.wav`: seed 202062, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_3.wav`: seed 202063, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_4.wav`: seed 202064, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))

### sfx/Down S01 후보

- `A_1.wav`: seed 2071, 14.4초 만에 생성
- `A_2.wav`: seed 2072, 5.3초 만에 생성
- `A_3.wav`: seed 2073, 5.4초 만에 생성
- `A_4.wav`: seed 2074, 5.4초 만에 생성
- `B_1.wav`: seed 2071, 13.5초 만에 생성
- `B_2.wav`: seed 2072, 2.3초 만에 생성
- `B_3.wav`: seed 2073, 2.3초 만에 생성
- `B_4.wav`: seed 2074, 2.4초 만에 생성
- `C_1.wav`: seed 2071, 24.2초 만에 생성
- `C_2.wav`: seed 2072, 24.1초 만에 생성
- `C_3.wav`: seed 2073, 24.0초 만에 생성
- `C_4.wav`: seed 2074, 24.2초 만에 생성
- `D_1.wav`: seed 2071, 5.5초 만에 생성
- `D_2.wav`: seed 2072, 1.3초 만에 생성
- `D_3.wav`: seed 2073, 1.3초 만에 생성
- `D_4.wav`: seed 2074, 1.3초 만에 생성

### sfx/Victory S01 후보

- `A_1.wav`: seed 102081, 5.4초 만에 생성
- `A_2.wav`: seed 2082, 5.4초 만에 생성
- `A_3.wav`: seed 2083, 5.4초 만에 생성
- `A_4.wav`: seed 2084, 5.3초 만에 생성
- `B_1.wav`: seed 2081, 14.4초 만에 생성
- `B_2.wav`: seed 2082, 2.4초 만에 생성
- `B_3.wav`: seed 2083, 2.4초 만에 생성
- `B_4.wav`: seed 2084, 2.3초 만에 생성
- `C_1.wav`: seed 2081, 24.1초 만에 생성
- `C_2.wav`: seed 2082, 24.0초 만에 생성
- `C_3.wav`: seed 2083, 24.0초 만에 생성
- `C_4.wav`: seed 2084, 24.3초 만에 생성
- `D_1.wav`: seed 2081, 6.4초 만에 생성
- `D_2.wav`: seed 102082, 1.3초 만에 생성
- `D_3.wav`: seed 2083, 1.3초 만에 생성
- `D_4.wav`: seed 202084, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.46s < 0.75s))

### sfx/Harvest S01 후보

- `A_1.wav`: seed 2091, 13.5초 만에 생성
- `A_2.wav`: seed 2092, 5.3초 만에 생성
- `A_3.wav`: seed 2093, 5.3초 만에 생성
- `A_4.wav`: seed 2094, 5.3초 만에 생성
- `B_1.wav`: seed 2091, 14.4초 만에 생성
- `B_2.wav`: seed 2092, 2.3초 만에 생성
- `B_3.wav`: seed 2093, 2.3초 만에 생성
- `B_4.wav`: seed 2094, 2.4초 만에 생성
- `C_1.wav`: seed 2091, 15.2초 만에 생성
- `C_2.wav`: seed 2092, 15.1초 만에 생성
- `C_3.wav`: seed 2093, 15.1초 만에 생성
- `C_4.wav`: seed 102094, 15.1초 만에 생성
- `D_1.wav`: seed 2091, 5.5초 만에 생성
- `D_2.wav`: seed 2092, 1.3초 만에 생성
- `D_3.wav`: seed 2093, 1.3초 만에 생성
- `D_4.wav`: seed 2094, 1.3초 만에 생성

### sfx/Water S01 후보

- `A_1.wav`: seed 2101, 14.5초 만에 생성
- `A_2.wav`: seed 2102, 5.4초 만에 생성
- `A_3.wav`: seed 2103, 5.4초 만에 생성
- `A_4.wav`: seed 2104, 5.4초 만에 생성
- `B_1.wav`: seed 2101, 14.4초 만에 생성
- `B_2.wav`: seed 2102, 2.4초 만에 생성
- `B_3.wav`: seed 2103, 2.3초 만에 생성
- `B_4.wav`: seed 2104, 2.3초 만에 생성
- `C_1.wav`: seed 2101, 23.4초 만에 생성
- `C_2.wav`: seed 2102, 23.5초 만에 생성
- `C_3.wav`: seed 2103, 23.3초 만에 생성
- `C_4.wav`: seed 2104, 23.2초 만에 생성
- `D_1.wav`: seed 2101, 5.5초 만에 생성
- `D_2.wav`: seed 2102, 1.3초 만에 생성
- `D_3.wav`: seed 2103, 1.3초 만에 생성
- `D_4.wav`: seed 2104, 1.3초 만에 생성

### sfx/Eat S01 후보

- `A_1.wav`: seed 2111, 13.4초 만에 생성
- `A_2.wav`: seed 2112, 5.4초 만에 생성
- `A_3.wav`: seed 2113, 5.4초 만에 생성
- `A_4.wav`: seed 102114, 5.3초 만에 생성
- `B_1.wav`: seed 2111, 14.5초 만에 생성
- `B_2.wav`: seed 2112, 2.3초 만에 생성
- `B_3.wav`: seed 2113, 2.3초 만에 생성
- `B_4.wav`: seed 2114, 2.3초 만에 생성
- `C_1.wav`: seed 2111, 15.3초 만에 생성
- `C_2.wav`: seed 102112, 15.2초 만에 생성
- `C_3.wav`: seed 2113, 15.2초 만에 생성
- `C_4.wav`: seed 2114, 15.2초 만에 생성
- `D_1.wav`: seed 202111, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.20s < 0.20s))
- `D_2.wav`: seed 102112, 1.3초 만에 생성
- `D_3.wav`: seed 202113, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.14s < 0.20s))
- `D_4.wav`: seed 2114, 1.3초 만에 생성

### sfx/Step S01 후보

- `A_1.wav`: seed 2121, 14.4초 만에 생성
- `A_2.wav`: seed 2122, 5.3초 만에 생성
- `A_3.wav`: seed 2123, 5.4초 만에 생성
- `A_4.wav`: seed 2124, 5.3초 만에 생성
- `B_1.wav`: seed 2121, 14.4초 만에 생성
- `B_2.wav`: seed 2122, 2.3초 만에 생성
- `B_3.wav`: seed 2123, 2.3초 만에 생성
- `B_4.wav`: seed 2124, 2.3초 만에 생성
- `C_1.wav`: seed 2121, 23.7초 만에 생성
- `C_2.wav`: seed 102122, 23.7초 만에 생성
- `C_3.wav`: seed 2123, 23.6초 만에 생성
- `C_4.wav`: seed 2124, 23.5초 만에 생성
- `D_1.wav`: seed 202121, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.01s < 0.15s))
- `D_2.wav`: seed 202122, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_3.wav`: seed 202123, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.10s < 0.15s))
- `D_4.wav`: seed 202124, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.01s < 0.15s))

### sfx/LevelUp S01 후보

- `A_1.wav`: seed 2131, 14.4초 만에 생성
- `A_2.wav`: seed 2132, 5.4초 만에 생성
- `A_3.wav`: seed 2133, 5.3초 만에 생성
- `A_4.wav`: seed 2134, 5.3초 만에 생성
- `B_1.wav`: seed 2131, 14.4초 만에 생성
- `B_2.wav`: seed 2132, 2.3초 만에 생성
- `B_3.wav`: seed 2133, 2.3초 만에 생성
- `B_4.wav`: seed 102134, 2.5초 만에 생성
- `C_1.wav`: seed 2131, 23.6초 만에 생성
- `C_2.wav`: seed 2132, 23.5초 만에 생성
- `C_3.wav`: seed 2133, 23.6초 만에 생성
- `C_4.wav`: seed 2134, 23.6초 만에 생성
- `D_1.wav`: seed 2131, 5.5초 만에 생성
- `D_2.wav`: seed 2132, 1.3초 만에 생성
- `D_3.wav`: seed 2133, 1.3초 만에 생성
- `D_4.wav`: seed 2134, 1.3초 만에 생성

### sfx/Cast S01 후보

- `A_1.wav`: seed 2141, 14.5초 만에 생성
- `A_2.wav`: seed 2142, 5.4초 만에 생성
- `A_3.wav`: seed 2143, 5.4초 만에 생성
- `A_4.wav`: seed 2144, 5.4초 만에 생성
- `B_1.wav`: seed 2141, 14.5초 만에 생성
- `B_2.wav`: seed 2142, 2.3초 만에 생성
- `B_3.wav`: seed 2143, 2.3초 만에 생성
- `B_4.wav`: seed 2144, 2.3초 만에 생성
- `C_1.wav`: seed 2141, 23.8초 만에 생성
- `C_2.wav`: seed 2142, 23.6초 만에 생성
- `C_3.wav`: seed 2143, 23.5초 만에 생성
- `C_4.wav`: seed 2144, 23.6초 만에 생성
- `D_1.wav`: seed 202141, 1.3초 만에 생성
- `D_2.wav`: seed 2142, 1.3초 만에 생성
- `D_3.wav`: seed 2143, 1.3초 만에 생성
- `D_4.wav`: seed 102144, 1.3초 만에 생성

### sfx/Bite S01 후보

- `A_1.wav`: seed 2151, 14.5초 만에 생성
- `A_2.wav`: seed 2152, 5.4초 만에 생성
- `A_3.wav`: seed 2153, 5.4초 만에 생성
- `A_4.wav`: seed 2154, 5.3초 만에 생성
- `B_1.wav`: seed 2151, 17.5초 만에 생성
- `B_2.wav`: seed 2152, 1.4초 만에 생성
- `B_3.wav`: seed 2153, 2.3초 만에 생성
- `B_4.wav`: seed 2154, 2.3초 만에 생성
- `C_1.wav`: seed 2151, 15.5초 만에 생성
- `C_2.wav`: seed 2152, 15.1초 만에 생성
- `C_3.wav`: seed 2153, 15.1초 만에 생성
- `C_4.wav`: seed 2154, 15.1초 만에 생성
- `D_1.wav`: seed 2151, 6.3초 만에 생성
- `D_2.wav`: seed 2152, 1.3초 만에 생성
- `D_3.wav`: seed 2153, 1.3초 만에 생성
- `D_4.wav`: seed 2154, 1.3초 만에 생성

### sfx/Splash S01 후보

- `A_1.wav`: seed 102161, 5.3초 만에 생성
- `A_2.wav`: seed 2162, 5.4초 만에 생성
- `A_3.wav`: seed 2163, 5.4초 만에 생성
- `A_4.wav`: seed 102164, 5.3초 만에 생성
- `B_1.wav`: seed 2161, 16.4초 만에 생성
- `B_2.wav`: seed 2162, 2.3초 만에 생성
- `B_3.wav`: seed 2163, 2.3초 만에 생성
- `B_4.wav`: seed 2164, 2.4초 만에 생성
- `C_1.wav`: seed 2161, 15.4초 만에 생성
- `C_2.wav`: seed 102162, 15.1초 만에 생성
- `C_3.wav`: seed 2163, 15.1초 만에 생성
- `C_4.wav`: seed 2164, 15.1초 만에 생성
- `D_1.wav`: seed 2161, 5.5초 만에 생성
- `D_2.wav`: seed 2162, 1.3초 만에 생성
- `D_3.wav`: seed 2163, 1.3초 만에 생성
- `D_4.wav`: seed 2164, 1.3초 만에 생성

### sfx/Learn S01 후보

- `A_1.wav`: seed 2171, 14.5초 만에 생성
- `A_2.wav`: seed 2172, 5.4초 만에 생성
- `A_3.wav`: seed 2173, 5.3초 만에 생성
- `A_4.wav`: seed 2174, 5.4초 만에 생성
- `B_1.wav`: seed 2171, 16.5초 만에 생성
- `B_2.wav`: seed 2172, 2.3초 만에 생성
- `B_3.wav`: seed 2173, 2.3초 만에 생성
- `B_4.wav`: seed 2174, 2.4초 만에 생성
- `C_1.wav`: seed 2171, 15.6초 만에 생성
- `C_2.wav`: seed 2172, 15.1초 만에 생성
- `C_3.wav`: seed 102173, 15.1초 만에 생성
- `C_4.wav`: seed 2174, 15.2초 만에 생성
- `D_1.wav`: seed 202171, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.36s < 0.40s))
- `D_2.wav`: seed 2172, 1.3초 만에 생성
- `D_3.wav`: seed 2173, 1.3초 만에 생성
- `D_4.wav`: seed 202174, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.39s < 0.40s))

### sfx/Story S01 후보

- `A_1.wav`: seed 2181, 15.6초 만에 생성
- `A_2.wav`: seed 2182, 5.3초 만에 생성
- `A_3.wav`: seed 2183, 5.3초 만에 생성
- `A_4.wav`: seed 2184, 5.4초 만에 생성
- `B_1.wav`: seed 2181, 17.5초 만에 생성
- `B_2.wav`: seed 2182, 2.3초 만에 생성
- `B_3.wav`: seed 2183, 2.3초 만에 생성
- `B_4.wav`: seed 2184, 2.4초 만에 생성
- `C_1.wav`: seed 2181, 15.7초 만에 생성
- `C_2.wav`: seed 2182, 15.1초 만에 생성
- `C_3.wav`: seed 2183, 15.2초 만에 생성
- `C_4.wav`: seed 2184, 15.2초 만에 생성
- `D_1.wav`: seed 2181, 6.4초 만에 생성
- `D_2.wav`: seed 2182, 1.3초 만에 생성
- `D_3.wav`: seed 2183, 1.3초 만에 생성
- `D_4.wav`: seed 2184, 1.3초 만에 생성

### sfx/Door S01 후보

- `A_1.wav`: seed 102191, 5.3초 만에 생성
- `A_2.wav`: seed 2192, 5.4초 만에 생성
- `A_3.wav`: seed 102193, 5.4초 만에 생성
- `A_4.wav`: seed 2194, 5.3초 만에 생성
- `B_1.wav`: seed 2191, 17.5초 만에 생성
- `B_2.wav`: seed 2192, 2.3초 만에 생성
- `B_3.wav`: seed 2193, 1.3초 만에 생성
- `B_4.wav`: seed 2194, 2.4초 만에 생성
- `C_1.wav`: seed 2191, 15.7초 만에 생성
- `C_2.wav`: seed 2192, 15.1초 만에 생성
- `C_3.wav`: seed 2193, 15.1초 만에 생성
- `C_4.wav`: seed 2194, 15.1초 만에 생성
- `D_1.wav`: seed 2191, 5.6초 만에 생성
- `D_2.wav`: seed 2192, 1.3초 만에 생성
- `D_3.wav`: seed 2193, 1.3초 만에 생성
- `D_4.wav`: seed 2194, 1.3초 만에 생성

### sfx/DoorShut S01 후보

- `A_1.wav`: seed 2201, 14.5초 만에 생성
- `A_2.wav`: seed 2202, 5.3초 만에 생성
- `A_3.wav`: seed 2203, 5.4초 만에 생성
- `A_4.wav`: seed 2204, 5.4초 만에 생성
- `B_1.wav`: seed 2201, 17.5초 만에 생성
- `B_2.wav`: seed 2202, 1.4초 만에 생성
- `B_3.wav`: seed 2203, 2.3초 만에 생성
- `B_4.wav`: seed 2204, 2.4초 만에 생성
- `C_1.wav`: seed 2201, 15.8초 만에 생성
- `C_2.wav`: seed 2202, 14.7초 만에 생성
- `C_3.wav`: seed 2203, 14.7초 만에 생성
- `C_4.wav`: seed 2204, 14.7초 만에 생성
- `D_1.wav`: seed 2201, 6.3초 만에 생성
- `D_2.wav`: seed 2202, 1.3초 만에 생성
- `D_3.wav`: seed 2203, 1.3초 만에 생성
- `D_4.wav`: seed 2204, 1.3초 만에 생성

### sfx/Hammer S01 후보

- `A_1.wav`: seed 2211, 15.4초 만에 생성
- `A_2.wav`: seed 2212, 5.4초 만에 생성
- `A_3.wav`: seed 2213, 5.4초 만에 생성
- `A_4.wav`: seed 2214, 5.4초 만에 생성
- `B_1.wav`: seed 2211, 16.5초 만에 생성
- `B_2.wav`: seed 102212, 2.3초 만에 생성
- `B_3.wav`: seed 2213, 2.3초 만에 생성
- `B_4.wav`: seed 202214, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.10s < 0.15s))
- `C_1.wav`: seed 2211, 15.2초 만에 생성
- `C_2.wav`: seed 102212, 15.1초 만에 생성
- `C_3.wav`: seed 2213, 15.1초 만에 생성
- `C_4.wav`: seed 2214, 15.0초 만에 생성
- `D_1.wav`: seed 202211, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.13s < 0.15s))
- `D_2.wav`: seed 202212, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.14s < 0.15s))
- `D_3.wav`: seed 2213, 1.3초 만에 생성
- `D_4.wav`: seed 202214, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.13s < 0.15s))

### sfx/Trample S01 후보

- `A_1.wav`: seed 2221, 14.5초 만에 생성
- `A_2.wav`: seed 2222, 5.4초 만에 생성
- `A_3.wav`: seed 2223, 5.3초 만에 생성
- `A_4.wav`: seed 102224, 5.3초 만에 생성
- `B_1.wav`: seed 2221, 14.6초 만에 생성
- `B_2.wav`: seed 2222, 2.3초 만에 생성
- `B_3.wav`: seed 2223, 2.3초 만에 생성
- `B_4.wav`: seed 2224, 2.4초 만에 생성
- `C_1.wav`: seed 2221, 23.7초 만에 생성
- `C_2.wav`: seed 2222, 23.7초 만에 생성
- `C_3.wav`: seed 2223, 23.5초 만에 생성
- `C_4.wav`: seed 2224, 23.6초 만에 생성
- `D_1.wav`: seed 2221, 5.6초 만에 생성
- `D_2.wav`: seed 2222, 1.3초 만에 생성
- `D_3.wav`: seed 2223, 1.3초 만에 생성
- `D_4.wav`: seed 2224, 1.3초 만에 생성

### sfx/Roll S01 후보

- `A_1.wav`: seed 2231, 14.4초 만에 생성
- `A_2.wav`: seed 2232, 5.4초 만에 생성
- `A_3.wav`: seed 2233, 5.3초 만에 생성
- `A_4.wav`: seed 2234, 5.4초 만에 생성
- `B_1.wav`: seed 2231, 15.3초 만에 생성
- `B_2.wav`: seed 2232, 2.3초 만에 생성
- `B_3.wav`: seed 2233, 2.3초 만에 생성
- `B_4.wav`: seed 2234, 2.3초 만에 생성
- `C_1.wav`: seed 2231, 23.3초 만에 생성
- `C_2.wav`: seed 2232, 23.6초 만에 생성
- `C_3.wav`: seed 102233, 23.7초 만에 생성
- `C_4.wav`: seed 2234, 23.5초 만에 생성
- `D_1.wav`: seed 2231, 6.4초 만에 생성
- `D_2.wav`: seed 2232, 1.3초 만에 생성
- `D_3.wav`: seed 2233, 1.4초 만에 생성
- `D_4.wav`: seed 2234, 1.4초 만에 생성

### sfx/GruntMale S01 후보

- `A_1.wav`: seed 2241, 14.4초 만에 생성
- `A_2.wav`: seed 2242, 5.4초 만에 생성
- `A_3.wav`: seed 2243, 5.4초 만에 생성
- `A_4.wav`: seed 2244, 5.4초 만에 생성
- `B_1.wav`: seed 2241, 15.4초 만에 생성
- `B_2.wav`: seed 2242, 2.4초 만에 생성
- `B_3.wav`: seed 2243, 2.3초 만에 생성
- `B_4.wav`: seed 2244, 2.3초 만에 생성
- `C_1.wav`: seed 2241, 23.6초 만에 생성
- `C_2.wav`: seed 2242, 23.6초 만에 생성
- `C_3.wav`: seed 2243, 23.6초 만에 생성
- `C_4.wav`: seed 2244, 23.5초 만에 생성
- `D_1.wav`: seed 2241, 6.3초 만에 생성
- `D_2.wav`: seed 2242, 1.3초 만에 생성
- `D_3.wav`: seed 2243, 1.3초 만에 생성
- `D_4.wav`: seed 2244, 1.3초 만에 생성

### sfx/GruntFemale S01 후보

- `A_1.wav`: seed 2251, 15.4초 만에 생성
- `A_2.wav`: seed 2252, 5.3초 만에 생성
- `A_3.wav`: seed 2253, 5.4초 만에 생성
- `A_4.wav`: seed 2254, 5.3초 만에 생성
- `B_1.wav`: seed 2251, 15.5초 만에 생성
- `B_2.wav`: seed 2252, 2.3초 만에 생성
- `B_3.wav`: seed 2253, 2.3초 만에 생성
- `B_4.wav`: seed 2254, 2.3초 만에 생성
- `C_1.wav`: seed 2251, 23.9초 만에 생성
- `C_2.wav`: seed 2252, 23.6초 만에 생성
- `C_3.wav`: seed 2253, 23.7초 만에 생성
- `C_4.wav`: seed 2254, 23.4초 만에 생성
- `D_1.wav`: seed 2251, 5.5초 만에 생성
- `D_2.wav`: seed 2252, 1.3초 만에 생성
- `D_3.wav`: seed 2253, 1.3초 만에 생성
- `D_4.wav`: seed 2254, 1.3초 만에 생성

### sfx/Buy S01 후보

- `A_1.wav`: seed 2261, 14.4초 만에 생성
- `A_2.wav`: seed 2262, 5.4초 만에 생성
- `A_3.wav`: seed 2263, 5.3초 만에 생성
- `A_4.wav`: seed 2264, 5.4초 만에 생성
- `B_1.wav`: seed 2261, 15.4초 만에 생성
- `B_2.wav`: seed 2262, 2.3초 만에 생성
- `B_3.wav`: seed 2263, 2.3초 만에 생성
- `B_4.wav`: seed 2264, 2.3초 만에 생성
- `C_1.wav`: seed 2261, 15.2초 만에 생성
- `C_2.wav`: seed 102262, 15.1초 만에 생성
- `C_3.wav`: seed 102263, 15.1초 만에 생성
- `C_4.wav`: seed 2264, 15.1초 만에 생성
- `D_1.wav`: seed 2261, 5.5초 만에 생성
- `D_2.wav`: seed 2262, 1.3초 만에 생성
- `D_3.wav`: seed 2263, 1.3초 만에 생성
- `D_4.wav`: seed 2264, 1.3초 만에 생성

### sfx/Chest S01 후보

- `A_1.wav`: seed 202271, 5.3초 만에 생성
- `A_2.wav`: seed 2272, 5.3초 만에 생성
- `A_3.wav`: seed 102273, 5.4초 만에 생성
- `A_4.wav`: seed 102274, 5.4초 만에 생성
- `B_1.wav`: seed 2271, 15.4초 만에 생성
- `B_2.wav`: seed 2272, 2.3초 만에 생성
- `B_3.wav`: seed 2273, 2.3초 만에 생성
- `B_4.wav`: seed 2274, 2.3초 만에 생성
- `C_1.wav`: seed 202271, 15.2초 만에 생성
- `C_2.wav`: seed 2272, 15.2초 만에 생성
- `C_3.wav`: seed 2273, 15.2초 만에 생성
- `C_4.wav`: seed 102274, 15.2초 만에 생성
- `D_1.wav`: seed 2271, 5.6초 만에 생성
- `D_2.wav`: seed 2272, 1.3초 만에 생성
- `D_3.wav`: seed 2273, 1.3초 만에 생성
- `D_4.wav`: seed 2274, 1.3초 만에 생성

### sfx/UiOpen S01 후보

- `A_1.wav`: seed 2281, 14.4초 만에 생성
- `A_2.wav`: seed 2282, 5.3초 만에 생성
- `A_3.wav`: seed 2283, 5.4초 만에 생성
- `A_4.wav`: seed 2284, 5.4초 만에 생성
- `B_1.wav`: seed 2281, 16.5초 만에 생성
- `B_2.wav`: seed 2282, 2.4초 만에 생성
- `B_3.wav`: seed 2283, 1.4초 만에 생성
- `B_4.wav`: seed 2284, 2.4초 만에 생성
- `C_1.wav`: seed 2281, 23.7초 만에 생성
- `C_2.wav`: seed 2282, 23.7초 만에 생성
- `C_3.wav`: seed 2283, 23.6초 만에 생성
- `C_4.wav`: seed 2284, 23.5초 만에 생성
- `D_1.wav`: seed 2281, 6.3초 만에 생성
- `D_2.wav`: seed 2282, 1.3초 만에 생성
- `D_3.wav`: seed 2283, 1.3초 만에 생성
- `D_4.wav`: seed 2284, 1.3초 만에 생성

### sfx/UiClose S01 후보

- `A_1.wav`: seed 2291, 14.4초 만에 생성
- `A_2.wav`: seed 2292, 5.4초 만에 생성
- `A_3.wav`: seed 2293, 5.4초 만에 생성
- `A_4.wav`: seed 2294, 5.3초 만에 생성
- `B_1.wav`: seed 2291, 16.4초 만에 생성
- `B_2.wav`: seed 2292, 2.4초 만에 생성
- `B_3.wav`: seed 2293, 2.3초 만에 생성
- `B_4.wav`: seed 2294, 2.3초 만에 생성
- `C_1.wav`: seed 2291, 23.7초 만에 생성
- `C_2.wav`: seed 2292, 23.4초 만에 생성
- `C_3.wav`: seed 2293, 23.6초 만에 생성
- `C_4.wav`: seed 2294, 23.7초 만에 생성
- `D_1.wav`: seed 2291, 6.4초 만에 생성
- `D_2.wav`: seed 2292, 1.3초 만에 생성
- `D_3.wav`: seed 2293, 1.3초 만에 생성
- `D_4.wav`: seed 2294, 1.3초 만에 생성

### sfx/UiHover S01 후보

- `A_1.wav`: seed 102301, 5.4초 만에 생성
- `A_2.wav`: seed 2302, 5.4초 만에 생성
- `A_3.wav`: seed 2303, 5.4초 만에 생성
- `A_4.wav`: seed 2304, 5.4초 만에 생성
- `B_1.wav`: seed 202301, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.01s < 0.15s))
- `B_2.wav`: seed 202302, 2.4초 만에 생성 (점검에 걸림: 길이 미달(0.03s < 0.15s))
- `B_3.wav`: seed 202303, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.05s < 0.15s))
- `B_4.wav`: seed 202304, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.02s < 0.15s))
- `C_1.wav`: seed 202301, 23.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `C_2.wav`: seed 102302, 23.6초 만에 생성
- `C_3.wav`: seed 2303, 23.6초 만에 생성
- `C_4.wav`: seed 102304, 23.4초 만에 생성
- `D_1.wav`: seed 202301, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_2.wav`: seed 202302, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_3.wav`: seed 202303, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))
- `D_4.wav`: seed 202304, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.00s < 0.15s))

### sfx/UiConfirm S01 후보

- `A_1.wav`: seed 2311, 14.4초 만에 생성
- `A_2.wav`: seed 2312, 5.3초 만에 생성
- `A_3.wav`: seed 2313, 5.3초 만에 생성
- `A_4.wav`: seed 2314, 5.4초 만에 생성
- `B_1.wav`: seed 2311, 17.4초 만에 생성
- `B_2.wav`: seed 202312, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.11s < 0.15s))
- `B_3.wav`: seed 202313, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.12s < 0.15s))
- `B_4.wav`: seed 202314, 2.3초 만에 생성 (점검에 걸림: 길이 미달(0.14s < 0.15s))
- `C_1.wav`: seed 2311, 24.0초 만에 생성
- `C_2.wav`: seed 2312, 23.5초 만에 생성
- `C_3.wav`: seed 2313, 23.5초 만에 생성
- `C_4.wav`: seed 2314, 23.5초 만에 생성
- `D_1.wav`: seed 2311, 6.3초 만에 생성
- `D_2.wav`: seed 2312, 1.3초 만에 생성
- `D_3.wav`: seed 202313, 1.3초 만에 생성 (점검에 걸림: 길이 미달(0.06s < 0.15s))
- `D_4.wav`: seed 202314, 1.5초 만에 생성 (점검에 걸림: 길이 미달(0.08s < 0.15s))

### sfx/UiCancel S01 후보

- `A_1.wav`: seed 2321, 14.5초 만에 생성
- `A_2.wav`: seed 2322, 5.4초 만에 생성
- `A_3.wav`: seed 2323, 5.3초 만에 생성
- `A_4.wav`: seed 2324, 5.4초 만에 생성
- `B_1.wav`: seed 2321, 17.4초 만에 생성
- `B_2.wav`: seed 2322, 2.3초 만에 생성
- `B_3.wav`: seed 2323, 2.3초 만에 생성
- `B_4.wav`: seed 2324, 2.3초 만에 생성
- `C_1.wav`: seed 102321, 23.6초 만에 생성
- `C_2.wav`: seed 2322, 23.6초 만에 생성
- `C_3.wav`: seed 202323, 23.6초 만에 생성
- `C_4.wav`: seed 2324, 23.6초 만에 생성
- `D_1.wav`: seed 2321, 6.3초 만에 생성
- `D_2.wav`: seed 2322, 1.3초 만에 생성
- `D_3.wav`: seed 102323, 1.3초 만에 생성
- `D_4.wav`: seed 2324, 1.3초 만에 생성

### sfx/UiFail S01 후보

- `A_1.wav`: seed 2331, 14.4초 만에 생성
- `A_2.wav`: seed 2332, 4.4초 만에 생성
- `A_3.wav`: seed 2333, 4.4초 만에 생성
- `A_4.wav`: seed 2334, 4.5초 만에 생성
- `B_1.wav`: seed 2331, 17.3초 만에 생성
- `B_2.wav`: seed 2332, 1.3초 만에 생성
- `B_3.wav`: seed 2333, 2.3초 만에 생성
- `B_4.wav`: seed 2334, 2.3초 만에 생성
- `C_1.wav`: seed 102331, 23.3초 만에 생성
- `C_2.wav`: seed 2332, 23.3초 만에 생성
- `C_3.wav`: seed 2333, 23.4초 만에 생성
- `C_4.wav`: seed 2334, 23.2초 만에 생성
- `D_1.wav`: seed 2331, 6.3초 만에 생성
- `D_2.wav`: seed 2332, 1.3초 만에 생성
- `D_3.wav`: seed 2333, 1.3초 만에 생성
- `D_4.wav`: seed 2334, 1.3초 만에 생성
