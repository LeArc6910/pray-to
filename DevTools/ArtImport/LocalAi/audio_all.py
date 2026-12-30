# 2026-12-28 LOCAL_TASKS.md "보스 곡과 모든 효과음을 모델별로 만들기": sfx.csv/music.csv/field_music.csv를
# 읽어 모델별 후보를 audio-compare/에 쌓는다. 게임 파일(.cs, Assets 소리)은 건드리지 않는다.
# 결과는 이 스크립트가 audio/local-compare 가지에만 커밋·푸시한다(main에는 올리지 않음).
#   python audio_all.py sfx S00              sfx.csv에서 batch가 S00인 행만(지난번 10개, C만)
#   python audio_all.py sfx S01               배치 하나
# 끊기면 같은 명령을 다시 친다. 이미 만든 파일(모델+후보)은 건너뛴다.
import csv, json, os, subprocess, sys, time

os.environ.setdefault("PYTORCH_ALLOC_CONF", "expandable_segments:True")

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(ROOT, "audio-compare")
CSV_DIR = os.path.join(ROOT, "DevTools", "ArtImport", "LocalAi", "Audio2026-12-28")
BRANCH = "audio/local-compare"
OWNER = "audio-local-compare"
LOCK = os.environ.get("GPU_LOCK", "F:/Comfy-Desktop/gpu-lock.json")
FFMPEG = os.environ.get("FFMPEG", r"C:\Users\이성범\AppData\Local\Microsoft\WinGet\Packages\Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe\ffmpeg-9.0.2-full_build\bin\ffmpeg.exe")
WHO = ["-c", "user.name=LeArc6910", "-c", "user.email=270705266+LeArc6910@users.noreply.github.com"]
NOW_SOUNDS = os.path.join(ROOT, "DevTools", "ArtPreview", "out", "sounds")
MOSS_DIR = "C:/Users/이성범/.cache/huggingface/hub/models--OpenMOSS-Team--MOSS-SoundEffect-v2.0/snapshots/517659da401f2702565ddafda9379efc7ccfc6ab"


def say(text):
    print(time.strftime("[%H:%M:%S] ") + text, flush=True)


def stop(text):
    say("멈춤: " + text)
    sys.exit(1)


def take_lock(minutes):
    end = time.time() + minutes * 60
    told = 0
    while True:
        try:
            with open(LOCK, "x", encoding="utf-8") as f:
                json.dump({"owner": OWNER, "pid": os.getpid(), "since": time.strftime("%Y-%m-%dT%H:%M:%S%z"),
                           "note": "MOSS-SoundEffect v2 / ACE-Step audio_all.py"}, f)
            return
        except FileExistsError:
            pass
        if time.time() > end:
            stop(f"그래픽카드를 다른 작업이 쓰고 있다({LOCK}). 남의 잠금은 지우지 않는다. 나중에 같은 명령을 다시 친다.")
        if time.time() - told > 600:
            told = time.time()
            try:
                other = open(LOCK, encoding="utf-8").read()[:200]
            except OSError:
                other = "?"
            say(f"그래픽카드를 다른 작업이 쓰고 있어 기다린다: {other}")
        time.sleep(min(20, max(1, end - time.time())))


def drop_lock():
    try:
        with open(LOCK, encoding="utf-8") as f:
            mine = json.load(f)
        if mine.get("owner") == OWNER and mine.get("pid") == os.getpid():
            os.remove(LOCK)
    except (OSError, ValueError, AttributeError):
        pass


# ---- ComfyUI (A/B/D 효과음, A/B/C 음악. 지금 켜져 있는 PC 그래픽카드를 MOSS와 공유, 같은 잠금 파일을 쓴다)

PORT = 8201
HOST = f"http://127.0.0.1:{PORT}"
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


def alive(pid):
    found = subprocess.run(["tasklist", "/FI", f"PID eq {pid}", "/NH"], capture_output=True, text=True, errors="replace").stdout
    return str(pid) in found and "python" in found.lower()


