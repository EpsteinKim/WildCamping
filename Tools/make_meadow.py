"""Assets/Art/Ground/grass_d.jpg, grass_n.jpg, grass_m.jpg: the ground between the meadow's tufts, short turf in patches over last year's blades lying flat (2.4 m, it repeats).
python Tools/make_meadow.py <folder with withered/ (Poly Haven withered_grass 2k: diff, nor (GL), arm, disp .jpg) and Grass004/ (ambientCG, 1K-JPG)> <out folder>      (needs pillow and numpy)
Its mean colour and the spread of its height are those of the picture before it: Ground.hlsl's tints and the far slopes are tuned to them. That one was moss under trees, with twigs, and so rough that a low sun left half its grains black."""
import sys
import numpy as np
from PIL import Image
src, out = sys.argv[1:3]; N = 2048; MEAN = np.array([.0685, .0761, .0280])
lin = lambda a: np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4); srgb = lambda a: np.where(a <= .0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - .055)
def load(f, twice=False):
    a = np.asarray(Image.open(f'{src}/{f}.jpg').convert('RGB').resize((N // (1 + twice),) * 2, Image.LANCZOS), np.float64) / 255; return np.tile(a, (2, 2, 1)) if twice else a
f = np.fft.fftfreq(N)
def blur(a, wide): return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * wide) ** 2 * (f[:, None] ** 2 + f[None] ** 2))).real  # it repeats
even = lambda a: (a - a.mean()) / a.std()
hay, turf = lin(load('withered/diff')), lin(load('Grass004/Grass004_1K-JPG_Color', True))
grey = lambda a: a @ np.array([.2126, .7152, .0722])
def flat(c): g = grey(c); return c * (grey(c).mean() / blur(g, 160))[..., None]  # large blotches would show how often it repeats
hay, turf = flat(hay), flat(turf); hay /= grey(hay).mean(); turf /= grey(turf).mean()
high_hay, high_turf = even(load('withered/disp')[..., 0]), even(load('Grass004/Grass004_1K-JPG_Displacement', True)[..., 0])
rng = np.random.default_rng(3); cloud = even(blur(rng.normal(size=(N, N)), 26)) * .45 + even(blur(rng.normal(size=(N, N)), 9)) * .4  # no wider than a hand, or one saw them again every 2.4 m
green = np.clip((cloud + .25 + .35 * (high_turf - high_hay)) / 1.3 + .5, 0, 1)  # its tips stand out of the thatch at the rim
mix = lambda a, b: a * (1 - green[..., None]) + b * green[..., None]
c = mix(.1 * hay, .07 * turf * [1.12, 1, .9]); g = grey(c)[..., None]; c = g + (c - g) * .8; c *= MEAN / c.mean((0, 1))
n = mix(load('withered/nor') * 2 - 1, load('Grass004/Grass004_1K-JPG_NormalGL', True) * 2 - 1); xy = n[..., :2] - n[..., :2].mean((0, 1)); xy *= .15 / xy.std(); n = np.dstack([xy, np.sqrt(np.maximum(1 - (xy ** 2).sum(2), .04))])
ao = mix(load('withered/arm')[..., :1], load('Grass004/Grass004_1K-JPG_AmbientOcclusion', True)[..., :1])[..., 0]; high = np.clip(.527 + .17 * even(high_hay * (1 - green) + high_turf * green + .3 * green), 0, 1)
m = np.dstack([np.full((N, N), .05), np.clip(.8 + .1 * even(ao), 0, 1), high])  # no gloss: dead blades mirrored the low sun
for name, a in (('grass_d', srgb(c)), ('grass_n', n * .5 + .5), ('grass_m', m)): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{name}.jpg', quality=92, subsampling=0)
print('MEADOW green', green.mean().round(2), 'mean', c.mean((0, 1)).round(4), 'spread', grey(c).std().round(4), 'slope', xy.std().round(3), 'height', high.mean().round(3), high.std().round(3))
assert abs(c.mean((0, 1)) - MEAN).max() < .001 and .4 < green.mean() < .85
