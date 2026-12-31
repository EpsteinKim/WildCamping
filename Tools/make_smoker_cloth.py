"""The canvas round the smoker as smoke leaves it: tarred black-brown at the top edge where it goes out, amber under that, run down in streaks by the rain,
mud and ash along the hem. From the tent's own canvas (Assets/Art/Camp/tarp_d.jpg), a stretch without seams. One picture for the whole cloth, hem at the bottom, and a
small mask (R metal, G occlusion, B threads, A smoothness): tar counts as metal, which here only takes away the 4 % every cloth mirrors. With it soot was half as bright as clean canvas by the fire.
<venv>/bin/python Tools/make_smoker_cloth.py [folder]   (numpy, PIL)"""
import os, sys
import numpy as np
from PIL import Image
here = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Art', 'Camp')
W, H = 2048, 1024
rng = np.random.default_rng(23)

def noise(nx, ny):
    """Soft noise, nx by ny lumps, about 0 to 1."""
    a = Image.fromarray(rng.random((ny + 3, nx + 3)).astype(np.float32)).resize((W, H), Image.BICUBIC)
    return np.asarray(a)
def ease(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a * (1 - t[..., None]) + np.asarray(b, np.float32) * t[..., None]

weave = np.asarray(Image.open(f'{here}/tarp_d.jpg').convert('RGB').crop((130, 720, 970, 1330)), np.float32) / 255
weave = weave ** 2.2
weave /= weave.mean((0, 1))
weave = np.concatenate([weave, weave[:, ::-1]], 1); weave = np.concatenate([weave, weave[::-1]], 0)
weave = np.tile(weave, (1 + H // weave.shape[0], 1 + W // weave.shape[1], 1))[:H, :W]

up = 1 - (np.arange(H, dtype=np.float32)[:, None] + 0.5) / H            # 0 at the hem, 1 at the top edge
lumps = 0.6 * noise(9, 5) + 0.4 * noise(26, 13)
runs = 0.6 * noise(70, 3) + 0.4 * noise(190, 5)                         # what the rain has drawn down: narrow across, long down
c = np.ones((H, W, 3), np.float32) * (0.088, 0.071, 0.044)              # canvas that has hung in weather and smoke, never washed
c = mix(c, (0.064, 0.054, 0.037), ease(0.45, 0.75, noise(5, 4)) * 0.7)
amber = ease(0.18, 0.80, up + 0.34 * (lumps - 0.5) + 0.24 * (runs - 0.5))
c = mix(c, (0.050, 0.029, 0.013), amber * 0.88)
tar = ease(0.60, 1.0, up + 0.20 * (lumps - 0.5) + 0.30 * (runs - 0.5))
c = mix(c, (0.013, 0.010, 0.008), tar * 0.95)
c = mix(c, (0.028, 0.018, 0.010), ease(0.62, 0.80, runs) * ease(0.25, 0.6, up) * (1 - tar) * 0.6)
mud = ease(0.24, 0.02, up + 0.13 * (lumps - 0.5) + 0.05 * (noise(120, 60) - 0.5))
c = mix(c, (0.034, 0.026, 0.018), mud * 0.85)
ash = ease(0.3, 1.0, 0.5 * noise(420, 210) + 0.5 * noise(60, 30)) * ease(0.45, 0.05, up) * ease(0.3, 0.7, noise(12, 7))   # dust, no spots
c = mix(c, (0.13, 0.122, 0.108), ash * 0.4)
c *= weave
out = sys.argv[1] if len(sys.argv) > 1 else f'{here}/Resources'
Image.fromarray((np.clip(c, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).save(f'{out}/smoker_cloth.jpg', quality=92)
flat = np.ones((H, W), np.float32)
m = np.stack([np.clip(amber * 0.6 + tar, 0, 1), flat, flat, flat * 0.12], -1)
Image.fromarray((m * 255).astype(np.uint8), 'RGBA').resize((512, 256), Image.BOX).save(f'{out}/smoker_cloth_m.png')
