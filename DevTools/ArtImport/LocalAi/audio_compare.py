# 효과음·음악 모델 비교(LOCAL_TASKS.md 2026-12-27 "효과음 모델 비교", "음악 모델 비교"): 지금 쓰는 모델과 후보
# 모델들로 같은 프롬프트의 소리/곡을 여러 개 만들어 audio-compare/에 쌓는다. 게임 파일은 건드리지 않는다.
# 결과는 이 스크립트가 audio/local-compare 가지에만 커밋·푸시한다(main에는 올리지 않음).
#   python audio_compare.py sfx [번호 ...]      효과음 10종(또는 적은 번호만)
#   python audio_compare.py music [번호 ...]    음악 4곡(또는 적은 번호만)
#   python audio_compare.py all                둘 다(효과음 먼저)
# 끊기면 같은 명령을 다시 친다. 이미 만든 파일은 건너뛴다. ComfyUI는 이 스크립트가 켜고 끈다(그래픽카드 잠금 공유).
import json, os, subprocess, sys, time, urllib.request, urllib.parse, uuid

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(ROOT, "audio-compare")
BRANCH = "audio/local-compare"
PORT = 8201
OWNER = "audio-compare"
LOCK = os.environ.get("GPU_LOCK", "F:/Comfy-Desktop/gpu-lock.json")
HOST = f"http://127.0.0.1:{PORT}"
FFMPEG = os.environ.get("FFMPEG", r"C:\Users\이성범\AppData\Local\Microsoft\WinGet\Packages\Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe\ffmpeg-9.0.2-full_build\bin\ffmpeg.exe")
WHO = ["-c", "user.name=LeArc6910", "-c", "user.email=270705266+LeArc6910@users.noreply.github.com"]
NOW_SOUNDS = os.path.join(ROOT, "DevTools", "ArtPreview", "out", "sounds")


def say(text):
    print(time.strftime("[%H:%M:%S] ") + text, flush=True)


def stop(text):
    say("멈춤: " + text)
    sys.exit(1)


# ---- the graphics card and ComfyUI (same convention as figures.py)

def alive(pid):
    found = subprocess.run(["tasklist", "/FI", f"PID eq {pid}", "/NH"], capture_output=True, text=True, errors="replace").stdout
    return str(pid) in found and "python" in found.lower()


def write_lock(mode, **more):
    with open(LOCK, mode, encoding="utf-8") as f:
        json.dump({"owner": OWNER, "port": PORT, "pid": os.getpid(), "started": time.strftime("%Y-%m-%d %H:%M:%S"), **more}, f)


def answers(url):
    try:
        with urllib.request.urlopen(url + "/system_stats", timeout=5) as r:
            return r.status == 200
    except OSError:
        return False


def kill(pid):
    subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True)


def take_lock(minutes):
    end = time.time() + minutes * 60
    told = 0
    while True:
        try:
            return write_lock("x")
        except FileExistsError:
            pass
        except OSError as e:
            stop(f"잠금 파일을 만들 수 없다({LOCK}): {e}")
        try:
            with open(LOCK, encoding="utf-8") as f:
                other = json.load(f)
        except (OSError, ValueError):
            other = {}
        if isinstance(other, dict) and other.get("owner") == OWNER and isinstance(other.get("pid"), int) and not alive(other["pid"]):
            say("지난번에 끊긴 내 잠금 파일을 지우고 다시 잡는다.")
            left = other.get("comfy")
            if isinstance(left, int) and alive(left) and answers(f"http://127.0.0.1:{other.get('port', PORT)}"):
                kill(left)
            os.remove(LOCK)
            continue
        if time.time() > end:
            stop(f"그래픽카드를 다른 작업이 쓰고 있다({LOCK}). 남의 잠금은 지우지 않는다. 나중에 같은 명령을 다시 친다.")
        if time.time() - told > 600:
            told = time.time()
            say(f"그래픽카드를 다른 작업이 쓰고 있어 기다린다: {json.dumps(other, ensure_ascii=False)[:200]}")
        time.sleep(min(20, max(1, end - time.time())))