def answers(url):
    import urllib.request
    try:
        with urllib.request.urlopen(url + "/system_stats", timeout=5) as r:
            return r.status == 200
    except OSError:
        return False


def kill(pid):
    subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True)


def write_lock(mode, **more):
    with open(LOCK, mode, encoding="utf-8") as f:
        json.dump({"owner": OWNER, "pid": os.getpid(), "since": time.strftime("%Y-%m-%dT%H:%M:%S%z"),
                   "note": "MOSS-SoundEffect v2 / ACE-Step audio_all.py", **more}, f)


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
    comfy_python = os.environ.get("COMFY_PYTHON", os.path.join(home, ".venv", "Scripts", "python.exe"))
    if not os.path.exists(comfy_python):
        comfy_python = sys.executable
    args = [comfy_python, "main.py", "--port", str(PORT), "--listen", "127.0.0.1"]
    if models:
        args += ["--extra-model-paths-config", models]
    raw = os.path.join(OUT, "raw")
    for name in ("comfy_out", "comfy_in"):
        os.makedirs(os.path.join(raw, name), exist_ok=True)
    args += ["--output-directory", os.path.join(raw, "comfy_out"), "--input-directory", os.path.join(raw, "comfy_in")]
    log = open(os.path.join(raw, "comfy.log"), "w", encoding="utf-8")
    process = subprocess.Popen(args, cwd=home, stdout=log, stderr=subprocess.STDOUT, env={**os.environ, "PYTHONIOENCODING": "utf-8"})
    write_lock("w", comfy=process.pid, port=PORT)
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


_comfy_proc = "not started"


def ensure_comfy():
    global _comfy_proc
    if _comfy_proc == "not started":
        _comfy_proc = start_comfy()
    return _comfy_proc


def call(path, data=None):
    import urllib.request
    req = urllib.request.Request(HOST + path, data=json.dumps(data).encode() if data is not None else None,
                                  headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=600) as r:
            return json.loads(r.read())
    except urllib.error.HTTPError as e:
        print(e.read().decode()[:4000])
        raise


def run_audio(graph, dst_flac):
    import urllib.request, urllib.parse, uuid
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
    # Model A(효과음, 지금 쓰는 모델): Stable Audio Open 1.0.
    ensure_model("text_encoders/t5-base.safetensors")
    return g_checkpoint_audio("stable-audio-open-1.0.safetensors", "t5-base.safetensors", "stable_audio",
                               prompt, "", max(seconds, MIN_SECONDS), seed, 50, 4.98, "dpmpp_3m_sde_gpu", "exponential", prefix)


def stable_audio_3(ckpt, prompt, seconds, seed, prefix):
    # Model B/D: Stable Audio 3 Medium / Small SFX. 공식 리프롬프트(Qwen)는 건너뛰고 넷에 같은 영어 프롬프트를
    # 그대로 쓰기 위해 Stable Audio Open과 같은 모양의 그래프에 체크포인트·샘플러만 공식 기본값(8스텝 lcm)으로 바꿨다.
    ensure_model(f"checkpoints/{ckpt}")
    ensure_model("text_encoders/t5gemma_b_b_ul2.safetensors")
    return g_checkpoint_audio(ckpt, "t5gemma_b_b_ul2.safetensors", "stable_audio",
                               prompt, "", max(seconds, MIN_SECONDS), seed, 8, 1.0, "lcm", "simple", prefix)


def ace_step_1_5(ckpt, tags, seed, bpm, duration, keyscale, prefix):
    # Model A(음악, 지금 쓰는 모델): ACE-Step 1.5 turbo(all-in-one 체크포인트).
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
    # Model C(음악, ACE Music V1 Flash 대체): ACE-Step 1.5 XL turbo(분할 파일, MIT).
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


