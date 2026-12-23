"""Blender: four heaps of flat stones that mark the paths (Places/waymark_0..3.fbx), three pale ones that lie along their edges (wayside_0..2.fbx) and their picture. The summit's big cairn is in make_places.py.
Tools/blender.sh --factory-startup -b -P Tools/make_cairns.py -- Assets/Art
The stones are the scans of Assets/Art/Cover (rock_moss_set_02), the picture the scan of Assets/Art/Ground/rock (rock_boulder_dry) in four tones: grey, brown, dark, and pale for the stone on top."""
import bpy, bmesh, sys, os, math, itertools
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

art = os.path.abspath(sys.argv[sys.argv.index('--') + 1]); out = art + '/Places'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
SIDE, DENSITY = 1024, 1000  # pixels, pixels a metre
GREY, BROWN, DARK, PALE = range(4)

def pixels(path):
    i = bpy.data.images.load(path); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); return a.reshape(i.size[1], i.size[0], -1)[:, :, :3]

def save(name, a):
    j = bpy.data.images.new(name, SIDE, SIDE); j.pixels.foreach_set(np.dstack([np.clip(a, 0, 1), np.ones((SIDE, SIDE), np.float32)]).astype(np.float32).ravel())
    j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92)

H = SIDE // 2
corner = {GREY: (0, 0), BROWN: (H, 0), DARK: (0, H), PALE: (H, H)}  # u, v
colour, bumps = pixels(art + '/Ground/rock_d.jpg'), pixels(art + '/Ground/rock_n.jpg')
crop = {GREY: (1000, 1100), BROWN: (100, 1400), DARK: (900, 900), PALE: (1400, 200)}
tone = {GREY: (.7, .78), BROWN: (.1, .8), DARK: (.6, .58), PALE: (.5, 1.1)}  # how much of its colour goes, how bright
flat, rough = np.zeros((SIDE, SIDE, 3), np.float32), np.zeros((SIDE, SIDE, 3), np.float32)
for k, (u, v) in corner.items():
    x, y = crop[k]; c = colour[y:y + H, x:x + H]; grey = c.mean(2, keepdims=True); fade, light = tone[k]
    flat[v:v + H, u:u + H] = (c + (grey - c) * fade) * light; rough[v:v + H, u:u + H] = bumps[y:y + H, x:x + H]
# The pale quarter: below a band for the sides of the stones by the path, earth at the foot and grey above it, over it the bright tops, both with lichen.
BAND = 200
def cloud(n, seed):
    a = np.random.default_rng(seed).random((n + 1, n + 1)); t = np.linspace(0, n, H, endpoint=False); i = t.astype(int); f = t - i; f = f * f * (3 - 2 * f)
    r = a[i][:, :-1] * (1 - f[:, None]) + a[i + 1][:, :-1] * f[:, None]; c = np.hstack([a[i][:, -1:] * (1 - f[:, None]) + a[i + 1][:, -1:] * f[:, None]]); r = np.hstack([r, c])
    return r[:, i] * (1 - f) + r[:, i + 1] * f
spot = cloud(9, 1) * .5 + cloud(23, 2) * .3 + cloud(60, 3) * .2; pale = flat[H:, H:]; up = np.arange(H)[:, None] / 160
def over(where, colour): pale[:] = pale * (1 - where[..., None]) + np.array(colour, np.float32) * (.6 + .8 * pale.mean(2, keepdims=True)) * where[..., None]
over(np.clip((spot - .56) * 14, 0, 1) * .6, (.47, .48, .43)); over(np.clip((cloud(31, 4) * .6 + cloud(70, 5) * .4 - .74) * 16, 0, 1) * .5, (.55, .47, .3))
side = np.where(np.arange(H)[:, None] < BAND, 1, 0); pale *= (1 - side * (.3 - .2 * np.clip(up - .3, 0, 1)))[..., None]
over(side * np.clip((.4 + (spot - .5) * 1.2 - up) * 4, 0, 1) * .8, (.34, .28, .21))
save('waymark_d.jpg', flat); save('waymark_n.jpg', rough)