def drop_lock():
    try:
        with open(LOCK, encoding="utf-8") as f:
            mine = json.load(f)
        if mine.get("owner") == OWNER and mine.get("pid") == os.getpid():
            os.remove(LOCK)
    except (OSError, ValueError, AttributeError):
        pass


def start_comfy():
    home = os.environ.get("COMFY_DIR", "F:/Comfy-Desktop/ComfyUI-Installs/AI용/ComfyUI")
    if not os.path.exists(os.path.join(home, "main.py")):
        stop(f"ComfyUI가 없다: {home}")
    if answers(HOST):
        say("이미 떠 있는 ComfyUI를 쓴다.")
        return None
    models = os.environ.get("COMFY_MODELS")
    if not models:
        import glob
        folder = os.path.join(os.environ.get("APPDATA", ""), "Comfy Desktop", "instance-model-paths")
        known = os.path.join(folder, "inst-1786870746066.yaml")
        models = known if os.path.exists(known) else next(iter(sorted(glob.glob(os.path.join(folder, "inst-*.yaml")))), "")
    args = [sys.executable, "main.py", "--port", str(PORT), "--listen", "127.0.0.1"]
    if models:
        args += ["--extra-model-paths-config", models]
    raw = os.path.join(OUT, "raw")
    for name in ("comfy_out", "comfy_in"):
        os.makedirs(os.path.join(raw, name), exist_ok=True)
    args += ["--output-directory", os.path.join(raw, "comfy_out"), "--input-directory", os.path.join(raw, "comfy_in")]
    log = open(os.path.join(raw, "comfy.log"), "w", encoding="utf-8")
    process = subprocess.Popen(args, cwd=home, stdout=log, stderr=subprocess.STDOUT, env={**os.environ, "PYTHONIOENCODING": "utf-8"})
    write_lock("w", comfy=process.pid)
    say(f"ComfyUI를 켠다(포트 {PORT})")
    for _ in range(600):
        if answers(HOST):
            return process
        if process.poll() is not None:
            break
        time.sleep(1)
    with open(log.name, encoding="utf-8", errors="replace") as f:
        print("".join(f.readlines()[-30:]))
    stop("ComfyUI가 켜지지 않았다. 위 기록을 결과 보고에 붙인다.")


def stop_comfy(process):
    if process is None:
        return
    kill(process.pid)
    say("ComfyUI를 껐다")


# ---- model downloads

MODELS_DIR = os.environ.get("COMFY_MODELS_DIR", "F:/Comfy-Desktop/ComfyUI-Shared/models")

DOWNLOADS = {
    "checkpoints/stable_audio_3_medium.safetensors": "https://huggingface.co/Comfy-Org/stable-audio-3/resolve/main/checkpoints/stable_audio_3_medium.safetensors",
    "checkpoints/stable_audio_3_small_sfx.safetensors": "https://huggingface.co/Comfy-Org/stable-audio-3/resolve/main/checkpoints/stable_audio_3_small_sfx.safetensors",
    "text_encoders/t5gemma_b_b_ul2.safetensors": "https://huggingface.co/Comfy-Org/stable-audio-3/resolve/main/text_encoders/t5gemma_b_b_ul2.safetensors",
    "diffusion_models/acestep_v1.5_xl_turbo_bf16.safetensors": "https://huggingface.co/Comfy-Org/ace_step_1.5_ComfyUI_files/resolve/main/split_files/diffusion_models/acestep_v1.5_xl_turbo_bf16.safetensors",
    "vae/ace_1.5_vae.safetensors": "https://huggingface.co/Comfy-Org/ace_step_1.5_ComfyUI_files/resolve/main/split_files/vae/ace_1.5_vae.safetensors",
    "text_encoders/qwen_0.6b_ace15.safetensors": "https://huggingface.co/Comfy-Org/ace_step_1.5_ComfyUI_files/resolve/main/split_files/text_encoders/qwen_0.6b_ace15.safetensors",
    "text_encoders/qwen_4b_ace15.safetensors": "https://huggingface.co/Comfy-Org/ace_step_1.5_ComfyUI_files/resolve/main/split_files/text_encoders/qwen_4b_ace15.safetensors",
    "text_encoders/t5-base.safetensors": "https://huggingface.co/ComfyUI-Wiki/t5-base/resolve/main/t5-base.safetensors",
}


