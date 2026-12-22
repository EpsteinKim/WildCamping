"""Two minutes at a fishing place as the ear gets them, laid out from the timers and conditions in the code (Ambience singers and
bees, Waterside heights and spate, FishingSounds.Waiting, NightWater, AnimalSounds via Wildlife, Tarn), with each sound's level at
the ear in dB (its loudest 400 ms, the code's volume, distance). Beds are steady levels. Lull, the shared rule for rare sounds, is
applied as in Assets/Scripts/Sound/Lull.cs: a rare sound or a bout begins only 15 s after the last call (times Spacing), after
three in a minute only 30 s after, never while a fish is at the bait or 8 s after; refused, it tries again 3 to 8 s later.
A model, not a recording: what it says about spacing holds; the levels are good to a few dB. python3 Tools/sound/places_sim.py [-v]"""
import random, math, sys
VERBOSE = "-v" in sys.argv
def db(v): return 20 * math.log10(max(v, 1e-6))
def g(near, dist): return 1 if dist <= near else near / dist
LOUD = {"song": -20, "chip": -29, "drum": -26, "trunk": -24, "owl": -22, "loon": -21, "bee": -27, "swallow": -28, "crow": -22, "bark": -21,
        "ptarmigan": -24, "stone": -24, "restcreak": -33, "linetick": -36, "pawl": -35, "moth": -34, "dimple": -39, "rise": -32, "gulp": -33,
        "pebbles": -27, "slap": -26, "clack": -30, "drop": -31, "bell": -27}
BAND_OF_BITE = {"clack", "pawl", "linetick", "moth", "chip", "swallow", "dimple"}  # in the band of the plucks or of the bell
FREQUENT = {"pebbles", "slap", "clack", "drop"}           # beds made of events, not held by Lull
TELLING = {"rise", "gulp", "dimple", "bell", "stone"}     # they tell the angler something, or are the world's own; never held
def place(name, seed):
    random.seed(seed)
    G = []  # name, every (lo, hi), volume, near, distance, bout (count lo, hi, gap lo, hi) or None, rare
    def add(n, every, vol, near, dist, bout=None): G.append([n, every, vol, near, dist, bout])
    spacing, bite = 1, []
    if name == "brook, early morning":
        beds = {"brook": -30, "trees": -34}
        for i in range(4): add("song", (20, 60), 0.6, 20, 45, (2, 6, 2.5, 8))
        add("drum", (150, 420), 0.6, 35, 80, (2, 3, 8, 20)); add("chip", (3, 16), 0.3, 8, 10); add("trunk", (40, 130), 0.45, 7, 20, (1, 3, 2, 9))
        add("rise", (20, 60), 0.6, 6, 12); add("pawl", (18, 50), 0.35, 1.5, 0.6); add("linetick", (40, 90), 0.35, 1.2, 0.6)
    if name == "lake shore, noon":
        beds = {"lapping": -24, "wind": -31}
        for i in range(2): add("song", (20 / 0.15, 60 / 0.15), 0.35, 20, 50, (2, 5, 2.5, 8))
        add("pebbles", (1.6, 3.8), 0.4, 2.5, 4); add("bee", (70, 200), 0.35, 1.5, 2); add("swallow", (3, 10), 0.24, 6, 12)
        add("crow", (14, 50), 0.2, 20, 80); add("chip", (6, 20), 0.3, 8, 12); add("rise", (25, 70), 0.6, 6, 15)
        add("pawl", (18, 50), 0.35, 1.5, 0.6); add("linetick", (25, 60), 0.4, 1.2, 0.6)
    if name == "tarn, night":
        beds = {"ridge wind": -38, "lapping": -42, "rill": -44}
        add("bark", (60, 200), 0.35, 60, 220); add("stone", (45, 160), 0.5, 40, 120); add("pawl", (18, 50), 0.35, 1.5, 0.6)
    if name == "tarn, dusk":
        beds = {"ridge wind": -38, "lapping": -40, "rill": -44}
        add("ptarmigan", (150, 330), 0.5, 30, 80); add("stone", (45, 160), 0.5, 40, 120); add("pawl", (18, 50), 0.35, 1.5, 0.6)
    if name == "night ledger, brook after rain":
        beds = {"brook in spate": -27, "crickets": -38, "tree drip": -40, "lantern": -45}
        add("clack", (1.2 / 1.3, 4.5 / 1.3), 0.4, 2.5, 6); add("drop", (1, 4), 0.25, 1.5, 4)
        add("owl", (50, 170), 1, 25, 80, (2, 5, 4, 10)); add("restcreak", (18, 50), 0.35, 1.5, 1.5); add("pawl", (36, 100), 0.35, 1.5, 0.6)
        add("moth", (8, 25), 0.3, 0.8, 3)
        bite = [70 + 1.2 * k for k in range(6)]
    if name == "boat at anchor, breeze":
        beds = {"hull": -33, "wind": -30, "lapping far": -45}
        add("slap", (1.0, 3.8), 0.35, 2, 1.5); add("loon", (90, 260), 0.8, 70, 200, (1, 3, 7, 20)); add("rise", (25, 70), 0.6, 6, 20)
        add("linetick", (20, 45), 0.45, 1.2, 0.6); add("pawl", (30, 80), 0.35, 1.5, 0.6)
    if name == "plunge pool":
        beds = {"roar": -26, "spray": -38, "trees": -36}
        spacing = 4
        for i in range(3): add("song", (20, 60), 0.6, 20, 40, (2, 6, 2.5, 8))
        add("chip", (3, 16), 0.3, 8, 10); add("trunk", (40, 130), 0.45, 7, 20, (1, 3, 2, 9))
        add("pawl", (18, 50), 0.35, 1.5, 0.6); add("linetick", (40, 90), 0.35, 1.2, 0.6)
    # timeline: each generator asks at its own times; Lull decides
    asks = []
    for i, (n, every, vol, near, dist, bout) in enumerate(G): asks.append([random.uniform(0, every[1] * 0.5), i])
    recent, ev = [-999, -999, -999], []
    busy = (bite[0] - 0.5, bite[-1] + 8) if bite else None
    while asks:
        asks.sort(); t, i = asks.pop(0)
        if t >= 120: continue
        n, every, vol, near, dist, bout = G[i]
        lvl = LOUD[n] + db(vol * g(near, dist))
        inbusy = busy and busy[0] <= t <= busy[1]
        if n in FREQUENT:
            if not (n == "clack" and inbusy): ev.append((t, n, lvl))
            asks.append([t + random.uniform(*every), i]); continue
        if n not in TELLING:
            since = t - recent[2]
            if inbusy or since < 15 * spacing or (t - recent[0] < 60 and since < 30 * spacing):
                asks.append([t + random.uniform(3, 8), i]); continue
            recent = [recent[1], recent[2], t]
        tt = t
        for k in range(random.randint(bout[0], bout[1]) if bout else 1):
            if tt < 120: ev.append((tt, n, lvl))
            if n not in TELLING: recent[2] = max(recent[2], tt)  # Lull.Still: the rest counts from the last call
            tt += random.uniform(bout[2], bout[3]) if bout else 0
        asks.append([tt + random.uniform(*every), i])
    for b in bite: ev.append((b, "bell", LOUD["bell"] + db(0.7)))
    ev.sort()
    return beds, ev, bite
