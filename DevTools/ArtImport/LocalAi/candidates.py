# Ten candidates for each talk portrait the owner marked as awkward on the review page (review/portrait_review.py,
# Docs/NpcPortraits.md): the same face from the same neutral picture through ten wordings of its expression
# (drafts_2026-11-29/v_<face>.txt) plus what to keep on that person (k_<id>.txt), cut to the game's size beside
# the current one. A marked neutral face gets ten new Anima pictures instead (seeds 11-20), which would mean
# redoing that person's other faces from the one chosen.
#   python -I candidates.py make      (needs ComfyUI on COMFY, the GPU lock taken)
#   python -I candidates.py cut       (out/cand_raw -> out/cand/<id>_<face>/NN.png, what the page shows)
import json, os, subprocess, sys
import importlib.util

HERE = os.path.dirname(os.path.abspath(__file__))
D = os.path.join(HERE, "drafts_2026-11-29")
OUT = os.path.join(HERE, "out")
RAW, CAND, FACES = os.path.join(OUT, "cand_raw"), os.path.join(OUT, "cand"), os.path.join(OUT, "an_faces")
spec = importlib.util.spec_from_file_location("portrait", os.path.join(HERE, "portrait.py"))
P = importlib.util.module_from_spec(spec)
spec.loader.exec_module(P)
KEEP = ("Keep everything else exactly the same: the same person, face shape, hair, clothes, pose, hands, art style, "
        "line art, colors, framing and the plain flat light grey background. Change only the face.")
PEOPLE = sorted((f[:-len("_neutral.png")] for f in os.listdir(FACES) if f.endswith("_neutral.png")), key=len, reverse=True)


def split(key):
    for pid in PEOPLE:
        if key.startswith(pid + "_"):
            return pid, key[len(pid) + 1:]
    raise ValueError(key)


def picks():
    return json.load(open(os.path.join(OUT, "review", "picks.json"), encoding="utf-8"))


def make():
    os.makedirs(RAW, exist_ok=True)
    for key in picks():
        pid, face = split(key)
        if face == "neutral":
            for n, seed in enumerate(range(11, 21), 1):
                dst = os.path.join(RAW, f"{key}_{n:02d}.png")
                if not os.path.exists(dst):
                    subprocess.run([sys.executable, "-I", "comfy.py", "anima", f"cand_raw/{key}_t", os.path.join(D, f"p_{pid}.txt"), str(seed)],
                                   cwd=HERE, env=dict(os.environ, MODEL="anima-aesthetic-v1.1.safetensors"), check=True)
                    os.replace(os.path.join(RAW, f"{key}_t_{seed}.png"), dst)
            continue
        lines = [l.strip() for l in open(os.path.join(D, f"v_{face}.txt"), encoding="utf-8") if l.strip()]
        k = os.path.join(D, f"k_{pid}.txt")
        extra = (" " + open(k, encoding="utf-8").read().strip()) if os.path.exists(k) else ""
        for n, line in enumerate(lines[:10], 1):
            if os.path.exists(os.path.join(RAW, f"{key}_{n:02d}.png")):
                continue
            subprocess.run([sys.executable, "-I", "comfy.py", "edit", os.path.join(FACES, f"{pid}_neutral.png"), f"cand_raw/{key}_{n:02d}",
                            str(100 + n), f"{line} {KEEP}{extra}"], cwd=HERE, check=True)


def cut():
    crops = os.path.join(D, "portrait_crops.json")
    if os.path.exists(crops):
        P.CROPS.update(json.load(open(crops, encoding="utf-8")))
    from PIL import Image
    for key in picks():
        pid, face = split(key)
        plain = P.load(os.path.join(FACES, f"{pid}_neutral.png"))
        _, mask = P.cut(plain)
        box = P.box_of(mask, pid)
        folder = os.path.join(CAND, key)
        os.makedirs(folder, exist_ok=True)
        for n in range(1, 11):
            src = os.path.join(RAW, f"{key}_{n:02d}.png")
            if not os.path.exists(src):
                continue
            arr = P.load(src)
            if face != "neutral":
                arr = P.only_the_face(arr, plain, mask)
                im, _ = P.cut(arr)
                b = box
            else:
                im, m = P.cut(arr)
                b = P.box_of(m, pid)
            im.crop(b).convert("RGBa").resize((P.W, P.H), Image.LANCZOS).convert("RGBA").save(os.path.join(folder, f"{n:02d}.png"))
        print(key, len(os.listdir(folder)))


if __name__ == "__main__":
    {"make": make, "cut": cut}[sys.argv[1]]()
