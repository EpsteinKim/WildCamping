"""Assets/Art/Ground/crag.png: a cracked, ledged cliff for the mountains seen from 200 m and more (Crag in Assets/Shaders/Stone.hlsl).
uv run --no-project -q --with pillow --with numpy python Tools/make_crag.py <folder with Poly Haven's marble_cliff_02_*_2k.jpg> Assets/Art/Ground/crag.png
Red: height, dark in cracks. Green, blue: slope along u and v, 0.5 is level, an eighth of the real one. Alpha: how bright the stone is beside its surroundings, 0.5 is even."""
import sys
import numpy as np
from PIL import Image
src, out = sys.argv[1:3]
def load(kind): return np.asarray(Image.open(f'{src}/marble_cliff_02_{kind}_2k.jpg').convert('RGB'), np.float32) / 255
def blur(a, wide):  # it repeats, so its middle values must be the same all over
    f = np.fft.fftfreq(len(a)); return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * wide) ** 2 * (f[:, None] ** 2 + f[None] ** 2))).real
colour, normal, high, ao = load('diff') ** 2.2, load('nor_gl') * 2 - 1, load('disp')[..., 0], load('ao')[..., 0]
grey = colour @ np.array([.3, .59, .11], np.float32); grey = grey / blur(grey, 160)
high = high - blur(high, 220); high = np.clip(.5 + high / (4 * high.std()), 0, 1) * (.35 + .65 * ao)
slope = -normal[..., :2] / np.maximum(normal[..., 2:], .2); slope -= slope.mean((0, 1))
a = np.dstack([high, .5 + slope / 8, np.clip(grey * .5, 0, 1)]); print('CRAG mean', a.mean((0, 1)).round(3), 'spread', a.std((0, 1)).round(3))
assert abs(a[..., 1:3].mean() - .5) < .01 and .4 < a[..., 3].mean() < .6
Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(out)