def scan(i):
    had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{art}/Cover/rock_{i}.fbx')
    new = [o for o in bpy.data.objects if o not in had]; o = next(o for o in new if o.name.endswith('LOD0'))
    o.data.transform(o.matrix_world); o.matrix_world = Matrix(); m = o.data.copy()
    for p in new: bpy.data.objects.remove(p)
    b = np.array([v.co[:] for v in m.vertices]); low, high = b.min(0), b.max(0); d = high - low
    turn = Matrix.Rotation(math.pi / 2, 4, 'Z') if d[1] > d[0] else Matrix()
    d = np.array([max(d[:2]), min(d[:2]), d[2]])
    m.transform(Matrix.Diagonal((*(1 / d), 1)) @ turn @ Matrix.Translation(-Vector((low + high) / 2))); return m
scans = [scan(i) for i in (7, 8, 9, 11, 12)]

def thin(mesh, faces):
    o = bpy.data.objects.new('t', mesh.copy()); scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
    d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / len(mesh.polygons)); bpy.ops.object.modifier_apply(modifier='d'); m = o.data; bpy.data.objects.remove(o); return m

def tree(m, at): return BVHTree.FromPolygons([at @ v.co for v in m.vertices], [p.vertices[:] for p in m.polygons])

GRID = .012
def settle(pile, m, x, y, rng):
    """Turned, tilted a little and let down until it touches: of many ways to lie the one with the smallest gaps, borne under its middle."""
    best = None
    for yaw in rng.uniform(0, 6.3, 5):
        for a, b in itertools.product((-.2, -.1, 0, .1, .2), repeat=2):
            turn = Matrix.Rotation(a, 4, 'X') @ Matrix.Rotation(b, 4, 'Y') @ Matrix.Rotation(yaw, 4, 'Z'); own = tree(m, turn); gaps, at = [], []
            for u, v in itertools.product(np.arange(-.3, .3, GRID * 2), repeat=2):
                under = own.ray_cast(Vector((u, v, -1)), Vector((0, 0, 1)))[0]
                if under is None: continue
                top = 0
                for t in pile:
                    hit = t.ray_cast(Vector((x + u, y + v, 3)), Vector((0, 0, -1)))[0]
                    if hit: top = max(top, hit.z)
                gaps.append(under.z - top); at.append((u, v))
            gaps = np.array(gaps); at = np.array(at); fall = gaps.min(); gaps -= fall; near = gaps < .012
            cost = np.minimum(gaps, .05).mean() + .6 * np.hypot(*at[near].mean(0)) + .02 * (abs(a) + abs(b))
            if best is None or cost < best[0]: best = (cost, Matrix.Translation((x, y, -fall - .003)) @ turn)
    return best[1]

def finish(m, look, luck, foot=False):
    """Its picture laid on from three sides, inside its own tone's quarter; `foot`: a stone by the path, whose pale sides come from the band with the earth."""
    u0, v0 = corner[look]; layer = m.uv_layers.new(name='UVMap'); co = np.array([v.co[:] for v in m.vertices]); size = co.max(0) - co.min(0); low = co.min(0)
    room = H - 16; scale = min(DENSITY, room / size.max()); shift = luck * (room - size.max() * scale)
    for p in m.polygons:
        n = np.abs(p.normal); axes = ((1, 2), (0, 2), (0, 1))[int(n.argmax())]
        for l in p.loop_indices:
            c = co[m.loops[l].vertex_index] - low; layer.data[l].uv = [(o + 8 + s + c[a] * scale) / SIDE for o, s, a in zip((u0, v0), shift, axes)]
            if look == PALE:
                k = axes[1]; v = c[k] * scale; layer.data[l].uv[1] = (v0 + (4 + v if foot and k == 2 else BAND + 8 + min(v, H - BAND - 16))) / SIDE

