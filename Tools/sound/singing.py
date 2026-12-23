"""How far the line's singing (Fishing/hum) stands out while it is wound against a running fish, as FishingSounds plays it: the level of
its strongest partial over everything else in the same third of an octave, for Worn 0 to 1. The other sounds of that moment: reel, drag and
strain at the code's volumes, and the lake with the wind, still and blowing. 0 dB is heard by one who listens, +6 by anyone, +12 stands
in front. No distance or masking across bands: good to a few dB. python3 Tools/sound/singing.py"""
import array, math, os, wave
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Audio/")
lerp = lambda a, b, t: a + (b - a) * min(1, max(0, t))
into = lambda a, b, v: min(1, max(0, (v - a) / (b - a)))
db = lambda p: 10 * math.log10(max(p, 1e-12))
def clip(name, seconds=4):
    w = wave.open(A + name + ".wav"); n = w.getnchannels()
    return [v / 32768 for v in array.array("h", w.readframes(int(seconds * w.getframerate())))[::n]]
known = {}
def power(name, f):
    """Mean power of a clip in the third of an octave about f."""
    f = round(f / 20) * 20
    if (name, f) in known: return known[name, f]
    x = known.setdefault(name, None) or clip(name); known[name] = x
    for _ in range(2):  # twice, for steeper sides
        w = 2 * math.pi * f / 48000; a = math.sin(w) / (2 * 4.3); c = math.cos(w)
        y1 = y2 = x1 = x2 = 0; out = []
        for v in x:
            y = (a * (v - x2) + 2 * c * y1 - (1 - a) * y2) / (1 + a)
            x2, x1, y2, y1 = x1, v, y1, y; out.append(y)
        x = out
    known[name, f] = sum(v * v for v in x[4800:]) / (len(x) - 4800)
    return known[name, f]
def moment(worn, blow, now):
    parts = 1 / lerp(1 / 20, 1 / 8, worn)
    load = into(4, parts, 8)
    # Before, the clip was 10 dB quieter and only the load counted.
    if now: volume, pitch = singing(worn, load)
    else: edge = into(0.62, 0.95, load); volume, pitch = edge * edge * 0.6 * 10 ** (-10 / 20), lerp(0.9, 1.35, edge)
    best = -99
    for partial in (1180, 1775, 2370):
        f = partial * pitch
        rest = [("Fishing/reel", 0.3, 1.19), ("Fishing/drag", 0.55, 1), ("Fishing/strain", lerp(0.05, 0.8, load), lerp(0.8, 1.45, load)),
                ("Ambience/lake_calm", lerp(1, 0.6, blow), 1), ("Ambience/lake_waves", lerp(0.15, 1, blow), 1), ("Ambience/wind_open", 0.15 + 0.75 * blow, 1)]
        best = max(best, db(power("Fishing/hum", partial) * volume ** 2) - db(sum(power(n, f / p) * v * v for n, v, p in rest)))
    return volume, pitch, best
def singing(worn, load):
    """The same as in FishingSounds.Update."""
    edge = max(into(0.62, 0.95, load), into(0.15, 1, worn))
    return edge ** 0.4, lerp(0.9, 1.5, edge)
if __name__ == "__main__":
    print("Worn   before: volume pitch  still  blowing     now: volume pitch  still  blowing")
    for i in (0, 2, 3, 3.5, 4, 5, 6, 7, 8, 9, 10):
        row = f"{i / 10:4.2f}"
        for now in (False, True):
            v, p, still = moment(i / 10, 0, now); row += f"           {v:4.2f}  {p:4.2f} {still:6.1f} {moment(i / 10, 1, now)[2]:6.1f}"
        print(row)