def judge(name, seeds=range(1, 9)):
    rows = []
    for s in seeds:
        beds, ev, bite = place(name, s)
        starts, last = [], -99
        for t, n, l in ev:  # a bout counts once
            if n in FREQUENT or n == "bell": continue
            if n == "song" and t - last < 9: last = t; continue
            if n == "song": last = t
            starts.append((t, n))
        quiet = [0] + [t for t, n, l in ev if n not in FREQUENT] + [120]
        longest = max(b - a for a, b in zip(quiet, quiet[1:]))
        pairs = sum(1 for a, b in zip(starts, starts[1:]) if b[0] - a[0] < 3 and a[1] not in TELLING and b[1] not in TELLING)
        near_bite = sum(1 for t, n, l in ev if n in BAND_OF_BITE and bite and bite[0] - 1 <= t <= bite[-1] + 2)
        rare = sum(1 for t, n in starts if n not in TELLING)
        songs = [x for x in starts if x[1] == "song"]
        ends = []
        bouts, cur = [], None
        for t, n, l in ev:
            if n != "song": continue
            if cur and t - cur[1] < 9: cur[1] = t
            else:
                if cur: bouts.append(cur)
                cur = [t, t]
        if cur: bouts.append(cur)
        gaps = [b[0] - a[1] for a, b in zip(bouts, bouts[1:])]
        rows.append((rare, len(starts) - rare, pairs, longest, near_bite, min(gaps) if gaps else 0))
    avg = [sum(r[k] for r in rows) / len(rows) for k in range(6)]
    return beds, avg, place(name, 1)[1]
if __name__ == "__main__":
    print("| place (beds dB) | rare sounds or bouts in 2 min | telling ones (rises, gulps, stones) | pairs under 3 s | longest stretch of only water and wind | in the bite's band during a bite | shortest rest between bird bouts |")
    print("|---|---|---|---|---|---|---|")
    for name in ["brook, early morning", "lake shore, noon", "tarn, night", "tarn, dusk", "night ledger, brook after rain", "boat at anchor, breeze", "plunge pool"]:
        beds, avg, ev = judge(name)
        print(f"| {name} ({', '.join(f'{k} {v}' for k, v in beds.items())}) | {avg[0]:.1f} | {avg[1]:.1f} | {avg[2]:.1f} | {avg[3]:.0f} s | {avg[4]:.1f} | {avg[5]:.0f} s |")
        if VERBOSE: print("   " + " ".join(f"{t:.0f}s {n} {l:.0f}" for t, n, l in ev if n not in FREQUENT))
