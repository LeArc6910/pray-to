#!/usr/bin/env python3
"""비교 페이지에 올릴 보스 하나의 자료를 만든다(Docs/BossRemake.md 5절).

  compare.py movies <gif 폴더> <mp4 폴더> [--small]
      PatternStage가 --wide나 --portrait로 찍은 gif를 두 배 크기의 mp4로 바꾼다. ffmpeg가 있어야 한다.
      --small은 페이지에 남은 용량이 적을 때: 눈에 띄는 차이 없이 크기가 3분의 2쯤으로 준다(오래 걸린다).

  compare.py doc <보스 id> --notes 메모.json --before 전.md [--after 후.md]
                 --before-movies 폴더 [--after-movies 폴더] --assets 목록.json [목록2.json ...] --out <보스 id>.json
      판정(CoreSandbox --patterns <보스> 1 --md)과 올린 그림의 주소를 합쳐 페이지의 문서 하나를 만든다.
      그림의 주소는 sha256으로 짝을 짓는다: 목록.json은 페이지에 올라간 그림 목록([{sha256, url}, ...]).
  compare.py doc <보스 id> --into 받은문서.json --notes 메모.json --after 후.md --after-movies 폴더 --assets 목록.json --out <보스 id>.json
      페이지에 이미 있는 문서에서 "전"은 그대로 두고 "후"와 메모만 채운다(새 그림만 뽑고 올리면 된다).
      받은문서.json은 페이지에서 받은 그대로(한 줄에 문서 하나, {"id", "data", …})이거나 data만 한 줄로 적은 것.
  compare.py version <보스 id> --notes 메모.json --table 판정.md --movies 폴더 --assets 목록.json --out <보스 id>.json
                     [--root 가지폴더] [--also 짝보스id] [--into 받은문서.json] [--phone-movies 폴더]
      개성 비교 페이지(Docs/BossPersonality.md 4절)의 문서 하나, 곧 한 보스의 한 판을 만든다.
      --root는 그 판의 시트가 있는 작업 폴더(가지), --also는 함께 싸우는 짝(쌍둥이). --into를 주면 개성표(identity)를 이어받는다.
      --phone-movies는 휴대폰 세로로 찍은 영상(이름은 공격 id). 있는 공격만 PC 영상 옆에 나란히 보인다(새 보스의 필살기).
      공격이 아닌 영상(거신의 바늘 등)은 메모의 "attacks"에 "name"을 적으면 함께 들어간다.
      메모.json: {"status": "ready"|"doing", "device": {"name", "text"}, "bots": "…", "attacks": {"<공격 id>": {"what", "how"}}}
"""
import argparse, csv, hashlib, json, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
SHEETS = os.path.join(ROOT, "Assets", "_Project", "Data", "Bosses")


def sheet(name, folder=SHEETS):
    with open(os.path.join(folder, name), encoding="utf-8-sig") as f:
        return list(csv.DictReader(l for l in f if l.strip() and not l.startswith("#")))


def movies(source, target, small=False):
    os.makedirs(target, exist_ok=True)
    names = sorted(n[:-4] for n in os.listdir(source) if n.endswith(".gif"))

    def one(name):
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-threads", "1", "-i", os.path.join(source, name + ".gif"), "-an",
                        "-vf", "scale=iw*2:ih*2:flags=neighbor,format=yuv420p", "-c:v", "libx264", "-crf", "30" if small else "27",
                        "-preset", "veryslow" if small else "slow", "-g", "60" if small else "20", "-movflags", "+faststart", os.path.join(target, name + ".mp4")], check=True)
        return os.path.getsize(os.path.join(target, name + ".mp4"))

    with ThreadPoolExecutor(3) as pool:
        sizes = list(pool.map(one, names))
    print(f"{target}: {len(names)}개, {sum(sizes) / 1e6:.1f}MB")


