# 로컬 영상 모델로 모션 만들기 (2026-12-02)

게임 그림 한 장에서 짧은 영상을 뽑고, 그 장면들을 다시 게임 도트로 되돌려 모션으로 쓰는 방법이다. 발두인(`black_knight`)의 망치 내려찍기를 이 방법으로 만들었고, 사람이 "엄청나게 자연스럽고 부드러워졌다"고 했다.

## 1. 사람이 정한 것 (2026-12-02)

- 발두인 새 모션을 **게임에 넣는 것은 미룬다**
- 앞으로 모션은 둘 중 하나로 만든다
  - 처음부터 이 방법으로 만든다
  - 코드로 임시 모션을 만들어 바탕을 먼저 갖추고, 나중에 **한꺼번에** 이 방법의 모션으로 바꾼다
- 바꿀 모션은 8절 표에 모은다

## 2. 어디에 쓰나

발두인에서 해 본 것:

| 동작 | 결과 | 방법 |
|---|---|---|
| 무기를 크게 들어 내려치기 | 아주 좋다 | 첫 그림 하나로 처음부터 끝까지 |
| 천천히 당기기(예고) | 좋다 | 쉬는 자세 → 당긴 자세, 두 그림 사이 |
| 되돌아오기 | 좋다 | 끝난 자세 → 쉬는 자세, 두 그림 사이 |
| 옆으로 빠르게 휘두르기 | 안 된다(무기를 머리 위로 들고, 무기가 둘이 되기도 한다) | 휘두르는 순간은 코드 그림 |

- 어울릴 것으로 보는 것: 64픽셀 안팎의 큰 보스가 온몸을 쓰는 동작, 필살기의 특별한 몸짓
- 코드 모션을 그대로 쓰는 것: 작은 몬스터의 걷기(몇 장 안 되고, 흐려지면 알아보기 어렵다)
- 아직 안 해 본 것: 걷기, 불·마법 이펙트, 사람이 아닌 몸, 앞옆·뒤옆·뒤 모습

## 3. 준비 (이 컴퓨터에는 다 되어 있다)

- 그래픽카드: RTX 5080 16GB. 49장 영상 하나에 46~110초
- ComfyUI 모델 폴더 `F:\Comfy-Desktop\ComfyUI-Shared\models`. 여섯 파일, 약 29GB, 모두 Apache-2.0, SHA-256 확인함

| 폴더 | 파일 | 크기 | 받은 곳(Hugging Face) |
|---|---|---|---|
| `diffusion_models` | `Wan2.2-I2V-A14B-HighNoise-Q4_K_M.gguf`, `…LowNoise…` | 9.65GB씩 | `QuantStack/Wan2.2-I2V-A14B-GGUF` |
| `loras` | `wan2.2_i2v_lightning_4steps_seko_v1_high.safetensors`, `…_low…` | 1.23GB씩 | `lightx2v/Wan2.2-Lightning`의 `Wan2.2-I2V-A14B-4steps-lora-rank64-Seko-V1`(받은 뒤 이름을 바꿨다) |
| `text_encoders` | `umt5_xxl_fp8_e4m3fn_scaled.safetensors` | 6.74GB | `Comfy-Org/Wan_2.2_ComfyUI_Repackaged` |
| `vae` | `wan_2.1_vae.safetensors` | 0.25GB | 위와 같음 |

- **MiniMax H3는 쓰지 않는다.** 이미 깔려 있지만 라이선스가 한국에서의 사용(결과물 포함)을 막는다
- 새 모델을 받아야 하면 파일 이름, 출처, 크기, 라이선스를 알리고 사람 허락을 먼저 받는다
- 파이썬은 ComfyUI의 것을 쓴다: `F:\Comfy-Desktop\ComfyUI-Installs\AI용\ComfyUI\.venv\Scripts\python.exe`(아래 `$PY`)

## 4. 켜고 끄기

1. `F:/Comfy-Desktop/gpu-lock.json`이 **없을 때만** 시작한다. `set -o noclobber`로 만들어 두 세션이 동시에 잡지 못하게 한다
2. 화면 없이 켠다(Git Bash)

   ```
   cd "F:/Comfy-Desktop/ComfyUI-Installs/AI용/ComfyUI"
   PYTHONIOENCODING=utf-8 ./.venv/Scripts/python.exe main.py --port 8197 --listen 127.0.0.1 --extra-model-paths-config "$APPDATA/Comfy Desktop/instance-model-paths/inst-1786870746066.yaml" --output-directory <작업 폴더>/comfy_out --input-directory <작업 폴더>/comfy_in
   ```

3. 끝나면 포트 8197의 프로세스를 끄고, **내가 만든** 잠금 파일인지 보고 지운다. `nvidia-smi`로 메모리가 돌아왔는지 본다

## 5. 순서