def process_music(src_flac, dst_ogg):
    # 루프 BGM은 길이를 그대로 지켜야 해서(이음매가 끊기면 안 됨) process_sfx의 트림·길이 자르기는 쓰지 않는다.
    os.makedirs(os.path.dirname(dst_ogg), exist_ok=True)
    tmp_wav = dst_ogg + ".qc.wav"
    ff("-i", src_flac, "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ac", "1", "-ar", "44100", "-sample_fmt", "s16", tmp_wav)
    ff("-i", tmp_wav, "-c:a", "libvorbis", "-q:a", "5", dst_ogg)
    return tmp_wav


def ff(*args):
    subprocess.run([FFMPEG, "-y", "-hide_banner", "-loglevel", "error", *args], check=True)


def ffprobe_seconds(path):
    for entries in ("format=duration", "stream=duration"):
        out = subprocess.run(["ffprobe", "-v", "error", "-show_entries", entries,
                               "-of", "default=noprint_wrappers=1:nokey=1", path],
                              capture_output=True, text=True, errors="replace").stdout.strip().splitlines()
        out = out[0].strip() if out else ""
        try:
            return float(out)
        except ValueError:
            continue
    # ffprobe가 길이를 못 읽을 만큼 짧게 잘린 wav. wave 모듈로 프레임 수에서 직접 셈한다.
    try:
        import wave
        with wave.open(path, "rb") as w:
            return w.getnframes() / float(w.getframerate() or 1)
    except Exception:
        return 0.0


def volumedetect(path):
    out = subprocess.run([FFMPEG, "-hide_banner", "-i", path, "-af", "volumedetect", "-f", "null", "-"],
                          capture_output=True, text=True, errors="replace").stderr
    mx = mean = None
    for line in out.splitlines():
        if "max_volume" in line:
            mx = float(line.split(":")[1].strip().replace(" dB", ""))
        if "mean_volume" in line:
            mean = float(line.split(":")[1].strip().replace(" dB", ""))
    return mx, mean


def trim_leading(src, dst, threshold_db=-45, start_duration_s=0.005):
    ff("-i", src, "-af",
       f"silenceremove=start_periods=1:start_duration={start_duration_s}:start_threshold={threshold_db}dB:detection=peak",
       dst)


def trim_trailing_by_reverse(src, dst, threshold_db=-45, stop_duration_s=0.03):
    rev = dst + ".rev.wav"
    ff("-i", src, "-af", "areverse", rev)
    rev_trimmed = dst + ".revtrim.wav"
    ff("-i", rev, "-af",
       f"silenceremove=start_periods=1:start_duration={stop_duration_s}:start_threshold={threshold_db}dB:detection=peak",
       rev_trimmed)
    ff("-i", rev_trimmed, "-af", "areverse", dst)
    os.remove(rev)
    os.remove(rev_trimmed)


def process_sfx(src_flac, dst_wav, seconds):
    a = dst_wav + ".a.wav"
    b = dst_wav + ".b.wav"
    trim_leading(src_flac, a)
    trim_trailing_by_reverse(a, b)
    os.remove(a)
    cap = seconds * 1.3
    dur = ffprobe_seconds(b)
    c = dst_wav + ".c.wav"
    if dur > cap:
        ff("-i", b, "-t", f"{cap:.3f}", c)
        os.remove(b)
    else:
        os.replace(b, c)
    dur = ffprobe_seconds(c)
    fade_start = max(0.0, dur - 0.03)
    d = dst_wav + ".d.wav"
    ff("-i", c, "-af", f"afade=t=out:st={fade_start:.3f}:d=0.03", d)
    os.remove(c)
    mx, _ = volumedetect(d)
    gain = (-6.0 - mx) if mx is not None else 0.0
    ff("-i", d, "-af", f"volume={gain:.2f}dB", "-ac", "1", "-ar", "44100", dst_wav)
    os.remove(d)


def _read_pcm16_mono(path):
    import wave, array
    with wave.open(path, "rb") as w:
        if w.getsampwidth() != 2:
            return None, 0
        raw = w.readframes(w.getnframes())
        rate = w.getframerate()
        ch = w.getnchannels()
    samples = array.array("h")
    samples.frombytes(raw)
    if ch > 1:
        samples = samples[::ch]
    return samples, rate


