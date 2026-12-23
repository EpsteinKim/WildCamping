"""Blender: the rowing boat and its oar, all made here. All of it is one wood, from one scan (Tools/camp/fetch.py ph hinoki_planks), weathered here; wet, dirt and wear are laid over the whole boat on its second layout.
Tools/blender.sh --factory-startup -b -P Tools/make_boat.py -- Assets/Art/Boat <folder of fetch.py> [look <folder>] [grey <folder>: the shape alone in grey, nothing is written into the game]
Measures are in Unity's axes: x right, y up from the waterline, z to the bow."""
import bpy, bmesh, sys, os, math
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import picture, save, linear, srgb, mix, ease, noise, over, bumps, mask, sample, TAU

args = sys.argv[sys.argv.index('--') + 1:]; out = kit.out = os.path.abspath(args[0]); src = os.path.abspath(args[1]); os.makedirs(out, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
rng = np.random.default_rng(8)
PLANK = [(i / 5 + .01, (i + 1) / 5 - .01) for i in range(5)]
CLEAN = [(a + .012, b - .034) for a, b in PLANK]   # without the grime of the lap
STERN, BOW, STRAKES, SKIN, THICK = -1.9, 1.95, 6, .013, .015

# ---------------------------------------------------------------- pictures: five planks side by side, 0.7 m across and 2.2 m along
def planks(name, asset, column, turned, stretch, colour, smooth):
    """`column(i)`: where in the scan the i-th plank lies across; `stretch`: scan lengths in 2.2 m; `turned`: its grain runs across the picture."""
    W, H = 1024, 2048; y, x = (np.mgrid[0:H, 0:W] + .5) / np.array([H, W])[:, None, None]; i = np.floor(x * 5).astype(int); f = x * 5 - i; a, b = (np.array([column(k)[q] for k in range(5)])[i] for q in (0, 1)); u, v = a + (b - a) * f, y * stretch + i * .37
    if turned: u, v = v, u
    get = lambda kind, e='jpg': sample(picture(f'{src}/{asset}/{kind}.{e}')[..., :3], u, v); n = get('nor_gl')
    if turned: n = np.stack([n[..., 1], 1 - n[..., 0], n[..., 2]], -1)
    m = lambda *r: noise(np.random.default_rng(31), (H, W), *r); c, rough = colour(linear(get('Diffuse')), i, m), get('Rough')[..., 0]
    save(f'{name}_d.jpg', srgb(c)); save(f'{name}_n.jpg', n); save(f'{name}_m.png', mask(get('AO')[..., 0], np.clip(smooth(1 - rough), .03, .8), 1))   # blue 1: HDRP lays the wear of boat_worn on only where it stands; at 0 none of it was ever seen in the game; 
def pine(c, i, m):
    """Knotty softwood after some years out: honey where it is fresh, grey-brown where sun and rain had it, each plank in its own measure."""
    f = (np.arange(c.shape[1]) + .5) / c.shape[1] * 5 % 1; lum = c.mean(-1, keepdims=True); honey = (c * .66 + lum * .34) * np.array((1.20, 1.05, .98)); grey = lum * np.array((1.06, .87, .66))
    old = np.clip(np.array((.46, .70, .36, .58, .82))[i] + .20 * m(260, 45) + .10 * m(70, 3), .08, .95); wood = mix(honey, grey, old) * np.array((1.0, .90, 1.10, .96, .86))[i][..., None] * (1 + .07 * m(90, 20))[..., None] * (1 - ease(1.0, 2.4, m(70, 7))[..., None] * np.array((.22, .30, .38)))
    lap = f[None, :] + .008 * m(30, 40); return wood * ((1 - .34 * ease(.80, .925, lap)) * (1 - .66 * ease(.918, .934, lap)))[..., None]   # darker towards the lap, its last 4 mm grimy: a sharp line (boat_worn is far too coarse for it)
if 'grey' not in args: planks('boat_plank', 'hinoki_planks', lambda k: (lambda t: (1 - (t + 1) / 13 + .006, 1 - t / 13 - .006))((2, 6, 5, 3, 7)[k]), True, 2.2 / 1.89, pine, lambda s: s * .7 + .04)   # boards 4 and 9 of the scan show the same knots twice

# ---------------------------------------------------------------- lines of the hull
def beam(z): return .68 * (1 - max(0, (z + .1) / 2.05) ** 2.4) if z > -.1 else .68 * (1 - .27 * ((-.1 - z) / 1.8) ** 2)
def sheer(z): return .32 + .17 * max(0, z / BOW) ** 2 + .07 * max(0, -z / 1.9) ** 2
def keel(z): return -.14 + .05 * max(0, -z / 1.9) ** 2 + (max(0, z - 1.15) / .8) ** 2.6 * .62
def section(z, u):
    """The round section amidships and aft."""
    h, k, a = sheer(z), min(keel(z), sheer(z) - .02), u * math.pi / 2; return np.array([(beam(z) + .012) * math.sin(a) ** .85, k + (h - k) * (1 - math.cos(a)) ** .92])
# The edges of the planks, 0 at the keel to STRAKES at the sheer. Amidships the planks are equally wide; forward each edge runs fair to its own place on the stem,
# as in any real clinker boat. When all of them ran to the stem's head they gathered there in pleats.
MID = -.1
_u = np.linspace(0, 1, 400); _g = np.concatenate([[0], np.cumsum([np.linalg.norm(section(MID, q) - section(MID, r)) for q, r in zip(_u, _u[1:])])]); SHARE = np.interp(np.linspace(0, 1, STRAKES + 1), _g / _g[-1], _u)
HEAD = [-.14, -.092, .004, .108, .222, .346, sheer(BOW)]   # heights at which they meet the stem
LAND = [1.12] + [1.15 + .8 * ((y + .14) / .62) ** (1 / 2.6) for y in HEAD[1:-1]] + [BOW]
HALF = .017   # half the stem where the planks end in it
def edge(j, z):
    """The edge j of the planks at z, no further than the stem."""
    if j == 0: return np.array([HALF, keel(min(z, LAND[0])) if z < LAND[0] else keel(z)])
    if z >= LAND[j]: return np.array([HALF, max(HEAD[j], keel(z))])
    if j == STRAKES: return np.array([max(beam(z) + .012, HALF), sheer(z)])
    if z <= MID: return section(z, SHARE[j])
    m = section(MID, SHARE[j]); t = (z - MID) / (LAND[j] - MID); return np.array([m[0] + (HALF - m[0]) * t ** (1.75 + .11 * j), m[1] + (HEAD[j] - m[1]) * t ** 2.3])
def skin(z, u, off=0):
    """The plank line at u, 0 keel to 1 sheer, moved outwards by `off`. Between two edges a plank is flat."""
    j = min(int(u * STRAKES), STRAKES - 1); f = u * STRAKES - j; p, q = edge(j, z), edge(j + 1, z); d = q - p
    while np.linalg.norm(d) < 1e-4 and j < STRAKES - 1: j += 1; d = edge(j + 1, z) - p
    n = np.array([d[1], -d[0]]); n /= np.linalg.norm(n) + 1e-9; return np.array([*(p + (q - p) * f + n * off), z])
def rivet(i, z):
    """Where a rivet's head sits outside: 13 mm over the lower edge of plank i, in the middle of the lap. Its point and the way it faces, in the section at z."""
    low, high = edge(i, z), edge(i + 1, z); low = low + (edge(i - 1, z) - low) / np.linalg.norm(edge(i - 1, z) - low) * .020; d = high - low; w = np.linalg.norm(d); n = np.array([d[1], -d[0]]) / w; k = .013 / w
    return low + d * k + n * THICK * (1 - k) * float(np.clip((1 - (z - STERN) / (LAND[i] - STERN)) / .07, 0, 1)), n
def inside(z, y):
    """Half the width between the planks at a height."""
    lo, hi = 0, 1
    for _ in range(30): m = (lo + hi) / 2; lo, hi = (m, hi) if skin(z, m)[1] < y else (lo, m)
    return skin(z, lo, -SKIN)[0]

# ---------------------------------------------------------------- solids
def CHAMFER(w, t, by=.003):
    """Corners of a board of width w and thickness t with their edges worn off, as shares of both."""
    x, y = .5 - by / w, .5 - by / t; return ((-x, -.5), (x, -.5), (.5, -y), (.5, y), (x, .5), (-x, .5), (-.5, y), (-.5, -y))
class Solid:
    def __init__(s): s.v, s.f, s.uv, s.m, s.mats = [], [], [], [], []
    def slot(s, name):
        if name not in s.mats: s.mats.append(name)
        return s.mats.index(name)
    def loft(s, rings, mat, caps=True, plank=None, face=False, taper=False, under=0):
        """Closed rings of equal size, joined one to the next. Grain runs from ring to ring."""
        n, c, base = len(rings), len(rings[0]), len(s.v); u0, u1 = plank or CLEAN[rng.integers(5)]; v = rng.random(); way = 1 if mat == 'rope' else rng.choice((-1, 1)); m = s.slot(mat)
        for r in rings: s.v += [(-p[0], -p[2], p[1]) for p in r]
        along = [0]
        for a, b in zip(rings, rings[1:]): along.append(along[-1] + np.linalg.norm(np.mean(b, 0) - np.mean(a, 0)) / 2.2)
        along = [a * way for a in along]   # every other plank from its other end
        edge = [0]
        for k in range(c): edge.append(edge[-1] + np.linalg.norm(np.subtract(rings[n // 2][(k + 1) % c], rings[n // 2][k])))
        wide = [u0 + (u1 - u0) * (1 - abs(2 * e / edge[-1] - 1)) for e in edge]
        if mat == 'rope': wide = [k / c for k in range(c + 1)]; along = [a * 2.2 / .066 for a in along]   # one turn of its strands to the picture
        if mat == 'oar_wood': along = [a * .5 for a in along]   # shafts are split along the grain: drawn out, the slant of the scan goes
        if mat == 'boat_iron': along = [a * 8 for a in along]   # a rivet's rim is 2 mm high: a sliver of the picture otherwise
        share = [min(1, sum(np.linalg.norm(np.subtract(r[(k + 1) % c], r[k])) for k in range(c)) / edge[-1]) if taper else 1 for r in rings]; at = lambda i, k: u1 - (u1 - wide[k]) * share[i]   # a plank that narrows shows less of its picture, not a squeezed one
        for i in range(n - 1):
            for k in range(c):
                j = (k + 1) % c; e0, e1 = ((u1 - .006, u1 - .001),) * 2 if taper and k in (3, 7) else [[at(q, r) + under * (k < 3) for r in (k, k + 1)] for q in (i, i + 1)]; s.f.append([base + q for q in (i * c + k, i * c + j, (i + 1) * c + j, (i + 1) * c + k)]); s.m.append(m)
                s.uv.append([(e0[0], v + along[i]), (e0[1], v + along[i]), (e1[1], v + along[i + 1]), (e1[0], v + along[i + 1])])
        if caps:
            for i in ((0, n - 1) if caps is True else (n - 1,)): s.f.append([base + i * c + k for k in range(c)]); s.m.append(m); s.uv.append([(u0 + (u1 - u0) * (p[1] - face[0]) / (face[1] - face[0]), v + p[0] / 2.2) for p in rings[i]] if face else [(u0 + (u1 - u0) * (.5 + .1 * math.cos(k * TAU / c)), v + .007 * math.sin(k * TAU / c)) for k in range(c)])
    def dome(s, c, n, r, h, mat, u):
        """The head of a nail."""
        t = np.array([0, 0, 1.]); w = np.cross(n, t); w /= np.linalg.norm(w); base, m, v = len(s.v), s.slot(mat), rng.random(); ring = [(math.cos(q), math.sin(q)) for q in np.arange(6) * TAU / 6]
        s.v += [(-p[0], -p[2], p[1]) for p in [c + (t * x + w * y) * r for x, y in ring] + [c + n * h]]
        for k in range(6): j = (k + 1) % 6; s.f.append([base + k, base + j, base + 6]); s.m.append(m); s.uv.append([(u + r * ring[k][0] / 2, v + r * ring[k][1] / 2.2), (u + r * ring[j][0] / 2, v + r * ring[j][1] / 2.2), (u, v)])
    def board(s, a, b, across, thick, mat, rough=.002):
        a, b, w, t = (np.array(x, float) for x in (a, b, across, thick))
        s.loft([[e + w * i + t * j + rng.normal(0, rough, 3) for i, j in CHAMFER(np.linalg.norm(w), np.linalg.norm(t))] for e in (a, a + (b - a) * .25, (a + b) / 2, a + (b - a) * .75, b)], mat)
    def tube(s, points, radii, mat, sides=10, flat=None, plank=None):
        pts = [np.array(p, float) for p in points]; rings = []; side = None
        for i, p in enumerate(pts):
            d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d)
            if side is None: side = np.cross(d, (0, 1, 0) if abs(d[1]) < .9 else (1, 0, 0))
            side = side - d * side.dot(d); side /= np.linalg.norm(side); up = np.cross(side, d); r = radii[i] if hasattr(radii, '__len__') else radii
            rx, ry = r if hasattr(r, '__len__') else (r, r)
            rings.append([p + side * math.cos(q) * rx + up * math.sin(q) * ry for q in np.arange(sides) * 2 * math.pi / sides])
        s.loft(rings, mat, plank=plank)
    def done(s, name, smooth=40):
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, v)) for v in s.v], [], s.f)
        m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([c for f in s.uv for c in f], np.float32).ravel())
        for x in s.mats: m.materials.append(bpy.data.materials.get(x) or bpy.data.materials.new(x))
        m.polygons.foreach_set('material_index', s.m); m.update()
        b = bmesh.new(); b.from_mesh(m); bmesh.ops.recalc_face_normals(b, faces=b.faces); bmesh.ops.dissolve_degenerate(b, dist=1e-5, edges=b.edges); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4], ngon_method='BEAUTY'); print('THIN', [(m.materials[f.material_index].name, [tuple(round(x, 4) for x in v.co) for v in f.verts]) for f in b.faces if f.calc_area() < 1e-7]); b.to_mesh(m); b.free()
        o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth)); return o