def ensure_model(rel):
    dst = os.path.join(MODELS_DIR, rel.replace("/", os.sep))
    if os.path.exists(dst) and os.path.getsize(dst) > 10_000_000:
        return
    url = DOWNLOADS[rel]
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    say(f"내려받는다: {rel} <- {url}")
    tmp = dst + ".part"
    t = time.time()
    subprocess.run(["curl", "-L", "--fail", "-o", tmp, url], check=True)
    os.replace(tmp, dst)
    say(f"다 받았다: {rel} ({os.path.getsize(dst)/1e9:.2f} GB, {time.time()-t:.0f}s)")


# ---- the ComfyUI API

def call(path, data=None):
    req = urllib.request.Request(HOST + path, data=json.dumps(data).encode() if data is not None else None,
                                  headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=600) as r:
            return json.loads(r.read())
    except urllib.error.HTTPError as e:
        print(e.read().decode()[:4000])
        raise


def run_audio(graph, dst_flac):
    pid = call("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
    while True:
        h = call("/history/" + pid)
        if pid in h:
            st = h[pid].get("status", {})
            if st.get("status_str") == "error":
                print(json.dumps(st, ensure_ascii=False)[:3000])
                raise RuntimeError("comfyui error")
            if st.get("completed"):
                break
        time.sleep(1)
    for node in h[pid]["outputs"].values():
        for item in node.get("audio", []):
            q = urllib.parse.urlencode({"filename": item["filename"], "subfolder": item["subfolder"], "type": item["type"]})
            with urllib.request.urlopen(HOST + "/view?" + q) as r:
                os.makedirs(os.path.dirname(dst_flac), exist_ok=True)
                open(dst_flac, "wb").write(r.read())
                return dst_flac
    raise RuntimeError("no audio output found")


# ---- graph builders

def g_checkpoint_audio(ckpt, clip_name, clip_type, prompt, negative, seconds, seed, steps, cfg, sampler, scheduler, prefix):
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": ckpt}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": clip_name, "type": clip_type, "device": "default"}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": prompt}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": negative}},
        "5": {"class_type": "EmptyLatentAudio", "inputs": {"seconds": seconds, "batch_size": 1}},
        "6": {"class_type": "KSampler", "inputs": {"model": ["1", 0], "positive": ["3", 0], "negative": ["4", 0], "latent_image": ["5", 0],
                                                    "seed": seed, "steps": steps, "cfg": cfg, "sampler_name": sampler, "scheduler": scheduler, "denoise": 1.0}},
        "7": {"class_type": "VAEDecodeAudio", "inputs": {"samples": ["6", 0], "vae": ["1", 2]}},
        "8": {"class_type": "SaveAudio", "inputs": {"audio": ["7", 0], "filename_prefix": prefix}},
    }


MIN_SECONDS = 1.2  # EmptyLatentAudio가 1.0초 아래를 안 받는다. 짧은 효과음은 길게 만들고 뒤를 잘라낸다(process_sfx).


def stable_audio_open(prompt, seconds, seed, prefix):
    # Model A (지금 효과음 모델): Stable Audio Open 1.0. 템플릿 audio_stable_audio_example.json의 기본값 그대로.
    ensure_model("text_encoders/t5-base.safetensors")
    return g_checkpoint_audio("stable-audio-open-1.0.safetensors", "t5-base.safetensors", "stable_audio",
                               prompt, "", max(seconds, MIN_SECONDS), seed, 50, 4.98, "dpmpp_3m_sde_gpu", "exponential", prefix)


