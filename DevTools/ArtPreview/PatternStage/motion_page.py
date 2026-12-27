#!/usr/bin/env python3
"""보스 모션 비교 페이지에 올릴 자료를 만든다(Docs/BossMotion.md 5절).

  motion_page.py film <보스 id> --root <작업 폴더> --phase 3 --clips "enter,walk,iai;kaiten,fall" --out <폴더>
      동작을 하나씩 찍는다. 가로는 <폴더>/land, 휴대폰 세로는 <폴더>/port. ;로 나눈 묶음은 나란히 돈다.
      작업 폴더에서 PatternStage를 먼저 빌드해 둔다(-c Release). --frames로 로컬 AI 장을 끼운다.
      정면으로 만든 등장은 --face front로 따로 찍는다. 자르기 전 장(whole/)이 있으면 그것이 나온다.
      높이 나는 동작은 --feet로 몸만 찍는 틀에서 발을 낮춘다(그 틀의 아래에서 몇 점 위에 발이 서는지).
  motion_page.py same <지금 폴더> <코드 폴더>
      두 판의 상태·자리·때린 뒤 첫 그림의 시각이 같은지 본다(같아야 한다).
  motion_page.py movies --now <폴더> --code <폴더> [--ai <폴더>] --out <폴더>
      찍은 것을 페이지에 올릴 크기로 줄인다: <동작>_<now|code|ai>_<body|land|port>.mp4
  motion_page.py doc <보스 id> --notes 메모.json --movies <폴더> --assets 목록.json [목록2.json ...] [--into 받은문서.json] --out <보스 id>.json
      페이지의 문서 하나(motion/<보스 id>)를 만든다. 목록.json은 upload_asset이나 list_assets가 돌려준 [{sha256, url}, ...].
      --into는 페이지에 이미 있는 문서. 이번에 만들지 않은 칸(지금, 코드, 로컬 AI)을 이어받는다.
      메모.json: {"about": "무엇을 어떻게 바꿨나 두세 문장", "clips": [{"id": "walk", "name": "걷기", "was": "전에 어색했던 것", "now": "고친 것", "ai": "로컬 AI 칸의 설명"}, ...],
                  "fight": {"about": "보스전 전체의 설명", "scenes": [{"t": 초, "name": "장면", "note": "무엇으로 채웠나"}, ...]}}  (fight는 있을 때만. 영상은 fight_ai_<body|land|port>.mp4)
"""
import argparse, csv, glob, hashlib, json, os, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

STAGE = "DevTools/ArtPreview/PatternStage/bin/Release/net8.0/Game.Client.dll"
VERSIONS, SCREENS = ("now", "code", "ai"), ("body", "land", "port")


def run(jobs, work, at_once=4):
    with ThreadPoolExecutor(at_once) as pool:
        return list(pool.map(work, jobs))


def film(a):
    out = os.path.abspath(a.out)

    def one(job):
        clips, screen = job
        folder = os.path.join(out, screen)
        os.makedirs(folder, exist_ok=True)
        command = ["dotnet", STAGE, a.boss, "--clip", clips, "--face", a.face, "--fps", str(a.fps), "--phase", str(a.phase), "--out", folder]
        command += ["--portrait"] if screen == "port" else []
        command += ["--feet", str(a.feet)] if a.feet else []
        command += ["--frames", os.path.abspath(a.frames)] if a.frames else []
        done = subprocess.run(command, cwd=a.root, capture_output=True, text=True)
        if done.returncode:
            sys.exit(f"{clips} {screen}: {done.stderr[-800:]}")

    run([(clips, screen) for clips in a.clips.split(";") for screen in ("land", "port")], one)
    print("찍음:", ", ".join(sorted(os.path.basename(p)[5:-4] for p in glob.glob(os.path.join(out, "land", "clip_*.mp4")))))


def shots(path):
    with open(path, encoding="utf-8") as f:
        return list(csv.DictReader(f))


def same(a):
    bad = 0
    for before in sorted(glob.glob(os.path.join(a.now, "land", "clip_*.csv"))):
        name = os.path.basename(before)
        after = os.path.join(a.code, "land", name)
        if name == "clip_fall.csv" or not os.path.exists(after):  # 쓰러짐은 규칙이 끝난 뒤의 그림이다
            continue
        x, y = shots(before), shots(after)
        states = sum(p["state"] != q["state"] for p, q in zip(x, y))
        apart = max((abs(float(p["x"]) - float(q["x"])) + abs(float(p["y"]) - float(q["y"])) for p, q in zip(x, y)), default=0)
        fine = len(x) == len(y) and not states and apart < 0.05
        bad += not fine
        print(f"{name[5:-4]:12} 장 {len(x)}/{len(y)}  상태 다름 {states}  자리 차 {apart:.2f}  {'같음' if fine else '다름!'}")
    sys.exit(1 if bad else 0)