# Stones from the ground up: x, y, length, width, height in cm, tone. The last stands or lies on top and is pale.
HEAPS = [
    [(-13, 3, 34, 26, 15, DARK), (14, -2, 31, 27, 13, GREY), (0, 0, 52, 36, 11, BROWN), (1, 1, 40, 31, 9, GREY), (-10, 0, 21, 17, 12, BROWN), (11, 1, 24, 18, 11, DARK), (0, 0, 31, 19, 6, GREY), (1, 0, 22, 17, 28, PALE)],
    [(0, 0, 50, 38, 13, GREY), (2, -1, 42, 31, 10, BROWN), (-2, 1, 37, 29, 8, DARK), (1, 1, 33, 23, 9, GREY), (0, -1, 26, 21, 6, BROWN), (-1, 0, 23, 17, 8, GREY), (1, 1, 19, 14, 5, DARK), (0, 0, 25, 19, 17, PALE)],
    [(-15, -9, 29, 23, 14, BROWN), (15, -8, 27, 24, 13, GREY), (0, 15, 30, 22, 14, DARK), (0, 0, 44, 33, 8, GREY), (3, 0, 27, 22, 10, BROWN), (1, 1, 22, 17, 7, DARK), (34, 16, 20, 15, 9, GREY), (1, 0, 20, 15, 27, PALE)],
    [(-17, -12, 28, 24, 12, GREY), (16, -14, 30, 22, 11, BROWN), (18, 13, 25, 21, 12, GREY), (-15, 14, 29, 23, 13, DARK), (0, 0, 30, 26, 14, BROWN), (-9, -5, 30, 22, 9, GREY), (12, 4, 29, 21, 8, DARK), (0, 2, 33, 22, 7, BROWN), (-3, 0, 20, 16, 9, GREY), (-2, 1, 28, 21, 18, PALE)],
]
for n, heap in enumerate(HEAPS):
    rng = np.random.default_rng(20 + n); pile, laid = [], []
    for x, y, *size, look in heap:
        # The upright one on top is a scan on end.
        upright = size[2] > size[0]; m = scans[int(rng.integers(len(scans)))].copy()
        if upright: m.transform(Matrix.Rotation(math.pi / 2, 4, 'Y'))
        m.transform(Matrix.Diagonal((*(np.array(size) / 100), 1)))
        body = thin(m, 240); at = settle(pile, body, x / 100, y / 100, rng); pile.append(tree(body, at)); laid.append((m, at, look, rng.random(2)))
    lods = []
    for level, faces in enumerate((260, 110, 28)):  # the lighter, the more edges are left hard, or the shading runs against the shape
        parts = []
        for m, at, look, shift in laid:
            t = thin(m, faces); t.uv_layers.remove(t.uv_layers[0]); finish(t, look, shift); t.transform(at); t.materials.clear(); t.materials.append(bpy.data.materials.get('waymark') or bpy.data.materials.new('waymark'))
            t.polygons.foreach_set('use_smooth', [True] * len(t.polygons)); t.set_sharp_from_angle(angle=(.9, .45, .3)[level])
            o = bpy.data.objects.new('stone', t); scene.collection.objects.link(o); parts.append(o)
        bpy.ops.object.select_all(action='DESELECT')
        for o in parts: o.select_set(True)
        bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); parts[0].name = parts[0].data.name = f'waymark_{n}_LOD{level}'; lods.append(parts[0])
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('CAIRN', n, len(heap), 'stones', [len(o.data.polygons) for o in lods], [round(x, 2) for x in lods[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/waymark_{n}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

# One pale stone each, worn round by the brook, its foot at z 0, to lie half a hand deep in the ground: it catches the moon.
def worn(m):
    b = bmesh.new(); b.from_mesh(m)
    for _ in range(40): bmesh.ops.smooth_vert(b, verts=b.verts, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    m = m.copy(); b.to_mesh(m); b.free(); co = np.array([v.co[:] for v in m.vertices]); m.transform(Matrix.Diagonal((*(1 / (co.max(0) - co.min(0))), 1))); return m
for n, size in enumerate(((36, 27, 16), (31, 25, 15), (27, 20, 15))):
    lods = []
    for level, faces in enumerate((220, 80, 36)):
        t = thin(worn(scans[(0, 2, 4)[n]]), faces); t.transform(Matrix.Diagonal((*(np.array(size) / 100), 1))); t.transform(Matrix.Translation((0, 0, -min(v.co.z for v in t.vertices))))
        t.uv_layers.remove(t.uv_layers[0]); finish(t, BROWN if n == 1 else PALE, np.array((.3 * n, .2 * n)), True); t.materials.clear(); t.materials.append(bpy.data.materials['waymark'])
        t.polygons.foreach_set('use_smooth', [True] * len(t.polygons)); t.set_sharp_from_angle(angle=(1.2, .8, .7)[level])
        o = bpy.data.objects.new(f'wayside_{n}_LOD{level}', t); t.name = o.name; scene.collection.objects.link(o); lods.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('WAYSIDE', n, [len(o.data.polygons) for o in lods], [round(x, 2) for x in lods[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/wayside_{n}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
