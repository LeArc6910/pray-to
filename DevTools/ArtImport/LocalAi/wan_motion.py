# A motion clip from a still (Docs/MotionVideo.md, 2026-12-02): Wan 2.2 I2V 14B (GGUF Q4, Apache-2.0)
# with the 4-step Lightning LoRAs in a local ComfyUI, from a first picture (and a last one, if given) to numbered frames.
# Models, in ComfyUI's model folders: Wan2.2-I2V-A14B-{High,Low}Noise-Q4_K_M.gguf, the two Lightning LoRAs (LORAS below),
# umt5_xxl_fp8_e4m3fn_scaled.safetensors, wan_2.1_vae.safetensors. ComfyUI listens on COMFY as for comfy.py.
#   python wan_motion.py <out_dir> <first.png> <last.png or -> <prompt file> <frames, 4k+1> <seed> [<seed> ...]
#   SIZE=640 sets the square the clip is drawn in, SIZE=864x528 a wide or tall one (each a multiple of 16).
import os, sys, time, urllib.parse, urllib.request, uuid, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comfy

def size_of(text):
    """(width, height) out of "640" or "864x528"."""
    sides = [int(v) for v in text.lower().split("x")]
    return sides[0], sides[-1]


SIZE = size_of(os.environ.get("SIZE", "640"))
LORAS = ("wan2.2_i2v_lightning_4steps_seko_v1_high.safetensors", "wan2.2_i2v_lightning_4steps_seko_v1_low.safetensors")
NEGATIVE = "blurry, motion blur, smooth shading, camera movement, zoom, changing background, ground, shadow, text, extra limbs, extra weapon, deformed"


def graph(first, last, prompt, frames, seed, steps=4, size=None):
    width, height = size or SIZE
    g = {
        "1": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": "Wan2.2-I2V-A14B-HighNoise-Q4_K_M.gguf"}},
        "2": {"class_type": "UnetLoaderGGUF", "inputs": {"unet_name": "Wan2.2-I2V-A14B-LowNoise-Q4_K_M.gguf"}},
        "3": {"class_type": "LoraLoaderModelOnly", "inputs": {"model": ["1", 0], "lora_name": LORAS[0], "strength_model": 1.0}},
        "4": {"class_type": "LoraLoaderModelOnly", "inputs": {"model": ["2", 0], "lora_name": LORAS[1], "strength_model": 1.0}},
        "5": {"class_type": "ModelSamplingSD3", "inputs": {"model": ["3", 0], "shift": 5.0}},
        "6": {"class_type": "ModelSamplingSD3", "inputs": {"model": ["4", 0], "shift": 5.0}},
        "7": {"class_type": "CLIPLoader", "inputs": {"clip_name": "umt5_xxl_fp8_e4m3fn_scaled.safetensors", "type": "wan", "device": "default"}},
        "8": {"class_type": "VAELoader", "inputs": {"vae_name": "wan_2.1_vae.safetensors"}},
        "9": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["7", 0], "text": prompt}},
        "10": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["7", 0], "text": NEGATIVE}},
        "11": {"class_type": "LoadImage", "inputs": {"image": first}},
        "13": {"class_type": "WanFirstLastFrameToVideo", "inputs": {"positive": ["9", 0], "negative": ["10", 0], "vae": ["8", 0], "width": width,
                                                                     "height": height, "length": frames, "batch_size": 1, "start_image": ["11", 0]}},
        "14": {"class_type": "KSamplerAdvanced", "inputs": {"model": ["5", 0], "add_noise": "enable", "noise_seed": seed, "steps": steps, "cfg": 1.0,
                                                            "sampler_name": "euler", "scheduler": "simple", "positive": ["13", 0], "negative": ["13", 1],
                                                            "latent_image": ["13", 2], "start_at_step": 0, "end_at_step": steps // 2, "return_with_leftover_noise": "enable"}},
        "15": {"class_type": "KSamplerAdvanced", "inputs": {"model": ["6", 0], "add_noise": "disable", "noise_seed": seed, "steps": steps, "cfg": 1.0,
                                                            "sampler_name": "euler", "scheduler": "simple", "positive": ["13", 0], "negative": ["13", 1],
                                                            "latent_image": ["14", 0], "start_at_step": steps // 2, "end_at_step": 10000, "return_with_leftover_noise": "disable"}},
        "16": {"class_type": "VAEDecode", "inputs": {"samples": ["15", 0], "vae": ["8", 0]}},
        "17": {"class_type": "SaveImage", "inputs": {"images": ["16", 0], "filename_prefix": "wan_motion"}},
    }
    if last:
        g["12"] = {"class_type": "LoadImage", "inputs": {"image": last}}
        g["13"]["inputs"]["end_image"] = ["12", 0]
    return g


def film(folder, first, last, prompt, frames, seed, size=None):
    """One clip's frames as folder/000.png, 001.png, ...; first and last are names comfy.upload gave (last may be None)."""
    comfy.OUT = folder
    os.makedirs(folder, exist_ok=True)
    saved = comfy.run(graph(first, last, prompt, frames, seed, size=size), "f")
    # comfy.run names them f.png, f_1.png, ...: numbered from 000 so that they sort.
    for i, path in enumerate(saved):
        os.replace(path, os.path.join(folder, f"{i:03d}.png"))
    return len(saved)


if __name__ == "__main__":
    out, first, last, prompt_file, frames = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], int(sys.argv[5])
    prompt = open(prompt_file, encoding="utf-8").read().strip()
    a = comfy.upload(first)
    b = comfy.upload(last) if last != "-" else None
    for seed in [int(s) for s in sys.argv[6:]]:
        t = time.time()
        made = film(os.path.join(out, f"s{seed}"), a, b, prompt, frames, seed)
        print(out, seed, made, f"{time.time() - t:.1f}s", flush=True)
