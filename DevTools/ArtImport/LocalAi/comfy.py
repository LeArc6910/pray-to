# A small client for a local ComfyUI (Docs/ArtSources.md 로컬 AI로 보스 그림, 2026-11-28): one picture from text
# (Z-Image-Turbo with a pixel-art LoRA) and the same picture turned to another angle (Qwen-Image-Edit-2511 GGUF with
# the Multiple-Angles LoRA and the 4-step Lightning LoRA). The models must be in ComfyUI's model folders and the
# ComfyUI-GGUF nodes installed; ComfyUI listening on COMFY (default http://127.0.0.1:8190). Pictures go to out/.
#   python -I comfy.py t2i <out_prefix> <prompt file> <seed> [<seed> ...]     (LORA=1.0 for the pixel-art LoRA's weight)
#   python -I comfy.py angle <input.png> <out_prefix> <seed> "<sks> left side view elevated shot medium shot"
#   python -I comfy.py edit <input.png> <out_prefix> <seed> "<what to change>"   (the same Qwen-Image-Edit without the
#   angle LoRA: a face's expression, Docs/NpcPortraits.md)
#   python -I comfy.py anima <out_prefix> <prompt file> <seed> [<seed> ...]   (Anima, the anime model of circlestone-labs,
#   as the owner's batch UI sets it up; MODEL=anima-aesthetic-v1.1.safetensors for the other one on this PC)
#   python -I comfy.py i2v <input.png> <out_prefix> <seed> "<motion prompt>"   (Wan2.2 I2V A14B GGUF, two-stage
#   high/low noise + 4-step lightning LoRAs; WH=512 size, LEN=49 frames, STEPS=4, SHIFT=5.0; saves every decoded
#   frame as its own PNG, out/<out_prefix>_00001.png ...)
import json, os, sys, time, urllib.request, urllib.parse, uuid

HOST = os.environ.get("COMFY", "http://127.0.0.1:8190")
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "out")
os.makedirs(OUT, exist_ok=True)


def call(path, data=None):
    req = urllib.request.Request(HOST + path, data=json.dumps(data).encode() if data is not None else None,
                                 headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=600) as r:
            return json.loads(r.read())
    except urllib.error.HTTPError as e:
        print(e.read().decode()[:3000])
        raise


def run(graph, prefix):
    pid = call("/prompt", {"prompt": graph, "client_id": str(uuid.uuid4())})["prompt_id"]
    while True:
        h = call("/history/" + pid)
        if pid in h:
            st = h[pid].get("status", {})
            if st.get("status_str") == "error":
                print(json.dumps(st, ensure_ascii=False)[:3000])
                sys.exit(1)
            if st.get("completed"):
                break
        time.sleep(2)
    saved = []
    for node in h[pid]["outputs"].values():
        for i, img in enumerate(node.get("images", [])):
            q = urllib.parse.urlencode({"filename": img["filename"], "subfolder": img["subfolder"], "type": img["type"]})
            with urllib.request.urlopen(HOST + "/view?" + q) as r:
                dst = os.path.join(OUT, f"{prefix}.png" if i == 0 else f"{prefix}_{i}.png")
                open(dst, "wb").write(r.read())
                saved.append(dst)
    return saved


def t2i(prompt, seed, lora=0.8, w=1024, h=1024, steps=8):
    return {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": "z_image_turbo_int8_convrot.safetensors", "weight_dtype": "default"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen_3_4b_fp8_mixed.safetensors", "type": "lumina2", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "ae.safetensors"}},
        "4": {"class_type": "LoraLoaderModelOnly", "inputs": {"model": ["1", 0], "lora_name": "pixel_art_style_z_image_turbo.safetensors", "strength_model": lora}},
        "5": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["4", 0], "shift": 3.0}},
        "6": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": prompt}},
        "7": {"class_type": "ConditioningZeroOut", "inputs": {"conditioning": ["6", 0]}},
        "8": {"class_type": "EmptySD3LatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
        "9": {"class_type": "KSampler", "inputs": {"model": ["5", 0], "positive": ["6", 0], "negative": ["7", 0], "latent_image": ["8", 0],
                                                    "seed": seed, "steps": steps, "cfg": 1.0, "sampler_name": "res_multistep", "scheduler": "simple", "denoise": 1.0}},
        "10": {"class_type": "VAEDecode", "inputs": {"samples": ["9", 0], "vae": ["3", 0]}},
        "11": {"class_type": "SaveImage", "inputs": {"images": ["10", 0], "filename_prefix": "serpent_t2i"}},
    }