def lod(o, name, faces):
    c = bpy.data.objects.new(name, o.data.copy()); bpy.context.scene.collection.objects.link(c)
    b = bmesh.new(); b.from_mesh(c.data); heads = [v for v in b.verts if len(v.link_faces) == 6 and all(len(e.other_vert(v).link_faces) == 2 for e in v.link_edges)]; bmesh.ops.delete(b, geom=list({w for v in heads for w in [v, *(e.other_vert(v) for e in v.link_edges)]}), context='VERTS'); b.to_mesh(c.data); b.free()   # nail heads are for near by
    d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / sum(len(p.vertices) - 2 for p in c.data.polygons))
    bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d')
    b = bmesh.new(); b.from_mesh(c.data); bmesh.ops.dissolve_degenerate(b, dist=1e-5, edges=b.edges); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS')
    left = set(b.faces)   # a part that collapsed inside out is turned back
    while left:
        part, more = set(), [left.pop()]
        while more: f = more.pop(); part.add(f); near = {g for e in f.edges for g in e.link_faces} & left; left -= near; more += near
        mid = sum((v.co for f in part for v in f.verts), start=b.verts[:][0].co * 0) / sum(len(f.verts) for f in part)
        if sum((f.calc_center_median() - mid).dot(f.normal) * f.calc_area() for f in part) < 0: bmesh.ops.reverse_faces(b, faces=list(part))
    b.to_mesh(c.data); b.free()
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40)); return c   # what is folded sharper now needs its edges again

