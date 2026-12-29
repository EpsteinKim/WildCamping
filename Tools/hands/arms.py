#!/usr/bin/env python3
"""Reads arms-<deed>.csv (HandsReview.Arms, one line a frame, the eye's axes, metres): where the arms lie in the picture and how the chain moves.
python3 Tools/hands/arms.py Logs/hands/<number> [field of view, 65]
Shares are of the picture: x 0 left to 1 right, y 0 bottom to 1 top. `slope`: the forearm against level, seen; `sleeve`: share of the picture that a sleeve of our girth covers."""
import csv, math, pathlib, sys
F = 1 / math.tan(math.radians(float(sys.argv[2]) if len(sys.argv) > 2 else 65) / 2); WIDE = 16 / 9
sub = lambda a, b: [x - y for x, y in zip(a, b)]
size = lambda a: math.sqrt(sum(x * x for x in a))
seen = lambda p: (.5 + p[0] / max(p[2], .02) * F / WIDE / 2, .5 + p[1] / max(p[2], .02) * F / 2)
def bend(a, b): return math.degrees(math.acos(max(-1, min(1, sum(x * y for x, y in zip(a, b)) / (size(a) * size(b))))))
def cloth(s, e, w):  # discs along upper arm and forearm, painted on a coarse raster
    N, M = 96, 54; on = set()
    for a, b, r0, r1, n in ((s, e, .062, .052, 40), (e, [x + (y - x) * .85 for x, y in zip(e, w)], .052, .038, 40)):
        for k in range(n + 1):
            p = [x + (y - x) * k / n for x, y in zip(a, b)]
            if p[2] < .05: continue
            u, v = seen(p); r = (r0 + (r1 - r0) * k / n) / p[2] * F / 2
            for j in range(max(0, int((v - r) * M)), min(M, int((v + r) * M) + 1)):
                for i in range(max(0, int((u - r / WIDE) * N)), min(N, int((u + r / WIDE) * N) + 1)):
                    if (((i + .5) / N - u) * WIDE) ** 2 + ((j + .5) / M - v) ** 2 <= r * r: on.add((i, j))
    return on, N * M
for deed in ("rest", "walk", "cast", "wind", "strike", "lift"):
    path = pathlib.Path(sys.argv[1]) / f"arms-{deed}.csv"
    if not path.exists(): continue
    rows = [[float(x) for x in r] for r in csv.reader(open(path))]; print(f"\n== {deed}")
    for side in (1, 0):
        at = lambda i, k: rows[i][1 + side * 9 + k * 3:4 + side * 9 + k * 3]
        for i in range(5, len(rows), 12):
            s, e, w = at(i, 0), at(i, 1), at(i, 2); a, b = seen(e), seen(w); on, all_ = cloth(s, e, w)
            print(f"  {'LR'[side]} {rows[i][0]:4.1f}s wrist {b[0]:5.2f} {b[1]:5.2f}  elbow {a[0]:5.2f} {a[1]:5.2f} ({e[0]:5.2f} {e[1]:5.2f} {e[2]:5.2f} m)  shoulder {s[0]:5.2f} {s[1]:5.2f} {s[2]:5.2f}  slope {math.degrees(math.atan2(w[1] / w[2] - e[1] / max(e[2], .05), abs(w[0] / w[2] - e[0] / max(e[2], .05)))):4.0f}  elbow bent {bend(sub(e, s), sub(w, e)):3.0f}  sleeve {len(on) / all_ * 100:3.0f} %")
        for k, n in enumerate(("shoulder", "elbow", "wrist")):
            print(f"  {'LR'[side]} {n:8} goes {100 * max(size(sub(at(i, k), at(0, k))) for i in range(len(rows))):5.1f} cm, fastest {max(60 * size(sub(at(i, k), at(i - 1, k))) for i in range(1, len(rows))):5.2f} m/s at {max(range(1, len(rows)), key=lambda i: size(sub(at(i, k), at(i - 1, k)))) / 60:.2f}")
