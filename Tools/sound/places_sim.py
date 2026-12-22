"""Two minutes at six fishing places as the ear gets them: rare sounds by the timers and conditions in the code (Ambience, Waterside,
FishingSounds, NightWater, AnimalSounds/Birds, Tarn), levels in dB at the ear (clip loudness + volume + distance), beds as constant levels.
With RULE the shared rule is applied: no rare sound within GAP s of another, none while a fish is at the bait."""
import random, math, sys
RULE = "--rule" in sys.argv
GAP = 6.0
def db(v): return 20 * math.log10(max(v, 1e-6))
def g(near, dist): return 1 if dist <= near else near / dist
# name: (clip loudest-400ms dB, band)
CLIP = {"song": (-20, "2-5k"), "chip": (-29, "5-8k"), "alarm": (-24, "2.6-5k"), "drum": (-26, "0.3-3k"), "trunk": (-24, "0.2-0.9k"),
        "owl": (-22, "0.5-1.8k"), "loon": (-21, "0.5-2.2k"), "bee": (-27, "0.2-2k"), "swallow": (-28, "3-7k"), "crow": (-22, "0.5-2k"),
        "raven": (-20, "0.3-3.5k"), "bark": (-21, "0.5-2.6k"), "ptarmigan": (-24, "0.3-3k"), "stone": (-24, "0.2-3k"),
        "restcreak": (-33, "0.4-1.5k"), "linetick": (-36, "3.6-7.4k"), "pawl": (-35, "2-6k"), "moth": (-34, "3-6k"), "dimple": (-39, "1.3-2k"),
        "rise": (-32, "0.9-2.6k"), "pebbles": (-27, "0.3-9k"), "slap": (-26, "0.15-2k"), "clack": (-30, "0.6-2.3k"), "plink": (-27, "1.3-2.6k"),
        "drop": (-31, "0.3-5k"), "bite": (-31, "0.6-1.7k"), "bell": (-27, "2.9-9k")}