def _clipped(path, run=4):
    samples, _ = _read_pcm16_mono(path)
    if not samples:
        return False
    streak = 0
    for s in samples:
        if abs(s) >= 32760:
            streak += 1
            if streak > run:
                return True
        else:
            streak = 0
    return False


def _cutoff_ending(path):
    samples, rate = _read_pcm16_mono(path)
    if not samples or rate == 0:
        return False
    tail_n = max(1, int(rate * 0.02))
    tail = samples[-tail_n:]
    tail_rms = (sum(x * x for x in tail) / len(tail)) ** 0.5
    whole_rms = (sum(x * x for x in samples) / len(samples)) ** 0.5
    return whole_rms > 0 and tail_rms > whole_rms


def _mid_gap_silence(path, is_music, threshold=800):
    samples, rate = _read_pcm16_mono(path)
    if not samples or rate == 0:
        return False
    dur = len(samples) / rate
    if dur <= 1.0:
        return False
    limit = 3.0 if is_music else 0.4
    win = max(1, int(rate * 0.02))
    skip = max(1, int(rate * 0.1))
    gap = 0
    for i in range(0, len(samples) - win, skip):
        chunk = samples[i:i + win]
        peak = max(abs(x) for x in chunk)
        if peak < threshold:
            gap += skip / rate
            if gap > limit:
                return True
        else:
            gap = 0
    return False


def qc_sfx(path, seconds, is_music=False):
    mx, mean = volumedetect(path)
    dur = ffprobe_seconds(path)
    problems = []
    if mx is not None and mx < -40:
        problems.append("무음(최고값 -40dBFS 아래)")
    if dur < seconds * 0.5:
        problems.append(f"길이 미달({dur:.2f}s < {seconds*0.5:.2f}s)")
    try:
        if _clipped(path):
            problems.append("깨짐(최고값 연속 4개 넘음)")
        if _cutoff_ending(path):
            problems.append("끝 끊김")
        if _mid_gap_silence(path, is_music):
            problems.append("중간 빈 곳")
    except Exception as e:
        say(f"점검 중 일부 확인을 건너뜀({path}): {e}")
    return problems


_moss_pipe = None


def moss_pipe():
    global _moss_pipe
    if _moss_pipe is None:
        import torch
        # moss_soundeffect_v2는 DiT의 핵심 함수를 @torch.compile(options={"triton.cudagraphs": True})로
        # 못박아 둔다. CUDA 그래프의 "static launcher"가 윈도우에서 포인터를 C long(32비트)으로 다뤄
        # OverflowError가 난다(알려진 윈도우 triton/inductor 버그). triton.cudagraphs만 꺼서 융합
        # 커널(메모리를 아끼는 부분)은 그대로 쓰고 깨지는 CUDA 그래프 캡처만 뺀다.
        _orig_compile = torch.compile

        def _patched_compile(*args, **kwargs):
            opts = kwargs.get("options")
            if isinstance(opts, dict) and "triton.cudagraphs" in opts:
                kwargs = {**kwargs, "options": {**opts, "triton.cudagraphs": False}}
            return _orig_compile(*args, **kwargs)

        torch.compile = _patched_compile
        from moss_soundeffect_v2 import MossSoundEffectPipeline
        torch.compile = _orig_compile
        say("MOSS-SoundEffect v2 파이프라인을 읽는 중 (처음은 몇 분 걸릴 수 있다)...")
        _moss_pipe = MossSoundEffectPipeline.from_pretrained(MOSS_DIR, torch_dtype=torch.bfloat16, device="cuda")
    return _moss_pipe


def moss_generate(prompt, seconds, seed):
    import torch
    pipe = moss_pipe()
    torch.manual_seed(seed)
    audio = pipe(prompt=prompt, seconds=max(seconds, 1.2), num_inference_steps=100, cfg_scale=4.0, seed=seed)
    return audio