def export(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    print('BOAT', name, [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x, 2) for x in o.dimensions]) for o in obs])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

# ---------------------------------------------------------------- the boat
def slack(points, n):
    P = np.array([points[0], *points, points[-1]], float); out_ = []
    for i in range(1, len(P) - 2):
        for t in np.arange(n) / n: a, b_, c, d = P[i - 1:i + 3]; out_.append(tuple(.5 * (2 * b_ + (c - a) * t + (2 * a - 5 * b_ + 4 * c - d) * t * t + (3 * b_ - a - 3 * c + d) * t ** 3)))
    return out_ + [tuple(P[-1])]
b = Solid(); zs = np.concatenate([np.linspace(STERN, 1.1, 20), np.linspace(1.2, BOW - .015, 12)]); ts = 1 - (1 - np.linspace(0, 1, 28)) ** 1.25   # closer together where they bend, at the bow
for s in (-1, 1):
    side = np.array([s, 1, 1])
    for i in range(STRAKES):
        rings = []; on = lambda j, t: (lambda z: np.array([*edge(j, z), z]))(STERN + t * (LAND[j] - STERN)); unit = lambda v: v / (np.linalg.norm(v) + 1e-9)
        for t in ts:
            # Each plank laps 2 cm over the one below and stands out there by its own thickness, bevelled into it at the stem. A ledge of 1 cm lets sunlight leak past the shadow, so the one below is bevelled too.
            low, high = on(i, t), on(i + 1, t); ahead = unit(on(i, min(t + .01, 1)) - on(i, max(t - .01, 0)) + on(i + 1, min(t + .01, 1)) - on(i + 1, max(t - .01, 0))); n = unit(np.cross(unit(high - low), ahead)); n = n if n[0] > 0 or n[1] < 0 else -n; gain = float(ease(1, .93, t)) * (i > 0)
            if i: low = low + unit(on(i - 1, t) - low) * .020
            # As it is built: the inner face of a plank sits on the outer face of the one below. The planks meet at an angle, so what is left of the lower one stands out inside as a ledge of some 5 mm.
            wide = np.linalg.norm(high - low); at = (0, .45, 1 - min(.4, .012 / max(wide, 1e-3)), 1); lift = lambda k: THICK * (1 - k) * gain
            outer = [low + (high - low) * k + n * lift(k) for k in at]; inner = [low + (high - low) * k + n * (lift(k) - THICK + .003 * (k == 1 and i < STRAKES - 1)) for k in at[::-1]]
            for p in outer + inner: p[0] = max(p[0], .006)
            rings.append([p * side for p in outer + inner])
        b.loft(rings, 'boat_plank', plank=PLANK[(i * 2 + (s > 0)) % 5], taper=True, under=.0275 * (i < STRAKES - 1))   # outside, the dark line of the picture lies right under the lap of the next plank
    # Gunwale: a rail on either side of the top plank. Its worn edges are 3 mm: on a wider slope the sun's shadow breaks up into ticks.
    rail = np.linspace(STERN - .02, BOW - .03, 26); path = [np.array([max(beam(z) + .008, .02), sheer(z) + .006, z]) for z in rail]
    rings = []
    for i, p in enumerate(path):
        d = path[min(i + 1, 25)] - path[max(i - 1, 0)]; d /= np.linalg.norm(d); w = np.array([d[2], 0, -d[0]]); w /= np.linalg.norm(w)
        rings.append([(p + w * x + np.array([0, y, 0])) * side for x, y in ((-.038, -.02), (.028, -.024), (.032, .013), (.029, .016), (-.035, .016), (-.038, .013))])
    b.loft(rings, 'boat_wood', plank=CLEAN[2])
    for z in np.arange(-1.6, 1.5, .29):  # ribs
        # A flat lath of 28 by 12 mm, bent hot in one sweep: it touches the planks at the laps only, and light stops under it in between.
        at = lambda j, off: (skin(z, max(j / STRAKES - 1e-4, 0), off) + skin(z, min(j / STRAKES, 1), off)) / 2; ease_ = lambda P: [P[0]] + [.12 * a_ + .76 * b_ + .12 * c_ for a_, b_, c_ in zip(P, P[1:], P[2:])] + [P[-1]]
        under, over_ = (slack(ease_([at(j, off) for j in (.12, 1, 2, 3, 4, 5, 6)]), 3) for off in (-.0145, -.0265))
        b.loft([[np.array([c[0], c[1], z + w]) * side for c, w in ((p, -.014), (p, .014), (q, .014), (q, -.014))] for p, q in zip(under, over_)], 'boat_wood', plank=CLEAN[rng.integers(5)])
        for j in range(1, STRAKES): p, q = np.array(under[3 * j]), np.array(over_[3 * j]); b.dome(q * side, (q - p) / np.linalg.norm(q - p) * side, .0055, .0018, 'boat_iron', .5)
    # Copper rivets along every lap, a head outside and a rove inside, every third through a rib.
    for h, z in enumerate(np.arange(-1.6, 1.4, .29 / 3)):
        for i in range(1, STRAKES):
            if z > LAND[i] - .1: continue
            c, n = rivet(i, z); b.dome(np.array([*c, z]) * side, np.array([*n, 0]) * side, .005, .0014, 'boat_iron', .5)
            if h % 3: u = (i - .085) / STRAKES; c = skin(z, u, -SKIN - .0022); n = skin(z, u, -SKIN - .0034) - c; b.dome(c * side, n / np.linalg.norm(n) * side, .005, .0012, 'boat_iron', .5)
    # Where the oar lies: a block shaped to the rail and an iron rowlock in it.
    x, y = beam(.4) + .004, sheer(.4) + .022; rings = []
    for z in (.265, .285, .31, .4, .49, .515, .535):
        p, d = np.array([beam(z) + .004, sheer(z) + .012, z]), np.array([beam(z + .01) - beam(z - .01), 0, .02]); w = np.array([d[2], 0, -d[0]]) / np.hypot(d[0], d[2]); t = float(np.interp(z, (.265, .285, .31, .49, .515, .535), (.018, .030, .038, .038, .030, .018)))
        rings.append([(p + w * i * .058 + np.array([0, t * (j + .5) - .004 * (j < 0), 0])) * side for i, j in CHAMFER(.058, t)])
    b.loft(rings, 'boat_wood', plank=CLEAN[2])
    b.board((x * s, y + .0285, .365), (x * s, y + .0285, .435), (.036, 0, 0), (0, .008, 0), 'boat_iron', 0)
    b.tube([(x * s, y + .02, .4), (x * s, y + .045, .4)], .009, 'boat_iron', 8)
    b.tube([(x * s, y + .045 + .042 - .042 * math.cos(a) + (.02 if abs(a) > 1.9 else 0), .4 + .038 * math.sin(a)) for a in np.linspace(-2.1, 2.1, 13)], [.005, .0095, *[.0088, .0082, .0078, .0075, .0072, .0075, .0078, .0082, .0088], .0095, .005], 'boat_iron', 8)
