# The calmer, more varied faces of the talk portraits (Docs/NpcPortraits.md): every face people.json gives a person
# ("all", then their own; "-face" leaves one of "all" out),
# from their neutral picture, worded by x_<face>.txt + how strongly this person
# shows feelings (level_*.txt) + keep.txt + what to keep on them (drafts_2026-11-29/k_<id>.txt).
# The first pictures (out/an_faces/<id>_neutral.png) mostly smile, and every face drawn from a smile came out as someone a
# little different. So the neutral face is made first, one is picked into out/x_base/<id>_neutral.png, and all the other
# faces are drawn from that one.
#   python -I faces.py 5,6 [id,id ...] [face,face ...]     -> out/x_raw/<id>_<face>_<seed>.png (made ones are skipped)
import importlib.util, json, os, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
D = os.path.join(HERE, "drafts_2026-12-29")
spec = importlib.util.spec_from_file_location("comfy", os.path.join(HERE, "comfy.py"))
comfy = importlib.util.module_from_spec(spec)
spec.loader.exec_module(comfy)


def text(path):
    return open(path, encoding="utf-8").read().strip() if os.path.exists(path) else ""


def words(pid, face, level):
    return " ".join(t for t in (text(os.path.join(D, f"x_{face}.txt")), text(os.path.join(D, f"level_{level}.txt")),
                                text(os.path.join(D, "keep.txt")), text(os.path.join(HERE, "drafts_2026-11-29", f"k_{pid}.txt"))) if t)


def main():
    people = json.load(open(os.path.join(D, "people.json"), encoding="utf-8"))
    every = people.pop("all")
    seeds = [int(s) for s in sys.argv[1].split(",")]
    who = sys.argv[2].split(",") if len(sys.argv) > 2 else list(people)
    only = sys.argv[3].split(",") if len(sys.argv) > 3 else None
    os.makedirs(os.path.join(HERE, "out", "x_raw"), exist_ok=True)
    for pid in who:
        level, own = people[pid][0], people[pid][1:]
        first = os.path.join(HERE, "out", "an_faces", f"{pid}_neutral.png")
        base = os.path.join(HERE, "out", "x_base", f"{pid}_neutral.png")
        for face in only or [f for f in every if "-" + f not in own] + [f for f in own if f[0] != "-"]:
            for seed in seeds:
                if os.path.exists(os.path.join(HERE, "out", "x_raw", f"{pid}_{face}_{seed}.png")):
                    continue
                t = time.time()
                name = comfy.upload(base if face != "neutral" and os.path.exists(base) else first)
                comfy.run(comfy.edit(name, words(pid, face, level), seed), f"x_raw/{pid}_{face}_{seed}")
                print(pid, face, seed, f"{time.time() - t:.0f}s", flush=True)


if __name__ == "__main__":
    main()