def stable_audio_3(ckpt, prompt, seconds, seed, prefix):
    # Model B/D: Stable Audio 3 Medium / Small SFX. 공식 리프롬프트(Qwen) 서브그래프는 건너뛰고, 넷에 같은 영어
    # 프롬프트를 그대로 쓰기 위해 Stable Audio Open과 같은 모양의 그래프에 체크포인트·샘플러만 공식 기본값(8스텝 lcm)으로 바꿨다.
    ensure_model(f"checkpoints/{ckpt}")
    ensure_model("text_encoders/t5gemma_b_b_ul2.safetensors")
    return g_checkpoint_audio(ckpt, "t5gemma_b_b_ul2.safetensors", "stable_audio",
                               prompt, "", max(seconds, MIN_SECONDS), seed, 8, 1.0, "lcm", "simple", prefix)


def ace_step_1_5(ckpt, tags, seed, bpm, duration, keyscale, prefix):
    # Model A(지금 음악 모델): ACE-Step 1.5 turbo(all-in-one 체크포인트). 템플릿 audio_ace_step_1_5_checkpoint.json.
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": ckpt}},
        "2": {"class_type": "TextEncodeAceStepAudio1.5", "inputs": {"clip": ["1", 1], "tags": tags, "lyrics": "",
              "seed": seed, "bpm": bpm, "duration": duration, "timesignature": "4", "language": "en", "keyscale": keyscale,
              "generate_audio_codes": True, "cfg_scale": 2.0, "temperature": 0.85, "top_p": 0.9, "top_k": 0, "min_p": 0.0}},
        "3": {"class_type": "ConditioningZeroOut", "inputs": {"conditioning": ["2", 0]}},
        "4": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["1", 0], "shift": 3.0}},
        "5": {"class_type": "EmptyAceStep1.5LatentAudio", "inputs": {"seconds": duration, "batch_size": 1}},
        "6": {"class_type": "KSampler", "inputs": {"model": ["4", 0], "positive": ["2", 0], "negative": ["3", 0], "latent_image": ["5", 0],
                                                    "seed": seed, "steps": 8, "cfg": 1.0, "sampler_name": "euler", "scheduler": "simple", "denoise": 1.0}},
        "7": {"class_type": "VAEDecodeAudio", "inputs": {"samples": ["6", 0], "vae": ["1", 2]}},
        "8": {"class_type": "SaveAudio", "inputs": {"audio": ["7", 0], "filename_prefix": prefix}},
    }


def ace_step_1_5_xl(tags, seed, bpm, duration, keyscale, prefix):
    # Model C(음악, 대체): ACE-Step 1.5 XL turbo(분할 파일, MIT). 템플릿 audio_ace_step1_5_xl_turbo.json.
    for rel in ("diffusion_models/acestep_v1.5_xl_turbo_bf16.safetensors", "vae/ace_1.5_vae.safetensors",
                "text_encoders/qwen_0.6b_ace15.safetensors", "text_encoders/qwen_4b_ace15.safetensors"):
        ensure_model(rel)
    return {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "acestep_v1.5_xl_turbo_bf16.safetensors", "weight_dtype": "default"}},
        "2": {"class_type": "VAELoader", "inputs": {"vae_name": "ace_1.5_vae.safetensors"}},
        "3": {"class_type": "DualCLIPLoader", "inputs": {"clip_name1": "qwen_0.6b_ace15.safetensors", "clip_name2": "qwen_4b_ace15.safetensors", "type": "ace", "device": "default"}},
        "4": {"class_type": "TextEncodeAceStepAudio1.5", "inputs": {"clip": ["3", 0], "tags": tags, "lyrics": "",
              "seed": seed, "bpm": bpm, "duration": duration, "timesignature": "4", "language": "en", "keyscale": keyscale,
              "generate_audio_codes": True, "cfg_scale": 2.0, "temperature": 0.85, "top_p": 0.9, "top_k": 0, "min_p": 0.0}},
        "5": {"class_type": "ConditioningZeroOut", "inputs": {"conditioning": ["4", 0]}},
        "6": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["1", 0], "shift": 3.0}},
        "7": {"class_type": "EmptyAceStep1.5LatentAudio", "inputs": {"seconds": duration, "batch_size": 1}},
        "8": {"class_type": "KSampler", "inputs": {"model": ["6", 0], "positive": ["4", 0], "negative": ["5", 0], "latent_image": ["7", 0],
                                                    "seed": seed, "steps": 8, "cfg": 1.0, "sampler_name": "euler", "scheduler": "simple", "denoise": 1.0}},
        "9": {"class_type": "VAEDecodeAudio", "inputs": {"samples": ["8", 0], "vae": ["2", 0]}},
        "10": {"class_type": "SaveAudio", "inputs": {"audio": ["9", 0], "filename_prefix": prefix}},
    }


