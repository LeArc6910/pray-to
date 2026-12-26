# Candidates for the great figures of the classes' effects (Docs/FigureArt.md): draws every row of figures/figures.json
# with the local models comfy.py already uses, checks each picture by numbers, lays a figure's candidates on one sheet
# and commits and pushes figure by figure. Stopped halfway, the same command goes on from there: what is made is skipped.
# DevTools/Local/figures.ps1 and figures.sh find the Python and call this; use those.
#   figures.py run [<id> ...]                 all figures, or only these
#   figures.py edits [<id> ...]               other poses of the figures already chosen (figures/edits.json), drawn over the
#                                             chosen picture with Qwen-Image-Edit instead of from words alone
#   figures.py reject <id> <seed> "<why>"     throw a candidate out by eye; the next run draws another in its place
#   figures.py status                         how far each figure is
# --comfy <url>: a ComfyUI that is already on (its owner holds the lock and turns it off). --no-push: commit only.
# --wait <minutes>: how long to wait for the graphics card's lock (default 720).
# COMFY_DIR (ComfyUI's folder), COMFY_MODELS (its extra model paths file) and GPU_LOCK replace this PC's places.
#
# A candidate's seed says what it is: 1203 is round 1, look 2, third try. A figure whose words change gets a higher
# "round" in figures.json, and only that figure is drawn again.
import argparse, glob, json, os, signal, subprocess, sys, time, urllib.request
from collections import Counter

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import comfy  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
HOME = os.path.join(HERE, "figures")
MADE = os.path.join(HOME, "made")
RAW = os.path.join(HOME, "raw")
BRANCH = "art/local-figures"
PORT = 8199
OWNER = "local-figures"
LOCK = os.environ.get("GPU_LOCK", "F:/Comfy-Desktop/gpu-lock.json")
WHO = ["-c", "user.name=LeArc6910", "-c", "user.email=270705266+LeArc6910@users.noreply.github.com"]


def say(text):
    print(time.strftime("[%H:%M:%S] ") + text, flush=True)


def stop(text):
    say("멈춤: " + text)
    sys.exit(1)


# ---- what to draw

def load():
    with open(os.path.join(HOME, "figures.json"), encoding="utf-8") as f:
        return json.load(f)


def load_edits():
    """figures/edits.json in the shape of figures.json: each row takes its job and background from the figure it changes."""
    with open(os.path.join(HOME, "edits.json"), encoding="utf-8") as f:
        book = json.load(f)
    base = {f["id"]: f for f in load()["figures"]}
    book["figures"] = [{**{k: base[e["from"].rsplit("_", 1)[0]][k] for k in ("job", "bg")}, **e} for e in book.pop("edits")]
    return book


def source(fig):
    return os.path.join(MADE, fig["from"].rsplit("_", 1)[0], fig["from"] + ".png")


def words(book, fig, look):
    if "from" in fig:
        return book["style"].format(subject=fig["subject"], look=fig["looks"][look], view=fig["view"])
    return book["style"].format(subject=fig["subject"], look=fig["looks"][look], view=fig["view"], palette=fig["palette"],
                                background=book["backgrounds"][fig["bg"]])


def notes_path(fig):
    return os.path.join(MADE, fig["id"], "made.json")


def notes(fig):
    if not os.path.exists(notes_path(fig)):
        return {}
    with open(notes_path(fig), encoding="utf-8") as f:
        return json.load(f)


def keep_notes(fig, made):
    os.makedirs(os.path.dirname(notes_path(fig)), exist_ok=True)
    with open(notes_path(fig) + ".new", "w", encoding="utf-8", newline="\n") as f:
        json.dump(dict(sorted(made.items())), f, ensure_ascii=False, indent=1)
        f.write("\n")
    os.replace(notes_path(fig) + ".new", notes_path(fig))


def picture(fig, seed):
    return os.path.join(MADE, fig["id"], f"{fig['id']}_{seed}.png")