b.loft([[(x, y, z) for x, y in ((-.016, -.185), (.016, -.185), (.016, keel(z) + .012), (-.016, keel(z) + .012))] for z in np.linspace(STERN, 1.12, 10)], 'boat_wood')  # keel, deeper aft where the bottom rises
# Stem: a grown timber with the planks' ends let into its sides, and its inner half between them.
foot = [np.array([0, keel(z), z]) for z in np.linspace(1.02, BOW, 14)] + [np.array([0, sheer(BOW) + .055, BOW + .022])]; rings = []
for i, p in enumerate(foot):
    d = foot[min(i + 1, 14)] - foot[max(i - 1, 0)]; d /= np.linalg.norm(d); o_ = np.array([0, -d[2], d[1]]); rings.append([p + np.array([x, 0, 0]) + o_ * y for x, y in ((-.013, .036), (.013, .036), (.024, .012), (.024, -.030), (-.024, -.030), (-.024, .012))])
b.loft(rings, 'boat_wood')
lip = [skin(STERN, u) for u in np.linspace(0, 1, STRAKES + 1)]; ys, xs = [p[1] for p in lip], [p[0] for p in lip]   # transom: four boards, each a hair thicker than the one below: a ledge that looks up catches the sun through the shadow
for k, (y0, y1) in enumerate(((ys[0], -.012), (-.016, .114), (.110, .244), (.240, ys[-1]))):
    side = [(np.interp(y, ys, xs), y) for y in [y0, *[y for y in ys if y0 + .01 < y < y1 - .01], y1]]; ring = [np.array([x, y, 0]) for x, y in side[::-1]] + [np.array([-x, y, 0]) for x, y in side]
    b.loft([[p + np.array([0, 0, z]) for p in ring] for z in (STERN - .012, STERN + .013 + .002 * k)], 'boat_wood', plank=CLEAN[(3, 0, 4, 1)[k]], face=(y0, y1))
