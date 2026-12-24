"""Chalk of earlier climbers on a hold, 55 by 45 cm (ChalkBuilder.cs lays it on the rock; the hold's lip runs across at 0.62 of the height).
As on real boulders: brightest in a small patch along the lip, thinning out all round into a veil without a rim, sitting on the raised grain so that
the rock shows through everywhere, smeared down over the face below by thumbs and fingers; the rock beside it a shade darker with the grease of hands.

Tools/blender.sh --factory-startup -b -P Tools/make_chalk.py -- <out.png> [seed]"""
import struct
import sys
import zlib

import numpy as np

out, seed = sys.argv[sys.argv.index("--") + 1], int((sys.argv[sys.argv.index("--") + 2:] or [4])[0])
SIZE = 512
rng = np.random.default_rng(seed)
v, u = np.mgrid[1:-1:SIZE * 1j, -1:1:SIZE * 1j]  # row 0 is the top


def noise(across, down):
    """Smooth noise from 0 to 1 with so many cells across and down the picture."""
    g = rng.random((down + 2, across + 2))
    x, y = (u + 1) / 2 * across, (1 - v) / 2 * down
    i, j = x.astype(int), y.astype(int)
    fx, fy = (t * t * (3 - 2 * t) for t in (x - i, y - j))
    return (g[j, i] * (1 - fx) + g[j, i + 1] * fx) * (1 - fy) + (g[j + 1, i] * (1 - fx) + g[j + 1, i + 1] * fx) * fy


def rough(cells, down=0.8):
    return sum(noise(int(cells * 2 ** k), max(1, int(cells * down * 2 ** k))) / 2 ** k for k in range(3)) / 1.75


wu, wv = u + 0.7 * (rough(3) - 0.5), v - 0.24 + 0.5 * (rough(3) - 0.5)
core = np.exp(-(wu / 0.5) ** 2 - (wv / np.where(wv > 0, 0.15, 0.3)) ** 2) * np.clip(rough(5) * 2.4 - 0.4, 0.25, 1)
below = np.exp(-(wu / 0.42) ** 2 - ((wv + 0.42) / 0.36) ** 2) * np.clip(0.5 * rough(4) + 0.9 * noise(9, 3) - 0.15, 0.2, 1)  # thumbs and slipping fingers on the face under it: from the ground only that is seen
veil = np.exp(-(wu / 0.66) ** 2 - ((wv + 0.08) / 0.42) ** 2) * np.clip(rough(4) * 2.2 - 0.45, 0.15, 1)
powder = 0.8 * core + 0.58 * below + 0.36 * veil
grain = 0.35 * rough(16) + 0.4 * rough(48) + 0.25 * rng.random((SIZE, SIZE))
grain = np.clip((grain - grain.mean()) / grain.std() * 0.25 + 0.5, 0, 1)
white = 0.86 * np.clip(powder * (0.35 + 1.2 * grain) + 0.25 * core * grain, 0, 0.86)  # most on what stands out, a breath of it in the pits
grease = 0.45 * np.exp(-((wu + 0.25) / 0.6) ** 2 - ((wv + 0.12) / 0.45) ** 2) * np.clip(rough(4) * 2 - 0.55, 0, 1)
rim = np.clip((1 - np.maximum(abs(u), abs(v))) * 7, 0, 1)
alpha = white + grease * (1 - white)
share = (white / np.maximum(alpha, 1e-4))[..., None]
colour = np.array([0.13, 0.11, 0.095]) * (1 - share) + np.array([0.85, 0.85, 0.845]) * share
picture = (np.clip(np.dstack([colour, alpha * rim]), 0, 1) * 255 + 0.5).astype(np.uint8)
rows = b"".join(b"\0" + row.tobytes() for row in picture)
piece = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
open(out, "wb").write(b"\x89PNG\r\n\x1a\n" + piece(b"IHDR", struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)) + piece(b"IDAT", zlib.compress(rows, 9)) + piece(b"IEND", b""))
print(f"CHALK {out}: white over half {np.mean(white > 0.5):.3f} of the picture, over a tenth {np.mean(white > 0.1):.3f}, most {white.max():.2f}")
