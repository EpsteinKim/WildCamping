#!/usr/bin/env python3
"""When chest, elbow and wrist are at their fastest in the throw: python3 Tools/hands/leads.py Logs/hands/<number>   (a real one: chest, 0.07 s, wrist; CMU 79_35)"""
import csv, math, sys
R = [[float(x) for x in r] for r in csv.reader(open(sys.argv[1] + "/arms-cast.csv"))]
v = lambda i, o: 60 * math.dist(R[i][o:o + 3], R[i - 1][o:o + 3])
yaw = [math.degrees(math.atan2(-(r[12] - r[3]), r[10] - r[1])) for r in R]
span = range(50, 90); at = lambda f: max(span, key=f)
print(f"chest turned {max(yaw):.0f} to {min(yaw):.0f}, fastest {60 * max(yaw[i - 1] - yaw[i] for i in span):.0f} deg/s at {at(lambda i: yaw[i - 1] - yaw[i]) / 60:.2f}; elbow {v(at(lambda i: v(i, 13)), 13):.2f} m/s at {at(lambda i: v(i, 13)) / 60:.2f}; wrist {v(at(lambda i: v(i, 16)), 16):.2f} m/s at {at(lambda i: v(i, 16)) / 60:.2f}")
print("chest, wrist by frame:", *(f"{yaw[i]:.0f}/{v(i, 16):.1f}" for i in range(54, 76, 2)))
