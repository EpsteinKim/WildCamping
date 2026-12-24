#!/usr/bin/env python3
"""The climbing rope's sheath: rope_d.jpg, rope_n.jpg and rope_m.png in Assets/Art/Climb.
  uv run --no-project -q --with numpy --with pillow python Tools/make_rope.py

The rope is a ribbon turned to the eye (LineRenderer), so its roundness lies in the pictures: across them is half the way round as one sees it
from the front (v = .5 + .5 sin), along them LONG metres. Measures from photographs with a ruler (a 10.7 mm rope of 32 strands): one strand is 1.6 to 2 mm
wide, a stitch about 3 mm long, and every strand goes round at some 40 degrees to the rope, half of them to the left, half to the right."""
import numpy as np
from PIL import Image

R, LONG, ROUND = .00475, .072, 12          # ROUND strands each way: a stitch every 2.5 mm round; LONG is one whole turn of them, or the picture's ends do not meet
W, H, FINE = 1024, 64, 4                    # 142 px/cm along, 67 across
STITCH = LONG / (2 * ROUND)
x, v = np.meshgrid((np.arange(W * FINE) + .5) / (W * FINE) * LONG, (np.arange(H * FINE) + .5) / (H * FINE))
s = 2 * v - 1; angle = np.arcsin(s)
a, b = angle / (2 * np.pi) * ROUND + x / STITCH / 2, angle / (2 * np.pi) * ROUND - x / STITCH / 2       # which strand to the left, which to the right
over = (np.floor(a) + np.floor(b)) % 2 == 0                                                            # the one that lies on top here
along, across = np.where(over, a % 1, b % 1), np.where(over, b % 1, a % 1); strand = np.where(over, np.floor(b), np.floor(a)).astype(int)
lump = np.sin(np.pi * along) ** .6 * np.sin(np.pi * across) ** .6
threads = np.sin((across * 7 + along * .8) * 2 * np.pi)                                               # the yarns of one strand
high = R * np.sqrt(1 - np.minimum(s * s, .985)) + .00055 * lump + .000018 * threads
high = high.reshape(H, FINE, W, FINE).mean((1, 3))
dx = (np.roll(high, -1, 1) - np.roll(high, 1, 1)) / (2 * LONG / W); dy = np.gradient(high, 2 * R / H, axis=0)
n = np.stack([-dx, -dy, np.ones_like(dx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
# red, with one dark and one pale strand each way: two thin lines that wind round it. ROUND strands on, it is the same strand again
red, dark, pale = np.array((142, 60, 45.)), np.array((46, 37, 40.)), np.array((152, 130, 102.)); k = strand % ROUND
colour = np.where((k == 2)[..., None], pale, np.where(((k == 7) | (k == 8))[..., None], dark, red))
rng = np.random.default_rng(3); colour = colour * (1 + .05 * threads + rng.normal(0, .05, threads.shape))[..., None]
colour = colour.reshape(H, FINE, W, FINE, 3).mean((1, 3)); lin = np.where(colour / 255 < .04045, colour / 255 / 12.92, ((colour / 255 + .055) / 1.055) ** 2.4).mean((0, 1))
print('mean linear colour', lin.round(3))
Image.fromarray(colour.clip(0, 255).astype(np.uint8)[::-1]).save('Assets/Art/Climb/rope_d.jpg', quality=93, subsampling=0)
Image.fromarray(((n * .5 + .5) * 255).round().astype(np.uint8)[::-1]).save('Assets/Art/Climb/rope_n.jpg', quality=95, subsampling=0)
# where the sky does not reach: between the stitches, and towards the sides, where the rope hides half of it and lies on the rock. In the shade nothing else shows that it is round
open_ = ((.35 + .65 * lump) * (.30 + .70 * np.sqrt(1 - s * s))).reshape(H, FINE, W, FINE).mean((1, 3)); full = np.full_like(open_, 255)
Image.fromarray(np.stack([full * 0, open_ * 255, full * .5, full * .15], -1).round().astype(np.uint8)[::-1], 'RGBA').save('Assets/Art/Climb/rope_m.png')