# ---- ffmpeg post-processing

def ff(*args):
    subprocess.run([FFMPEG, "-y", "-hide_banner", "-loglevel", "error", *args], check=True)


def peak_gain(path, target_db=-6.0):
    out = subprocess.run([FFMPEG, "-hide_banner", "-i", path, "-af", "volumedetect", "-f", "null", "-"],
                          capture_output=True, text=True, errors="replace").stderr
    mv = None
    for line in out.splitlines():
        if "max_volume" in line:
            mv = float(line.split(":")[1].strip().replace(" dB", ""))
    return (target_db - mv) if mv is not None else 0.0


def process_sfx(src_flac, dst_wav):
    trimmed = dst_wav + ".trim.wav"
    ff("-i", src_flac,
       "-af", "silenceremove=start_periods=1:start_duration=0:start_threshold=-45dB:detection=peak,"
              "silenceremove=stop_periods=1:stop_duration=0.1:stop_threshold=-45dB:detection=peak",
       trimmed)
    gain = peak_gain(trimmed, -6.0)
    ff("-i", trimmed, "-af", f"volume={gain:.2f}dB", "-ac", "1", "-ar", "44100", dst_wav)
    os.remove(trimmed)


def process_music(src_flac, dst_ogg):
    ff("-i", src_flac, "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-c:a", "libvorbis", "-q:a", "5", dst_ogg)


def export_now_sound(name, dst_wav):
    src = os.path.join(NOW_SOUNDS, name + ".wav")
    if not os.path.exists(src):
        say(f"지금 소리가 없다: {name} (dotnet run --project DevTools/ArtPreview -- --only sounds 먼저 돌린다)")
        return
    os.makedirs(os.path.dirname(dst_wav), exist_ok=True)
    ff("-i", src, "-ac", "1", "-ar", "44100", dst_wav)


def export_now_music(name, dst_ogg):
    for ext in (".ogg", ".wav", ".mp3"):
        src = os.path.join(ROOT, "Assets", "_Project", "Resources", "Music", name + ext)
        if os.path.exists(src):
            os.makedirs(os.path.dirname(dst_ogg), exist_ok=True)
            ff("-i", src, "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-c:a", "libvorbis", "-q:a", "5", dst_ogg)
            return
    say(f"지금 곡을 못 찾았다: {name}")


# ---- git

