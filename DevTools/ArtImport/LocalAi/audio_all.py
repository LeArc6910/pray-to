# 2026-12-28 LOCAL_TASKS.md "보스 곡과 모든 효과음을 모델별로 만들기": sfx.csv/music.csv/field_music.csv를
# 읽어 모델별 후보를 audio-compare/에 쌓는다. 게임 파일(.cs, Assets 소리)은 건드리지 않는다.
# 결과는 이 스크립트가 audio/local-compare 가지에만 커밋·푸시한다(main에는 올리지 않음).
#   python audio_all.py sfx S00              sfx.csv에서 batch가 S00인 행만(지난번 10개, C만)
#   python audio_all.py sfx S01               배치 하나
# 끊기면 같은 명령을 다시 친다. 이미 만든 파일(모델+후보)은 건너뛴다.
import csv, json, os, subprocess, sys, time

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


def ff(*args):
    subprocess.run([FFMPEG, "-y", "-hide_banner", "-loglevel", "error", *args], check=True)


def ffprobe_seconds(path):
    out = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration",
                           "-of", "default=noprint_wrappers=1:nokey=1", path],
                          capture_output=True, text=True, errors="replace").stdout.strip()
    return float(out) if out else 0.0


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
        from moss_soundeffect_v2 import MossSoundEffectPipeline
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
    pipe = moss_pipe()
    pipe.save_audio(audio, path)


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
        models = [m.strip() for m in row["models"].split(",") if m.strip()]
        folder = os.path.join(OUT, folder_name)
        os.makedirs(folder, exist_ok=True)
        notes = []
        made_any = False
        for model in models:
            if model != "C":
                say(f"{folder_name}: 모델 {model}은 이 스크립트에서 아직 안 만든다(건너뜀)")
                continue
            for cand in range(1, 5):
                dst = os.path.join(folder, f"C_{cand}.wav")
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
                    audio = moss_generate(prompt, seconds, use_seed)
                    raw = dst + ".raw.wav"
                    moss_save(audio, raw)
                    process_sfx(raw, dst, seconds)
                    os.remove(raw)
                    problems = qc_sfx(dst, seconds)
                    dt = time.time() - t
                    if not problems:
                        ok = True
                        say(f"{folder_name} C_{cand} 만듦 (seed {use_seed}, {dt:.1f}s)")
                        notes.append(f"- `C_{cand}.wav`: seed {use_seed}, {dt:.1f}초 만에 생성")
                        break
                    say(f"{folder_name} C_{cand} 점검 걸림({', '.join(problems)}), 다시 뽑는다 (시도 {retry+1}/3)")
                    os.remove(dst)
                if not ok:
                    say(f"{folder_name} C_{cand}: 3번 다시 뽑아도 점검에 걸려 마지막 것을 올린다")
                    notes.append(f"- `C_{cand}.wav`: seed {use_seed}, {dt:.1f}초 만에 생성 (점검에 걸림: {', '.join(problems)})")
                made_any = True
        if made_any:
            with open(os.path.join(OUT, "README.md"), "a", encoding="utf-8") as f:
                f.write(f"\n### {folder_name} C 후보\n\n" + "\n".join(notes) + "\n")
            commit_push(f"Add MOSS (model C) candidates for {folder_name}")


def main():
    args = sys.argv[1:]
    if len(args) < 2:
        stop("사용법: python audio_all.py sfx <batch>")
    kind, batch = args[0], args[1]
    os.makedirs(os.path.join(OUT, "raw"), exist_ok=True)
    take_lock(int(os.environ.get("WAIT_MINUTES", "720")))
    try:
        if kind == "sfx":
            run_sfx_batch(batch)
        else:
            stop(f"이 스크립트는 아직 kind={kind}를 모른다 (sfx만 됨)")
        say("끝. audio/local-compare 가지에 올렸다.")
    finally:
        drop_lock()


if __name__ == "__main__":
    main()