b.board((-.5, sheer(STERN) + .005, STERN), (.5, sheer(STERN) + .005, STERN), (0, 0, .045), (0, .03, 0), 'boat_wood')
for s in (-1, 1):   # quarter knees tie the rail to the transom
    wall = lambda z: beam(z) - .028; a, c, e = np.array([wall(STERN) - .17, STERN + .015]), np.array([wall(STERN), STERN + .015]), np.array([wall(STERN + .19), STERN + .19]); rings = []
    for t in np.linspace(0, 1, 11):
        o_ = a + (c - a) * 2 * t if t < .5 else np.array([wall(STERN + .015 + .175 * (2 * t - 1)), STERN + .015 + .175 * (2 * t - 1)]); q = (a + (0, .016)) * (1 - t) ** 2 + (c + (-.05, .05)) * 2 * t * (1 - t) + (e + (-.016, 0)) * t * t; y = sheer(o_[1])
        rings.append([np.array([p[0] * s, y + h, p[1]]) for p, h in ((o_, -.012), (o_, .015), (q, .013), (q, -.010))])
    b.loft(rings, 'boat_wood', plank=CLEAN[2])
FLOOR = -.065   # Rower's Sole stands on it
def bed(z):
    """Half the width between the ribs' inner faces at the underside of the floorboards."""
    return next(p[0] for p in (skin(z, u, -.027) for u in np.linspace(.02, 1, 200)) if p[1] > FLOOR - .012)
for i in range(-2, 3):
    wide, at = (.105, i * .115) if abs(i) < 2 else (.05, i * .0985); fits = [z for z in np.linspace(-1.75, 1.2, 60) if bed(z) > abs(at) + wide / 2]; b.board((at, FLOOR - .006, fits[0]), (at, FLOOR - .006, fits[-1]), (wide, 0, 0), (0, .012, 0), 'planks_grey')
for z, y, n in ((-1.5, .18, 3), (-.15, .18, 2), (1.1, .2, 2)):  # thwarts
    for k in range(n):
        zz = z + (k - (n - 1) / 2) * .135; ring = [np.array([0, y - .014 + .028 * j, zz + .128 * i]) for i, j in CHAMFER(.128, .028)]; b.loft([[q * (0, 1, 1) + np.array([(inside(q[2], q[1]) - .016) * e, 0, 0]) + rng.normal(0, .0012, 3) * (abs(e) < 1) for q in ring] for e in (-1, -.5, 0, .5, 1)], 'planks_warm', plank=CLEAN[(k * 2 + int(z * 3 + 5)) % 5])   # cut to the slope of the planking
for s in (-1, 1):   # the risers they rest on run along the ribs
    b.loft([[np.array([(inside(z, h + .034 * j) - .016 - .020 * (.5 - i)) * s, h + .034 * j, z]) for i, j in CHAMFER(.02, .034)] for z in np.linspace(-1.78, 1.3, 16) for h in [np.interp(z, (.2, 1.0), (.152, .172)) - .017]], 'boat_wood', plank=CLEAN[1])
for z, y, n in ((-1.5, .18, 3), (-.15, .18, 2), (1.1, .2, 2)):   # two nails in each end
    for k in range(n):
        for e in (-.034, .036):
            zz = z + (k - (n - 1) / 2) * .135 + e
            for s in (-1, 1): x = (inside(zz, y) - .040) * s; b.loft([[(x + math.cos(q) * r, y + h, zz + math.sin(q) * r) for q in np.arange(6) * TAU / 6] for r, h in ((.0058, -.001), (.004, .0022))], 'boat_iron')
for z, y in ((-.15, .18), (1.01, .2)):   # a grown knee holds each end of a thwart to the side, along a rib and up to the rail
    for s in (-1, 1):
        wall = lambda h: inside(z, h) - .015; up = sheer(z) - .018; foot, corner, arm = np.array([wall(y) - .17, y - .002]), np.array([wall(y), y - .002]), np.array([wall(up), up]); bend = corner + (-.055, .052); rings = []
        for t in np.linspace(0, 1, 11):
            o_ = foot + (corner - foot) * 2 * t if t < .5 else np.array([wall(corner[1] + (arm[1] - corner[1]) * (2 * t - 1)), corner[1] + (arm[1] - corner[1]) * (2 * t - 1)]); f0, a0 = foot + (.004, .017), arm + (-.024, 0); q = f0 * (1 - t) ** 2 + bend * 2 * t * (1 - t) + a0 * t * t
            rings.append([np.array([c[0] * s, c[1], z + w]) for c, w in ((o_, -.018), (o_, .018), (q, .015), (q, -.015))])
        b.loft(rings, 'boat_wood', plank=CLEAN[3])
b.tube([(0, FLOOR, -.15), (0, .155, -.15)], .022, 'boat_wood', 8)  # post under the middle thwart
wander = lambda i, q: .5 * math.sin(i * .137 + q) + .5 * math.sin(i * .071 + 2.3 * q)   # loops dropped by hand: none lies on the one below
coil = [(.02 + .022 * wander(i, 1) + (.145 + .028 * wander(i, 4)) * math.cos(i * .42), FLOOR + .012 + .0008 * i + .004 * (1 + wander(i, 6)), .72 + .025 * wander(i, 2.5) + (.12 + .02 * wander(i, 5)) * math.sin(i * .42)) for i in range(62)]
b.tube(coil[:-1] + slack([coil[-1], (.12, FLOOR + .02, .93), (.05, -.052, 1.1), (-.03, -.04, 1.28), (.0, .02, 1.48), (.012, .13, 1.66), (.005, .28, 1.8), (0, sheer(1.85) - .01, 1.86)], 4), .0085, 'rope', 8)
b.tube([(.03 * math.cos(a), sheer(1.84) - .02 + .03 * math.sin(a), 1.87) for a in np.linspace(0, 6.1, 12)], .005, 'boat_iron', 6)
hull = b.done('boat_LOD0')
if 'grey' in args:
    folder = args[args.index('grey') + 1]; os.makedirs(folder, exist_ok=True); hull.data.materials.clear(); m = bpy.data.materials.new('clay'); m.use_nodes = True; p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); p.inputs['Base Color'].default_value = (.42, .42, .42, 1); p.inputs['Roughness'].default_value = .8; hull.data.materials.append(m); hull.data.polygons.foreach_set('material_index', [0] * len(hull.data.polygons)); kit.move(hull, kit.Matrix.Translation((0, 0, .19)))
    print('GREY', kit.tris(hull)); kit.sky((.8, 0, .9), 4.2)
    # Blender's axes: the bow lies at -y. Seat to stern as one rows, seat to bow, above, side, bow.
    for n, eye, to, lens in (('seat-stern', (0, .1, 1.05), (0, 1.5, .1), 75), ('seat-bow', (0, .1, 1.05), (0, -1.5, .25), 75), ('above', (.0, .5, 4.4), (0, .02, .1), 56), ('side', (2.9, -1.6, .95), (0, -.1, .25), 50), ('bow', (1.25, -2.5, .75), (.05, -1.35, .3), 50), ('bow-in', (.1, -.55, 1.15), (0, -1.6, .3), 60)): kit.shoot(f'{folder}/grey-{n}.jpg', eye, to, lens)
    sys.exit()

