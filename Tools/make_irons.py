#!/usr/bin/env python3
"""Pictures for the climbing irons, 6 cm a tile, laid on from three sides (their models have no picture of their own): iron_d.jpg, iron_m.png for the forged piton, alloy_m.png for the carabiner.
  uv run --no-project -q --with numpy --with pillow python Tools/make_irons.py
From photographs of a piton and a hanger left in the rock and of used carabiners: forged steel is a dull brown black with rust in patches and shows bare metal only where a hammer or the rope rubs;
a used carabiner is grey satin, full of fine scratches along it. Smooth clean metal mirrors nothing but the sky, and in the shade both were pale blue plastic."""
import numpy as np
from PIL import Image
N = 512; rng = np.random.default_rng(7); f = np.fft.fftfreq(N) * N; fx, fy = np.meshgrid(f, f)
def noise(size, power=1.6, x=1, y=1):
    """Seamless, 0 to 1 by rank; lumps of `size` tiles across, drawn out by x and y."""
    r = np.hypot(fx * x, fy * y) * size; a = np.fft.ifft2(np.fft.fft2(rng.normal(size=(N, N))) / (1 + r ** 2) ** power).real; return a.ravel().argsort().argsort().reshape(N, N) / N ** 2
ease = lambda a, b, x: np.clip((x - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((x - a) / (b - a), 0, 1))
srgb = lambda c: np.where(c < .0031308, c * 12.92, 1.055 * np.clip(c, 0, 1) ** (1 / 2.4) - .055)
def save(name, a): Image.fromarray((np.clip(a, 0, 1) * 255).round().astype(np.uint8)).save('Assets/Art/Climb/' + name, **({} if name.endswith('png') else dict(quality=93, subsampling=0)))
broad, mid, fine = noise(.22), noise(.06), noise(.012, 1.1)
rust = ease(.38, .66, .55 * broad + .3 * mid + .15 * fine); bare = ease(.80, .93, .6 * noise(.10) + .4 * fine) * (1 - rust)
colour = np.array((.056, .046, .039)) * (.75 + .5 * fine)[..., None]                                             # scale from the forge
colour += (np.array((.092, .050, .030)) * (.6 + .8 * mid)[..., None] - colour) * rust[..., None]; colour += (np.array((.42, .40, .38)) - colour) * bare[..., None]
save('iron_d.jpg', srgb(colour)); save('iron_m.png', np.stack([bare, .55 + .45 * fine, np.full((N, N), .5), .22 + .14 * (1 - rust) * (.5 + fine) + .22 * bare], -1))
scratch = np.maximum(noise(.004, 1.2, 1, 40), noise(.004, 1.2, 30, 1)); dull = noise(.12)
save('alloy_m.png', np.stack([np.ones((N, N)), .5 + .2 * dull, np.full((N, N), .5), .30 + .16 * dull - .14 * ease(.90, .99, scratch) + .04 * fine], -1))
