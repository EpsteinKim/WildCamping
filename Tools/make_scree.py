"""Assets/Art/Ground/scree.png: freshly broken stones of 10 to 30 cm for the fans at the foot of the walls (Scree in Assets/Shaders/Stone.hlsl). It repeats after 1.8 m.
uv run --no-project -q --with pillow --with numpy python Tools/make_scree.py <folder with Poly Haven's gray_rocks: diff.jpg and nor.jpg (GL) in 4k, ao.jpg and disp.jpg in 2k> Assets/Art/Ground/scree.png
Red: how bright, a third is the mean. Green: height, dark in the gaps. Blue, alpha: slope along u and v, 0.5 is level, a quarter of the real one.
The scan lay in a wood: leaves, earth and green between its stones are taken for gaps."""
import sys
import numpy as np
from PIL import Image
src, out = sys.argv[1:3]
N = 2048
def load(kind): return np.asarray(Image.open(f'{src}/{kind}.jpg').convert('RGB').resize((N, N), Image.LANCZOS), np.float32) / 255
def blur(a, wide):  # it repeats, so its middle values must be the same all over
    f = np.fft.fftfreq(N); return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * wide) ** 2 * (f[:, None] ** 2 + f[None] ** 2))).real
picture = load('diff'); colour, normal, high, ao = picture ** 2.2, load('nor') * 2 - 1, load('disp')[..., 0], load('ao')[..., 0]
grey = colour @ np.array([.3, .59, .11], np.float32)
dyed = blur((picture.max(2) - picture.min(2)) / np.maximum(picture.max(2), .05), 2.5)
gap = np.clip((dyed - .2) / .12, 0, 1)
high = high - blur(high, 200); high = np.clip(.55 + high / (4 * high.std()), 0, 1)
gap *= np.clip((.72 - high) / .12, 0, 1)  # rust on top of a stone is no gap
high *= (.4 + .6 * ao) * (1 - .7 * gap)
stone = grey[gap < .1].mean()
grey = grey / blur(grey * (1 - gap) + stone * gap, 260) * stone  # light and dark halves of the scan showed how often it repeats
grey = grey * (1 - gap) + gap * stone * .3 * (.6 + .8 * high)
grey *= (.35 + .65 * ao); grey *= .333 / grey.mean()
slope = -normal[..., :2] / np.maximum(normal[..., 2:], .25); slope[..., 0] = slope[..., 0] * (1 - .8 * gap); slope[..., 1] = slope[..., 1] * (1 - .8 * gap); slope -= slope.mean((0, 1))
a = np.dstack([grey, high, .5 + slope / 4]); print('SCREE gaps', gap.mean().round(3), 'mean', a.mean((0, 1)).round(3), 'spread', a.std((0, 1)).round(3), 'clipped', (a > 1).mean((0, 1)).round(4))
assert abs(a[..., 0].mean() - .333) < .01 and abs(a[..., 2:].mean() - .5) < .01 and .05 < gap.mean() < .5
Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(out)