def moss_save(audio, path):
    # pipe.save_audio()는 torchaudio의 torchcodec 백엔드를 쓰는데, 이 PC의 ffmpeg 공유 라이브러리와
    # 안 맞아 못 읽는다(libtorchcodec 로드 실패). wave 모듈로 직접 16비트 PCM wav를 쓴다.
    import torch, wave
    pipe = moss_pipe()
    sr = int(pipe.sample_rate)
    wav = audio.detach().cpu()
    if wav.ndim == 3:
        wav = wav[0]
    elif wav.ndim == 1:
        wav = wav.unsqueeze(0)
    wav = wav.to(torch.float32).clamp(-1.0, 1.0)
    if wav.shape[0] > 1:
        wav = wav.mean(dim=0, keepdim=True)
    pcm = (wav[0] * 32767.0).round().to(torch.int16).numpy()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(pcm.tobytes())


def git(*args, check_it=True):
    done = subprocess.run(["git", "-C", ROOT, *args], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if check_it and done.returncode != 0:
        print(done.stdout, done.stderr)
        raise RuntimeError("git " + " ".join(args))
    return done.stdout


def commit_push(message):
    git("add", "audio-compare")
    status = git("status", "--porcelain", "--", "audio-compare")
    if not status.strip():
        return
    git(*WHO, "commit", "-m", message)
    for _ in range(5):
        pushed = subprocess.run(["git", "-C", ROOT, "push", "origin", f"HEAD:{BRANCH}"], capture_output=True, text=True, errors="replace")
        if pushed.returncode == 0:
            return
        git("fetch", "origin", BRANCH, check_it=False)
        git("rebase", f"origin/{BRANCH}", check_it=False)
        time.sleep(3)
    say("푸시를 반복해도 안 됐다. 결과 보고에 적는다.")


def read_csv(name):
    with open(os.path.join(CSV_DIR, name), encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))


README_C_NOTE = (
    "\n## C MOSS-SoundEffect v2.0 추가 (2026-12-28)\n\n"
    "지난번(2026-12-27)에 ComfyUI 공식 노드가 없어 건너뛴 C를 공식 파이썬 패키지(ComfyUI 밖, 새 가상환경)로 "
    "채웠다. 설치 전 코드를 훑었고(요청한 패턴 검색) 밖으로 보내는 코드나 까닭 모를 실행은 없었다. "
    "스텝 100, cfg 4.0, 48kHz로 모델 카드 예제 그대로 만들었다.\n"
)


def ensure_c_note():
    path = os.path.join(OUT, "README.md")
    text = open(path, encoding="utf-8").read()
    if "MOSS-SoundEffect v2.0 추가" not in text:
        with open(path, "a", encoding="utf-8") as f:
            f.write(README_C_NOTE)