def angle(image_name, prompt, seed, lora=0.9, steps=4):
    return {
        "1": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": "qwen-image-edit-2511-Q4_K_M.gguf"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen_2.5_vl_7b_fp8_scaled.safetensors", "type": "qwen_image", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "qwen_image_vae.safetensors"}},
        "4": {"class_type": "LoraLoaderModelOnly", "inputs": {"model": ["1", 0], "lora_name": "Qwen-Image-Edit-2511-Lightning-4steps-V1.0-bf16.safetensors", "strength_model": 1.0}},
        "5": {"class_type": "LoraLoaderModelOnly", "inputs": {"model": ["4", 0], "lora_name": "qwen-image-edit-2511-multiple-angles-lora.safetensors", "strength_model": lora}},
        "6": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["5", 0], "shift": 3.1}},
        "7": {"class_type": "CFGNorm", "inputs": {"model": ["6", 0], "strength": 1.0}},
        "8": {"class_type": "LoadImage", "inputs": {"image": image_name}},
        "9": {"class_type": "ImageScaleToTotalPixels", "inputs": {"image": ["8", 0], "upscale_method": "nearest-exact", "megapixels": 1.0, "resolution_steps": 16}},
        "10": {"class_type": "TextEncodeQwenImageEditPlus", "inputs": {"clip": ["2", 0], "prompt": prompt, "vae": ["3", 0], "image1": ["9", 0]}},
        "11": {"class_type": "TextEncodeQwenImageEditPlus", "inputs": {"clip": ["2", 0], "prompt": "", "vae": ["3", 0], "image1": ["9", 0]}},
        "12": {"class_type": "FluxKontextMultiReferenceLatentMethod", "inputs": {"conditioning": ["10", 0], "reference_latents_method": "index_timestep_zero"}},
        "13": {"class_type": "FluxKontextMultiReferenceLatentMethod", "inputs": {"conditioning": ["11", 0], "reference_latents_method": "index_timestep_zero"}},
        "14": {"class_type": "VAEEncode", "inputs": {"pixels": ["9", 0], "vae": ["3", 0]}},
        "15": {"class_type": "KSampler", "inputs": {"model": ["7", 0], "positive": ["12", 0], "negative": ["13", 0], "latent_image": ["14", 0],
                                                     "seed": seed, "steps": steps, "cfg": 1.0, "sampler_name": "euler", "scheduler": "simple", "denoise": 1.0}},
        "16": {"class_type": "VAEDecode", "inputs": {"samples": ["15", 0], "vae": ["3", 0]}},
        "17": {"class_type": "SaveImage", "inputs": {"images": ["16", 0], "filename_prefix": "serpent_angle"}},
    }


def edit(image_name, prompt, seed, steps=4):
    graph = angle(image_name, prompt, seed, 0, steps)
    del graph["5"]
    graph["6"]["inputs"]["model"] = ["4", 0]
    graph["17"]["inputs"]["filename_prefix"] = "edit"
    return graph