도구는 `DevTools/ArtImport/LocalAi/`에 있다. `S`는 작업 폴더, `T`는 도구 폴더다.

1. **옛 프레임 뽑기.** 게임 그림 코드(`KnightArt.Draw` 등)를 그대로 불러 자세마다 PNG와, 줄마다 `번호 자세 장 초 단계`를 적은 글을 남긴다. 단계는 `rest`(쉼), `wind`(예고), `swing`(휘두름), `blow`(타격 뒤)다. 발두인용 예가 보관 폴더 `dump/`에 있다. 같은 PNG들이 7번의 색 모음이 된다
2. **열쇠 그림 만들기.** 시작 자세(와 끝 자세)를 초록 배경(0,177,64)에 5배로 놓는다

   ```
   $PY -I $T/wan_key.py 5 2 $S/keys/rest.png $S/orig/smash_side_00.png
   ```

   - 숫자 5는 게임 한 점을 몇 배로 키울지, 2는 발밑에 남길 점 수다. 640÷5 = 128점 안에 몸과 **가장 높이 든 무기**까지 들어가야 한다
   - 찍히는 `corner at x y`는 9·10번에서 자리를 맞출 때 쓴다(발두인은 `-2 10`)
3. **글 쓰기**(영어). 6절의 틀을 쓴다
4. **영상 뽑기.** 시드는 두 개부터

   ```
   export COMFY=http://127.0.0.1:8197
   $PY $T/wan_motion.py $S/clips/smash_side $S/keys/rest.png - $S/prompts/smash_side.txt 49 11 12
   ```

   - `-` 자리에 끝 그림을 넣으면 두 그림 사이를 잇는다
   - 장 수는 4의 배수 + 1: 긴 동작 49, 되돌아오기 25~33
5. **되돌아오기 따로 뽑기.** 첫 영상의 **마지막 장 → 쉬는 자세**를 25장으로 뽑아 붙인다. 이렇게 해야 게임의 쉬는 자세로 매끄럽게 이어진다
6. **눈으로 고르기.** 장들을 한 장에 늘어놓고 본다. 무기가 하나인지, 무기 크기가 그대로인지, 몸이 제자리인지, 화면 밖으로 잘리지 않았는지
7. **게임 도트로 되돌리기.** 초록을 색에서 빼고, 5×5칸을 한 점으로, 옛 그림의 색으로 맞춘다

   ```
   $PY -I $T/wan_frames.py 5 $S/orig $S/px/smash_side $S/clips/smash_side/s11/*.png
   ```

   - 옛 그림을 그대로 넣어 되돌리면 한 점도 달라지지 않는다(확인함). 새 모션이 달라 보이면 영상 탓이다
   - 남은 작은 조각은 45점보다 작은 덩어리를 지워 없앴다(보관 폴더 `work/build.py`의 `clean`)
8. **시간 맞추기.** 게임의 시간표는 그대로 두고 장만 나눠 담는다. 때리는 순간이 어긋나면 안 된다. 발두인 내려찍기 옆모습(49장)은 이렇게 나눴다

   | 단계 | 쓴 장 | 시간 |
   |---|---|---|
   | 쉼 | 옛 쉬는 자세 | 0.5초 |
   | 예고 | 0~25 | 옛 예고 시간 |
   | 휘두름 | 27, 29, 30, 31(빠르게 보이게 건너뜀) | 옛 휘두름 시간 |
   | 타격 | 32 | 0.2초 멈춤 |
   | 눌림 | 33~35 | 0.25초 |
   | 되돌아오기 | 36부터 하나 걸러, 이어서 되돌아오기 영상을 하나 걸러 | 남은 시간 |

   정면은 예고 0~21, 휘두름 23~26, 타격 28, 눌림 29~31이다
9. **비교 GIF.** 줄마다 `그림 초`를 적은 글 둘을 넣으면 왼쪽 옛 모션, 오른쪽 새 모션으로 함께 움직인다

   ```
   $PY -I $T/motion_gif.py $S/orig/old.txt $S/px/new.txt $S/smash-side.gif 2 -10
   $PY -I $T/motion_gif.py $S/orig/old.txt $S/px/new.txt $S/smash-side-slow.gif 2 -10 3
   ```

   - `2 -10`은 2번에서 찍힌 자리의 부호를 바꾼 것, 마지막 3은 3배 느리게다
   - 게임 속도와 3배 느린 것을 함께 사람에게 보이고 고르게 한다
10. **게임에 넣기**(아직 해 본 적 없다, 7절)

## 6. 글(프롬프트) 쓰는 법

예는 `DevTools/ArtImport/LocalAi/motion_2026-12-02/`에 있다. 이 차례로 쓴다.

