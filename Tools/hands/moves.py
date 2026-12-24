#!/usr/bin/env python3
"""Reads move-<deed>-<rod>.csv (HandsReview.Deeds, one line a frame, the player's axes, metres): what jumps, what leads, what slips.
python3 Tools/hands/moves.py Logs/hands/<number>"""
import csv, math, pathlib, sys

COLUMNS = {"eye": 2, "rod": 5, "dir": 8, "tip": 11, "l_shoulder": 14, "l_elbow": 17, "l_wrist": 20, "l_up": 23, "l_onrod": 26,
           "r_shoulder": 29, "r_elbow": 32, "r_wrist": 35, "r_up": 38, "r_onrod": 41, "knob": 44}


def sub(a, b): return [x - y for x, y in zip(a, b)]
def size(a): return math.sqrt(sum(x * x for x in a))
def turned(a, b): return math.degrees(math.acos(max(-1, min(1, sum(x * y for x, y in zip(a, b)) / (size(a) * size(b) or 1)))))


for path in sorted(pathlib.Path(sys.argv[1]).glob("move-*.csv")):
    rows = [[float(x) for x in r] for r in csv.reader(open(path))]
    at = lambda name, i: rows[i][COLUMNS[name]:COLUMNS[name] + 3]
    t = [r[0] for r in rows]
    print(f"\n== {path.stem}  {len(rows)} frames")
    for name in ("eye", "l_shoulder", "l_elbow", "l_wrist", "r_shoulder", "r_elbow", "r_wrist"):
        v = [[60 * x for x in sub(at(name, i), at(name, i - 1))] for i in range(1, len(rows))]
        speed = [size(x) for x in v]
        jolt = sorted(((size(sub(v[i], v[i - 1])), t[i + 1]) for i in range(1, len(v))), reverse=True)[:3]
        top = max(range(len(speed)), key=speed.__getitem__)
        span = max(size(sub(at(name, i), at(name, 0))) for i in range(len(rows)))
        print(f"  {name:10} fastest {speed[top]:5.2f} m/s at {t[top + 1]:.2f}  goes {span * 100:5.1f} cm  worst change in a frame " + "  ".join(f"{j:.2f} m/s at {w:.2f}" for j, w in jolt))
    for name in ("dir", "l_up", "r_up"):
        w = [60 * turned(at(name, i), at(name, i - 1)) for i in range(1, len(rows))]
        jolt = sorted(((abs(w[i] - w[i - 1]), t[i + 1]) for i in range(1, len(w))), reverse=True)[:3]
        top = max(range(len(w)), key=w.__getitem__)
        print(f"  {name:10} fastest {w[top]:5.0f} deg/s at {t[top + 1]:.2f}" + " " * 29 + "  ".join(f"{j:.0f} deg/s at {x:.2f}" for j, x in jolt))
    slip = [size(sub(at("r_onrod", i), at("r_onrod", 0))) * 1000 for i in range(len(rows))]
    print(f"  right hand slides on the rod {max(slip):.1f} mm, most at {t[slip.index(max(slip))]:.2f}")
    turning = [(size(at("knob", i)) * 1000, t[i]) for i in range(len(rows)) if rows[i][1] > 0.1]
    if turning: print(f"  pads to the knob while winding {min(turning)[0]:.0f} to {max(turning)[0]:.0f} mm (worst at {max(turning)[1]:.2f}), winding up to {max(r[1] for r in rows):.2f} turns/s")
