# A local page to pick the talk portraits that look wrong and then one of their candidates (Docs/NpcPortraits.md).
# Shows out/final/<id>_<face>.png (what the game has), saves picks to out/review/picks.json; candidates for a pick,
# when made, are out/cand/<id>_<face>/*.png and the chosen one is saved to out/review/choices.json.
#   python -I portrait_review.py [port]        (default 8767; open http://127.0.0.1:8767)
import json, os, sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import unquote, urlparse

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(HERE), "out")
FINAL, CAND, SAVE = os.path.join(OUT, "final"), os.path.join(OUT, "cand"), os.path.join(OUT, "review")
if not os.path.isdir(FINAL):   # a fresh clone: what the game has, from the repository
    FINAL = os.path.normpath(os.path.join(HERE, "../../../../Assets/_Project/Resources/Portraits"))
os.makedirs(SAVE, exist_ok=True)

PEOPLE = [("chief", "촌장 바르도", "#8A6A4A"), ("mina", "피난민 아이 미나", "#C85A6A"), ("blacksmith", "대장장이", "#C86A3A"),
          ("merchant", "상인 도라", "#9A5AC8"), ("queen", "여왕 세라핀", "#E8C860"), ("hero", "용사 카일", "#4A7AD8"),
          ("demon_elder", "마족 장로 우르", "#6A3A8A"), ("wanderer", "떠돌이 상인 모아", "#2EA89A"), ("captain", "근위대장 레온", "#5A7AB8"),
          ("lu", "소녀 루", "#B84AC8"), ("demon_watch", "마족 파수꾼 가르", "#8A3A3A"), ("harbor_master", "항구지기 마렌", "#3A7AA8"),
          ("fisher_ida", "어부 이다", "#5AA88A"), ("foreman", "광부 반장 도르", "#A8743A"), ("miner", "광부 브렌", "#7A6A5A"),
          ("temple_keeper", "신전지기 에일라", "#8A9AC8"), ("fisher", "어부 하루", "#3E8CC8"), ("alchemist", "연금술사 유리", "#9A5CD8"),
          ("royal_trader", "왕실 상인 엘라", "#E8B848"), ("demon_trader", "마족 상인 크루그", "#7A3A9A"), ("ore_trader", "광석상 마그", "#B8743A")]
FACES = [("neutral", "기본"), ("happy", "웃음"), ("surprised", "놀람"), ("angry", "분노"), ("sad", "슬픔"), ("thinking", "생각")]


def load(name):
    path = os.path.join(SAVE, name)
    return json.load(open(path, encoding="utf-8")) if os.path.exists(path) else {}


def state():
    cands = {}
    if os.path.isdir(CAND):
        for key in sorted(os.listdir(CAND)):
            folder = os.path.join(CAND, key)
            if os.path.isdir(folder):
                cands[key] = sorted(f for f in os.listdir(folder) if f.endswith(".png"))
    return {"people": [{"id": i, "name": n, "color": c} for i, n, c in PEOPLE], "faces": [{"id": f, "name": n} for f, n in FACES],
            "picks": load("picks.json"), "choices": load("choices.json"), "candidates": cands}


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def send(self, code, body, kind):
        self.send_response(code)
        self.send_header("Content-Type", kind)
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        path = unquote(urlparse(self.path).path)
        if path in ("/", "/index.html"):
            return self.send(200, open(os.path.join(HERE, "portrait_review.html"), "rb").read(), "text/html; charset=utf-8")
        if path == "/api/state":
            return self.send(200, json.dumps(state(), ensure_ascii=False).encode(), "application/json; charset=utf-8")
        for prefix, root in (("/final/", FINAL), ("/cand/", CAND)):
            if path.startswith(prefix):
                file = os.path.normpath(os.path.join(root, path[len(prefix):]))
                if file.startswith(root) and file.endswith(".png") and os.path.isfile(file):
                    return self.send(200, open(file, "rb").read(), "image/png")
        self.send(404, b"not found", "text/plain")

    def do_POST(self):
        path = urlparse(self.path).path
        names = {"/api/picks": "picks.json", "/api/choices": "choices.json"}
        if path not in names:
            return self.send(404, b"not found", "text/plain")
        data = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0))) or b"{}")
        json.dump(data, open(os.path.join(SAVE, names[path]), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        self.send(200, b'{"ok":true}', "application/json")


if __name__ == "__main__":
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 8767
    print(f"http://127.0.0.1:{port}", flush=True)
    ThreadingHTTPServer(("127.0.0.1", port), Handler).serve_forever()