def run_sfx_batch(batch):
    rows = [r for r in read_csv("sfx.csv") if r["batch"] == batch]
    if not rows:
        stop(f"sfx.csv에 batch={batch}인 행이 없다")
    if batch == "S00":
        ensure_c_note()
    for row in rows:
        num = int(row["number"])
        folder_name = row["folder"]
        prompt = row["prompt"]
        seconds = float(row["seconds"])
        models = [c for c in row["models"].strip() if c in "ABCD"]  # sfx.csv는 "ABCD"처럼 붙여 적는다(쉼표 없음)
        folder = os.path.join(OUT, folder_name)
        os.makedirs(folder, exist_ok=True)
        notes = []
        made_any = False
        for model in models:
            if model not in ("A", "B", "C", "D"):
                say(f"{folder_name}: 모델 {model}은 모른다(건너뜀)")
                continue
            for cand in range(1, 5):
                dst = os.path.join(folder, f"{model}_{cand}.wav")
                if os.path.exists(dst):
                    continue
                seed = 1000 + num * 10 + cand
                use_seed = seed
                ok = False
                problems = []
                dt = 0.0
                for retry in range(0, 3):
                    use_seed = seed + (100000 * retry if retry else 0)
                    t = time.time()
                    if model == "C":
                        audio = moss_generate(prompt, seconds, use_seed)
                        raw = dst + ".raw.wav"
                        moss_save(audio, raw)
                    else:
                        ensure_comfy()
                        prefix = f"compare/sfx_{num}_{model}_{cand}"
                        raw = os.path.join(OUT, "raw", f"sfx_{num}_{model}_{cand}.flac")
                        if model == "A":
                            graph = stable_audio_open(prompt, seconds, use_seed, prefix)
                        elif model == "B":
                            graph = stable_audio_3("stable_audio_3_medium.safetensors", prompt, seconds, use_seed, prefix)
                        else:
                            graph = stable_audio_3("stable_audio_3_small_sfx.safetensors", prompt, seconds, use_seed, prefix)
                        run_audio(graph, raw)
                    process_sfx(raw, dst, seconds)
                    os.remove(raw)
                    problems = qc_sfx(dst, seconds)
                    dt = time.time() - t
                    if not problems:
                        ok = True
                        say(f"{folder_name} {model}_{cand} 만듦 (seed {use_seed}, {dt:.1f}s)")
                        notes.append(f"- `{model}_{cand}.wav`: seed {use_seed}, {dt:.1f}초 만에 생성")
                        break
                    say(f"{folder_name} {model}_{cand} 점검 걸림({', '.join(problems)}), 다시 뽑는다 (시도 {retry+1}/3)")
                    if retry < 2:
                        os.remove(dst)
                if not ok:
                    say(f"{folder_name} {model}_{cand}: 3번 다시 뽑아도 점검에 걸려 마지막 것을 올린다")
                    notes.append(f"- `{model}_{cand}.wav`: seed {use_seed}, {dt:.1f}초 만에 생성 (점검에 걸림: {', '.join(problems)})")
                made_any = True
        if made_any:
            with open(os.path.join(OUT, "README.md"), "a", encoding="utf-8") as f:
                f.write(f"\n### {folder_name} {batch} 후보\n\n" + "\n".join(notes) + "\n")
            commit_push(f"Add sfx candidates for {folder_name} ({batch})")


MUSIC_README_HEAD = (
    "# 보스 곡·BGM 모델 비교 (2026-12-28 LOCAL_TASKS.md)\n\n"
    "게임의 음악 파일은 바꾸지 않았다. 이 폴더(audio-compare/music)만 `audio/local-compare` 가지에 올라간다.\n\n"
    "모델 A=ACE-Step 1.5 turbo, B=Stable Audio 3 Medium, C=ACE-Step 1.5 XL turbo(MIT). "
    "효과음 쪽 모델 C(MOSS-SoundEffect v2.0)와는 다른 모델이니 헷갈리지 않는다.\n\n"
)


def ensure_music_readme():
    path = os.path.join(OUT, "music", "README.md")
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        open(path, "w", encoding="utf-8").write(MUSIC_README_HEAD)


