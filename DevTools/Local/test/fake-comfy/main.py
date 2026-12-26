# Stands in for ComfyUI: answers the few calls comfy.py makes and draws a plain figure on the background the words ask
# for. A seed ending in 2 draws one cut by the picture's side, one ending in 3 a background of no single colour.
import io, json, sys, urllib.parse
from http.server import BaseHTTPRequestHandler, HTTPServer

import numpy as np
from PIL import Image, ImageDraw

jobs, uploads = {}, []


def draw(words, seed, w, h):
    im = Image.new("RGB", (w, h), (10, 240, 20) if "bright green" in words else (240, 10, 235))
    d = ImageDraw.Draw(im)
    left = 0 if seed % 10 == 2 else w // 5
    d.ellipse((left, h // 6, w * 4 // 5, h * 5 // 6), fill=(90, 80, 160 + seed % 90), outline=(20, 20, 30), width=12)
    if seed % 10 == 3:
        im = Image.fromarray(np.random.default_rng(seed).integers(0, 255, (h, w, 3), dtype=np.uint8))
    out = io.BytesIO()
    im.save(out, "PNG")
    return out.getvalue()


class Handler(BaseHTTPRequestHandler):
    def reply(self, body, kind="application/json"):
        self.send_response(200)
        self.send_header("Content-Type", kind)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        body = self.rfile.read(int(self.headers["Content-Length"]))
        if self.path == "/upload/image":  # The picture an edit starts from.
            uploads.append(Image.open(io.BytesIO(body[body.index(b"\x89PNG"):])).convert("RGB"))
            return self.reply(b'{"name": "from.png"}')
        graph = json.loads(body)["prompt"]
        if "15" in graph:  # Qwen-Image-Edit: the same background and size, the figure turned over.
            seed, out = graph["15"]["inputs"]["seed"], io.BytesIO()
            uploads[-1].transpose(Image.FLIP_LEFT_RIGHT).save(out, "PNG")
            jobs[str(seed)] = out.getvalue()
            return self.reply(json.dumps({"prompt_id": str(seed)}).encode())
        size = graph["8"]["inputs"]
        seed = graph["9"]["inputs"]["seed"]
        jobs[str(seed)] = draw(graph["6"]["inputs"]["text"], seed, size["width"], size["height"])
        self.reply(json.dumps({"prompt_id": str(seed)}).encode())

    def do_GET(self):
        url = urllib.parse.urlparse(self.path)
        if url.path.startswith("/history/"):
            job = url.path.rsplit("/", 1)[1]
            self.reply(json.dumps({job: {"status": {"status_str": "success", "completed": True},
                                         "outputs": {"11": {"images": [{"filename": job, "subfolder": "", "type": "output"}]}}}}).encode())
        elif url.path == "/view":
            self.reply(jobs[urllib.parse.parse_qs(url.query)["filename"][0]], "image/png")
        else:
            self.reply(b"{}")

    def log_message(self, *args):
        pass


HTTPServer(("127.0.0.1", int(sys.argv[sys.argv.index("--port") + 1])), Handler).serve_forever()