# ---------------------------------------------------------------- what years on the lake left, over the whole boat
def baked(o, size, node):
    """What a shader node gives at every point of the model, on the layout now active."""
    m = bpy.data.materials.new('bake'); m.use_nodes = True; t = m.node_tree; e = t.nodes.new('ShaderNodeEmission'); g = t.nodes.new('ShaderNodeNewGeometry'); t.links.new(g.outputs[node], e.inputs[0]); t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0]); return shot(o, size, m, 'EMIT', 1)
def shot(o, size, m, kind, samples):
    i = bpy.data.images.new('b', size, size, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; p = m.node_tree.nodes.new('ShaderNodeTexImage'); p.image = i; m.node_tree.nodes.active = p; c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c); c.data.materials.clear(); c.data.materials.append(m)
    c.data.polygons.foreach_set('material_index', [0] * len(c.data.polygons)); o.hide_render = True; bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; bpy.ops.object.bake(type=kind, margin=8); a = np.empty(size * size * 4, np.float32); i.pixels.foreach_get(a); bpy.data.objects.remove(c); o.hide_render = False; return a.reshape(size, size, 4)[..., :3]
def second(o, name, stain):
    d = o.data; d.uv_layers.new(name='UV2'); d.uv_layers['UV2'].active = True; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.0015); bpy.ops.object.mode_set(mode='OBJECT')
    uv = np.empty(2 * len(d.loops), np.float32); d.uv_layers['UV2'].data.foreach_get('uv', uv); d.uv_layers['UV2'].data.foreach_set('uv', .022 + .978 * uv)   # the lower left corner stays free for the oar
    N = 2048 if name == 'boat_worn' else 512; P, Q = baked(o, N, 'Position'), baked(o, N, 'Normal'); m = bpy.data.materials.new('ao'); m.use_nodes = True; bpy.context.scene.world = bpy.context.scene.world or bpy.data.worlds.new('w'); ao = shot(o, N, m, 'AO', 48)[..., 0]
    x, y, z = -P[..., 0], P[..., 2], -P[..., 1]; nx, ny = -Q[..., 0], Q[..., 2]; dark, wet = stain(x, y, z, nx, ny, ao); half = np.full((N, N), .5); dark[:42, :84] = wet[:42, :84] = 0; dark[:42, 42:84], wet[:42, 42:84] = -.62, .30; save(name + '.png', np.stack([.5 + .5 * np.clip(dark, -1, 1), half, .5 + .5 * np.clip(wet, -1, 1), half], -1)); d.uv_layers['UVMap'].active = True
GRID = np.random.default_rng(12).standard_normal((32, 32, 32))
def cloud(x, y, z, size):
    """Smooth noise in space, so that a stain goes on from one plank to the next."""
    p = [q / size + 100 for q in (x, y, z)]; i = [np.floor(q).astype(int) for q in p]; f = [(q - k) ** 2 * (3 - 2 * (q - k)) for q, k in zip(p, i)]; total = 0
    for a in (0, 1):
        for b_ in (0, 1):
            for c in (0, 1): total = total + GRID[(i[0] + a) % 32, (i[1] + b_) % 32, (i[2] + c) % 32] * (f[0] if a else 1 - f[0]) * (f[1] if b_ else 1 - f[1]) * (f[2] if c else 1 - f[2])
    return total * 1.7