def anima(prompt, seed, model="anima-base-v1.0.safetensors", w=1024, h=1024, steps=30, cfg=4.5):
    # As the owner's batch UI draws "2D 이미지 (Anima)" (F:\minimax-claude\tools\batch_ui\image_gen.py): quality, rating,
    # then the request; er_sde / simple, 30 steps, CFG 4.5; the Aesthetic model takes no score tags either way.
    score = "aesthetic" not in model
    pos = "masterpiece, best quality" + (", score_7" if score else "") + ", safe, solo, " + prompt
    neg = ("worst quality, low quality" + (", score_1, score_2, score_3" if score else "") +
           ", artist name, signature, watermark, blurry, jpeg artifacts, chromatic aberration, nsfw, nude, nipples")
    return {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": model, "weight_dtype": "default"}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": "qwen_3_06b_base.safetensors", "type": "stable_diffusion", "device": "default"}},
        "3": {"class_type": "VAELoader", "inputs": {"vae_name": "qwen_image_vae.safetensors"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": pos}},
        "5": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": neg}},
        "6": {"class_type": "EmptyLatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
        "7": {"class_type": "KSampler", "inputs": {"model": ["1", 0], "positive": ["4", 0], "negative": ["5", 0], "latent_image": ["6", 0],
                                                   "seed": seed, "steps": steps, "cfg": cfg, "sampler_name": "er_sde", "scheduler": "simple", "denoise": 1.0}},
        "8": {"class_type": "VAEDecode", "inputs": {"samples": ["7", 0], "vae": ["3", 0]}},
        "9": {"class_type": "SaveImage", "inputs": {"images": ["8", 0], "filename_prefix": "anima"}},
    }


def i2v(image_name, prompt, seed, w=512, h=512, length=49, steps=4, shift=5.0):
    # Wan2.2 I2V A14B (GGUF, two-stage high/low noise MoE + 4-step lightning LoRAs), a motion comparison
    # (사람 요청 2026-12-03: 코드만 몸짓 vs 코드+영상 참고 vs 영상 프레임 그대로). Saves every decoded frame as a
    # separate PNG (out/<prefix>_00001.png ...), so frames can be picked without muxing a video file.
    neg = "static, blurry, low quality, worst quality, deformed, extra limbs, watermark, text, jpeg artifacts"
    return {
        "1": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": "Wan2.2-I2V-A14B-HighNoise-Q4_K_M.gguf"}},
        "2": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": "Wan2.2-I2V-A14B-LowNoise-Q4_K_M.gguf"}},
        "3": {"class_type": "LoraLoaderModelOnly", "inputs": {"model": ["1", 0], "lora_name": "wan2.2_i2v_lightning_4steps_seko_v1_high.safetensors", "strength_model": 1.0}},
        "4": {"class_type": "LoraLoaderModelOnly", "inputs": {"model": ["2", 0], "lora_name": "wan2.2_i2v_lightning_4steps_seko_v1_low.safetensors", "strength_model": 1.0}},
        "5": {"class_type": "ModelSamplingSD3", "inputs": {"model": ["3", 0], "shift": shift}},
        "6": {"class_type": "ModelSamplingSD3", "inputs": {"model": ["4", 0], "shift": shift}},
        "7": {"class_type": "CLIPLoader", "inputs": {"clip_name": "umt5_xxl_fp8_e4m3fn_scaled.safetensors", "type": "wan", "device": "default"}},
        "8": {"class_type": "VAELoader", "inputs": {"vae_name": "wan_2.1_vae.safetensors"}},
        "9": {"class_type": "LoadImage", "inputs": {"image": image_name}},
        "10": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["7", 0], "text": prompt}},
        "11": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["7", 0], "text": neg}},
        "12": {"class_type": "WanImageToVideo", "inputs": {"positive": ["10", 0], "negative": ["11", 0], "vae": ["8", 0],
                                                             "start_image": ["9", 0], "width": w, "height": h, "length": length, "batch_size": 1}},
        "13": {"class_type": "KSamplerAdvanced", "inputs": {"model": ["5", 0], "positive": ["12", 0], "negative": ["12", 1], "latent_image": ["12", 2],
                                                              "add_noise": "enable", "noise_seed": seed, "steps": steps, "cfg": 1.0,
                                                              "sampler_name": "euler", "scheduler": "simple", "start_at_step": 0, "end_at_step": steps // 2,
                                                              "return_with_leftover_noise": "enable"}},
        "14": {"class_type": "KSamplerAdvanced", "inputs": {"model": ["6", 0], "positive": ["12", 0], "negative": ["12", 1], "latent_image": ["13", 0],
                                                              "add_noise": "disable", "noise_seed": seed, "steps": steps, "cfg": 1.0,
                                                              "sampler_name": "euler", "scheduler": "simple", "start_at_step": steps // 2, "end_at_step": steps,
                                                              "return_with_leftover_noise": "disable"}},
        "15": {"class_type": "VAEDecode", "inputs": {"samples": ["14", 0], "vae": ["8", 0]}},
        "16": {"class_type": "SaveImage", "inputs": {"images": ["15", 0], "filename_prefix": "i2v"}},
    }


