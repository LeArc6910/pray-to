#!/usr/bin/env python3
"""The compare page's films of one class (Docs/PlayerMotion.md 9): SkillStage's clips joined into one film a view, and the
page's document about the class.

  reel.py join <class> <version> <folder of clips> <out folder>
      <class>_<version>_w.mp4 (landscape), _p.mp4 (portrait) and <class>_<version>.json (where each skill starts and ends)
  reel.py doc <class> <out folder> <document.json> [--into old.json] [--status ready] [--summary "..."] [--notes notes.json]
              [--lacking lacking.json] [--url code_w=/_blob/... --url code_p=/_blob/...]

version is now (the game as it is), code (the new motion) or ai (the local video model's). notes and lacking are
{"<skill>": "one sentence"}. Without --into the document starts empty, so pass the one the page has when it has one.
"""
import argparse, json, os, subprocess, sys, tempfile


def seconds(path):
    out = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v", "-show_entries", "stream=duration", "-of", "csv=p=0", path],
                         check=True, capture_output=True, text=True).stdout
    return float(out.strip().strip(","))


def join(of, version, clips, out):
    os.makedirs(out, exist_ok=True)
    names = sorted(n[:-4] for n in os.listdir(clips) if n.endswith(".mp4") and not n.endswith("_portrait.mp4"))
    cuts = {name: {} for name in names}
    for view, tail in (("w", ""), ("p", "_portrait")):
        at = 0.0
        with tempfile.NamedTemporaryFile("w", suffix=".txt", delete=False) as f:
            for name in names:
                path = os.path.abspath(os.path.join(clips, name + tail + ".mp4"))
                length = seconds(path)
                f.write(f"file '{path}'\n")
                cuts[name][view] = [round(at, 3), round(at + length, 3)]
                at += length
        film = os.path.join(out, f"{of}_{version}_{view}.mp4")
        # Every clip starts on a key frame, so they join as they are and the page can jump to any of them.
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", f.name, "-c", "copy", "-movflags", "+faststart", film], check=True)
        os.unlink(f.name)
        if abs(seconds(film) - at) > 0.2:
            sys.exit(f"{film}: {seconds(film):.2f}s, but the clips are {at:.2f}s")
        print(film, f"{len(names)} clips, {at:.1f}s, {os.path.getsize(film) / 1e6:.1f}MB")
    json.dump(cuts, open(os.path.join(out, f"{of}_{version}.json"), "w"))


def doc(a):
    d = json.load(open(a.into, encoding="utf-8")) if a.into else {}
    for key in ("reels", "cuts", "notes", "lacking"):
        d.setdefault(key, {})
    d["status"] = a.status or d.get("status", "now")
    if a.summary:
        d["summary"] = a.summary
    for pair in a.url:
        name, url = pair.split("=", 1)
        version, view = name.split("_")
        d["reels"].setdefault(version, {})[view] = url
        d["cuts"][version] = json.load(open(os.path.join(a.out, f"{a.of}_{version}.json")))
    for key in ("notes", "lacking"):
        if getattr(a, key):
            d[key].update(json.load(open(getattr(a, key), encoding="utf-8")))
    for version, films in d["reels"].items():
        if set(films) != {"w", "p"}:
            sys.exit(f"{version}: both views are needed, there is only {list(films)}")
    if d["status"] == "ready" and "code" not in d["reels"]:
        sys.exit("ready, but there is no code film")
    json.dump(d, open(a.file, "w", encoding="utf-8"), ensure_ascii=False)


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    sub = p.add_subparsers(dest="what", required=True)
    j = sub.add_parser("join")
    for n in ("of", "version", "clips", "out"):
        j.add_argument(n)
    q = sub.add_parser("doc")
    for n in ("of", "out", "file"):
        q.add_argument(n)
    for n in ("--into", "--status", "--summary", "--notes", "--lacking"):
        q.add_argument(n)
    q.add_argument("--url", action="append", default=[])
    a = p.parse_args()
    join(a.of, a.version, a.clips, a.out) if a.what == "join" else doc(a)