BEDS = np.linspace(-1.75, 1.2, 30); BEDS = BEDS, [bed(z) for z in BEDS]
def years(x, y, z, nx, ny, ao):
    """Dark (-) or rubbed pale (+), and wet (+) or dry. The game lays dark on by its square: .3 is hardly seen, .5 is a quarter of the way to black or white."""
    out_ = (nx * np.sign(x) > .12) & (ny < .5); far, near, fine = cloud(x, y, z, .35), cloud(x, y, z, .07), cloud(x, y, z, .018); inner = ~out_; n = .5 * far + .35 * near + .2 * fine
    dark = -.62 * (1 - ao) ** .8 + .07 * n; wet = -.05 * np.ones_like(x)
    tide = y + .022 * far + .007 * near; boards = (np.abs(y - FLOOR + .006) < .012) & (np.abs(x) < np.interp(z, BEDS[0], BEDS[1], 0, 0)); low = ease(-.012, -.062, tide) * inner * np.where(boards, .10, 1); dark -= .46 * low; wet += .32 * low * np.clip(.85 + .15 * near, 0, 1)     # rain and spray stand under the floorboards
    dark -= (.42 * np.exp(-((tide + .012) / .006) ** 2) + .28 * np.exp(-((tide - .026 - .01 * far) / .005) ** 2)) * inner * (np.abs(ny) < .97) - .05 * ease(.07, .0, tide) * (tide > .0) * inner   # and leave a rim each time they dry
    edge_ = y - .018 + .005 * n; under = ease(.004, -.004, edge_) * out_; dark -= .62 * under * np.clip(.85 + .35 * near, .3, 1.2); wet += .14 * under; dark -= .80 * np.exp(-(edge_ / .009) ** 2) * out_   # weed and slime up to the waterline, its rim the darkest
    dark += .55 * np.exp(-((edge_ - .021) / .009) ** 2) * out_ * ease(-.6, .8, far + .4 * near)   # and above it the pale crust the lake leaves
    scrape = cloud(x + 5, y * 9, z * .5, .09); dark += .25 * ease(.45, 1.0, scrape) * ease(.05, -.05, y + .03 * far) * out_   # scratched along by the shingle
    rowed = np.exp(-((z - .4 - .05 * near) / .11) ** 2) * ease(.14, .03, np.interp(z, zs, [sheer(q) for q in zs]) - y) * out_ * (y < np.interp(z, zs, [sheer(q) for q in zs]) - .022); dark += .40 * rowed * ease(-.3, .8, cloud(x, y * .4, z, .02) + .5 * near)   # the oars knock and drip here
    top = ny > .75; feet = top & (y < 0) & (y > -.08); stood = np.maximum(np.exp(-((z + .72) / .26) ** 2), .8 * np.exp(-((z - .38) / .2) ** 2)) * np.exp(-(x / .2) ** 4); dark -= .20 * ease(-.5, 1.3, .5 * near + far) * (1 - .8 * stood) * feet; dark += .46 * stood * np.clip(.62 + .16 * near + .16 * cloud(x, y, z * .08, .014), 0, 1) * feet          # boots, before and behind the seat
    seat = top & (y > .12) & (np.abs(x) < .42) & (np.abs(z) < 1.6); dark += .20 * np.exp(-(x / .22) ** 2) * seat * np.clip(.8 + .3 * near, 0, 1); wet += .20 * np.exp(-(x / .2) ** 2) * seat   # polished by sitting
    rail = (y > .30) & (np.abs(z - .4) < .4); dark += .10 * np.exp(-((z - .4) / .12) ** 2) * rail; gun = np.interp(z, zs, [sheer(q) for q in zs]); hand = (y > gun - .03) & (ny > .3) & (np.abs(z) < 1.9); dark += (.36 + .14 * ease(-.8, 1.2, near)) * hand * np.clip(.85 + .25 * far, .5, 1.1)   # hands, rope and landing wear the top of the rail
    ground_ = ease(-.115, -.15, y) * (np.abs(x) < .03) + (np.abs(x) < .03) * ease(1.0, 1.15, z) * ease(.10, -.02, y) * out_; dark += .55 * np.clip(ground_, 0, 1) * np.clip(.7 + .4 * near, 0, 1)   # the shingle, where it is drawn up
    runs = cloud(x * 0 + 1, y * .12, z, .03); dark -= .16 * ease(.6, 1.6, runs) * (np.abs(ny) < .8)   # the oars; streaks of rain
    iron = (y > gun + .056) & (np.abs(z - .4) < .06); dark += 1.1 * iron * ease(-.2, .7, near + .5 * fine) * (y < gun + .115); wet += .45 * iron   # the shaft keeps the rowlock bright
    side_ = np.abs(z) < 1.95; pale = ease(.2, 1.5, cloud(x + 9, y, z, .5)); dark += .26 * pale * side_ * (np.abs(ny) < .9)   # the sun has bleached it here and there
    for i in range(1, STRAKES):   # shade and dirt at each lap: under the edge outside, along the bevel inside
        lap = [edge(i, q) + (lambda v: v / (np.linalg.norm(v) + 1e-9))(edge(i - 1, q) - edge(i, q)) * .020 * (q < LAND[i]) for q in zs]; ex, ey = (np.interp(z, zs, [p[k] for p in lap]) for k in (0, 1)); go = ease(LAND[i] + .02, LAND[i] - .15, z)
        d = np.hypot(np.abs(x) - ex, y - ey); below = (y < ey + .004) | (np.abs(x) < ex - .004); dark -= .85 * np.exp(-d / .016) * below * out_ * go; dark -= .22 * np.exp(-d / .035) * below * out_ * go * np.clip(.6 + .6 * near, 0, 1.4)
        nx_, ny_ = (np.interp(z, zs, [skin(q, i / STRAKES - 1e-4, -SKIN * 1.15)[k] for q in zs]) for k in (0, 1)); dark -= .30 * np.exp(-np.hypot(np.abs(x) - nx_, y - ny_) / .0055) * inner * go * np.clip(.85 + .25 * near, .3, 1.1)
    step = np.abs((z + 1.6 + .29 / 6) % (.29 / 3) - .29 / 6)   # iron turns the wood round it black, further along the grain
    for i in range(1, STRAKES):
        for at_, much in ((lambda q: rivet(i, q)[0], .5), (lambda q: skin(q, (i - .085) / STRAKES, -SKIN), .62)): rx, ry = (np.interp(z, zs, [at_(q)[k] if q < LAND[i] - .02 else 0 for q in zs]) for k in (0, 1)); dark -= much * np.exp(-(step / .017) ** 2 - (np.hypot(np.abs(x) - rx, y - ry) / .008) ** 2) * (z < LAND[i] - .1) * (z > -1.65)
    for q, h, n in ((-1.5, .18, 3), (-.15, .18, 2), (1.1, .2, 2)):   # and where the ends of the thwarts meet the side
        gap = np.hypot(np.maximum(np.abs(z - q) - .0675 * n, 0), np.maximum(np.abs(y - h + .014) - .014, 0)); rim = np.interp(z, zs, [inside(k, h) for k in zs]); dark -= .5 * np.exp(-gap / .022) * (np.abs(x) > rim - .02) * inner + .3 * ease(.045, 0, rim - np.abs(x)) * (gap < .002) * (np.abs(x) < rim)
    return np.where(dark > 0, .56 * np.tanh(dark / .56), -.74 * np.tanh(-dark / .74)), wet   # worn wood is pale, not white; a wet corner dark, not black
second(hull, 'boat_worn', years)

def shell(name, points, faces):
    m = bpy.data.meshes.new(name); m.from_pydata([(-p[0], -p[2], p[1]) for p in points], [], faces); m.uv_layers.new(name='UVMap'); o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); return o