def judged(path):
    """The table and the two lines under it."""
    text = open(path, encoding="utf-8").read()
    rows = {}
    for line in text.splitlines():
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        if len(cells) != 8 or not cells[1].isdigit():
            continue
        name, phase, wide, moves, speed, beats, points, verdict = cells
        if wide == "때리지 않음":
            rows.setdefault(name.replace("(필)", ""), []).append({"phase": int(phase), "none": True})
            continue
        area, moment, _ = [c.strip() for c in wide.split("·")]
        steps, walk, roll, answer = [c.strip() for c in moves.split("·")]
        rows.setdefault(name.replace("(필)", ""), []).append({
            "phase": int(phase), "area": int(area.rstrip("%")), "moment": int(moment.rstrip("%")), "steps": int(steps), "walk": walk,
            "roll": roll, "answer": answer, "tell": speed.split("·")[0].strip(), "slack": speed.split("·")[1].strip(),
            "beats": int(beats.split("·")[0]), "points": points, "score": int(points.split("=")[1]), "verdict": verdict})
    verdicts = re.search(r"평타 (\d+)/(\d+)/(\d+) · 필살기 (\d+)/(\d+)/(\d+)", text)
    means = re.search(r"평타 \d+: 넓이 (\d+)% · 한순간 (\d+)% · 박자 ([\d.]+) · 생각 없이 (\d+)개 \| 필살기 \d+: 넓이 (\d+)% · 박자 ([\d.]+) · 생각 없이 (\d+)개", text)
    v, m = [int(x) for x in verdicts.groups()], [float(x) for x in means.groups()]
    return rows, {"blows": v[:3], "finishers": v[3:], "area": m[0], "moment": m[1], "beats": m[2], "mindless": m[3],
                  "finisherArea": m[4], "finisherBeats": m[5], "finisherMindless": m[6]}


