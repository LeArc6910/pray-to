# Gather the picked faces (drafts_2026-12-29/picks.json: "base" is out/x_base, a seed is out/x_raw, "first" the earlier
# picture in out/an_faces that stays) into out/x_faces and clean the lines unline.json lists for them.
#   python -I assemble.py [id,id ...]
import importlib.util, json, os, shutil, sys

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("unline", os.path.join(HERE, "unline.py"))
unline = importlib.util.module_from_spec(spec)
spec.loader.exec_module(unline)


def main():
    os.chdir(HERE)
    picks = json.load(open("drafts_2026-12-29/picks.json", encoding="utf-8"))
    boxes = json.load(open("drafts_2026-12-29/unline.json", encoding="utf-8"))
    os.makedirs("out/x_faces", exist_ok=True)
    for pid in sys.argv[1].split(",") if len(sys.argv) > 1 else picks:
        for face, seed in picks[pid].items():
            src = {"base": f"out/x_base/{pid}_neutral.png", "first": f"out/an_faces/{pid}_{face}.png"}.get(seed, f"out/x_raw/{pid}_{face}_{seed}.png")
            dst = f"out/x_faces/{pid}_{face}.png"
            if f"{pid}_{face}" in boxes and seed != "first":
                unline.write(dst, unline.clean(unline.read(src), boxes[f"{pid}_{face}"]))
            else:
                shutil.copyfile(src, dst)
        print(pid, len(picks[pid]))


if __name__ == "__main__":
    main()