zl = np.linspace(STERN + .01, BOW - .05, 18)
solid = [(s * (beam(z) + .03), sheer(z) + .02, z) for z in zl[::3] for s in (-1, 1)] + [(s * beam(z) * .75, keel(z) + .1, z) for z in zl[:15:3] for s in (-1, 1)] + [(0, keel(z) - .03, z) for z in zl[:15:3]] + [(0, sheer(BOW), BOW + .03)]
col = shell('boat_COL', solid, []); k = bmesh.new(); k.from_mesh(col.data); bmesh.ops.convex_hull(k, input=k.verts); k.to_mesh(col.data); k.free(); [setattr(q, 'uv', (col.data.vertices[l.vertex_index].co.y + col.data.vertices[l.vertex_index].co.x * .3, col.data.vertices[l.vertex_index].co.z + col.data.vertices[l.vertex_index].co.x)) for l, q in zip(col.data.loops, col.data.uv_layers[0].data)]
# The lid that keeps the lake out: it spans the hull just under the rails and is never seen itself.
lid = shell('boat_LID', [(s * max(beam(z) - .002, .004), sheer(z) - .012, z) for z in zl for s in (-1, 1)], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(17)])
if lid.data.polygons[0].normal.z < 0: lid.data.flip_normals()
export('boat', [hull, lod(hull, 'boat_LOD1', 3500), lod(hull, 'boat_LOD2', 600), col, lid])

# ---------------------------------------------------------------- the oar: origin where it lies in the rowlock, blade to +z and upright
o = Solid()
o.tube([(0, 0, -.08), (0, 0, -.078), (0, 0, .078), (0, 0, .08)], [.024, .027, .027, .024], 'leather', 20)
half = lambda z: np.interp(z, (1.33, 1.38, 1.5, 1.68, 1.94, 1.98, 2), (.019, .022, .050, .066, .065, .058, .044)); ridge = lambda z: np.interp(z, (1.33, 1.38, 1.55, 1.8, 2), (.0195, .018, .0135, .0085, .006))   # the shaft flattens into the ridge of the blade
# Shaft and blade are one piece of wood, and the grain runs through.
rings = [[np.array([r * math.cos(q), r * math.sin(q), z]) for q in np.arange(20) * TAU / 20] for z, r in ((-.64, .013), (-.632, .0165), (-.5, .0165), (-.46, .022), (-.3, .0235), (0, .0235), (.6, .021), (1.28, .0188))]
for z in (1.36, 1.4, 1.45, 1.5, 1.56, 1.63, 1.7, 1.78, 1.86, 1.94, 1.98, 2):
    flat = float(ease(1.35, 1.56, z)); ring = []
    for q in np.arange(20) * TAU / 20:
        c, n = math.cos(q), math.sin(q); edge = .004 + (ridge(z) - .004) * math.exp(-(n * half(z) / .017) ** 2)   # a ridge down the middle, thin towards the edges
        ring.append(np.array([ridge(z) * c * (1 - flat) + math.copysign(edge * abs(c) ** .45, c) * flat, half(z) * n, z]))
    rings.append(ring)
o.loft(rings, 'oar_wood', plank=(.42, .54))   # the plainest board of the scan
oar = o.done('oar_LOD0')   # the second layout: two spots of boat_worn, dark and smooth where hands hold it
layer = oar.data.uv_layers.new(name='UV2'); co = oar.data.vertices; layer.data.foreach_set('uv', [q for f in oar.data.polygons for l in f.loop_indices for q in ((62 if all(-co[k].co.y < -.48 for k in f.vertices) else 20) / 2048, 20 / 2048)]); oar.data.uv_layers['UVMap'].active = True; export('oar', [oar, lod(oar, 'oar_LOD1', 160)])
if 'look' in args:
    kit.clean(); [bpy.data.meshes.remove(m) for m in list(bpy.data.meshes)]; [bpy.data.materials.remove(m) for m in list(bpy.data.materials)]; folder = args[args.index('look') + 1]; kit.sky((.8, 0, .9), 4.2)
    for name, at in (('boat', (0, 0, .19)), ('oar', (1.35, .3, .05))):
        was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{out}/{name}.fbx')
        for o in set(bpy.data.objects) - was:
            o.hide_render = not o.name.endswith('LOD0')
            if o.name.endswith('LOD0'): w = o.matrix_world.copy(); o.parent = None; o.matrix_world = kit.Matrix.Translation(at) @ w
    for m in bpy.data.materials:
        if m.name == 'rope': m.name = 'cord'
    kit.dress({'planks_warm': ('boat_plank', (1, 1, 1), 1), 'planks_grey': ('boat_plank', (.8, .84, .86), 1), 'boat_wood': ('boat_plank', (.84, .77, .70), 1), 'oar_wood': ('boat_plank', (1, .96, .9), 1), 'boat_iron': (None, (.05, .04, .035), .4), 'leather': (None, (.05, .03, .02), .45), 'cord': (None, (.3, .24, .16), .1)})
    for m in bpy.data.materials:   # the second layer as the game lays it on
        if m.name.split('.')[0] in ('boat_plank', 'boat_wood', 'planks_warm', 'planks_grey'):
            t = m.node_tree; b_ = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); uv = t.nodes.new('ShaderNodeUVMap'); uv.uv_map = 'UV2'; i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(out + '/boat_worn.png', check_existing=True); i.image.colorspace_settings.name = 'Non-Color'; i.image.alpha_mode = 'CHANNEL_PACKED'; t.links.new(uv.outputs[0], i.inputs[0]); sep = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(i.outputs[0], sep.inputs[0])
            mul = t.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = 2; t.links.new(sep.outputs[0], mul.inputs[0]); x = t.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; was = b_.inputs['Base Color'].links[0].from_socket; t.links.new(was, x.inputs[6]); t.links.new(mul.outputs[0], x.inputs[7]); t.links.new(x.outputs[2], b_.inputs['Base Color'])
            r_ = b_.inputs['Roughness'].links[0].from_socket; k = t.nodes.new('ShaderNodeMath'); k.operation = 'MULTIPLY_ADD'; k.inputs[1].default_value = -1.6; k.inputs[2].default_value = .8; t.links.new(sep.outputs[2], k.inputs[0]); a = t.nodes.new('ShaderNodeMath'); a.use_clamp = True; t.links.new(k.outputs[0], a.inputs[0]); t.links.new(r_, a.inputs[1]); t.links.new(a.outputs[0], b_.inputs['Roughness'])
    kit.shoot(folder + '/boat.jpg', (2.2, -1.9, 1.75), (0, 0, .15), 55); kit.shoot(folder + '/boat-in.jpg', (.15, 1.75, 1.35), (0, -.4, .1), 60); kit.shoot(folder + '/boat-near.jpg', (.75, .75, .9), (.35, -.35, .25), 45)
print('BOAT DONE')