1. `Pixel art game sprite animation of` + 생김새(갑옷, 투구, 무기의 모양과 **잡는 법**)
2. 보는 방향: `Seen from the side, facing right.`
3. 동작을 시간 차례로. **무게와 몸을 함께** 적는다: 몸을 젖히고, 뒷발에 무게, 멈췄다가, 무릎을 굽히며 내려치고, 잠시 박혀 있고, 천천히 되돌린다
4. 지킬 것: `Only one hammer. The hammer keeps its size and shape. Crisp hard-edged pixels, limited palette.`
5. 배경: `Static locked camera, plain flat solid green background, no shadow, no ground, no dust, no trail.`

겪은 문제:

| 문제 | 해 본 것 |
|---|---|
| 무기를 자꾸 머리 위로 든다 | `stays below his chest`라고 적어도 빠른 휘두르기는 안 고쳐졌다. 그 순간만 코드 그림을 쓴다 |
| 무기가 둘이 된다 | `Only one hammer`. 그래도 나오면 시드를 바꾸거나 짧게 나눈다 |
| 먼지·흰 줄·그림자가 생긴다 | `no dust, no trail, no lines, no shadow`. 조금 남은 것은 조각 지우기로. 정면 내려찍기에는 아직 흰 조각이 남아 있다 |
| 무기 끝이 화면 밖으로 나간다 | 2번에서 여백을 넉넉히. 비교 GIF를 자를 때도 잘리지 않게 |
| 조금 흐리고 어둡다 | 색은 옛 그림으로 맞추지만 밝고 어두운 차이가 줄어든다. 아직 못 고쳤다 |
| 무기 머리가 조금 커진다(정면) | 아직 못 고쳤다. 시드를 바꿔 본다 |

## 7. 게임에 넣을 때 (나중에, 클라우드가 코드를 맡는다)

- 보는 방향 다섯(정면·앞옆·옆·뒤옆·뒤)을 모두 만든다. 왼쪽은 게임이 옆모습을 뒤집는다. 한쪽에만 있는 장식이 왼쪽에서 반대로 가는지 본다
- 발두인 코드는 몸을 비트는 장에서 보는 방향을 바꾼다(`KnightArt.TwistOf`). 영상 모션은 영상 안에서 몸이 돌므로, 바꾼 동작에서는 이 값을 0으로 둘지 정한다
- 때리는 순간은 `KnightArt.StrikeFrame`, 장 시간은 `FrameSeconds`, 예고 길이는 `boss_attacks.csv`가 정한다. 장 수가 바뀌어도 이 셋이 맞아야 한다
- 장이 많아진다(옛 34장, 새것 50장 안팎 × 방향 다섯). 넣기 전에 파일 크기와 웹 데모 로딩을 잰다. 크면 예고·되돌아오기의 장을 줄인다
- 화면 흔들림, 먼지, 소리, 무기 빛 같은 덧그림은 코드 것을 그대로 쓴다. 무기 자리가 바뀌므로 덧그림 자리를 다시 본다

**코드로 임시 모션을 만들 때** 지켜 두면 나중에 바꾸기 쉽다.

- 동작을 예고·휘두름·타격·되돌아오기로 나누고 시간을 먼저 정한다. 새 모션은 이 시간에 맞춘다
- 쉬는 자세와, 예고의 끝 자세, 타격 자세를 또렷하게 그린다. 이 셋이 영상의 열쇠 그림이 된다
- 덧그림(빛·궤적·먼지)은 몸 그림과 따로 둔다. 몸에 섞이면 영상에 얼룩으로 남는다
- 8절 표에 한 줄 적는다

## 8. 나중에 한꺼번에 바꿀 모션

| 누구 | 동작 | 상태 |
|---|---|---|
| 발두인 | 망치 내려찍기 | 옆·정면 시안을 사람이 좋다고 함. 앞옆·뒤옆·뒤는 아직. 적용 미룸 |
| 발두인 | 휩쓸어 치기 | 당기기·되돌아오기만 시안 있음. 휘두르는 순간은 못 만듦. 사람 판단 아직 없음 |

## 9. 자료

- 보관 폴더 `F:\Comfy-Desktop\pray-to-drafts\knight-video-2026-12-02`(220MB): 옛 프레임 `orig`, 옛 프레임 뽑는 코드 `dump`, 열쇠 그림 `keys`, 글 `prompts`, 영상 장 `clips`, 게임 도트 `px`, 조립 `work`, 비교 GIF `page`, 모델 주소와 해시 `urls.txt`·`sha.txt`
- 쓴 영상: 내려찍기 `smash_side_free` 시드 11 + `smash_side_back` 12, `smash_front_free` 11 + `smash_front_back` 11. 휩쓸기 `sweep_*_wind` 11, `sweep_*_bk1` 11 + `sweep_*_bk2` 12
- 처음 조사와 모델 고른 까닭: `Docs/ArtSources.md` 로컬 영상 모델로 몸짓
