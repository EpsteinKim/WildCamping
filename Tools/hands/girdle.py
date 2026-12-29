#!/usr/bin/env python3
"""How far and how fast each shoulder goes from where it rests: python3 Tools/hands/girdle.py Logs/hands/<number> [...]   (arms-*.csv; a collar bone gives 4 to 6 cm, the rest is the chest turning and leaning)"""
import csv, math, pathlib, sys
for run in sys.argv[1:]:
    print(run)
    for f in sorted(pathlib.Path(run).glob("arms-*.csv")):
        R = [[float(x) for x in r] for r in csv.reader(open(f))]; line = ""
        for name, o, x in (("left", 1, -.21), ("right", 10, .21)):
            off = [math.dist(r[o:o + 3], (x, -.31, -.07)) for r in R]; i = off.index(max(off))
            v = [60 * math.dist(a[o:o + 3], b[o:o + 3]) for a, b in zip(R, R[1:])]; k = v.index(max(v))
            line += f"  {name} {100 * off[i]:4.1f} cm at {R[i][0]:.2f} ({', '.join(f'{100 * (a - b):.0f}' for a, b in zip(R[i][o:o + 3], (x, -.31, -.07)))}), {v[k]:.2f} m/s at {R[k + 1][0]:.2f}"
        print(f"  {f.stem[5:]:7}{line}")