FREQUENT = {"song", "pebbles", "slap", "clack", "plink", "drop", "chip"}  # beds of events, not 'rare'
def run(place, seed=3):
    random.seed(seed)
    gens = []  # (name, first, interval(), level(), bout (count, gap) or None)
    P = place
    def add(name, every, vol, near, dist, bout=None, first=None): gens.append([name, first if first is not None else random.uniform(0, every[1] * 0.5), every, vol, near, dist, bout])
    beds = {}
    bite_at = []
    if P == "brook morning":
        beds = {"brook (glide, riffle)": -30, "trees, wind": -34}
        for i in range(4): add("song", (6, 40), 0.6, 20, 45, bout=(random.randint(2, 8), (2.5, 8)))
        add("drum", (150, 420), 0.6, 35, 80, bout=(3, (8, 20)), first=40)
        add("chip", (3, 16), 0.3, 8, 10)
        add("trunk", (40, 130), 0.45, 7, 20, bout=(3, (2, 9)))
        add("rise", (20, 60), 0.6, 6, 12)
        add("pawl", (18, 50), 0.35, 1.5, 0.6); add("linetick", (40, 90), 0.35, 1.2, 0.6)
    if P == "lake noon":
        beds = {"lapping": -24, "wind, trees": -31, "grasshoppers": -40}
        add("pebbles", (1.6, 3.8), 0.4, 2.5, 4)
        for i in range(2): add("song", (6, 40), 0.35, 20, 50, bout=(random.randint(2, 5), (2.5, 8)))
        add("bee", (70, 200), 0.35, 1.5, 2)
        add("swallow", (3, 10), 0.4 * 0.6, 6, 12)
        add("crow", (14, 50), 0.4 * 0.5, 20, 80)
        add("rise", (25, 70), 0.6, 6, 15)
        add("pawl", (18, 50), 0.35, 1.5, 0.6); add("linetick", (25, 60), 0.4, 1.2, 0.6)
    if P == "tarn night":
        beds = {"lapping (calm)": -42, "ridge wind": -38, "rill": -44}
        add("bark", (60, 200), 0.35, 60, 220); add("stone", (45, 160), 0.5, 40, 120)
        add("pawl", (18, 50), 0.35, 1.5, 0.6)
    if P == "night ledger, brook after rain":
        beds = {"brook in spate": -27, "crickets": -38, "tree drip": -40, "lantern hiss": -45}
        add("clack", (1.2 / 1.3, 4.5 / 1.3), 0.4, 2.5, 6)
        add("drop", (1, 4), 0.25, 1.5, 4)
        add("owl", (50, 170), 1, 25, 80, bout=(4, (4, 10)))
        add("restcreak", (18, 50), 0.35, 1.5, 1.5); add("pawl", (36, 100), 0.35, 1.5, 0.6)
        add("moth", (8, 25), 0.3, 0.8, 3); add("dimple", (16, 50), 0.8, 3, 3)
        bite_at = [70, 71.2, 72.4, 73.6, 74.8, 76.0]  # a fish at the bait: tings every ~1.2 s
    if P == "boat at anchor":
        beds = {"hull chuckle": -33, "open wind": -30, "lapping far": -45}
        add("slap", (1.2 / 1.2, 4.5 / 1.2), 0.35, 2, 1.5)
        add("loon", (90, 260), 0.8, 70, 200, bout=(3, (7, 20)))
        add("rise", (25, 70), 0.6, 6, 20)
        add("linetick", (20, 45), 0.45, 1.2, 0.6); add("pawl", (30, 80), 0.35, 1.5, 0.6)
    if P == "plunge pool":
        beds = {"roar": -26, "spray on stones": -38, "wind, trees": -36}
        for i in range(3): add("song", (6, 40), 0.6, 20, 40, bout=(random.randint(2, 6), (2.5, 8)))
        add("chip", (3, 16), 0.3, 8, 10); add("trunk", (40, 130), 0.45, 7, 20, bout=(3, (2, 9)))
        add("pawl", (18, 50), 0.35, 1.5, 0.6); add("linetick", (40, 90), 0.35, 1.2, 0.6)
    events = []
    last_rare = -99
    for gname, first, every, vol, near, dist, bout in gens:
        t = first
        while t < 120:
            n, gap = (bout[0], bout[1]) if bout else (1, None)
            tt = t
            for k in range(n):
                if tt >= 120: break
                events.append([tt, gname, CLIP[gname][0] + db(vol * g(near, dist))])
                tt += random.uniform(*gap) if gap else 0
            t = tt + random.uniform(*every)
    for b in bite_at: events.append([b, "bell", CLIP["bell"][0] + db(0.7)])
    events.sort()
    if RULE:
        kept, last = [], -99
        busy = [(bite_at[0] - 0.5, bite_at[-1] + 8)] if bite_at else []
        for e in events:
            t, n, l = e
            inbusy = any(a <= t <= b for a, b in busy)
            if n == "clack" and inbusy: continue  # Waterside holds the knocks while a fish is at the bait
            if n in FREQUENT or n == "bell": kept.append(e); continue
            if inbusy: continue
            if t - last < GAP:
                continue
            last = t; kept.append(e)
        events = kept
    return beds, events
for place in ["brook morning", "lake noon", "tarn night", "night ledger, brook after rain", "boat at anchor", "plunge pool"]:
    beds, ev = run(place)
    rare = [e for e in ev if e[1] not in FREQUENT and e[1] != "bell"]
    over = sum(1 for a, b in zip(rare, rare[1:]) if b[0] - a[0] < 3)
    times = [0] + [e[0] for e in ev if e[1] not in {"pebbles", "slap", "clack", "drop"}] + [120]
    longest = max(b - a for a, b in zip(times, times[1:]))
    bellband = [e for e in ev if e[1] in {"linetick", "pawl", "moth", "swallow", "alarm", "chip", "dimple", "clack", "plink"} and any(abs(e[0] - b) < 2 for b in ([70, 71.2, 72.4, 73.6, 74.8, 76.0] if "ledger" in place else []))]
    print(f"## {place}: beds " + ", ".join(f"{k} {v}" for k, v in beds.items()))
    print("   " + " ".join(f"{t:.0f}s {n} {l:.0f}" for t, n, l in ev if n not in {"pebbles", "slap", "clack", "drop"})[:900])
    print(f"   frequent: " + ", ".join(f"{n} x{sum(1 for e in ev if e[1]==n)}" for n in ["pebbles", "slap", "clack", "drop", "song", "chip"] if any(e[1]==n for e in ev)))
    print(f"   rare {len(rare)}, rare pairs under 3 s apart {over}, longest stretch with only water and wind {longest:.0f} s, in bell/bite band near the bite {len(bellband)}")