def doc(a):
    boss = next(b for b in sheet("bosses.csv") if b["id"] == a.boss)
    notes = json.load(open(a.notes, encoding="utf-8"))
    urls = {}
    for path in a.assets or []:
        for item in json.load(open(path, encoding="utf-8")):
            urls[item["sha256"]] = item["url"]
    # What the page hands back is one document a line; only this boss's is wanted.
    old = None
    if a.into:
        lines = [json.loads(line) for line in open(a.into, encoding="utf-8") if line.strip()]
        old = next(line for line in lines if line.get("id", a.boss) == a.boss)
    if old and isinstance(old.get("data"), dict):
        old = old["data"]
    kept = {x["id"]: x for x in old["attacks"]} if old else {}
    sides = {}
    for side, table, folder in (("before", a.before, a.before_movies), ("after", a.after, a.after_movies)):
        if table:
            sides[side] = (*judged(table), folder)
    tables = "".join(open(t, encoding="utf-8").read() for t in (a.before, a.after) if t)
    missing, attacks = [], []
    for row in sheet("boss_attacks.csv"):
        if row["boss"] != a.boss:
            continue
        note = notes.get("attacks", {}).get(row["id"], {})
        attack = {"id": row["id"], "name": row["name"], "what": note.get("what", ""), "how": note.get("how", "")}
        if row["id"] in kept:
            attack["before"] = kept[row["id"]]["before"]
        for side, (rows, _, folder) in sides.items():
            film = os.path.join(folder, row["id"] + ".mp4") if folder else None
            url = None
            if film and os.path.exists(film):
                url = urls.get(hashlib.sha256(open(film, "rb").read()).hexdigest())
                if url is None:
                    missing.append(film)
            attack[side] = {"film": url, "rows": rows.get(row["name"], [])}
        attack["finisher"] = f"{row['name']}(필)" in tables or kept.get(row["id"], {}).get("finisher", False)
        attacks.append(attack)
    out = {"name": boss["name"], "status": notes.get("status", "doing"), "device": notes["device"], "bots": notes.get("bots", ""), "attacks": attacks}
    if old:
        out["before"] = old["before"]
    for side, (_, total, _) in sides.items():
        out[side] = total
    json.dump(out, open(a.out, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print(f"{a.out}: 공격 {len(attacks)}, {os.path.getsize(a.out)}바이트")
    if missing:
        print("올라가지 않은 그림: " + ", ".join(missing))
        return 1
    return 0


def version(a):
    folder = os.path.join(a.root or ROOT, "Assets", "_Project", "Data", "Bosses")
    notes = json.load(open(a.notes, encoding="utf-8")) if a.notes else {}
    said = notes.get("attacks", {})
    urls = {item["sha256"]: item["url"] for path in a.assets or [] for item in json.load(open(path, encoding="utf-8"))}
    rows, totals = judged(a.table)
    text = open(a.table, encoding="utf-8").read()
    finishers = {name for name in rows if f"{name}(필)" in text}
    films = {n[:-4] for n in os.listdir(a.movies) if n.endswith(".mp4")}
    listed, seen = [], set()
    for boss in [a.boss] + ([a.also] if a.also else []):
        for row in sheet("boss_attacks.csv", folder):
            if row["boss"] == boss and row["id"] not in seen:
                seen.add(row["id"])
                listed.append((row["id"], row["name"]))
    listed += [(k, v["name"]) for k, v in said.items() if k not in seen and v.get("name")]
    phones = {n[:-4] for n in os.listdir(a.phone_movies) if n.endswith(".mp4")} if a.phone_movies else set()
    missing, attacks = [], []

    def address(film):
        url = urls.get(hashlib.sha256(open(film, "rb").read()).hexdigest())
        if url is None:
            missing.append(film)
        return url

    for key, name in listed:
        note = said.get(key, {})
        url = address(os.path.join(a.movies, key + ".mp4")) if key in films else None
        attacks.append({"id": key, "name": name, "finisher": name in finishers, "what": note.get("what", ""), "how": note.get("how", ""),
                        "film": url, "rows": rows.get(name, [])})
        if key in phones:
            attacks[-1]["phone"] = address(os.path.join(a.phone_movies, key + ".mp4"))
    out = {"name": notes.get("name") or next(b["name"] for b in sheet("bosses.csv", folder) if b["id"] == a.boss),
           "status": notes.get("status", "ready"), "bots": notes.get("bots", ""), "totals": totals, "attacks": attacks}
    if notes.get("device"):
        out["device"] = notes["device"]
    old = None
    if a.into:
        lines = [json.loads(line) for line in open(a.into, encoding="utf-8") if line.strip()]
        old = next((line.get("data", line) for line in lines if line.get("id", a.boss) == a.boss), None)
    if notes.get("identity") or (old and old.get("identity")):
        out["identity"] = notes.get("identity") or old["identity"]
    json.dump(out, open(a.out, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    print(f"{a.out}: 공격 {len(attacks)}, {os.path.getsize(a.out)}바이트")
    unused = (films | phones) - {k for k, _ in listed}
    if unused:
        print("어느 공격에도 붙지 않은 영상: " + ", ".join(sorted(unused)))
    if missing:
        print("올라가지 않은 그림: " + ", ".join(missing))
    silent = [name for key, name in listed if key not in films]
    if silent:
        print("영상이 없는 공격: " + ", ".join(silent))
    return 1 if missing or unused else 0


if __name__ == "__main__":
    if len(sys.argv) in (4, 5) and sys.argv[1] == "movies" and sys.argv[4:] in ([], ["--small"]):
        movies(sys.argv[2], sys.argv[3], bool(sys.argv[4:]))
    elif len(sys.argv) > 2 and sys.argv[1] == "doc":
        p = argparse.ArgumentParser()
        p.add_argument("boss")
        for name in ("--notes", "--out"):
            p.add_argument(name, required=True)
        for name in ("--into", "--before", "--after", "--before-movies", "--after-movies"):
            p.add_argument(name)
        p.add_argument("--assets", nargs="*")
        a = p.parse_args(sys.argv[2:])
        if not a.before and not a.into:
            p.error("--before나 --into 가운데 하나는 있어야 한다")
        sys.exit(doc(a))
    elif len(sys.argv) > 2 and sys.argv[1] == "version":
        p = argparse.ArgumentParser()
        p.add_argument("boss")
        for name in ("--table", "--movies", "--out"):
            p.add_argument(name, required=True)
        for name in ("--notes", "--root", "--also", "--into", "--phone-movies"):
            p.add_argument(name)
        p.add_argument("--assets", nargs="*")
        sys.exit(version(p.parse_args(sys.argv[2:])))
    else:
        print(__doc__)
        sys.exit(1)
