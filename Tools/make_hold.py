"""Assets/Art/Climb/hold_d.jpg, hold_n.jpg, hold_m.jpg: weathered rock with lichen for the long climb within reach of the hands (Rock.hlsl). They repeat after 1.8 m.
uv run --no-project -q --with pillow --with numpy python -I Tools/make_hold.py <folder with ambientCG's Rock043L_2K-JPG> Assets/Art/Climb
Mask: red 1 - roughness, green ambient occlusion, blue height, 0.5 on average, as the pictures in Art/Ground."""
import sys
import numpy as np
from PIL import Image
src, out = sys.argv[1:3]
N = 2048
def load(kind): return np.asarray(Image.open(f'{src}/Rock043L_2K-JPG_{kind}.jpg').convert('RGB'), np.float32) / 255
def blur(a, wide):  # it repeats
    f = np.fft.fftfreq(N); return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * wide) ** 2 * (f[:, None] ** 2 + f[None] ** 2))).real
colour = load('Color') ** 2.2
grey = colour @ np.array([.21, .72, .07], np.float32)
colour *= (grey.mean() / blur(grey, 220))[..., None]  # light and dark halves showed how often it repeats
high = load('Displacement')[..., 0]; high = high - blur(high, 200); high = np.clip(.5 + high / (5 * high.std()), 0, 1)
mask = np.dstack([1 - load('Roughness')[..., 0], load('AmbientOcclusion')[..., 0], high])
print('HOLD colour', colour.mean((0, 1)).round(3), 'mask', mask.mean((0, 1)).round(3), 'spread', mask.std((0, 1)).round(3))
assert abs(mask[..., 2].mean() - .5) < .02 and colour.shape == (N, N, 3)
def save(a, name): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{name}.jpg', quality=93, subsampling=0)
save(colour ** (1 / 2.2), 'hold_d'); save(mask, 'hold_m'); save(load('NormalGL'), 'hold_n')
