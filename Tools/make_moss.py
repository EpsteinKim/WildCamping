"""One picture of moss for the floor of the wood (Ground.hlsl): red its tone, green the height of its cushions, blue and alpha its slope. It repeats every 1.6 m, 6.4 px/cm.
python3 Tools/make_moss.py <folder with ambientCG Moss002_1K-JPG> Assets/Art/Ground/moss.png"""
import sys
import numpy as np
from PIL import Image
src, out = sys.argv[1:3]
read = lambda kind: np.asarray(Image.open(f'{src}/Moss002_1K-JPG_{kind}.jpg').convert('RGB'), float) / 255
blur = lambda a, r: np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * r) ** 2 * (np.fft.fftfreq(1024)[:, None] ** 2 + np.fft.fftfreq(1024)[None] ** 2))).real
tone = (read('Color') ** 2.2) @ (.2126, .7152, .0722); tone = .5 * tone / blur(tone, 40)  # its own light and dark patches would show the repeat
high = read('Displacement')[..., 0]; high = high - blur(high, 60); high = (high - np.percentile(high, .5)) / np.ptp(np.percentile(high, (.5, 99.5)))
n = read('NormalGL') * 2 - 1; n = n[..., :2] / np.maximum(n[..., 2:], .3)
Image.fromarray((np.clip(np.dstack([tone, high, n * .25 + .5]), 0, 1) * 255).round().astype(np.uint8), 'RGBA').save(out, optimize=True)
print('MOSS', 'tone', np.percentile(tone, (5, 50, 95)).round(2), 'height', np.percentile(high, (5, 50, 95)).round(2), 'slope', np.abs(n).mean().round(2))
