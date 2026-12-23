"""Blender: the rowing boat and its oar, all made here. Paint and wood come from scans (Tools/camp/fetch.py ph green_rough_planks rough_wood); wet, dirt and wear are laid over the whole boat on its second layout.
Tools/blender.sh --factory-startup -b -P Tools/make_boat.py -- Assets/Art/Boat <folder of fetch.py> [look <folder>]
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
STERN, BOW, STRAKES, SKIN = -1.9, 1.95, 6, .013

# ---------------------------------------------------------------- pictures: five planks side by side, 0.7 m across and 2.2 m along
def planks(name, asset, column, turned, stretch, colour, smooth):
    """`column(i)`: where in the scan the i-th plank lies across; `stretch`: scan lengths in 2.2 m; `turned`: its grain runs across the picture."""
    W, H = 1024, 2048; y, x = (np.mgrid[0:H, 0:W] + .5) / np.array([H, W])[:, None, None]; i = np.floor(x * 5).astype(int); f = x * 5 - i; a, b = (np.array([column(k)[q] for k in range(5)])[i] for q in (0, 1)); u, v = a + (b - a) * f, y * stretch + i * .37
    if turned: u, v = v, u
    get = lambda kind, e='jpg': sample(picture(f'{src}/{asset}/{kind}.{e}')[..., :3], u, v); n = get('nor_gl')
    if turned: n = np.stack([n[..., 1], 1 - n[..., 0], n[..., 2]], -1)
    m = lambda *r: noise(np.random.default_rng(31), (H, W), *r); c, rough = colour(linear(get('Diffuse')), i, m), get('Rough')[..., 0]
    save(f'{name}_d.jpg', srgb(c)); save(f'{name}_n.jpg', n); save(f'{name}_m.png', mask(get('AO')[..., 0], np.clip(smooth(1 - rough), .03, .8))); 
def paint(c, i, m):
    """Blue-green once, chalky now; where it has come off, grey wood and not white primer."""
    f = (np.arange(c.shape[1]) + .5) / c.shape[1] * 5 % 1; rim = np.minimum(f, 1 - f)[None] - .05 + .035 * m(60, 6); bare = np.maximum(ease(.16, .34, c.min(-1)), ease(.11, .03, rim) * ease(-.2, .9, m(14, 1.2)))   # it goes first along the edges
    grey = np.array((.30, .245, .175)) * (.55 + .7 * c.mean(-1))[..., None] * (1 + .12 * m(40, 1.5))[..., None]; lum = c.mean(-1, keepdims=True); p = (c * .72 + lum * .28) * np.array((1.12, 1.0, 1.02)) * np.array((.92, 1.06, .98, 1.1, .9))[i][..., None] * (1 + .07 * m(120, 30))[..., None]; return mix(p, grey, bare)
def timber(c, i, m): lum = c.mean(-1, keepdims=True); return (lum * .55 + c * .45) * np.array((1.32, 1.05, .78)) * 1.25 * np.array((1.0, 1.12, .88, 1.05, .94))[i][..., None] * (1 + .06 * m(90, 20))[..., None]
edges = [97 / 636, 210 / 636, 342 / 636, 472 / 636, 602 / 636, 733 / 636]
planks('boat_paint', 'green_rough_planks', lambda k: (1 - edges[k + 1] + .012, 1 - edges[k] - .012), True, 1.5, paint, lambda s: s * .75 + .05)
planks('boat_wood', 'rough_wood', lambda k: (.02 + k * .19, .02 + k * .19 + .17), False, 2.0, timber, lambda s: s * .8 + .06)

# ---------------------------------------------------------------- lines of the hull
def beam(z): return .68 * (1 - max(0, (z + .1) / 2.05) ** 2.4) if z > -.1 else .68 * (1 - .27 * ((-.1 - z) / 1.8) ** 2)
def sheer(z): return .32 + .17 * max(0, z / BOW) ** 2 + .07 * max(0, -z / 1.9) ** 2
def keel(z): return -.14 + .05 * max(0, -z / 1.9) ** 2 + (max(0, z - 1.15) / .8) ** 2.6 * .62
def skin(z, u, off=0):
    """The plank line at u, 0 keel to 1 sheer, moved outwards by `off`."""
    def at(u):
        b, k, h = beam(z) + .012, min(keel(z), sheer(z) - .02), sheer(z)
        a = u * math.pi / 2; return np.array([b * math.sin(a) ** .85, k + (h - k) * (1 - math.cos(a)) ** .92])
    p, q = at(u), at(min(1, u + .02)) - at(max(0, u - .02)); n = np.array([q[1], -q[0]]); n /= np.linalg.norm(n) + 1e-9
    return np.array([*(p + n * off), z])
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
    def loft(s, rings, mat, caps=True, plank=None, face=False, taper=False):
        """Closed rings of equal size, joined one to the next. Grain runs from ring to ring."""
        n, c, base = len(rings), len(rings[0]), len(s.v); u0, u1 = plank or PLANK[rng.integers(5)]; v = rng.random(); m = s.slot(mat)
        for r in rings: s.v += [(-p[0], -p[2], p[1]) for p in r]
        along = [0]
        for a, b in zip(rings, rings[1:]): along.append(along[-1] + np.linalg.norm(np.mean(b, 0) - np.mean(a, 0)) / 2.2)
        edge = [0]
        for k in range(c): edge.append(edge[-1] + np.linalg.norm(np.subtract(rings[n // 2][(k + 1) % c], rings[n // 2][k])))
        wide = [u0 + (u1 - u0) * (1 - abs(2 * e / edge[-1] - 1)) for e in edge]
        if mat == 'rope': wide = [k / c for k in range(c + 1)]; along = [a * 2.2 / .066 for a in along]   # one turn of its strands to the picture
        share = [min(1, sum(np.linalg.norm(np.subtract(r[(k + 1) % c], r[k])) for k in range(c)) / edge[-1]) if taper else 1 for r in rings]; at = lambda i, k: u0 + (wide[k] - u0) * share[i]   # a plank that narrows shows less of its picture, not a squeezed one
        for i in range(n - 1):
            for k in range(c):
                j = (k + 1) % c; s.f.append([base + q for q in (i * c + k, i * c + j, (i + 1) * c + j, (i + 1) * c + k)]); s.m.append(m)
                s.uv.append([(at(i, k), v + along[i]), (at(i, k + 1), v + along[i]), (at(i + 1, k + 1), v + along[i + 1]), (at(i + 1, k), v + along[i + 1])])
        if caps:
            for i in (0, n - 1): s.f.append([base + i * c + k for k in range(c)]); s.m.append(m); s.uv.append([((p[1] + .2) / .7, v + p[0] / 2.2) for p in rings[i]] if face else [(u0 + (u1 - u0) * (.5 + .1 * math.cos(k * TAU / c)), v + .007 * math.sin(k * TAU / c)) for k in range(c)])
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
    c = bpy.data.objects.new(name, o.data.copy()); bpy.context.scene.collection.objects.link(c); d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / sum(len(p.vertices) - 2 for p in c.data.polygons))
    bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d')
    b = bmesh.new(); b.from_mesh(c.data); bmesh.ops.dissolve_degenerate(b, dist=1e-5, edges=b.edges); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(c.data); b.free()
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40)); return c   # what is folded sharper now needs its edges again

def export(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    print('BOAT', name, [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x, 2) for x in o.dimensions]) for o in obs])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

# ---------------------------------------------------------------- the boat
b = Solid(); zs = np.concatenate([np.linspace(STERN, 1.1, 20), np.linspace(1.2, BOW - .015, 12)])
for s in (-1, 1):
    side = np.array([s, 1, 1])
    for i in range(STRAKES):
        u0, u1 = i / STRAKES - (.035 if i else 0), (i + 1) / STRAKES; rings = []  # the lap closes the seam
        for z in zs:
            # Each plank laps over the one below: its lower edge stands out by a plank's thickness, and the one below is bevelled there. A ledge of 1 cm lets sunlight leak past the shadow.
            outer = [skin(z, u0 + (u1 - u0) * k / 3, SKIN * (1 - k / 3) if i else 0) for k in range(4)]; inner = [skin(z, u0 + (u1 - u0) * k / 3, SKIN * (1 - k / 3) * .85 * (i > 0) - SKIN + .0085 * (k == 3 and i < STRAKES - 1)) for k in (3, 2, 1, 0)]
            for p in outer + inner: p[0] = max(p[0], .004)
            rings.append([p * side for p in outer + inner])
        b.loft(rings, 'boat_paint', plank=PLANK[(i * 2 + (s > 0)) % 5], taper=True)
    # Gunwale: a rail on either side of the top plank.
    rail = np.linspace(STERN - .02, BOW - .03, 26); path = [np.array([max(beam(z) + .008, .02), sheer(z) + .006, z]) for z in rail]
    rings = []
    for i, p in enumerate(path):
        d = path[min(i + 1, 25)] - path[max(i - 1, 0)]; d /= np.linalg.norm(d); w = np.array([d[2], 0, -d[0]]); w /= np.linalg.norm(w)
        rings.append([(p + w * x + np.array([0, y, 0])) * side for x, y in ((-.038, -.02), (.028, -.024), (.032, .008), (.024, .016), (-.034, .016), (-.038, .01))])
    b.loft(rings, 'boat_wood')
    for z in np.arange(-1.6, 1.5, .29):  # ribs
        us = np.linspace(.02, 1, 16); rings = []
        for u in us:
            p, q = skin(z, u, -SKIN), skin(z, u, -SKIN - .018); rings.append([np.array([c[0], c[1], z + w]) * side for c, w in ((p, -.013), (p, .013), (q, .011), (q, -.011))])
        b.loft(rings, 'boat_wood')
    # Copper rivets through every lap at every rib, a dome outside and a rove inside.
    for z in np.arange(-1.6, 1.5, .29):
        for i in range(1, STRAKES):
            u = i / STRAKES - .014
            for off, high in ((SKIN + .0005, .0032), (-SKIN - .0178, -.0022)):   # through the rib
                c, n = skin(z, u, off), skin(z, u, off + high) - skin(z, u, off); n = n / np.linalg.norm(n); t = np.array([0, 0, 1.]); w = np.cross(n, t); ring = lambda r, h: [(c + (t * math.cos(q) + w * math.sin(q)) * r + n * h) * side for q in np.arange(6) * TAU / 6]; b.loft([ring(.0068, 0), ring(.0045, abs(high))], 'boat_iron')
    # Where the oar lies: a block on the rail and an iron rowlock in it.
    x, y = beam(.4) + .004, sheer(.4) + .022; b.board((x * s, y + .012, .28), (x * s, y + .012, .52), (.062, 0, 0), (0, .03, 0), 'boat_wood')
    b.tube([(x * s, y + .02, .4), (x * s, y + .045, .4)], .009, 'boat_iron', 8)
    b.tube([(x * s, y + .045 + .042 - .042 * math.cos(a) + (.02 if abs(a) > 1.9 else 0), .4 + .038 * math.sin(a)) for a in np.linspace(-2.1, 2.1, 13)], .0065, 'boat_iron', 8)
b.loft([[(x, y, z) for x, y in ((-.016, -.185), (.016, -.185), (.016, keel(z) + .012), (-.016, keel(z) + .012))] for z in np.linspace(STERN, 1.12, 10)], 'boat_wood')  # keel, deeper aft where the bottom rises
b.tube([(0, keel(z) - .012, z + .012) for z in np.linspace(1.05, BOW - .02, 12)] + [(0, sheer(BOW) + .05, BOW + .02)], [(.02, .03)] * 13, 'boat_wood', 8)  # stem
lip = [skin(STERN, u) for u in np.linspace(0, 1, 10)]  # transom
ring = [np.array([p[0], p[1], 0]) for p in lip[::-1]] + [np.array([-p[0], p[1], 0]) for p in lip[1:]]
b.loft([[p + np.array([0, 0, z]) for p in ring] for z in (STERN - .012, STERN + .016)], 'boat_wood', face=True)
b.board((-.5, sheer(STERN) + .005, STERN), (.5, sheer(STERN) + .005, STERN), (0, 0, .045), (0, .03, 0), 'boat_wood')
FLOOR = -.065
for i in range(-2, 3):
    fits = [z for z in np.linspace(-1.75, 1.2, 60) if inside(z, FLOOR - .018) > abs(i) * .115 + .062]; b.board((i * .115, FLOOR - .009, fits[0]), (i * .115, FLOOR - .009, fits[-1]), (.105, 0, 0), (0, .018, 0), 'planks_grey')
for z, y, n in ((-1.5, .18, 3), (-.15, .18, 2), (1.1, .2, 2)):  # thwarts
    for k in range(n):
        zz = z + (k - (n - 1) / 2) * .135; ring = [np.array([0, y - .014 + .028 * j, zz + .128 * i]) for i, j in CHAMFER(.128, .028)]; b.loft([[q * (0, 1, 1) + np.array([(inside(q[2], q[1]) + .0115) * e, 0, 0]) + rng.normal(0, .0012, 3) * (abs(e) < 1) for q in ring] for e in (-1, -.5, 0, .5, 1)], 'planks_warm', plank=PLANK[int(k * 2 + (z + 2) * 2) % 5])   # cut to the slope of the planking
for s in (-1, 1):   # the risers they rest on run along the ribs
    b.loft([[np.array([(inside(z, h + .034 * j) - .018 - .020 * (.5 - i)) * s, h + .034 * j, z]) for i, j in CHAMFER(.02, .034)] for z in np.linspace(-1.78, 1.3, 16) for h in [np.interp(z, (.2, 1.0), (.152, .172)) - .017]], 'boat_wood')
for z, y, n in ((-1.5, .18, 3), (-.15, .18, 2), (1.1, .2, 2)):   # two nails in each end
    for k in range(n):
        for e in (-.034, .036):
            zz = z + (k - (n - 1) / 2) * .135 + e
            for s in (-1, 1): x = (inside(zz, y) - .036) * s; b.loft([[(x + math.cos(q) * r, y + h, zz + math.sin(q) * r) for q in np.arange(6) * TAU / 6] for r, h in ((.0058, -.001), (.004, .0022))], 'boat_iron')
for z, y in ((-.15, .18), (1.1, .2)):   # a grown knee holds each end of a thwart to the side
    for s in (-1, 1):
        wall = lambda h: inside(z, h) - .014; foot, corner, arm = np.array([wall(y) - .17, y - .002]), np.array([wall(y), y - .002]), np.array([wall(y + .105), y + .105]); bend = corner + (-.03, .032); rings = []
        for t in np.linspace(0, 1, 11):
            o_ = foot + (corner - foot) * 2 * t if t < .5 else np.array([wall(corner[1] + (arm[1] - corner[1]) * (2 * t - 1)), corner[1] + (arm[1] - corner[1]) * (2 * t - 1)]); f0, a0 = foot + (.004, .013), arm + (-.013, -.003); q = f0 * (1 - t) ** 2 + bend * 2 * t * (1 - t) + a0 * t * t
            rings.append([np.array([c[0] * s, c[1], z + w]) for c, w in ((o_, -.013), (o_, .013), (q, .011), (q, -.011))])
        b.loft(rings, 'boat_wood')
b.tube([(0, FLOOR, -.15), (0, .155, -.15)], .022, 'boat_wood', 8)  # post under the middle thwart
wander = lambda i, q: .5 * math.sin(i * .137 + q) + .5 * math.sin(i * .071 + 2.3 * q)   # loops dropped by hand: none lies on the one below
coil = [(.02 + .022 * wander(i, 1) + (.145 + .028 * wander(i, 4)) * math.cos(i * .42), FLOOR + .012 + .0008 * i + .004 * (1 + wander(i, 6)), .72 + .025 * wander(i, 2.5) + (.12 + .02 * wander(i, 5)) * math.sin(i * .42)) for i in range(62)]
def slack(points, n):
    P = np.array([points[0], *points, points[-1]], float); out_ = []
    for i in range(1, len(P) - 2):
        for t in np.arange(n) / n: a, b_, c, d = P[i - 1:i + 3]; out_.append(tuple(.5 * (2 * b_ + (c - a) * t + (2 * a - 5 * b_ + 4 * c - d) * t * t + (3 * b_ - a - 3 * c + d) * t ** 3)))
    return out_ + [tuple(P[-1])]
b.tube(coil[:-1] + slack([coil[-1], (.12, FLOOR + .02, .93), (.05, -.052, 1.1), (-.03, -.04, 1.28), (.0, .02, 1.48), (.012, .13, 1.66), (.005, .28, 1.8), (0, sheer(1.85) - .01, 1.86)], 4), .0085, 'rope', 8)
b.tube([(.03 * math.cos(a), sheer(1.84) - .02 + .03 * math.sin(a), 1.87) for a in np.linspace(0, 6.1, 12)], .005, 'boat_iron', 6)
hull = b.done('boat_LOD0')

# ---------------------------------------------------------------- what years on the lake left, over the whole boat
def baked(o, size, node):
    """What a shader node gives at every point of the model, on the layout now active."""
    m = bpy.data.materials.new('bake'); m.use_nodes = True; t = m.node_tree; e = t.nodes.new('ShaderNodeEmission'); g = t.nodes.new('ShaderNodeNewGeometry'); t.links.new(g.outputs[node], e.inputs[0]); t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0]); return shot(o, size, m, 'EMIT', 1)
def shot(o, size, m, kind, samples):
    i = bpy.data.images.new('b', size, size, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; p = m.node_tree.nodes.new('ShaderNodeTexImage'); p.image = i; m.node_tree.nodes.active = p; c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c); c.data.materials.clear(); c.data.materials.append(m)
    c.data.polygons.foreach_set('material_index', [0] * len(c.data.polygons)); o.hide_render = True; bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; bpy.ops.object.bake(type=kind, margin=8); a = np.empty(size * size * 4, np.float32); i.pixels.foreach_get(a); bpy.data.objects.remove(c); o.hide_render = False; return a.reshape(size, size, 4)[..., :3]
def second(o, name, stain):
    d = o.data; d.uv_layers.new(name='UV2'); d.uv_layers['UV2'].active = True; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.0015); bpy.ops.object.mode_set(mode='OBJECT')
    N = 2048 if name == 'boat_worn' else 512; P, Q = baked(o, N, 'Position'), baked(o, N, 'Normal'); m = bpy.data.materials.new('ao'); m.use_nodes = True; bpy.context.scene.world = bpy.context.scene.world or bpy.data.worlds.new('w'); ao = shot(o, N, m, 'AO', 48)[..., 0]
    x, y, z = -P[..., 0], P[..., 2], -P[..., 1]; nx, ny = -Q[..., 0], Q[..., 2]; dark, wet = stain(x, y, z, nx, ny, ao); half = np.full((N, N), .5); dark[:8, :8] = wet[:8, :8] = 0; save(name + '.png', np.stack([.5 + .5 * np.clip(dark, -1, 1), half, .5 + .5 * np.clip(wet, -1, 1), half], -1)); d.uv_layers['UVMap'].active = True
GRID = np.random.default_rng(12).standard_normal((32, 32, 32))
def cloud(x, y, z, size):
    """Smooth noise in space, so that a stain goes on from one plank to the next."""
    p = [q / size + 100 for q in (x, y, z)]; i = [np.floor(q).astype(int) for q in p]; f = [(q - k) ** 2 * (3 - 2 * (q - k)) for q, k in zip(p, i)]; total = 0
    for a in (0, 1):
        for b_ in (0, 1):
            for c in (0, 1): total = total + GRID[(i[0] + a) % 32, (i[1] + b_) % 32, (i[2] + c) % 32] * (f[0] if a else 1 - f[0]) * (f[1] if b_ else 1 - f[1]) * (f[2] if c else 1 - f[2])
    return total * 1.7
def years(x, y, z, nx, ny, ao):
    """Dark (-) or rubbed pale (+), and wet (+) or dry."""
    out_ = nx * np.sign(x) > .12; far, near, fine = cloud(x, y, z, .35), cloud(x, y, z, .07), cloud(x, y, z, .018); inner = ~out_; n = .5 * far + .35 * near + .2 * fine
    dark = -.62 * (1 - ao) ** .8 + .07 * n; wet = -.05 * np.ones_like(x)
    low = ease(.015, -.075, y + .02 * far + .006 * near) * inner; dark -= .50 * low; wet += .62 * low * np.clip(.85 + .15 * near, 0, 1)                      # rain and spray stand in the bilge
    line = np.exp(-((y - .012 + .006 * n) / .014) ** 2) * out_; under = ease(.02, -.03, y + .008 * n) * out_; dark -= .5 * line + .5 * under; wet += .18 * under   # scum at the waterline, weed below
    top = ny > .75; feet = top & (y < 0); dark -= .16 * ease(-.5, 1.5, .5 * near + far) * feet; dark += .14 * ease(.2, 1.4, fine + near) * feet          # boots
    seat = top & (y > .12) & (np.abs(x) < .42) & (np.abs(z) < 1.6); dark += .20 * np.exp(-(x / .22) ** 2) * seat * np.clip(.8 + .3 * near, 0, 1); wet += .20 * np.exp(-(x / .2) ** 2) * seat   # polished by sitting
    rail = (y > .30) & (np.abs(z - .4) < .4); dark += .30 * np.exp(-((z - .4) / .12) ** 2) * rail * np.clip(.6 + .5 * fine, 0, 1); runs = cloud(x * 0 + 1, y * .12, z, .03); dark -= .16 * ease(.6, 1.6, runs) * (np.abs(ny) < .8)   # the oars; streaks of rain
    wide = np.interp(z, zs, [beam(q) for q in zs]); ledge = (ny > .55) & (y > -.01) & (y < .29) & (np.abs(y - .185) > .025) & (np.abs(x) > .6 * wide) & (np.abs(x) < wide - .002); dark -= (.62 + .12 * near) * ledge   # dirt lies on the laps
    for i in range(1, STRAKES):   # shade and dirt under each lap
        below = np.interp(z, zs, [skin(q, i / STRAKES - .035)[1] for q in zs]) - y; dark -= .42 * np.exp(-np.maximum(below, 0) / .007) * (below > -.001) * (ny < .5) * out_ * (z < 1.6)
    for q, h, n in ((-1.5, .18, 3), (-.15, .18, 2), (1.1, .2, 2)):   # and where the ends of the thwarts meet the side
        gap = np.hypot(np.maximum(np.abs(z - q) - .0675 * n, 0), np.maximum(np.abs(y - h + .014) - .014, 0)); rim = np.interp(z, zs, [inside(k, h) for k in zs]); dark -= .5 * np.exp(-gap / .022) * (np.abs(x) > rim - .02) * inner + .3 * ease(.045, 0, rim - np.abs(x)) * (gap < .002) * (np.abs(x) < rim)
    return dark, wet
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
o.tube([(0, 0, z) for z in (-.64, -.632, -.5, -.49, -.3, 0, .6, 1.30, 1.38)], [.013, .0165, .0165, .022, .0235, .0235, .021, .0185, .0165], 'oar_wood', 20, plank=(.615, .675))   # a strip of the scan without knots
o.tube([(0, 0, -.08), (0, 0, -.078), (0, 0, .078), (0, 0, .08)], [.024, .027, .027, .024], 'leather', 20)
half = lambda z: np.interp(z, (1.33, 1.38, 1.5, 1.68, 1.94, 1.98, 2), (.019, .022, .050, .066, .065, .058, .044)); ridge = lambda z: np.interp(z, (1.33, 1.38, 1.55, 1.8, 2), (.0195, .018, .0135, .0085, .006))   # the shaft flattens into the ridge of the blade
rings = []
for z in (1.33, 1.36, 1.4, 1.45, 1.5, 1.56, 1.63, 1.7, 1.78, 1.86, 1.94, 1.98, 2):
    flat = float(ease(1.35, 1.56, z)); ring = []
    for q in np.arange(16) * TAU / 16:
        c, n = math.cos(q), math.sin(q); edge = .004 + (ridge(z) - .004) * math.exp(-(n * half(z) / .017) ** 2)   # a ridge down the middle, thin towards the edges
        ring.append(np.array([ridge(z) * c * (1 - flat) + math.copysign(edge * abs(c) ** .45, c) * flat, half(z) * n, z]))
    rings.append(ring)
o.loft(rings, 'boat_paint')
oar = o.done('oar_LOD0'); layer = oar.data.uv_layers.new(name='UV2'); layer.data.foreach_set('uv', [0.0] * (2 * len(oar.data.loops))); oar.data.uv_layers['UVMap'].active = True; export('oar', [oar, lod(oar, 'oar_LOD1', 160)])
if 'look' in args:
    kit.clean(); [bpy.data.meshes.remove(m) for m in list(bpy.data.meshes)]; [bpy.data.materials.remove(m) for m in list(bpy.data.materials)]; folder = args[args.index('look') + 1]; kit.sky((.8, 0, .9), 4.2)
    for name, at in (('boat', (0, 0, .19)), ('oar', (1.35, .3, .05))):
        was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{out}/{name}.fbx')
        for o in set(bpy.data.objects) - was:
            o.hide_render = not o.name.endswith('LOD0')
            if o.name.endswith('LOD0'): w = o.matrix_world.copy(); o.parent = None; o.matrix_world = kit.Matrix.Translation(at) @ w
    for m in bpy.data.materials:
        if m.name == 'rope': m.name = 'cord'
    kit.dress({'planks_warm': ('boat_wood', (1.1, 1.05, 1), 1), 'planks_grey': ('boat_wood', (.8, .84, .88), 1), 'boat_wood': ('boat_wood', (.62, .5, .4), 1), 'oar_wood': ('boat_wood', (1, .85, .66), 1), 'boat_iron': (None, (.12, .07, .045), .4), 'leather': (None, (.05, .03, .02), .45), 'cord': (None, (.3, .24, .16), .1)})
    for m in bpy.data.materials:   # the second layer as the game lays it on
        if m.name.split('.')[0] in ('boat_paint', 'boat_wood', 'planks_warm', 'planks_grey'):
            t = m.node_tree; b_ = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); uv = t.nodes.new('ShaderNodeUVMap'); uv.uv_map = 'UV2'; i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(out + '/boat_worn.png', check_existing=True); i.image.colorspace_settings.name = 'Non-Color'; i.image.alpha_mode = 'CHANNEL_PACKED'; t.links.new(uv.outputs[0], i.inputs[0]); sep = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(i.outputs[0], sep.inputs[0])
            mul = t.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = 2; t.links.new(sep.outputs[0], mul.inputs[0]); x = t.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; was = b_.inputs['Base Color'].links[0].from_socket; t.links.new(was, x.inputs[6]); t.links.new(mul.outputs[0], x.inputs[7]); t.links.new(x.outputs[2], b_.inputs['Base Color'])
            r_ = b_.inputs['Roughness'].links[0].from_socket; k = t.nodes.new('ShaderNodeMath'); k.operation = 'MULTIPLY_ADD'; k.inputs[1].default_value = -1.6; k.inputs[2].default_value = .8; t.links.new(sep.outputs[2], k.inputs[0]); a = t.nodes.new('ShaderNodeMath'); a.use_clamp = True; t.links.new(k.outputs[0], a.inputs[0]); t.links.new(r_, a.inputs[1]); t.links.new(a.outputs[0], b_.inputs['Roughness'])
    kit.shoot(folder + '/boat.jpg', (2.2, -1.9, 1.75), (0, 0, .15), 55); kit.shoot(folder + '/boat-in.jpg', (.15, 1.75, 1.35), (0, -.4, .1), 60); kit.shoot(folder + '/boat-near.jpg', (.75, .75, .9), (.35, -.35, .25), 45)
print('BOAT DONE')