def movies(a):
    os.makedirs(a.out, exist_ok=True)
    jobs = []
    for version in VERSIONS:
        folder = getattr(a, version)
        if not folder:
            continue
        for path in sorted(glob.glob(os.path.join(folder, "land", "clip_*.mp4"))):
            clip = os.path.basename(path)[5:-4]
            jobs += [(os.path.join(folder, "land", f"body_{clip}.mp4"), clip, version, "body", path),
                     (path, clip, version, "land", None), (os.path.join(folder, "port", f"clip_{clip}.mp4"), clip, version, "port", None)]
        whole = [("body", "land/fight_body.mp4"), ("land", "land/fight.mp4"), ("port", "port/fight.mp4")]  # --fight로 찍은 보스전 전체
        jobs += [(os.path.join(folder, f), "fight", version, screen, None) for screen, f in whole if os.path.exists(os.path.join(folder, f))]

    def long(path):
        return float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path], capture_output=True, text=True).stdout or 0)

    def one(job):
        path, clip, version, screen, whole = job
        look = "null" if screen == "body" or clip == "fight" else "scale=iw*2/3:ih*2/3:flags=neighbor"
        if whole and long(whole) - long(path) > 0.1:  # 몸이 먼저 사라진 뒤에는 빈 화면
            look = f"tpad=stop_mode=add:stop_duration={long(whole) - long(path):.2f}:color=0x5f626e"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-threads", "2", "-i", path, "-an", "-vf", look + ",format=yuv420p", "-c:v", "libx264", "-preset", "slow",
                        "-crf", "22" if screen == "body" else str(a.crf), "-g", "25", "-movflags", "+faststart", os.path.join(a.out, f"{clip}_{version}_{screen}.mp4")], check=True)

    run(jobs, one)
    sizes = [os.path.getsize(p) for p in glob.glob(os.path.join(a.out, "*.mp4"))]
    print(f"{len(sizes)}개, {sum(sizes) / 1048576:.1f}MB, 가장 큰 것 {max(sizes) / 1048576:.2f}MB")


def doc(a):
    urls = {}
    for name in a.assets:
        listed = json.load(open(name, encoding="utf-8"))
        urls.update({x["sha256"]: x["url"] for x in (listed if isinstance(listed, list) else listed["assets"])})
    notes = json.load(open(a.notes, encoding="utf-8"))
    old = json.loads(open(a.into, encoding="utf-8").readline()) if a.into else {}
    page = old.get("data", old)
    old = {c["id"]: c for c in page.get("clips", [])}
    clips, missing = [], []
    for note in notes["clips"]:
        clip = {k: note[k] for k in ("id", "name", "was", "now", "ai") if k in note}
        clip["film"] = dict(old.get(note["id"], {}).get("film", {}))
        for version in VERSIONS:
            made = {}
            for screen in SCREENS:
                path = os.path.join(a.movies, f"{note['id']}_{version}_{screen}.mp4")
                if os.path.exists(path):
                    url = urls.get(hashlib.sha256(open(path, "rb").read()).hexdigest())
                    made[screen] = url
                    missing += [] if url else [os.path.basename(path)]
            if made:
                clip["film"][version] = made
        clips.append(clip)
    fight = notes.get("fight")  # 보스전 전체: {"about", "scenes": [{"t": 초, "name", "note"}]}
    if fight:
        fight["film"] = {}
        for screen in SCREENS:
            path = os.path.join(a.movies, f"fight_ai_{screen}.mp4")
            if os.path.exists(path):
                fight["film"][screen] = urls.get(hashlib.sha256(open(path, "rb").read()).hexdigest())
                missing += [] if fight["film"][screen] else [os.path.basename(path)]
        page["fight"] = fight
    if missing:
        sys.exit("올라가지 않은 영상: " + ", ".join(missing))
    kept = {k: page[k] for k in page if k not in ("status", "about", "clips")}  # 고른 시안 그림 따위
    json.dump({"status": "ready", "about": notes.get("about", ""), "clips": clips, **kept}, open(a.out, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"{a.boss}: 동작 {len(clips)}개, 칸 {sum(len(c['film']) for c in clips)}개")


p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
s = p.add_subparsers(dest="do", required=True)
q = s.add_parser("film"); q.add_argument("boss"); q.add_argument("--root", default="."); q.add_argument("--phase", type=int, default=1); q.add_argument("--clips", required=True)
q.add_argument("--face", default="side"); q.add_argument("--feet", type=int); q.add_argument("--fps", type=int, default=50); q.add_argument("--frames"); q.add_argument("--out", required=True)
q = s.add_parser("same"); q.add_argument("now"); q.add_argument("code")
q = s.add_parser("movies"); [q.add_argument("--" + v) for v in VERSIONS]; q.add_argument("--crf", type=int, default=29); q.add_argument("--out", required=True)
q = s.add_parser("doc"); q.add_argument("boss"); q.add_argument("--notes", required=True); q.add_argument("--movies", required=True); q.add_argument("--assets", nargs="+", required=True)
q.add_argument("--into"); q.add_argument("--out", required=True)
a = p.parse_args()
{"film": film, "same": same, "movies": movies, "doc": doc}[a.do](a)