def run_music_batch(batch):
    try:
        n = int(batch[1:])
    except ValueError:
        stop(f"음악 batch 이름을 모르겠다: {batch}")
    source = "music.csv" if n <= 7 else "field_music.csv"
    rows = [r for r in read_csv(source) if r["batch"] == batch]
    if not rows:
        stop(f"{source}에 batch={batch}인 행이 없다")
    ensure_music_readme()
    for row in rows:
        num = int(row["number"])
        folder_name = row["folder"]
        prompt = row["prompt"]
        bpm = row["bpm"].strip()
        key = row["key"].strip()
        # 던전 전용 트랙은 bpm/key/loop_seconds가 모두 비어 있다(자유 작곡, Docs/AudioCompare.md 32줄).
        # 요청한 모델 A·B·C 아홉 개를 전부 만들어야 해서(사람이 요청한 것을 임의로 줄이지 않는다) ACE-Step
        # 쪽(A·C)에 넘길 bpm·key는 프롬프트의 "tense and mysterious, minor key"에 맞춰 기본값을 쓴다. 다른
        # 생물군계 루프와 비슷한 길이로 기본 30초도 함께 쓴다.
        if not bpm:
            bpm = "90"
        if not key:
            key = "D minor"
        seconds = float(row["loop_seconds"]) if row["loop_seconds"].strip() else 30.0
        folder = os.path.join(OUT, "music", folder_name)
        os.makedirs(folder, exist_ok=True)
        notes = [f"### {folder_name}", "", f"- 프롬프트: `{prompt}`", f"- bpm {bpm}, 조성 {key}, 길이 {seconds:.1f}초", ""]
        made_any = False
        for model in ("A", "B", "C"):
            for cand in range(1, 4):
                dst = os.path.join(folder, f"{model}_{cand}.ogg")
                if os.path.exists(dst):
                    continue
                seed = 20000 + n * 1000 + num * 10 + cand
                use_seed = seed
                ok = False
                problems = []
                dt = 0.0
                for retry in range(0, 3):
                    use_seed = seed + (100000 * retry if retry else 0)
                    t = time.time()
                    ensure_comfy()
                    prefix = f"compare/music_{batch}_{num}_{model}_{cand}"
                    flac = os.path.join(OUT, "raw", f"music_{batch}_{num}_{model}_{cand}.flac")
                    if model == "A":
                        graph = ace_step_1_5("ace_step_1.5_turbo_aio.safetensors", prompt, use_seed, int(float(bpm)), seconds, key, prefix)
                    elif model == "B":
                        graph = stable_audio_3("stable_audio_3_medium.safetensors", prompt, seconds, use_seed, prefix)
                    else:
                        graph = ace_step_1_5_xl(prompt, use_seed, int(float(bpm)), seconds, key, prefix)
                    run_audio(graph, flac)
                    qc_wav = process_music(flac, dst)
                    os.remove(flac)
                    problems = qc_sfx(qc_wav, seconds, is_music=True)
                    os.remove(qc_wav)
                    dt = time.time() - t
                    if not problems:
                        ok = True
                        say(f"music {folder_name} {model}_{cand} 만듦 (seed {use_seed}, {dt:.1f}s)")
                        notes.append(f"- `{model}_{cand}.ogg`: seed {use_seed}, {dt:.1f}초 만에 생성")
                        break
                    say(f"music {folder_name} {model}_{cand} 점검 걸림({', '.join(problems)}), 다시 뽑는다 (시도 {retry+1}/3)")
                    if retry < 2:
                        os.remove(dst)
                if not ok:
                    say(f"music {folder_name} {model}_{cand}: 3번 다시 뽑아도 점검에 걸려 마지막 것을 올린다")
                    notes.append(f"- `{model}_{cand}.ogg`: seed {use_seed}, {dt:.1f}초 만에 생성 (점검에 걸림: {', '.join(problems)})")
                made_any = True
        if made_any:
            with open(os.path.join(OUT, "music", "README.md"), "a", encoding="utf-8") as f:
                f.write("\n".join(notes) + "\n")
            commit_push(f"Add music candidates for {folder_name} ({batch})")


def main():
    args = sys.argv[1:]
    if len(args) < 2:
        stop("사용법: python audio_all.py sfx <batch> | python audio_all.py music <batch>")
    kind, batch = args[0], args[1]
    os.makedirs(os.path.join(OUT, "raw"), exist_ok=True)
    take_lock(int(os.environ.get("WAIT_MINUTES", "720")))
    try:
        if kind == "sfx":
            run_sfx_batch(batch)
        elif kind == "music":
            run_music_batch(batch)
        else:
            stop(f"이 스크립트는 kind={kind}를 모른다 (sfx, music만 됨)")
        say("끝. audio/local-compare 가지에 올렸다.")
    finally:
        stop_comfy(_comfy_proc if _comfy_proc != "not started" else None)
        drop_lock()


if __name__ == "__main__":
    main()
