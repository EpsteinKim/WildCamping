"""What the old journey (save.json beside this, in the form of 297302d) lost on its way through the game: compare.py <the save written at quitting>.
The base is a save of that build (journey "notebook"); most parts were filled in by hand. The player and the lantern stand on the gravel in the plunge pool, which is gone,
and the last catch was in the hands at quitting. Lists may have grown; what lives on by the clock (MOVING) need only be there."""
import base64, json, os, sys

MOVING = {"day", "fire", "warmth", "warmthDeep", "player", "lantern", "boat", "old 무지개송어", "old 산천어", "pot", "stone"}

def parts(path): return {p["name"]: json.loads(p["data"])["value"] for p in json.load(open(path))["parts"]}

def lost(a, b, at):
    if isinstance(a, dict):
        for k in a: yield from lost(a[k], b[k], f"{at}.{k}") if isinstance(b, dict) and k in b else [f"{at}.{k} is gone"]
    elif isinstance(a, list):
        if len(b) < len(a): yield f"{at}: {len(a)} became {len(b)}"
        for i, (x, y) in enumerate(zip(a, b)): yield from lost(x, y, f"{at}[{i}]")
    elif isinstance(a, (int, float)) and not isinstance(a, bool):
        if abs(a - b) > 1e-3 * max(1, abs(a)): yield f"{at}: {a} became {b}"
    elif at == "map.land":
        x, y = base64.b64decode(a), base64.b64decode(b)
        known = lambda b: sum(bin(v).count("1") for v in b)
        if len(x) != len(y) or known(y) < known(x) / 4: yield f"map.land: of {known(x)} drawn squares {known(y)} are left"  # the land is smaller since 2026-12-23
    elif a != b: yield f"{at}: {a} became {b}"

old, new = parts(os.path.join(os.path.dirname(os.path.abspath(__file__)), "save.json")), parts(sys.argv[1])
def moved(p):
    """Where a place on the first land lies now: only the brook's (Land.Stream) and the camp's, which stays, occur here."""
    return {**p, "x": p["x"] + 154, "z": p["z"] + 332} if p["z"] < -400 else p
for n in ("pressure", "fishMemory"):
    for one in old[n]: one["at"] = moved(one["at"])
old["map"]["way"] = [{**s, **moved(s)} for s in old["map"]["way"]]
held = old["catches"][-1]
held["released"] = True  # it was in the hands, not in the bag
wrong = [f"the part {n} is gone" for n in old if n not in new]
for n in old:
    if n == "firewood" and n in new: old[n]["y"] = max(old[n]["y"], new[n]["y"])  # new rounds lie at the block as soon as the player is 90 m off (Chopper), as here
    if n in new and n not in MOVING: wrong += lost(old[n], new[n], n)
wrong += [f"{n} counts as kept" for n in new if n.startswith("old ") and new[n]["kept"]]
if new["day"] < old["day"]: wrong.append("the clock went back")
for w in wrong: print("WRONG", w)
if not wrong: print(f"ok    all {len(old)} parts of the old save are in the new one")
