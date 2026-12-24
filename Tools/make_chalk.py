"""Chalk of earlier climbers on a hold: four marks in one picture, two by two, each some 65 by 52 cm (ChalkBuilder.cs lays them on the rock; the hold's
lip runs across at 0.62 of a mark's height). As on real boulders: brightest where the fingers took the lip, thinning out all round into a veil without a
rim, sitting on the raised grain so that the rock shows through everywhere, smeared down over the face below by thumbs and slipping fingers; the rock
beside it a shade darker with the grease of hands.

Tools/blender.sh --factory-startup -b -P Tools/make_chalk.py -- <out.png>"""
import struct
import sys
import zlib

import numpy as np

out = sys.argv[sys.argv.index("--") + 1]
SIZE = 512
rng = np.random.default_rng(4)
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


def mark(wide, tips, lip, smear, veiled):
    """wide: half the width of the lip used; tips: where fingers pressed; lip, smear, veiled: how much there, on the face below, all round."""
    wu, wv = u + 0.5 * (rough(3) - 0.5), v - 0.24 + 0.4 * (rough(3) - 0.5)
    edge = np.exp(-(wu / wide) ** 4 - (wv / np.where(wv > 0, 0.09, 0.14)) ** 2) * np.clip(rough(6) * 2.6 - 0.6, 0.1, 1)
    fingers = np.zeros_like(u)
    for at in tips:  # 2 cm wide, 4 to 7 long, each a little askew and slid down
        x, y, long = at + rng.uniform(-0.02, 0.02), rng.uniform(-0.06, 0.04), rng.uniform(0.1, 0.2)
        d = wv - y
        fingers = np.maximum(fingers, rng.uniform(0.65, 1) * np.exp(-((wu - x - 0.25 * d) / 0.05) ** 2 - (d / np.where(d > 0, 0.08, long)) ** 2))
    below = np.exp(-(wu / (wide * 0.9)) ** 2 - ((wv + 0.4) / 0.36) ** 2) * np.clip(0.3 * rough(4) + 1.3 * noise(10, 2) - 0.3, 0.3, 1)  # from the ground only that is seen
    veil = np.exp(-(wu / (wide * 1.35)) ** 2 - ((wv + 0.1) / 0.42) ** 2) * np.clip(rough(4) * 2.2 - 0.45, 0.15, 1)
    powder = lip * np.maximum(0.6 * edge, fingers) + smear * below + veiled * veil
    # It holds on the raised grain and leaves the pits bare: far off that is a grey veil, near by the rock is seen between the specks.
    grain = 0.25 * rough(18, 1.2) + 0.4 * rough(60, 1.2) + 0.35 * noise(230, 230)
    grain = np.argsort(np.argsort(grain, axis=None)).reshape(SIZE, SIZE) / SIZE ** 2  # evenly spread from 0 to 1
    powder = np.clip(powder, 0, 0.85)
    white = powder * (0.52 + 0.4 * np.clip((grain - 1 + powder) / 0.9 + 0.3, 0, 1))
    grease = 0.45 * np.exp(-((wu + 0.2) / (wide * 1.3)) ** 2 - ((wv + 0.12) / 0.45) ** 2) * np.clip(rough(4) * 2 - 0.55, 0, 1)
    alpha = white + grease * (1 - white)
    share = (white / np.maximum(alpha, 1e-4))[..., None]
    colour = np.array([0.13, 0.11, 0.095]) * (1 - share) + np.array([0.93, 0.93, 0.92]) * share
    print(f"CHALK white over half {np.mean(white > 0.5):.3f} of the mark, over a tenth {np.mean(white > 0.1):.3f}, most {white.max():.2f}")
    return np.dstack([colour, alpha * np.clip((1 - np.maximum(abs(u), abs(v))) * 7, 0, 1)])


hand = np.arange(4) * 0.12 - 0.18
marks = [
    mark(0.46, [*(hand - 0.06), *(hand + 0.2)], 1.0, 0.62, 0.5),  # an edge both hands take
    mark(0.42, hand, 1.0, 0.66, 0.46),  # one hand, slipped down
    mark(0.62, [*(hand - 0.3), *(hand + 0.28)], 0.95, 0.56, 0.52),  # a long lip
    mark(0.52, [*hand, 0.3], 1.0, 1.1, 0.75),  # one hand, much used: more cloud than fingers
]
picture = (np.clip(np.vstack([np.hstack(marks[:2]), np.hstack(marks[2:])]), 0, 1) * 255 + 0.5).astype(np.uint8)
rows = b"".join(b"\0" + row.tobytes() for row in picture)
piece = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
open(out, "wb").write(b"\x89PNG\r\n\x1a\n" + piece(b"IHDR", struct.pack(">IIBBBBB", 2 * SIZE, 2 * SIZE, 8, 6, 0, 0, 0)) + piece(b"IDAT", zlib.compress(rows, 9)) + piece(b"IEND", b""))
