# Paper and ink for the menus: blender -b -P Tools/make_paper.py
import bpy, numpy as np, os
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets/Art/Frame")
rng = np.random.default_rng(5)

def noise(h, w, fx, fy, power=1.6):
    """Smooth random field, 0..1; larger fx or fy gives finer detail along that axis."""
    y, x = np.fft.fftfreq(h)[:, None] * h / fy, np.fft.fftfreq(w)[None, :] * w / fx
    f = np.fft.fft2(rng.standard_normal((h, w))) / (1 + np.hypot(x, y)) ** power
    n = np.real(np.fft.ifft2(f))
    n = (n - n.mean()) / n.std()
    return np.clip(n * 0.22 + 0.5, 0, 1)

def ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

def save(name, rgb, alpha):
    h, w = alpha.shape
    px = np.dstack([rgb, alpha]).astype(np.float32)[::-1]
    image = bpy.data.images.new(name, w, h, alpha=True)
    image.alpha_mode = 'CHANNEL_PACKED'
    image.pixels.foreach_set(px.ravel())
    image.filepath_raw = os.path.join(OUT, name + ".png")
    image.file_format = 'PNG'
    image.save()

# A sheet that thins out to the right like a wash running dry.
h, w = 1080, 1440
x = np.linspace(0, 1, w)[None, :]
edge = 0.76 + (noise(h, w, 2, 4) - 0.5) * 0.16
bristle = noise(h, w, 4, 60, 1.6)
alpha = ease(0.22, -0.16, x - edge + (bristle - 0.5) * 0.09) * 0.97 * ease(1, 0.96, x)
grain = (noise(h, w, 260, 260, 0.6) - 0.5) * 0.030 + (noise(h, w, 60, 8, 1.4) - 0.5) * 0.028
rgb = np.array([0.915, 0.880, 0.805]) * (1 + grain[..., None])
save("paper", np.clip(rgb, 0, 1), alpha)

# One stroke of the brush: the mark before the chosen word.
h, w = 64, 384
x, y = np.linspace(0, 1, w)[None, :], np.linspace(-1, 1, h)[:, None]
body = 0.50 * ease(0, 0.10, x) * (1 - 0.72 * ease(0.25, 1, x))
middle = 0.16 * np.sin(x * 3.0) - 0.06
dry = noise(h, w, 4, 26, 1.2)
alpha = ease(0.10, -0.10, np.abs(y - middle) - body + (dry - 0.5) * 0.30 * ease(0.35, 1, x)) * (1 - ease(0.93, 1, x))
save("stroke", np.ones((h, w, 3)), alpha)