def upload(path):
    boundary = uuid.uuid4().hex
    name = os.path.basename(path)
    body = (f"--{boundary}\r\nContent-Disposition: form-data; name=\"image\"; filename=\"{name}\"\r\n"
            f"Content-Type: image/png\r\n\r\n").encode() + open(path, "rb").read() + \
           f"\r\n--{boundary}\r\nContent-Disposition: form-data; name=\"overwrite\"\r\n\r\ntrue\r\n--{boundary}--\r\n".encode()
    req = urllib.request.Request(HOST + "/upload/image", data=body, headers={"Content-Type": f"multipart/form-data; boundary={boundary}"})
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read())["name"]


if __name__ == "__main__":
    mode = sys.argv[1]
    if mode == "t2i":
        prompt = open(sys.argv[3] if len(sys.argv) > 3 and not sys.argv[3].isdigit() else os.path.join(HERE, "prompt.txt"), encoding="utf-8").read().strip()
        seeds = [int(s) for s in sys.argv[3:] if s.isdigit()]
        lora = float(os.environ.get("LORA", "0.8"))
        wh = int(os.environ.get("WH", "1024"))
        for s in seeds:
            t = time.time()
            print(run(t2i(prompt, s, lora, wh, wh), f"{sys.argv[2]}_{s}"), f"{time.time() - t:.1f}s", flush=True)
    elif mode == "angle":
        name = upload(sys.argv[2])
        t = time.time()
        print(run(angle(name, sys.argv[5], int(sys.argv[4]), float(os.environ.get("LORA", "0.9"))), sys.argv[3]), f"{time.time() - t:.1f}s", flush=True)
    elif mode == "edit":
        name = upload(sys.argv[2])
        t = time.time()
        print(run(edit(name, sys.argv[5], int(sys.argv[4])), sys.argv[3]), f"{time.time() - t:.1f}s", flush=True)
    elif mode == "anima":
        prompt = open(sys.argv[3], encoding="utf-8").read().strip()
        model = os.environ.get("MODEL", "anima-base-v1.0.safetensors")
        for seed in [int(x) for x in sys.argv[4:]]:
            t = time.time()
            print(run(anima(prompt, seed, model), f"{sys.argv[2]}_{seed}"), f"{time.time() - t:.1f}s", flush=True)
    elif mode == "i2v":
        # python -I comfy.py i2v <input.png> <out_prefix> <seed> "<motion prompt>"   (WH=512 size, LEN=49 frames,
        # STEPS=4 sampler steps, SHIFT=5.0 ModelSamplingSD3; frames land as out/<out_prefix>_NNNNN.png)
        name = upload(sys.argv[2])
        wh = int(os.environ.get("WH", "512"))
        length = int(os.environ.get("LEN", "49"))
        steps = int(os.environ.get("STEPS", "4"))
        shift = float(os.environ.get("SHIFT", "5.0"))
        t = time.time()
        print(run(i2v(name, sys.argv[5], int(sys.argv[4]), wh, wh, length, steps, shift), sys.argv[3]), f"{time.time() - t:.1f}s", flush=True)
