"""Blender: four cairns that mark the paths (Places/waymark_0..3.fbx) with their picture (waymark_heap_d/_n), and three pale stones that lie along the paths' edges (wayside_0..2.fbx) with theirs (waymark_d/_n). The summit's big cairn is in make_places.py.
Tools/blender.sh --factory-startup -b -P Tools/make_cairns.py -- Assets/Art [look <folder>]
A cairn as hill walkers build it: rings of flat stones, each ring narrower and its joints over the middles of the last, a flat one over them and a small pale one on top. Seen from afar it is a cone, and nothing in nature is.
The stones are the scans of Assets/Art/Cover (rock_moss_set_02) with their own picture, once as it is and once bleached for the pale one. Those by the edges wear the scan of Assets/Art/Ground/rock (rock_boulder_dry)."""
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

# The cairns' picture: left the scans' own, warm grey as weathered stone is, right the same bleached to quartz, of which only the grain and a little lichen are left.
def light(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def file(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def half(a): return (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
own, bumps2 = half(light(pixels(art + '/Cover/rock_moss_set_02_d.jpg'))), half(pixels(art + '/Cover/rock_moss_set_02_n.jpg'))
grey = own.mean(2, keepdims=True); tone_ = grey / grey.mean(); stone = tone_ ** 1.35 * (own / grey / (own / grey).mean((0, 1))) ** 2.2 * np.array((.155, .139, .115), np.float32)
quartz = (tone_ ** .8 * .56) * np.array((1, .97, .9), np.float32) * (.75 + .25 * own / grey)
def wide(name, a):
    j = bpy.data.images.new(name, 2 * SIDE, SIDE); j.pixels.foreach_set(np.dstack([np.clip(a, 0, 1), np.ones((SIDE, 2 * SIDE), np.float32)]).astype(np.float32).ravel()); j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92)
wide('waymark_heap_d.jpg', np.hstack([file(stone), file(quartz)])); wide('waymark_heap_n.jpg', np.hstack([bumps2, bumps2]))

def scan(i, level='LOD0'):
    had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{art}/Cover/rock_{i}.fbx')
    new = [o for o in bpy.data.objects if o not in had]; o = next(o for o in new if o.name.endswith(level))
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

GRID = .03
def settle(pile, m, x, y, yaw, rng):
    """Tilted a little and let down until it touches: of some ways to lie the one with the smallest gaps, borne under its middle."""
    best = None; near_ = [t for t, u, v, r in pile if math.hypot(u - x, v - y) < r + .25]
    for yaw in yaw + rng.normal(0, .22, 3):
        for a, b in itertools.product((-.14, 0, .14), repeat=2):
            turn = Matrix.Rotation(a, 4, 'X') @ Matrix.Rotation(b, 4, 'Y') @ Matrix.Rotation(yaw, 4, 'Z'); own = tree(m, turn); gaps, at = [], []
            for u, v in itertools.product(np.arange(-.21, .211, GRID), repeat=2):
                under = own.ray_cast(Vector((u, v, -1)), Vector((0, 0, 1)))[0]
                if under is None: continue
                hits = [t.ray_cast(Vector((x + u, y + v, 3)), Vector((0, 0, -1)))[0] for t in near_]; gaps.append(under.z - max([0] + [h.z for h in hits if h])); at.append((u, v))
            gaps = np.array(gaps); at = np.array(at); fall = np.partition(gaps, 1)[1]; gaps -= fall; near = gaps < .015   # one corner may sink in: it is packed, not balanced
            cost = np.minimum(gaps, .05).mean() + .4 * np.hypot(*at[near].mean(0)) + .02 * (abs(a) + abs(b))
            if best is None or cost < best[0]: best = (cost, Matrix.Translation((x, y, -fall - .004)) @ turn)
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

flats = [scan(i, 'LOD1') for i in (7, 8, 9, 11, 12)]
def dressed(m, pale):
    for q in m.uv_layers[0].data: q.uv = (q.uv[0] % 1 / 2 + (.5 if pale else 0), q.uv[1])
# Rings from the ground up: how far out their faces stand, how high the stones are, in metres; the last cairn is a slighter one.
RINGS = [[(.40, .14), (.35, .13), (.29, .12), (.235, .11), (.18, .10)], [(.37, .16), (.305, .14), (.24, .125), (.18, .11)], [(.43, .13), (.375, .13), (.32, .115), (.265, .11), (.21, .10), (.155, .09)], [(.34, .15), (.28, .13), (.22, .12), (.165, .10)]]
for n, rings in enumerate(RINGS):
    rng = np.random.default_rng((40, 51, 42, 43)[n]); pile, laid, first = [], [], 0
    def lay(size, x, y, yaw, pale=False):
        m = flats[int(rng.integers(len(flats)))].copy(); m.transform(Matrix.Diagonal((*size, 1)))
        if rng.random() < .5: m.transform(Matrix.Rotation(math.pi, 4, 'X'))
        body = thin(m, 120); at = settle(pile, body, x, y, yaw, rng); pile.append((tree(body, at), x, y, max(size) / 2)); laid.append((m, at, pale))
    for far, high in rings:
        deep = min(.2, far * .75); long = max(.16, min(.30, far * .8)); count = max(3, round(math.tau * (far - deep / 2) / long)); first += math.pi / count
        if far > .15: lay((max(.13, 2 * (far - deep) + .05), max(.11, 2 * (far - deep) + .02), high), 0, 0, rng.random() * 6)   # what fills the middle bears the next ring
        for k in range(count):
            turn = first + k * math.tau / count + rng.normal(0, .05); l = long * rng.uniform(.88, 1.16); r = far - deep / 2 + rng.normal(0, .012)
            lay((l, deep * rng.uniform(.85, 1.15), high * rng.uniform(.75, 1.2)), math.cos(turn) * r, math.sin(turn) * r, turn + math.pi / 2)
    last = rings[-1][0]; lay((last * 1.8, last * 1.5, .085), 0, 0, rng.random() * 6); lay((.15, .125, .12), .01, 0, rng.random() * 6, True)
    for u in range(3): t = rng.random() * 6.28; lay((.17, .13, .08), math.cos(t) * (rings[0][0] + .1), math.sin(t) * (rings[0][0] + .1), rng.random() * 6)   # rolled off it
    lods = []
    for level, faces in enumerate((150, 44, 12)):  # the lighter, the more edges are left hard, or the shading runs against the shape
        parts = []
        for m, at, pale in laid:
            t = thin(m, faces); dressed(t, pale); t.transform(at); t.materials.clear(); t.materials.append(bpy.data.materials.get('heap') or bpy.data.materials.new('heap'))
            t.polygons.foreach_set('use_smooth', [True] * len(t.polygons)); t.set_sharp_from_angle(angle=(.75, .45, .15)[level])
            o = bpy.data.objects.new('stone', t); scene.collection.objects.link(o); parts.append(o)
        bpy.ops.object.select_all(action='DESELECT')
        for o in parts: o.select_set(True)
        bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); parts[0].name = parts[0].data.name = f'waymark_{n}_LOD{level}'; lods.append(parts[0])
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('CAIRN', n, len(laid), 'stones', [len(o.data.polygons) for o in lods], [round(x, 2) for x in lods[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/waymark_{n}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    for o in lods: o.location.x = 1.3 * n - 2; o.hide_render = not o.name.endswith('LOD0')

# Loose splinters beside a path, of the same rock (TarnBuilder.Chips joins them by the hundred).
for n, i in enumerate((1, 4, 2, 3)):
    m = flats[i].copy(); m.transform(Matrix.Diagonal((1.15, .9, (.5, .62, .4, .55)[n], 1))); bpy.ops.object.select_all(action='DESELECT')
    for level, faces in enumerate((90, 32, 10)):
        t = thin(m, faces); dressed(t, False); t.materials.clear(); t.materials.append(bpy.data.materials['heap']); t.polygons.foreach_set('use_smooth', [True] * len(t.polygons)); t.set_sharp_from_angle(angle=(.6, .3, .15)[level])
        o = bpy.data.objects.new(f'chip_{n}_LOD{level}', t); scene.collection.objects.link(o); o.select_set(True); o.hide_render = True
    bpy.ops.export_scene.fbx(filepath=f'{out}/chip_{n}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

# One pale stone each, worn round by the brook, its foot at z 0, to lie half a hand deep in the ground: it catches the moon.
def worn(m):
    b = bmesh.new(); b.from_mesh(m)
    for _ in range(40): bmesh.ops.smooth_vert(b, verts=b.verts, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    m = m.copy(); b.to_mesh(m); b.free(); co = np.array([v.co[:] for v in m.vertices]); m.transform(Matrix.Diagonal((*(1 / (co.max(0) - co.min(0))), 1))); return m
for n, size in enumerate(((36, 27, 16), (31, 25, 15), (27, 20, 15))):
    lods = []
    for level, faces in enumerate((220, 80, 36)):
        t = thin(worn(scans[(0, 2, 4)[n]]), faces); t.transform(Matrix.Diagonal((*(np.array(size) / 100), 1))); t.transform(Matrix.Translation((0, 0, -min(v.co.z for v in t.vertices))))
        t.uv_layers.remove(t.uv_layers[0]); finish(t, BROWN if n == 1 else PALE, np.array((.3 * n, .2 * n)), True); t.materials.clear(); t.materials.append(bpy.data.materials.get('waymark') or bpy.data.materials.new('waymark'))
        t.polygons.foreach_set('use_smooth', [True] * len(t.polygons)); t.set_sharp_from_angle(angle=(1.2, .8, .7)[level])
        o = bpy.data.objects.new(f'wayside_{n}_LOD{level}', t); t.name = o.name; scene.collection.objects.link(o); lods.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('WAYSIDE', n, [len(o.data.polygons) for o in lods], [round(x, 2) for x in lods[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/wayside_{n}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

if 'look' in sys.argv:
    for o in scene.objects: o.hide_render = o.hide_render or o.name.startswith('wayside')
    m = bpy.data.materials['heap']; m.use_nodes = True; nt = m.node_tree; p = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); p.inputs['Roughness'].default_value = .85
    t, u, k = nt.nodes.new('ShaderNodeTexImage'), nt.nodes.new('ShaderNodeTexImage'), nt.nodes.new('ShaderNodeNormalMap'); t.image = bpy.data.images.load(f'{out}/waymark_heap_d.jpg'); u.image = bpy.data.images.load(f'{out}/waymark_heap_n.jpg'); u.image.colorspace_settings.name = 'Non-Color'
    nt.links.new(t.outputs[0], p.inputs['Base Color']); nt.links.new(u.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], p.inputs['Normal'])
    bpy.ops.mesh.primitive_plane_add(size=200); g = bpy.data.materials.new('grass'); g.use_nodes = True; next(x for x in g.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.06, .075, .025, 1); bpy.context.object.data.materials.append(g)
    w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; q = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); q.inputs[0].default_value = (.6, .75, 1, 1); q.inputs[1].default_value = .7
    l = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); l.data.energy = 4; l.data.angle = .01; l.rotation_euler = (.7, .35, .5); scene.collection.objects.link(l)
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(c); scene.camera = c; c.data.lens = 30
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 32; scene.render.resolution_x, scene.render.resolution_y = 1400, 700; scene.view_settings.view_transform = 'Standard'
    for i, (eye, to) in enumerate((((0, -3.6, 1.65), (0, 0, .3)), ((-3.5, -1.6, 1.2), (-2, 0, .35)), ((0, -40, 1.65), (0, 0, .5)))):
        c.location = eye; c.rotation_euler = (Vector(to) - c.location).to_track_quat('-Z', 'Y').to_euler(); c.data.lens = 200 if i == 2 else 30; scene.render.filepath = f'{sys.argv[-1]}/c{i}.png'; bpy.ops.render.render(write_still=True)