def good(fig, made):
    return [s for s, m in sorted(made.items()) if m["ok"] and int(s) // 1000 == fig["round"] and os.path.exists(picture(fig, s))]


def next_seed(book, fig, made):
    """The next seed to draw, from the look that has the fewest good ones, or None when there is nothing left to do."""
    looks = len(fig["looks"])
    have = Counter(int(s) // 100 % 10 for s in good(fig, made))
    if sum(have.values()) >= book["keep"]:
        return None
    for look in sorted(range(1, looks + 1), key=lambda n: (have[n], n)):
        for n in range(1, book["tries_per_look"] + 1):
            seed = str(fig["round"] * 1000 + look * 100 + n)
            if seed not in made or (made[seed]["ok"] and not os.path.exists(picture(fig, seed))):
                return seed
    return None


# ---- the checks by numbers: only what makes a picture useless, the rest is for eyes

def cut_out(px, bg):
    """What is figure and what is background: the background's own colour is read off the picture's rim."""
    rim = np.concatenate([px[:4].reshape(-1, 3), px[-4:].reshape(-1, 3), px[:, :4].reshape(-1, 3), px[:, -4:].reshape(-1, 3)])
    r, g, b = (rim[:, i].astype(int) for i in range(3))
    asked = (g > r + 50) & (g > b + 50) if bg == "green" else (r > g + 50) & (b > g + 50)
    if asked.mean() < 0.35:
        return None
    tone = np.median(rim[asked], axis=0)
    return np.sqrt(((px.astype(float) - tone) ** 2).sum(axis=2)) > 75


def pieces(mask):
    """The share of the figure that hangs together in its largest piece."""
    small = np.asarray(Image.fromarray(mask.astype(np.uint8) * 255).resize((128, 128), Image.BOX)) > 60
    left, best = small.copy(), 0
    for y, x in zip(*np.nonzero(small)):
        if not left[y, x]:
            continue
        left[y, x] = False
        todo, count = [(y, x)], 0
        while todo:
            a, b = todo.pop()
            count += 1
            for c, d in ((a + i, b + j) for i in (-1, 0, 1) for j in (-1, 0, 1)):
                if 0 <= c < 128 and 0 <= d < 128 and left[c, d]:
                    left[c, d] = False
                    todo.append((c, d))
        best = max(best, count)
    return best / max(1, small.sum())


def check(im, fig):
    """Why a picture is no use, or nothing."""
    px = np.asarray(im.convert("RGB"))
    mask = cut_out(px, fig["bg"])
    if mask is None:
        return "바탕이 한 색이 아니다"
    sides = {"top": mask[:3], "bottom": mask[-3:], "left": mask[:, :3], "right": mask[:, -3:]}
    names = {"top": "위", "bottom": "아래", "left": "왼쪽", "right": "오른쪽"}
    hit = [names[s] for s, strip in sides.items() if s not in fig["cut"] and strip.mean() > 0.02]
    if hit:
        return "그림 끝에서 잘렸다: " + ", ".join(hit)
    if mask.mean() < (0.04 if fig["loose"] else 0.1):
        return "너무 작다"
    if mask.mean() > 0.9:
        return "바탕이 거의 없다"
    ys, xs = np.nonzero(mask)
    if max(np.ptp(ys) / mask.shape[0], np.ptp(xs) / mask.shape[1]) < 0.5:
        return "너무 작다"
    if not fig["loose"] and pieces(mask) < 0.7:
        return "여러 조각으로 흩어졌다"
    return ""


# ---- the sheet: today's picture, then each candidate large and at the size the game shows it

def at_game_size(im, fig):
    mask = cut_out(np.asarray(im), fig["bg"])
    out = im.convert("RGBA")
    if mask is not None:
        out.putalpha(Image.fromarray(mask.astype(np.uint8) * 255))
    small = out.convert("RGBa").resize(tuple(fig["game"]), Image.BOX).convert("RGBA")
    small.putalpha(small.getchannel("A").point(lambda a: 255 if a > 127 else 0))
    return small


def sheet(fig, made):
    seeds = good(fig, made)
    w, h = fig["size"]
    big = (320, round(320 * h / w))
    small_h = fig["game"][1]
    cell = (330, big[1] + small_h + 34)
    columns = 5
    rows = -(-(len(seeds) + 1) // columns)
    page = Image.new("RGB", (cell[0] * columns, cell[1] * rows), (58, 58, 68))
    draw = ImageDraw.Draw(page)
    for i, seed in enumerate([None] + seeds):
        x, y = i % columns * cell[0] + 5, i // columns * cell[1] + 5
        draw.text((x, y), f"{fig['id']}  NOW" if seed is None else seed, fill=(255, 255, 255))
        if seed is None:
            try:
                if "from" in fig:  # The chosen picture it was made from.
                    first = Image.open(source(fig)).convert("RGB")
                    first.thumbnail(big, Image.LANCZOS)
                    page.paste(first, (x, y + 14))
                    continue
                now = Image.open(os.path.join(HOME, "now", fig["id"] + ".png")).convert("RGBA")
            except OSError:
                continue  # Its LFS file is not here; the sheet is as good without it.
            page.paste(now, (x, y + 14 + big[1] + 6), now)
            continue
        im = Image.open(picture(fig, seed)).convert("RGB")
        page.paste(im.resize(big, Image.LANCZOS), (x, y + 14))
        little = at_game_size(im, fig)
        page.paste(little, (x, y + 14 + big[1] + 6), little)
    page.save(os.path.join(MADE, fig["id"], "sheet.jpg"), quality=88)


# ---- git

def git(*args, check_it=True):
    # A pull must not fetch the whole project's pictures into this folder; own_pictures brings this tool's.
    done = subprocess.run(["git", "-C", ROOT, *args], capture_output=True, text=True, encoding="utf-8", errors="replace",
                          env={**os.environ, "GIT_LFS_SKIP_SMUDGE": "1"})
    if check_it and done.returncode:
        stop(f"git {' '.join(args[:3])}: {(done.stderr or done.stdout).strip()[-600:]}")
    return done


def on_branch():
    now = git("rev-parse", "--abbrev-ref", "HEAD").stdout.strip()
    if now != BRANCH:
        stop(f"지금 가지가 {now}다. 가지 {BRANCH}의 작업 폴더에서 돌린다(LOCAL_TASKS.md의 준비).")


def ready_git(push):
    on_branch()
    if git("lfs", "version", check_it=False).returncode:
        stop("Git LFS가 없다. https://git-lfs.com 에서 설치한다.")
    git("lfs", "install", "--local", check_it=False)  # Its hook sends the pictures along with a push.
    if push:
        # A round the cloud asked for again comes in here. Nothing on the server yet is no trouble.
        if git("fetch", "-q", "origin", BRANCH, check_it=False).returncode == 0:
            git(*WHO, "pull", "-q", "--rebase", "--autostash", "origin", BRANCH)
    own_pictures()


def own_pictures():
    git("lfs", "pull", "-I", "DevTools/ArtImport/LocalAi/figures/**", check_it=False)


def commit(fig, made, push):
    folder = os.path.relpath(os.path.join(MADE, fig["id"]), ROOT).replace(os.sep, "/")
    if not git("status", "--porcelain", "--", folder).stdout.strip():
        return True
    git("add", "-A", "--", folder)
    git(*WHO, "commit", "-q", "-m", f"Add figure candidates for {fig['id']} [skip ci]", "-m",
        f"{len(good(fig, made))} candidates of round {fig['round']} to choose from, with a sheet that shows them beside today's picture.", "--", folder)
    return not push or send()


def send():
    for wait in (0, 5, 15):
        time.sleep(wait)
        if git("push", "-q", "-u", "origin", BRANCH, check_it=False).returncode == 0:
            return True
        if git(*WHO, "pull", "-q", "--rebase", "--autostash", "origin", BRANCH, check_it=False).returncode:
            git("rebase", "--abort", check_it=False)
        own_pictures()
    say("푸시가 안 됐다. 커밋은 남아 있고 다음 형상 때 다시 올린다.")
    return False


# ---- the graphics card and ComfyUI

def alive(pid):
    if os.name == "nt":
        found = subprocess.run(["tasklist", "/FI", f"PID eq {pid}", "/NH"], capture_output=True, text=True, errors="replace").stdout
        return str(pid) in found and "python" in found.lower()
    try:
        os.kill(pid, 0)
        return True
    except OSError:
        return False


def write_lock(mode, **more):
    with open(LOCK, mode, encoding="utf-8") as f:
        json.dump({"owner": OWNER, "port": PORT, "pid": os.getpid(), "started": time.strftime("%Y-%m-%d %H:%M:%S"), **more}, f)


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
            if isinstance(left, int) and alive(left) and answers(f"http://127.0.0.1:{PORT}"):
                say("그때 켜 둔 ComfyUI를 끈다.")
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


def answers(url):
    try:
        with urllib.request.urlopen(url + "/system_stats", timeout=5) as r:
            return r.status == 200
    except OSError:
        return False


def start_comfy():
    home = os.environ.get("COMFY_DIR", "F:/Comfy-Desktop/ComfyUI-Installs/AI용/ComfyUI")
    if not os.path.exists(os.path.join(home, "main.py")):
        stop(f"ComfyUI가 없다: {home} (COMFY_DIR로 알려 준다)")
    if answers(comfy.HOST):
        stop(f"포트 {PORT}를 이미 다른 ComfyUI가 쓰고 있다. 그것을 쓰려면 --comfy {comfy.HOST}")
    models = os.environ.get("COMFY_MODELS")
    if not models:
        folder = os.path.join(os.environ.get("APPDATA", ""), "Comfy Desktop", "instance-model-paths")
        known = os.path.join(folder, "inst-1786870746066.yaml")
        models = known if os.path.exists(known) else next(iter(sorted(glob.glob(os.path.join(folder, "inst-*.yaml")))), "")
    args = [sys.executable, "main.py", "--port", str(PORT), "--listen", "127.0.0.1"]
    if models:
        args += ["--extra-model-paths-config", models]
    for name in ("comfy_out", "comfy_in"):
        os.makedirs(os.path.join(RAW, name), exist_ok=True)
    args += ["--output-directory", os.path.join(RAW, "comfy_out"), "--input-directory", os.path.join(RAW, "comfy_in")]
    log = open(os.path.join(RAW, "comfy.log"), "w", encoding="utf-8")
    process = subprocess.Popen(args, cwd=home, stdout=log, stderr=subprocess.STDOUT, env={**os.environ, "PYTHONIOENCODING": "utf-8"})
    write_lock("w", comfy=process.pid)
    say(f"ComfyUI를 켠다(포트 {PORT}, 기록 {os.path.relpath(log.name, ROOT)})")
    for _ in range(300):
        if answers(comfy.HOST):
            return process
        if process.poll() is not None:
            break
        time.sleep(1)
    stop_comfy(process)
    log.close()
    with open(log.name, encoding="utf-8", errors="replace") as f:
        print("".join(f.readlines()[-20:]))
    stop("ComfyUI가 켜지지 않았다. 위 기록을 결과 보고에 붙인다.")


def kill(pid):
    if os.name == "nt":  # The venv's python.exe starts the real one as its child.
        subprocess.run(["taskkill", "/PID", str(pid), "/T", "/F"], capture_output=True)
    else:
        os.kill(pid, signal.SIGTERM)
    for _ in range(20):
        if not answers(f"http://127.0.0.1:{PORT}"):
            return
        time.sleep(0.5)


def stop_comfy(process):
    if process.poll() is None:
        kill(process.pid)
        try:
            process.wait(30)
        except subprocess.TimeoutExpired:
            process.kill()


# ---- the commands

def is_picture(path):
    try:
        with Image.open(path):
            return True
    except OSError:  # Not there, or only its LFS pointer.
        return False


def draw(book, fig, seed):
    look = int(seed) // 100 % 10 - 1
    prefix = f"{fig['id']}_{seed}"
    raw = os.path.join(RAW, prefix + ".png")
    if not os.path.exists(raw):
        comfy.OUT = RAW
        if "from" in fig:
            graph = comfy.edit(comfy.upload(source(fig)), words(book, fig, look), int(seed))
        else:
            graph = comfy.t2i(words(book, fig, look), int(seed), 1.0, *fig["size"])
        comfy.run(graph, prefix)
    im = Image.open(raw).convert("RGB")
    why = check(im, fig)
    if not why:
        os.makedirs(os.path.join(MADE, fig["id"]), exist_ok=True)
        # 256 colours of its own: a third of the bytes, and no difference to an eye or to the five tones it ends in.
        im.quantize(256, Image.MEDIANCUT, dither=Image.NONE).save(picture(fig, seed), optimize=True)
    return why


def run(book, figs, args):
    ready_git(not args.no_push)
    book = load_edits() if args.command == "edits" else load()  # The pull may have changed the words.
    ids = {f["id"] for f in figs}
    figs = [f for f in book["figures"] if f["id"] in ids]
    os.makedirs(RAW, exist_ok=True)
    todo = [f for f in figs if next_seed(book, f, notes(f))]
    lost = sorted({f["from"] for f in todo if "from" in f and not is_picture(source(f))})
    if lost:
        stop("고른 그림이 없다(git lfs pull이 됐는지 본다): " + ", ".join(lost))
    say(f"형상 {len(figs)}개 가운데 그릴 것 {len(todo)}개")
    process, pushed, started, drawn, failed = None, True, time.time(), 0, 0
    comfy.HOST = args.comfy or f"http://127.0.0.1:{PORT}"
    if todo and not args.comfy:
        take_lock(args.wait)
    try:
        if todo and not args.comfy:
            process = start_comfy()
        for n, fig in enumerate(figs, 1):
            made = notes(fig)
            before = json.dumps(made)
            while True:
                seed = next_seed(book, fig, made)
                if not seed:
                    break
                try:
                    why = draw(book, fig, seed)
                    failed = 0
                except (Exception, SystemExit) as e:  # comfy.run leaves by sys.exit when a graph fails.
                    failed += 1
                    say(f"{fig['id']} {seed}: 만들지 못했다({type(e).__name__}: {e})")
                    if failed >= 3:
                        stop("세 번 이어서 만들지 못했다. figures/raw/comfy.log의 끝을 결과 보고에 붙인다.")
                    continue
                drawn += 1
                made[seed] = {"ok": not why, "why": why}
                keep_notes(fig, made)
            if json.dumps(made) != before or not os.path.exists(os.path.join(MADE, fig["id"], "sheet.jpg")):
                if made:
                    sheet(fig, made)
            pushed = commit(fig, made, not args.no_push) and pushed if made else pushed
            have = len(good(fig, made))
            say(f"[{n}/{len(figs)}] {fig['id']} {fig['name']}: 후보 {have}장" + ("" if have >= book["keep"] else f" (바라던 {book['keep']}장보다 적다)"))
    finally:
        if process:
            stop_comfy(process)
            say("ComfyUI를 껐다")
        if not args.comfy:
            drop_lock()
    if not args.no_push:
        pushed = send()  # Also what an earlier run or a reject left behind.
    say(f"끝: 그린 그림 {drawn}장, {(time.time() - started) / 60:.1f}분" + ("" if pushed else ", 푸시 안 됨"))
    if not pushed:
        sys.exit(1)


def reject(book, args):
    on_branch()
    fig = next((f for f in book["figures"] + load_edits()["figures"] if f["id"] == args.id), None)
    if not fig:
        stop(f"그런 형상이 없다: {args.id}")
    made = notes(fig)
    if args.seed not in made:
        stop(f"{args.id}에 후보 {args.seed}이 없다")
    made[args.seed] = {"ok": False, "why": "눈으로 뺌: " + args.why}
    keep_notes(fig, made)
    if os.path.exists(picture(fig, args.seed)):
        os.remove(picture(fig, args.seed))
    sheet(fig, made)
    commit(fig, made, False)  # Left uncommitted, the next LFS pull would bring the picture back.
    say(f"{args.id} {args.seed}을 뺐다. run을 다시 치면 새 후보로 채운다.")


def status(book, figs):
    for fig in figs:
        made = notes(fig)
        out = Counter(m["why"].split(":")[0] for s, m in made.items() if not m["ok"] and int(s) // 1000 == fig["round"])
        print(f"{fig['id']:18} {fig['job']} {fig['name']}: {len(good(fig, made))}/{book['keep']}장" +
              (f"  뺀 것 {dict(out)}" if out else ""))


def main():
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8", errors="replace")
    parser = argparse.ArgumentParser()
    sub = parser.add_subparsers(dest="command", required=True)
    for name in ("run", "edits"):
        one = sub.add_parser(name)
        one.add_argument("ids", nargs="*")
        one.add_argument("--comfy", default="")
        one.add_argument("--no-push", action="store_true")
        one.add_argument("--wait", type=float, default=720)
    one = sub.add_parser("reject")
    one.add_argument("id")
    one.add_argument("seed")
    one.add_argument("why")
    one = sub.add_parser("status")
    one.add_argument("ids", nargs="*")
    args = parser.parse_args()
    book = load()
    if args.command == "reject":
        return reject(book, args)
    if args.command == "edits":
        book = load_edits()
    unknown = set(args.ids) - {f["id"] for f in book["figures"]}
    if unknown:
        stop("그런 형상이 없다: " + ", ".join(sorted(unknown)))
    figs = [f for f in book["figures"] if not args.ids or f["id"] in args.ids]
    if args.command in ("run", "edits"):
        return run(book, figs, args)
    status(book, figs)
    edits = load_edits()
    if not args.ids:
        status(edits, edits["figures"])


if __name__ == "__main__":
    main()