def git(*args, check_it=True):
    done = subprocess.run(["git", "-C", ROOT, *args], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if check_it and done.returncode != 0:
        print(done.stdout, done.stderr)
        raise RuntimeError("git " + " ".join(args))
    return done.stdout


def commit_push(message):
    git("add", "audio-compare")
    done = git("status", "--porcelain", "--", "audio-compare")
    if not done.strip():
        return
    git(*WHO, "commit", "-m", message)
    for _ in range(5):
        if git(*WHO, "push", "origin", f"HEAD:{BRANCH}", check_it=False) == "" or True:
            pull = subprocess.run(["git", "-C", ROOT, "push", "origin", f"HEAD:{BRANCH}"], capture_output=True, text=True, errors="replace")
            if pull.returncode == 0:
                return
            git("fetch", "origin", BRANCH, check_it=False)
            git("rebase", f"origin/{BRANCH}", check_it=False)
        time.sleep(3)
    say("푸시를 반복해도 안 됐다. 결과 보고에 적는다.")


# ---- what to make (LOCAL_TASKS.md 2026-12-27의 두 표를 그대로 옮긴 것. 넷에 같은 영어 프롬프트를 쓴다)

SFX = [
    (1, "samuraicutair", "a single fast sharp sword slash cutting through air, quick clean whoosh, no metallic ring, dry transient, short", 0.3),
    (2, "bossswing", "a huge heavy weapon swinging through the air, massive powerful whoosh, deep and weighty", 0.45),
    (3, "kylesheathe", "a sword sliding into its sheath, metal against leather, soft click at the very end", 0.45),
    (4, "apostleparry", "a short hard metal clash, a sword parrying a blow, no long ringing tail afterward", 0.3),
    (5, "dash", "a fast whoosh of a body dashing past, quick air movement, short gust", 0.3),
    (6, "dragonroar", "a huge dragon roar, deep guttural monstrous bellow", 2.0),
    (7, "colossusslam", "a massive heavy slam into the ground, deep impact with rock debris scattering", 0.9),
    (8, "icebreak", "thick ice cracking and shattering apart into pieces", 0.6),
    (9, "thunder", "a close lightning strike, sharp crack immediately followed by booming thunder", 0.9),
    (10, "heal", "a soft gentle healing light, warm rising magical shimmer, short chime without a long bell tail", 0.8),
]

# A=지금(Stable Audio Open 1.0), B=Stable Audio 3 Medium, D=Stable Audio 3 Small SFX. C(MOSS-SoundEffect v2.0)는
# 건너뛴다: ComfyUI에 공식 노드가 없고 비공식 서드파티 커스텀노드(Linchwe/ComfyUI-MOSS-SFX,
# HuizhiXu/comfyui-moss-soundeffect-v2)뿐이라, 검토되지 않은 외부 코드를 그래픽카드 PC에 설치하지 않았다.
SFX_MODELS = ["A", "B", "D"]

MUSIC = [
    (1, "boss", "electric guitar and double bass kick drums, 170 bpm, intense driving instrumental boss battle theme, no vocals, instrumental", 170, "E minor"),
    (2, "village", "warm calm folk instruments, peaceful village theme, gentle and cozy, instrumental, no vocals", 95, "D major"),
    (3, "cave", "dark quiet exploration theme, low strings and dripping water-like percussion, tense and sparse, instrumental, no vocals", 70, "C minor"),
    (4, "title", "grand but lyrical main theme melody, epic orchestral instrumental title screen music, no vocals", 85, "G major"),
]

# A=지금(ACE-Step 1.5 turbo), B=Stable Audio 3 Medium, C=ACE-Step 1.5 XL turbo(MIT, LOCAL_TASKS.md가 적어 둔
# 대체재). ACE Music V1 Flash는 이 ComfyUI의 번들 템플릿에 없고(2026-12-11 공개라 버전이 못 따라감) 라이선스
# 조항도 출처마다 달라(영문·일문 ComfyUI 문서가 다름) 작업 지침이 허락한 대체재를 그대로 썼다.
MUSIC_MODELS = ["A", "B", "C"]
MUSIC_SECONDS = 75.0

README_SFX_HEAD = """# 효과음 모델 비교 (2026-12-27 LOCAL_TASKS.md)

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

"""

README_MUSIC_HEAD = """# 음악 모델 비교 (2026-12-27 LOCAL_TASKS.md)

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

"""


def readme_path(music=False):
    return os.path.join(OUT, "music", "README.md") if music else os.path.join(OUT, "README.md")


def ensure_readme(music=False):
    path = readme_path(music)
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        open(path, "w", encoding="utf-8").write(README_MUSIC_HEAD if music else README_SFX_HEAD)


def append_readme(line, music=False):
    with open(readme_path(music), "a", encoding="utf-8") as f:
        f.write(line + "\n")


def make_sfx(nums):
    ensure_readme(False)
    items = [s for s in SFX if not nums or s[0] in nums]
    for num, key, prompt, seconds in items:
        folder = os.path.join(OUT, f"{num:02d}_{key}")
        now_dst = os.path.join(folder, "now.wav")
        if not os.path.exists(now_dst):
            export_now_sound(key, now_dst)
        notes = [f"### {num:02d} {key}", "", f"- 프롬프트: `{prompt}`", f"- 길이: {seconds}초", ""]
        made_any = False
        for model in SFX_MODELS:
            for cand in range(1, 5):
                dst = os.path.join(folder, f"{model}_{cand}.wav")
                if os.path.exists(dst):
                    continue
                seed = 1000 + num * 10 + cand
                flac = os.path.join(OUT, "raw", f"sfx_{num}_{model}_{cand}.flac")
                prefix = f"compare/sfx_{num}_{model}_{cand}"
                t = time.time()
                if model == "A":
                    graph = stable_audio_open(prompt, seconds, seed, prefix)
                elif model == "B":
                    graph = stable_audio_3("stable_audio_3_medium.safetensors", prompt, seconds, seed, prefix)
                else:
                    graph = stable_audio_3("stable_audio_3_small_sfx.safetensors", prompt, seconds, seed, prefix)
                run_audio(graph, flac)
                process_sfx(flac, dst)
                os.remove(flac)
                dt = time.time() - t
                say(f"{num:02d}_{key} {model}_{cand} 만듦 ({dt:.1f}s)")
                notes.append(f"- `{model}_{cand}.wav`: seed {seed}, {dt:.1f}초 만에 생성")
                made_any = True
        if made_any:
            append_readme("\n".join(notes), False)
            commit_push(f"Add sfx compare candidates for {key}")


def make_music(nums):
    ensure_readme(True)
    items = [m for m in MUSIC if not nums or m[0] in nums]
    for num, key, tags, bpm, keyscale in items:
        folder = os.path.join(OUT, "music", f"{num:02d}_{key}")
        now_dst = os.path.join(folder, "now.ogg")
        if not os.path.exists(now_dst):
            export_now_music(f"music_{key}", now_dst)
        notes = [f"### {num:02d} {key}", "", f"- 프롬프트: `{tags}`", f"- bpm {bpm}, 조성 {keyscale}, 길이 {MUSIC_SECONDS}초", ""]
        made_any = False
        for model in MUSIC_MODELS:
            for cand in range(1, 4):
                dst = os.path.join(folder, f"{model}_{cand}.ogg")
                if os.path.exists(dst):
                    continue
                seed = 2000 + num * 10 + cand
                flac = os.path.join(OUT, "raw", f"music_{num}_{model}_{cand}.flac")
                prefix = f"compare/music_{num}_{model}_{cand}"
                t = time.time()
                if model == "A":
                    graph = ace_step_1_5("ace_step_1.5_turbo_aio.safetensors", tags, seed, bpm, MUSIC_SECONDS, keyscale, prefix)
                elif model == "B":
                    graph = stable_audio_3("stable_audio_3_medium.safetensors", tags, MUSIC_SECONDS, seed, prefix)
                else:
                    graph = ace_step_1_5_xl(tags, seed, bpm, MUSIC_SECONDS, keyscale, prefix)
                run_audio(graph, flac)
                process_music(flac, dst)
                os.remove(flac)
                dt = time.time() - t
                say(f"music {num:02d}_{key} {model}_{cand} 만듦 ({dt:.1f}s)")
                notes.append(f"- `{model}_{cand}.ogg`: seed {seed}, {dt:.1f}초 만에 생성")
                made_any = True
        if made_any:
            append_readme("\n".join(notes), True)
            commit_push(f"Add music compare candidates for {key}")


def build_index():
    rows = []
    for num, key, *_ in SFX:
        folder = f"{num:02d}_{key}"
        cells = "".join(f'<audio controls preload="none" src="{folder}/{m}_{c}.wav"></audio><span>{m}{c}</span>'
                         for m in SFX_MODELS for c in (1, 2, 3, 4) if os.path.exists(os.path.join(OUT, folder, f"{m}_{c}.wav")))
        now = f'<audio controls preload="none" src="{folder}/now.wav"></audio>' if os.path.exists(os.path.join(OUT, folder, "now.wav")) else ""
        rows.append(f"<section><h3>{num:02d} {key}</h3><div class=now>지금: {now}</div><div class=cands>{cells}</div></section>")
    mrows = []
    for num, key, *_ in MUSIC:
        folder = f"music/{num:02d}_{key}"
        cells = "".join(f'<audio controls preload="none" src="{folder}/{m}_{c}.ogg"></audio><span>{m}{c}</span>'
                         for m in MUSIC_MODELS for c in (1, 2, 3) if os.path.exists(os.path.join(OUT, folder, f"{m}_{c}.ogg")))
        now = f'<audio controls preload="none" src="{folder}/now.ogg"></audio>' if os.path.exists(os.path.join(OUT, folder, "now.ogg")) else ""
        mrows.append(f"<section><h3>{num:02d} {key}</h3><div class=now>지금: {now}</div><div class=cands>{cells}</div></section>")
    html = f"""<!DOCTYPE html><html lang="ko"><head><meta charset="utf-8">
<title>pray-to 오디오 모델 비교</title>
<style>
body{{font-family:sans-serif;background:#151515;color:#eee;padding:16px}}
section{{margin-bottom:28px;padding-bottom:16px;border-bottom:1px solid #444}}
h3{{margin:0 0 8px}}
.now{{margin-bottom:8px}}
.cands{{display:flex;flex-wrap:wrap;gap:12px;align-items:center}}
.cands span{{font-size:12px;color:#999;margin-right:16px}}
audio{{height:32px;vertical-align:middle}}
h1,h2{{color:#fff}}
</style></head><body>
<h1>pray-to 오디오 모델 비교</h1>
<p>A=지금 모델. 효과음은 A/B/D(Stable Audio Open 1.0 / Stable Audio 3 Medium / Small SFX), 음악은
A/B/C(ACE-Step 1.5 turbo / Stable Audio 3 Medium / ACE-Step 1.5 XL turbo). 자세한 설정과 라이선스는
README.md, music/README.md.</p>
<h2>효과음</h2>
{''.join(rows)}
<h2>음악</h2>
{''.join(mrows)}
</body></html>"""
    open(os.path.join(OUT, "index.html"), "w", encoding="utf-8").write(html)


def main():
    args = sys.argv[1:]
    mode = args[0] if args else "all"
    nums = [int(a) for a in args[1:] if a.isdigit()]
    os.makedirs(os.path.join(OUT, "raw"), exist_ok=True)
    take_lock(int(os.environ.get("WAIT_MINUTES", "720")))
    process = None
    try:
        process = start_comfy()
        if mode in ("sfx", "all"):
            make_sfx(nums if mode == "sfx" else [])
        if mode in ("music", "all"):
            make_music(nums if mode == "music" else [])
        build_index()
        git("add", "audio-compare")
        if git("status", "--porcelain", "--", "audio-compare").strip():
            git(*WHO, "commit", "-m", "Update audio compare index")
        commit_push("Update audio compare index")
        say("끝. audio/local-compare 가지에 올렸다.")
    finally:
        stop_comfy(process)
        drop_lock()


if __name__ == "__main__":
    main()
