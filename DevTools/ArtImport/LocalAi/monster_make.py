# One big monster from its layout (monsters/<id>.json) to the game (2026-11-29, Docs/NpcArtDrafts.md): the picked
# draft and its turned back view -> monster_sprite.py at the old picture's size with the layout's "sprite" settings ->
# monster_rows.py -> Assets/_Project/Scripts/Client/Art/MonsterPictureArt.<Class>.cs, and <work>/parts.png to check.
#   python -I monster_make.py <id> <work dir holding side.png and back.png>
import json, os, subprocess, sys

here = os.path.dirname(os.path.abspath(__file__))
root = os.path.abspath(os.path.join(here, "..", "..", ".."))
mid, work = sys.argv[1], sys.argv[2]
lay = json.load(open(os.path.join(here, "monsters", mid + ".json"), encoding="utf-8"))
sp = lay.get("sprite", {})
env = dict(os.environ)
for key in ("tall", "holes", "shadow", "keep"):
    if key in sp:
        env[key.upper()] = str(sp[key])
w, h = lay["size"]
subprocess.run([sys.executable, "-I", os.path.join(here, "monster_sprite.py"), str(w), str(h), str(sp.get("colors", 24)),
                os.path.join(work, "px"), os.path.join(work, "side.png"), os.path.join(work, "back.png")], env=env, check=True)
out = os.path.join(root, "Assets", "_Project", "Scripts", "Client", "Art", f"MonsterPictureArt.{lay['class']}.cs")
subprocess.run([sys.executable, "-I", os.path.join(here, "monster_rows.py"), os.path.join(here, "monsters", mid + ".json"),
                os.path.join(work, "px"), out, os.path.join(work, "parts.png")], check=True)
# No more than the art lint's 16 colours a picture (monster_palette.py).
subprocess.run([sys.executable, "-I", os.path.join(here, "monster_palette.py"), "16", out], check=True)
