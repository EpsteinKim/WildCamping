"""Blender: the three fishing rods with their reels: a 3.9 m float rod, a 2.1 m lure rod, a 2.74 m fly rod.
blender --factory-startup -b -P Tools/make_rods.py -- Assets/Art/Rods [float lure fly] [quick] [look <folder>]
All measures below are millimetres in Unity's axes: +z from the butt to the tip, y down to the reel, -x the angler's left; the right hand's middle is at z = 152.
Each rod gives rod_<way>.fbx (every part about its own origin, unparented), rod_<way>.json (where each part goes, and the guides) and three baked pictures of the
reel and seat: colour, mask (metal, occlusion, -, smoothness) and normal. RodBuilder puts them together. In `blank` and `guides` the second UV is the z in metres that
the bend takes a vertex by: a guide goes as one stiff piece. Cork, thread and carbon are tiling pictures made here too."""
import bpy, bmesh, sys, os, math, json
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
out = os.path.abspath(args[0]); os.makedirs(out, exist_ok=True)
quick = 'quick' in args; look = os.path.abspath(args[args.index('look') + 1]) if 'look' in args else None
ways = [w for w in ('float', 'lure', 'fly') if w in args] or ['float', 'lure', 'fly']
TAU = 2 * math.pi
scene = bpy.context.scene
LIGHT = False  # each rod is built twice: fine, to be baked from, and light, for the game: fewer sides, and screws, knurls and threads only in the pictures
def fewer(n, least=6): return max(least, int(round(n * .55))) if LIGHT else n
def finely(make):
    """What is cast is always melted from fine parts and thinned afterwards, so that the light one lies on the fine one."""
    global LIGHT
    was, LIGHT = LIGHT, False; made = make(); LIGHT = was; return made

# ---------------------------------------------------------------- shapes
def smooth(points, steps=6):
    """A Catmull-Rom curve through the points."""
    if LIGHT: steps = max(2, steps // 2)
    p = np.array(points, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); o = []
    for i in range(1, len(p) - 2):
        for t in np.arange(steps) / steps:
            a, b, c, d = p[i - 1:i + 3]; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(o + [p[-2]])
def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)
def mesh(name, v, f, mat, uv=None, sharp=38, bend=None):
    """v in millimetres, Unity's axes. uv: one per face corner. bend: the z (mm) each vertex is bent by."""
    m = bpy.data.meshes.new(name); m.from_pydata([(-p[0] * .001, -p[2] * .001, p[1] * .001) for p in np.asarray(v, float).tolist()], [], f)
    m.materials.append(material(mat)); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o)
    l = m.uv_layers.new(name='UVMap')
    if uv is not None: l.data.foreach_set('uv', np.array([c for face in uv for c in face], np.float32).ravel())
    if bend is not None:
        l = m.uv_layers.new(name='Bend'); l.data.foreach_set('uv', np.array([(bend[i] * .001, 0) for p in m.polygons for i in p.vertices], np.float32).ravel())
    b = bmesh.new(); b.from_mesh(m); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-6); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(m); b.free()
    for p in m.polygons: p.use_smooth = True
    m.set_sharp_from_angle(angle=math.radians(sharp)); return o
def loft(name, rings, mat, caps=True, loop=False, tile=(1, 20), sharp=38, bend=None):
    """Closed rings joined one to the next. The picture goes once round (times tile[0]) and once every tile[1] mm along."""
    n, c = len(rings), len(rings[0]); v = [p for r in rings for p in r]; f, uv = [], []
    mid = [np.mean(r, 0) for r in rings]; along = np.concatenate([[0], np.cumsum([np.linalg.norm(b - a) for a, b in zip(mid, mid[1:])])]) + mid[0][2]
    # On a flat end, and where a loop closes, the rings lie in one place along: there the picture goes by the way over the surface, or it would be drawn out of a line.
    step = [np.linalg.norm(mid[(i + 1) % n] - mid[i]) for i in range(n)]; over = [np.linalg.norm(np.subtract(rings[(i + 1) % n], rings[i]), axis=1).mean() for i in range(n)]; step = [s if s > .2 * o else o for s, o in zip(step, over)]
    for i in range(n if loop else n - 1):
        for k in range(c):
            j, i1 = (k + 1) % c, (i + 1) % n; f.append((i * c + k, i * c + j, i1 * c + j, i1 * c + k))
            a, b = along[i] / tile[1], (along[i] + step[i]) / tile[1]; uv.append([(k / c * tile[0], a), ((k + 1) / c * tile[0], a), ((k + 1) / c * tile[0], b), (k / c * tile[0], b)])
    if caps and not loop:
        for i in (0, n - 1): p, q = np.argsort(np.ptp(rings[i], axis=0))[1:]; f.append(tuple(i * c + k for k in range(c))); uv.append([(rings[i][k][p] / 40 + .5, rings[i][k][q] / 40 + .5) for k in range(c)])
    if bend is None: b = None
    elif np.ndim(bend) == 0: b = [bend] * len(v)
    else: b = np.repeat(bend, c)
    return mesh(name, v, f, mat, uv, sharp, b)
def lathe(name, prof, mat, sides=64, axis=2, at=(0, 0, 0), loop=False, wave=None, tile=(1, 20), sharp=38, bend=None):
    """prof: (along, radius) about axis 0 x, 1 y or 2 z. wave(angle, along) is added to the radius."""
    rings = []
    if LIGHT: sides, wave = 46 if sides > 90 else fewer(sides, 8), None
    for l, r in prof:
        ring = []
        for q in np.arange(sides) * TAU / sides:
            p = [0., 0., 0.]; rr = max(r + (wave(q, l) if wave else 0), 0); p[axis] = l; p[(axis + 1) % 3] = math.cos(q) * rr; p[(axis + 2) % 3] = math.sin(q) * rr; ring.append(np.add(p, at))
        rings.append(ring)
    if bend == 'own': bend = [l + at[2] for l, r in prof]
    return loft(name, rings, mat, True, loop, tile, sharp, bend)
def tube(name, pts, radii, mat, sides=12, side=(1, 0, 0), power=2, sharp=50, bend=None):
    """A swept bar. radii: number, (across `side`, the other way), or a function of 0..1 giving either. power 2 is an ellipse, more is squarer."""
    pts = np.asarray(pts, float); rings = []; s = np.array(side, float); sides = fewer(sides, 4)
    for i, p in enumerate(pts):
        d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d); s = s - d * s.dot(d); s /= np.linalg.norm(s); u = np.cross(s, d)
        r = radii(i / (len(pts) - 1)) if callable(radii) else radii; rx, ry = r if hasattr(r, '__len__') else (r, r)
        P = lambda c: math.copysign(abs(c) ** (2 / power), c)
        rings.append([p + s * P(math.cos(q)) * rx + u * P(math.sin(q)) * ry for q in (np.arange(sides) + .5) * TAU / sides])
    return loft(name, rings, mat, sharp=sharp, bend=bend)
def torus(name, at, r, wire, mat, sides=10, steps=40, flat=1, bend=None):
    sides = fewer(sides, 4); return lathe(name, [(math.sin(a) * wire * flat, r + math.cos(a) * wire) for a in np.arange(sides) * TAU / sides], mat, steps, 2, at, True, bend=bend, sharp=60)
def only(*objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
def join(name, parts, origin=(0, 0, 0)):
    only(*parts); bpy.ops.object.join(); o = bpy.context.object; o.name = o.data.name = name
    o.data.transform(__import__('mathutils').Matrix.Translation((origin[0] * .001, origin[2] * .001, -origin[1] * .001))); o['at'] = [c * .001 for c in origin]; return o
def apply(o, kind, **how):
    m = o.modifiers.new(kind, kind)
    for k, x in how.items(): setattr(m, k, x)
    only(o); bpy.ops.object.modifier_apply(modifier=m.name)
def cast(name, parts, mat, tris, voxel=.5, rounds=6):
    """Solids melted into one, as a casting: the corners between them get a fillet."""
    o = join(name, parts); apply(o, 'REMESH', mode='VOXEL', voxel_size=voxel * .001); apply(o, 'SMOOTH', factor=.5, iterations=rounds)
    apply(o, 'DECIMATE', ratio=min(1, tris * (.22 if LIGHT else 1) / (2 * len(o.data.polygons)))); o.data.materials.clear(); o.data.materials.append(material(mat))
    if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
    for p in o.data.polygons: p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(60)); return o
def drill(o, cutters):
    for c in cutters:
        apply(o, 'BOOLEAN', object=c, operation='DIFFERENCE', solver='EXACT'); bpy.data.objects.remove(c)
    for p in o.data.polygons: p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(38)); return o
def tidy(o, sharp=None):
    """Melts needles and slivers under 0.01 mm away, as cutting and thinning leave them; `sharp` sets the hard edges anew."""
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b, faces=b.faces); seen = lambda f: f.calc_area() > 1e-6 * max(e.calc_length() for e in f.edges)
    for dist in (5e-6, 1e-5, 2e-5, 4e-5):
        bmesh.ops.dissolve_degenerate(b, dist=dist, edges=b.edges); bmesh.ops.triangulate(b, faces=b.faces)
        # A flat triangle with three long sides: its longest side is turned over into the neighbour.
        for f in [f for f in b.faces if not seen(f)]:
            if f.is_valid: bmesh.ops.rotate_edges(b, edges=[max(f.edges, key=lambda e: e.calc_length())])
        if all(map(seen, b.faces)): break
    bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(o.data); b.free()
    if sharp: o.data.set_sharp_from_angle(angle=math.radians(sharp))
def bare(*parts):
    """Takes off the faces that can never be seen, however the rod is turned: from them every way out ends on one of `parts`, which must not move against each other."""
    from mathutils import Vector; from mathutils.bvhtree import BVHTree
    place = lambda o: Vector((-o['at'][0], -o['at'][2], o['at'][1])); v, f = [], []
    for o in parts: n, at = len(v), place(o); v += [p.co + at for p in o.data.vertices]; f += [[n + i for i in p.vertices] for p in o.data.polygons]
    tree = BVHTree.FromPolygons(v, f); golden = [(math.sqrt(1 - z * z), 2.39996 * k, z) for k in range(160) for z in [1 - (2 * k + 1) / 160]]; ways = [Vector((r * math.cos(a), r * math.sin(a), z)) for r, a, z in golden]
    for o in parts:
        at = place(o); b = bmesh.new(); b.from_mesh(o.data); gone = []
        for p in b.faces:
            mid = p.calc_center_median(); out_ = [w for w in ways if w.dot(p.normal) > .03]
            if not any(tree.ray_cast(q + at + p.normal * 2e-6 + w * 1e-6, w, .5)[0] is None for q in [mid] + [mid.lerp(c.co, .85) for c in p.verts] for w in out_): gone.append(p)
        bmesh.ops.delete(b, geom=gone, context='FACES'); b.to_mesh(o.data); b.free()
def arc(r, a, b, n): return [(r * math.cos(t), r * math.sin(t)) for t in np.linspace(a, b, n)]

# ---------------------------------------------------------------- pictures that repeat: cork, carbon, thread
def blur(a, *r):
    for ax, k in enumerate(r):
        if k: a = np.real(np.fft.ifft(np.fft.fft(a, axis=ax) * np.exp(-2 * (math.pi * k * np.fft.fftfreq(a.shape[ax])) ** 2).reshape([-1 if i == ax else 1 for i in range(a.ndim)]), axis=ax))
    return a
def noise(rng, shape, *r): a = blur(rng.standard_normal(shape), *r); return a / a.std()
def save(name, rgb, colour, folder=None):
    h, w = rgb.shape[:2]; a = np.ones((h, w, 4), np.float32); a[..., :rgb.shape[2]] = rgb
    i = bpy.data.images.new(name, w, h, alpha=True, float_buffer=False); i.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'
    i.pixels.foreach_set(np.clip(a, 0, 1).ravel()); i.filepath_raw = f'{folder or out}/{name}.png'; i.file_format = 'PNG'; i.save(); return i
def bumps(h, mm, strength=1):
    """Normal picture of a height in mm on texels of `mm`."""
    dx, dy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * mm[0]), (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * mm[1]); n = np.stack([-dx * strength, -dy * strength, np.ones_like(h)], -1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True) * .5 + .5
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def pictures():
    rng = np.random.default_rng(11)
    # Cork, 80 mm round and 43 rings of 12.7 mm along, z 0 at its foot: one picture for every grip, soiled where hands lie. Every ring is cut from another piece of bark.
    W, L, rings = 1024, 4096, 43; mm = (80 / W, rings * 12.7 / L); edge = np.round(np.arange(rings + 1) * L / rings).astype(int); shade, pore, grain, joint = (np.zeros((L, W)) for _ in range(4))
    for k in range(rings):
        at = slice(edge[k], edge[k + 1]); h = edge[k + 1] - edge[k]; n = lambda *r: noise(rng, (512, W), *r)[:h]
        shade[at] = .25 * n(22, 30) + .25 * n(8, 8) + .2 * n(2.6, 3.5) + rng.uniform(-.8, .8); grain[at] = n(.8, 1) + .6 * n(1.9, 2)
        # The breathing pores of the bark run through the ring: dark streaks along the rod, and pits and specks between, more in one ring than in another.
        pore[at] = np.clip((n(rng.uniform(6, 13), 1.6) + .5 * n(19, 20) - rng.uniform(1.75, 2.5)) * 1.6, 0, 1); pore[at] = np.maximum(pore[at], np.clip((n(1.2, 1.7) - 2.3) * 1.8, 0, 1)); pore[at] = np.maximum(pore[at], np.clip((n(2.6, 3.6) - 2.35) * 1.5, 0, .9))
        y = np.arange(h) * mm[1]; joint[at] = (np.exp(-(np.minimum(y, h * mm[1] - y) / .16) ** 2) * rng.uniform(.5, 1))[:, None]
    joint *= np.clip(.8 + .35 * noise(rng, (L, W), 1, 14), 0, 1)
    light, dark, hole, dust = np.array((.55, .385, .235)), np.array((.32, .19, .10)), np.array((.075, .04, .022)), np.array((.40, .285, .175))
    t = np.clip(.42 + .24 * shade + .2 * grain, 0, 1)[..., None]; c = light * (1 - t * .8) + dark * t * .8
    # Sanding dust and filler sit in the middle of most pits, paler than their rim.
    filled = np.clip((blur(pore, 1.3, 1.1) - .5) * 3, 0, 1) * np.clip(noise(rng, (L, W), 14, 18) + .6, 0, 1); c = c * (1 - pore[..., None]) + (hole * (1 - filled[..., None]) + dust * filled[..., None]) * pore[..., None]
    z = np.arange(L) * mm[1]; z = np.where(z > 340, z - rings * 12.7, z); worn = np.exp(-((z - 138) / 42) ** 2) + .8 * np.exp(-((z + 118) / 45) ** 2) + .5 * np.exp(-((z - 50) / 25) ** 2) + .4 * np.exp(-((z - 238) / 14) ** 2)
    grime = np.clip(worn[:, None] * (.42 + .2 * noise(rng, (L, W), 30, 45) + .1 * noise(rng, (L, W), 5, 7)) + .08 + .05 * noise(rng, (L, W), 40, 60), 0, .8)
    c = c * (1 - grime[..., None] * np.array((.52, .60, .66))); c = c * (1 - joint[..., None] * .72); height = -.22 * blur(pore, .6, .8) * (1 - .6 * filled) + .014 * grain - .06 * joint
    save('cork_d', srgb(c), True); save('cork_n', bumps(height, mm), False)
    save('cork_m', np.stack([np.zeros((L, W)), 1 - .7 * blur(pore, .8, 1) - .3 * joint, np.zeros((L, W)), np.clip(.15 + .03 * shade - .1 * pore + .16 * grime, 0, 1)], -1), False)
    # Carbon as it comes off the mandrel, unsanded: the tape that pressed it leaves a slow screw of fine ridges, 50 mm to the picture, under clear lacquer.
    W, L = 256, 1024; u, v = np.meshgrid(np.arange(W) / W, np.arange(L) / L); turn = (v * 18 + u) % 1; ridge = np.minimum(turn, 1 - turn) * 2
    h = .006 * (1 - np.clip(ridge * 3, 0, 1)) ** 2 + .001 * noise(rng, (L, W), 40, 8); fibre = noise(rng, (L, W), 40, 1.2)
    k = .02 + .0012 * fibre + .003 * (1 - np.clip(ridge * 4, 0, 1)); save('carbon_d', srgb(np.stack([k, k * 1.02, k * 1.08], -1)), True); save('carbon_n', bumps(h, (30 / W, 50 / L)), False)
    # Whipping thread, 0.15 mm a turn, 6 mm to the picture, seen through resin.
    W, L = 64, 1024; u, v = np.meshgrid(np.arange(W) / W, np.arange(L) / L); q = (v * 40 + u) % 1; round_ = np.sqrt(np.clip(1 - (2 * q - 1) ** 2, 0, 1)); each = np.repeat(rng.uniform(.8, 1.1, 41), 26)[:L][:, None]
    k = (.35 + .65 * round_) * each * (1 + .06 * noise(rng, (L, W), 1, 5)); save('thread_d', srgb(np.stack([k] * 3, -1) * .8), True); save('thread_n', bumps(.02 * round_, (30 / W, 6 / L), .6), False)

# ---------------------------------------------------------------- paints of the reel and the seat, baked to one set of pictures a rod
PAINT = {  # `paint`, `slate`, `black` and `satin` are lacquer, not metal: at dusk Day and Bounce lift only the diffuse light, so a dark metal, which has none, was a black lump in a hand one saw well. `turned` shows the rings of the lathe
    'paint': ((.082, .086, .094), 0, .78, .7), 'slate': ((.112, .112, .116), 0, .84, .8), 'turned': ((.225, .213, .20), 1, .66, .3),  # linear colour, metal, smoothness, bare edge (colour, how much), orange-peel and scratches
    'black': ((.045, .046, .050), 0, .80, .7), 'satin': ((.082, .085, .093), 0, .65, .45), 'gun': ((.275, .258, .235), 1, .68, .4), 'silver': ((.45, .43, .395), 1, .74, .2), 'steel': ((.66, .63, .57), 1, .80, .1),  # a little warm: under a clear sky they mirror little but blue
    'gold': ((.60, .43, .19), 1, .76, .25), 'bronze': ((.20, .125, .07), 1, .64, .4), 'rubber': ((.017, .017, .018), 0, .34, 0), 'eva': ((.022, .022, .024), 0, .2, 0), 'wood': ((.13, .055, .022), 0, .68, 0),
    'mono': ((.075, .095, .07), 0, .80, 0), 'braid': ((.062, .080, .048), 0, .42, 0), 'flyline': ((.46, .41, .09), 0, .45, 0), 'backing': ((.65, .18, .04), 0, .3, 0), 'dark': ((.006, .006, .007), 0, .3, 0)}
def paints(kind):
    """Sets every paint's nodes for one pass: 'colour', 'mask' or 'normal'."""
    for name, (colour, metal, shine, edge) in PAINT.items():
        m = bpy.data.materials.get(name)
        if not m: continue
        m.use_nodes = True; t = m.node_tree; n, l = t.nodes, t.links; n.clear(); new = lambda k, **kw: [x := n.new(k), [setattr(x, a, b) for a, b in kw.items()]][0]
        o = new('ShaderNodeOutputMaterial'); target = new('ShaderNodeTexImage', name='target', image=bpy.data.images['bake'])
        n.active = target; target.select = True
        bevel = new('ShaderNodeBevel', samples=8); bevel.inputs['Radius'].default_value = .00045
        where = new('ShaderNodeTexCoord')
        def grain(scale, detail=3, stretch=(1, 1, 1)):
            q = new('ShaderNodeMapping'); q.inputs['Scale'].default_value = stretch; l.new(where.outputs['Object'], q.inputs[0]); x = new('ShaderNodeTexNoise'); x.inputs['Scale'].default_value = scale; x.inputs['Detail'].default_value = detail; l.new(q.outputs[0], x.inputs['Vector']); return x.outputs[0]
        def math_(op, a, b, c=None, clamp=False):
            x = new('ShaderNodeMath', operation=op, use_clamp=clamp)
            for i, y in enumerate((a, b, c)):
                if y is None: continue
                if isinstance(y, (int, float)): x.inputs[i].default_value = y
                else: l.new(y, x.inputs[i])
            return x.outputs[0]
        if kind == 'normal':
            b = new('ShaderNodeBsdfPrincipled'); normal = bevel.outputs[0]
            fine = {'rubber': (2500, .1), 'eva': (3000, .16), 'black': (900, .012), 'paint': (900, .012), 'slate': (900, .012), 'flyline': (0, 0), 'braid': (4000, .2), 'backing': (3000, .2)}.get(name, (0, 0))
            if fine[1]:
                u = new('ShaderNodeBump'); u.inputs['Strength'].default_value = 1; u.inputs['Distance'].default_value = fine[1] * .001; l.new(grain(fine[0]), u.inputs['Height']); l.new(normal, u.inputs['Normal']); normal = u.outputs[0]
            if name == 'turned':  # about the fly reel's axle: Blender's x through y -5, z -58 mm
                off = new('ShaderNodeVectorMath', operation='ADD'); off.inputs[1].default_value = (0, .005, .058); flat = new('ShaderNodeVectorMath', operation='MULTIPLY'); flat.inputs[1].default_value = (0, 1, 1); far = new('ShaderNodeVectorMath', operation='LENGTH')
                l.new(where.outputs['Object'], off.inputs[0]); l.new(off.outputs[0], flat.inputs[0]); l.new(flat.outputs[0], far.inputs[0]); u = new('ShaderNodeBump'); u.inputs['Strength'].default_value = 1; u.inputs['Distance'].default_value = .000014
                l.new(math_('SINE', math_('MULTIPLY', far.outputs['Value'], TAU / .0008), 0), u.inputs['Height']); l.new(normal, u.inputs['Normal']); normal = u.outputs[0]
            l.new(normal, b.inputs['Normal']); l.new(b.outputs[0], o.inputs[0]); continue
        geometry = new('ShaderNodeNewGeometry'); dot = new('ShaderNodeVectorMath', operation='DOT_PRODUCT'); l.new(bevel.outputs[0], dot.inputs[0]); l.new(geometry.outputs['Normal'], dot.inputs[1])
        turn = math_('SUBTRACT', 1, dot.outputs['Value']); worn = math_('MULTIPLY', math_('SUBTRACT', math_('MULTIPLY', turn, 7), math_('MULTIPLY', grain(420, 5), .9)), edge * 1.6, clamp=True)
        smudge = math_('SUBTRACT', grain(90, 5), .5); emit = new('ShaderNodeEmission'); l.new(emit.outputs[0], o.inputs[0])
        if kind == 'colour':
            mix = new('ShaderNodeMix', data_type='RGBA'); a, b = mix.inputs[6], mix.inputs[7]
            a.default_value = (*colour, 1); b.default_value = ((.34, .34, .34, 1) if metal or name in ('paint', 'slate', 'black', 'satin') else (*colour, 1))
            if name == 'wood':
                # Burr walnut: a warped, streaky figure.
                g = grain(420, 9, (1, .07, 1)); ramp = new('ShaderNodeValToRGB'); e = ramp.color_ramp.elements; e[0].position, e[1].position = .36, .66; e[0].color, e[1].color = (.050, .021, .009, 1), (.150, .064, .024, 1); l.new(g, ramp.inputs[0]); l.new(ramp.outputs[0], a)
                b.default_value = (.05, .02, .01, 1); worn = math_('MULTIPLY', math_('SUBTRACT', grain(900, 4, (1, .08, 1)), .56), 4, clamp=True)
            l.new(worn, mix.inputs[0]); l.new(mix.outputs[2], emit.inputs[0])
            if name in ('mono', 'braid', 'flyline'):
                # The strands lie beside each other and cross at a slant as the spool goes in and out: on a spinning reel about the rod's way, on the fly reel in rings about its axle.
                at = new('ShaderNodeSeparateXYZ'); l.new(where.outputs['Object'], at.inputs[0]); x, y, z = at.outputs
                if name == 'flyline': strand = math_('SINE', math_('MULTIPLY', math_('SQRT', math_('ADD', math_('POWER', math_('ADD', y, .005), 2), math_('POWER', math_('ADD', z, .058), 2)), 0), TAU / .0015), 0)
                else:
                    round_ = math_('MULTIPLY', math_('ARCTAN2', x, math_('SUBTRACT', z, AY * .001)), 14); along = math_('MULTIPLY_ADD', y, TAU / .0009, math_('MULTIPLY', grain(110, 3), 9))
                    strand = math_('MAXIMUM', math_('SINE', math_('ADD', along, round_), 0), math_('SUBTRACT', math_('SINE', math_('SUBTRACT', along, round_), 0), .8))
                dim = new('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); dim.inputs[0].default_value = 1; l.new(mix.outputs[2], dim.inputs[6]); l.new(math_('MULTIPLY_ADD', strand, .30, .82), dim.inputs[7]); l.new(dim.outputs[2], emit.inputs[0])
        else:
            s = math_('MULTIPLY_ADD', smudge, .16, shine); s = math_('SUBTRACT', s, math_('MULTIPLY', worn, .12), clamp=True); c = new('ShaderNodeCombineColor'); c.inputs[0].default_value = metal; l.new(s, c.inputs[2])
            l.new(c.outputs[0], emit.inputs[0])
def whole(parts):
    """A copy of the parts, each in its place, as one."""
    copies = []
    for p in parts:
        c = p.copy(); c.data = p.data.copy(); scene.collection.objects.link(c); at = p['at']; c.data.transform(__import__('mathutils').Matrix.Translation((-at[0], -at[2], at[1]))); copies.append(c)
    only(*copies); bpy.ops.object.join(); return bpy.context.object
def bake(way, fine, parts):
    """Unwraps the light parts into one square and bakes on them how the fine ones are painted, their occlusion, their small shapes and rounded edges. Writes the pictures."""
    size = 1024 if quick else 2048
    only(*parts); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=.0015, area_weight=.3, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT'); all_ = whole(parts)
    i = bpy.data.images.get('bake')
    if i: bpy.data.images.remove(i)
    i = bpy.data.images.new('bake', size, size, alpha=False, float_buffer=True); i.colorspace_settings.name = 'Non-Color'
    scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.render.bake.margin = 6; scene.world = scene.world or bpy.data.worlds.new('w'); scene.world.light_settings.distance = .012
    def take(kind, pass_, samples, across=True):
        paints(kind); scene.cycles.samples = samples; only(*([all_, fine] if across else [all_])); fine.hide_render = not across; bpy.ops.object.bake(type=pass_, use_clear=True, use_selected_to_active=across, use_cage=True, cage_extrusion=.0007, max_ray_distance=.0022); a = np.empty(size * size * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(size, size, 4)[..., :3].copy()
    n = 4 if quick else 24
    colour = take('colour', 'EMIT', n); mask = take('mask', 'EMIT', n); normal = take('normal', 'NORMAL', n); shade = take('mask', 'AO', 16 if quick else 64, False)[..., 0]  # the light one's own: taken across, every edge of the fine one shows as a dark line
    bpy.data.objects.remove(all_); bpy.data.objects.remove(fine)
    # Dust and skin lie in the corners: a little of the occlusion goes into the colour and takes the shine off.
    grime = np.clip((.75 - shade) / .75, 0, 1); colour = colour * (1 - .3 * grime[..., None]); mask[..., 2] *= 1 - .25 * grime
    save(f'reel_{way}_d', srgb(colour), True); save(f'reel_{way}_n', normal, False); save(f'reel_{way}_m', np.stack([mask[..., 0], shade, 0 * shade, mask[..., 2]], -1), False)

# ---------------------------------------------------------------- the reel seat and the grips
def seat(fixed, thread, z0=84, z1=222, r=11.6, foot=(122, 190)):
    """A tube with a fixed hood behind the reel's foot, a sliding hood before it and a knurled ring on the thread."""
    def hood(name, a, b, open_, mat):
        """A ring over the seat with a pocket below for the end of the foot; open_ is the end the foot comes in at."""
        rings = []; n = fewer(56)
        for s in np.linspace(0, 1, 9 if LIGHT else 13):
            z = a + (b - a) * s; e = min(1, min(s, 1 - s) / .12); rr = r + .35 + 1.55 * math.sqrt(e * (2 - e)); near = s if open_ > 0 else 1 - s; pocket = (1.2 + 2.7 * near) * math.sqrt(e * (2 - e))
            rings.append([(math.cos(q) * (rr + .2), math.sin(q) * rr - pocket * max(0, -math.sin(q)) ** 2.2, z) for q in np.arange(n) * TAU / n])
        inner = [[(math.cos(q) * (r - .3), math.sin(q) * (r - .3), z) for q in np.arange(n) * TAU / n] for z in (b, a)]
        return loft(name, rings + inner, mat, loop=True)
    p = [lathe('tube', [(z0, 9), (z0, r - .5), (z0 + .6, r)] + [(z0 + 8 + 2 * k, r) for k in range(3)] + [(z1 - .6, r), (z1, r - .5), (z1, 9)], fixed, 64)]
    for z in () if LIGHT else np.arange(196, 217, 1.4): p.append(torus('thread', (0, 0, z), r - .05, .42, fixed, 6, 56))
    p.append(hood('hood', foot[0] - 17, foot[0] + 8, 1, thread)); p.append(hood('hood', foot[1] - 7, foot[1] + 9, -1, thread))
    p.append(torus('trim', (0, 0, foot[0] - 17.6), r + .35, .55, 'gun', 8, 48)); p.append(torus('trim', (0, 0, foot[1] + 9.5), r + .35, .5, 'gun', 8, 48))
    p.append(lathe('ring', [(200, r - .2), (200, r + 1.5), (200.7, r + 2.2), (209.3, r + 2.2), (210, r + 1.5), (210, r - .2)], thread, 120, loop=True, wave=lambda q, l: .35 * math.cos(q * 40) if 200.5 < l < 209.5 else 0, sharp=30))
    return p
def cork(name, prof, sides=56):
    """Turned cork; its picture is laid by the place along the rod."""
    pts = smooth(prof, 6); return lathe(name, [(pts[0][0], 4)] + [tuple(q) for q in pts] + [(pts[-1][0], 4)], 'cork', sides, tile=(1, 43 * 12.7), sharp=42)

# ---------------------------------------------------------------- a 2500 fixed-spool reel; paints: body, side plates and rotor trim, spool, line, knob
AY, CZ = -83, 143  # the spool's axis below the rod's, the crank's place along the rod
def foot(z0, z1, half, thick, r=11.7, mat='body'):
    rings = []
    for s in np.linspace(0, 1, 9 if LIGHT else 25):
        e = math.sin(math.pi * s) ** .55 if 0 < s < 1 else 0; h, w = 1.1 + (thick - 1.1) * e, half * (.62 + .38 * e); xs = np.linspace(-w, w, 5 if LIGHT else 12)
        rings.append([(x, -math.sqrt(r * r - x * x), z0 + (z1 - z0) * s) for x in xs] + [(x, -math.sqrt(r * r - x * x) - h * (1 - .35 * (x / w) ** 4), z0 + (z1 - z0) * s) for x in xs[::-1]])
    return loft('foot', rings, mat)
def screw(at, axis, sign, r=1.7):
    """A small cap screw with a dark socket, its head towards sign on the axis."""
    if LIGHT: return []
    f = lambda l: l * sign
    return [lathe('screw', [(f(-1.2), r), (f(.5), r), (f(.8), r - .35), (f(.8), .95 * r / 1.7), (f(-.2), .9 * r / 1.7), (f(-.2), 0)], 'steel', 20, axis, at), lathe('socket', [(f(-.15), 0), (f(-.12), .85 * r / 1.7), (f(-.3), .85 * r / 1.7)], 'dark', 6, axis, at)]
def spinner(body, trim, rotor, spool, lip, line, knob, knob_end):
    made = {}
    # Gearbox: a wedge with creased sides, as wide as the rotor in front and drawn to a blunt point behind; the leg curves down from the foot and runs into it.
    shape = np.array([(27, 14.5), (10, 21), (-6, 19.5), (-25, 5), (-30, -4), (-24, -13), (-10, -20.5), (10, -21), (27, -15.5)], float)  # along the rod and up to it, from the middle
    side_ = np.roll(shape, -1, 0) - shape; out_ = np.stack([-side_[:, 1], side_[:, 0]], 1); out_ /= np.linalg.norm(out_, axis=1)[:, None]; deep = (out_ * shape).sum(1); out_ *= np.sign(deep)[:, None]; deep = np.abs(deep)
    def outline(q): d = np.array((math.cos(q), math.sin(q))); k = (np.maximum(0, out_ @ d / deep) ** 22).sum() ** (-1 / 22); return d * k
    rings = []
    for x in np.linspace(-1, 1, 25):
        k = (1 - abs(x * .995) ** 4) ** (1 / 2.6); ring = [outline(q) * k for q in np.arange(72) * TAU / 72]; rings.append([(x * 14.2 * (1 - .45 * min(1, max(0, (-a - 10) / 20)) ** 1.3), AY - 1 + b, 138 + a) for a, b in ring])
    leg = lambda: smooth([(0, -13, 155), (0, -22, 154.5), (0, -36, 152), (0, -50, 147), (0, -62, 142.5), (0, -74, 140)], 5)
    parts = finely(lambda: [loft('case', rings, body), foot(122, 190, 8, 4.2, 11.0, body),
             tube('leg', leg(), lambda t: (4.7 + 2.8 * max(0, 1 - t * 6) + 5 * max(0, t - .5) / .5, 8 + 7 * max(0, 1 - t * 6) ** 1.5 + 8 * max(0, t - .4) / .6), body, 28, power=2.3),
             lathe('collar', [(145, 13), (156, 14.6), (164, 15.2), (164, 5)], body, 48, 2, (0, AY, 0))])
    def seam(x):
        k = (1 - abs(x / 14.2) ** 4) ** (1 / 2.6) * 1.012; return [(x * (1 - .45 * min(1, max(0, (-a - 10) / 20)) ** 1.3), AY - 1 + b, 138 + a) for a, b in (outline(q) * k for q in np.arange(96) * TAU / 96)]
    parts.append(finely(lambda: loft('seam', [seam(-8.3), seam(-8.0)], 'dark')))  # where the halves of the housing meet
    line_ = parts.pop(); p = [cast('case', parts, body, 9000, rounds=3)]
    if LIGHT: bpy.data.objects.remove(line_)
    else: p.append(line_)
    p.append(lathe('ring', [(163.4, 11), (163.4, 15.2), (163.9, 15.7), (165.4, 15.7), (165.9, 15.2), (165.9, 11)], lip, 56, 2, (0, AY, 0)))
    for s in (-1, 1):  # side covers, a turned step and a groove, three screws each
        f = lambda l: s * l
        p.append(lathe('cover', [(f(9), 17.5), (f(14.6), 17.5), (f(15.5), 16.8), (f(15.7), 15.7), (f(15.1), 15.3), (f(15.1), 14.8), (f(15.7), 14.4), (f(16.1), 10), (f(16.2), 8.4), (f(17), 7.8), (f(17.3), 7.2), (f(17.3), 0)], trim, 64, 0, (0, AY, CZ)))
        for a in (.9, 3.0, 5.1): p += screw((f(15.5), AY + math.cos(a) * 12.2, CZ + math.sin(a) * 12.2), 0, s, 1.5)
    p.append(lathe('cap', [(17, 6.9), (18.8, 6.9), (19.6, 6.2), (19.6, 3.8), (18.6, 3.4), (18.6, 0)], 'steel', 40, 0, (0, AY, CZ), wave=lambda q, l: .22 * math.cos(q * 20) if 17.5 < l < 19 else 0, sharp=30))
    p.append(tube('switch', [(0, AY - 21.5, 128), (0, AY - 23.3, 131), (0, AY - 23.6, 136), (0, AY - 22, 139)], (3.2, 1.6), 'rubber', 14))
    made['reel'] = join('reel', p)
    # Rotor: a cup under the spool's skirt and two arms round it that carry the bail.
    def arms():
      o = []
      for s in (-1, 1):
        q = smooth([(0, 15, 172), (0, 23, 173.5), (0, 29.2, 180), (0, 31.6, 190), (0, 32.2, 202), (0, 32.4, 213)], 4); q[:, 1] *= s
        o += [tube('arm', q, lambda t: (17.5 - 9.3 * min(1, t * 1.15) ** .9, 3.5 - 1.0 * t), rotor, 20, power=3.2), lathe('boss', [(s * 29.4, 6.2), (s * 30, 7.2), (s * 33.7, 7.2), (s * 34.4, 6.2)], rotor, 28, 1, (0, 0, 213))]
      return o
    cup = lambda: lathe('cup', [(166.4, 8), (166.4, 15), (167.4, 16.4), (171.5, 19.6), (176, 22.2), (180, 23.4), (184.4, 23.6), (185.2, 23), (185.2, 18.4), (180, 18.2), (177, 8)], rotor, 64, loop=True)
    c = cast('shell', finely(lambda: arms() + [cup()]), rotor, 9000, .45, 4)
    p = [c, lathe('sleeve', [(184, 18.6), (184, 20.7), (200.5, 20.7), (200.5, 18.6)], 'dark', 32, loop=True), lathe('shaft', [(170, 4), (204, 4)], 'steel', 16)]
    p.append(lathe('band', [(181.4, 23.2), (181.4, 23.95), (182.8, 23.95), (182.8, 23.2)], lip, 72, loop=True))
    made['rotor'] = join('rotor', p, (0, 0, 190)); made['rotor']['at'] = [0, AY * .001, .19]
    # Bail, about the axis of its two pivots (y); shut, the wire goes round in front of the spool, leaning to the crank's side, where the angler sees it.
    d = np.array((-math.sin(math.radians(50)), 0, math.cos(math.radians(50)))); at = lambda y, a: (d[0] * a, y, 213 + d[2] * a)
    p = []
    for s in (-1, 1): p.append(tube('lever', [at(s * 35.8, -5), at(s * 36.4, 0), at(s * 36.6, 6), at(s * (36.2 if s > 0 else 35.6), 12), at(s * (35.8 if s > 0 else 34.8), 14.5)], lambda t: (1.7, 7.2 - 3.6 * t), trim, 20, (0, 1, 0), power=3)); p.append(lathe('pivot', [(s * 37.2, 3.6), (s * 38.5, 3.6), (s * 38.9, 3.1), (s * 38.9, 0)], lip, 24, 1, at(0, 0)))
    p.append(lathe('roller', [(29.6, 1.5), (29.6, 3.5), (30.1, 3.9), (30.9, 3.4), (32.2, 2.95), (33.4, 3.2), (34.2, 3.9), (34.7, 3.6), (34.7, 1.5)], 'steel', 32, 1, at(0, 11.5)))
    p.append(lathe('cone', [(25.6, .9), (26.3, 1.9), (27.6, 3.0), (29, 3.7), (29.4, 3.4), (29.4, 0)], 'silver', 28, 1, at(0, 11.5))); p += screw(at(37.6, 11.5), 1, 1, 1.9)
    wire = smooth([at(26.5, 11.5), at(26, 13.5), at(24.6, 18), at(20.6, 26), at(12, 33.6), at(0, 36.6), at(-12, 34.6), at(-23.4, 28), at(-31, 19.4), at(-34.6, 12.5)], 7)
    p.append(tube('wire', wire, lambda t: 1.45 if t > .08 else 1.45 + .8 * (1 - t / .08) ** 1.5, 'silver', 14))
    made['bail'] = join('bail', p, (0, 0, 213)); made['bail']['at'] = [0, 0, .023]; roller = [d[0] * 14.6 * .001, .0322, (d[2] * 14.6) * .001]
    # Spool: ported skirt, the line under a bright lip, the drag knob on its front.
    skirt = lathe('skirt', [(186, 21.7), (186, 23.3), (186.7, 23.9), (189, 23.9), (189.4, 23.6), (199.5, 23.6), (199.9, 23.9), (203.4, 23.9), (204.2, 23.2), (204.6, 19), (202.6, 19), (202.6, 21.7)], spool, 96, loop=True)
    holes = []
    for k in range(12):
        a = k * TAU / 12; u = np.array((math.cos(a), math.sin(a), 0)); holes.append(tube('hole', [u * 20 + (0, 0, 194.5), u * 27 + (0, 0, 194.5)], 2.6, 'dark', 20, (0, 0, 1)))
    p = [drill(skirt, holes), lathe('floor', [(201.8, 5), (201.8, 21.8), (202.8, 21.8), (202.8, 5)], spool, 48, loop=True)]
    turns = [(204.4, 21.4), (221.2, 20.65)] if LIGHT else [(204.4 + k * .28, 21.35 + .09 * (k % 2) - .75 * (k / 60)) for k in range(61)]
    p.append(lathe('line', [(204.4, 15)] + turns + [(221.3, 15)], line, 72, sharp=80))
    p.append(lathe('lip', [(221.3, 15), (221.3, 22.6), (222, 23.8), (223.2, 24.2), (224.6, 24.0), (226.6, 22.6), (228.3, 20.6), (228.7, 19.6), (228.4, 18.6), (227, 18), (226.6, 15)], lip, 96, loop=True))
    p.append(lathe('front', [(226.4, 18.6), (226.9, 17.6), (226.4, 16.6), (226.4, 13), (224, 13), (224, 18.6)], spool, 72, loop=True))
    p.append(lathe('knob', [(225.8, 14.6), (227, 15.1), (233.4, 14.6), (234.8, 13.7), (235.2, 12.4), (234.2, 11.4), (233.8, 0)], knob_end, 128, wave=lambda q, l: -.85 * max(0, math.cos(q * 14)) ** 4 if 226.5 < l < 234 else 0, sharp=35))
    p.append(tube('grip', [(-10.6, 0, 234.6), (-7, 0, 236.8), (0, 0, 237.6), (7, 0, 236.8), (10.6, 0, 234.6)], (3.6, 3.0), knob_end, 24, (0, 1, 0), power=3)); p.append(lathe('pip', [(236, 3.9), (240.3, 3.9), (240.8, 3.4), (240.8, 0)], lip, 32))
    clip = tube('clip', [(23.4, 0, 198.6), (24.9, 0, 199), (25.2, 0, 200.6), (24.9, 0, 202.4), (23.4, 0, 202.8)], (2.6, .55), 'steel', 12, (0, 1, 0), power=3); p.append(clip)
    made['spool'] = join('spool', p, (0, 0, 204)); made['spool']['at'] = [0, AY * .001, .204]
    # Crank on the angler's left, about x, the arm hanging down; the round knob turns on its own pin. 52 mm long (Daiwa gives 50 for an LT2500); its knob's middle 72 mm to
    # the side, as on a 2500 photographed head on, the spool's 46 mm for a scale (reference-rods.md): at 54 the winding hand ran into the one on the rod at the top of each turn.
    OUT = -18
    p = [lathe('hub', [(-17, 4), (-17, 6.4), (-17.6, 7), (-21, 7), (-22, 6.4), (-23, 5.6), (-28.6, 5.4), (-29.4, 4.6), (-29.4, 0)], body, 40, 0)]
    q = lambda: smooth([(-25.4, 5, 0), (-26.5, 0, 0), (-32, -9, 1.6), (-41, -21, 3.6), (-49, -33, 3.2), (-52.2, -44, 1.0), (-52, -52, 0), (-52, -57, 0)], 6); p.append(cast('arm', finely(lambda: [tube('arm', q(), lambda t: (3.8 - 1.2 * t, 7 - 2.6 * math.sin(math.pi * min(1, t * 1.05)) ** .8 - .6 * t), body, 24, power=2.8), lathe('eye', [(-36, 4.6), (-35.4, 5.4), (-32.4, 5.4), (-31.8, 4.6)], body, 32, 0, (OUT, -52, 0))]), body, 2600, .4, 3))
    p.append(lathe('pin', [(-35, 3.2), (-37.5, 3.2), (-37.9, 2.6), (-42.5, 2.6)], 'steel', 24, 0, (OUT, -52, 0))); p += screw((OUT - 31.7, -52, 0), 0, 1, 2.2) + screw((-29.6, -.5, 0), 0, -1, 2.4)
    made['crank'] = join('crank', p); made['crank']['at'] = [0, AY * .001, CZ * .001]
    p = [lathe('knob', [(-40.2, 3), (-40.2, 5.4), (-41, 6.6), (-43, 7.7), (-47, 9.2), (-52, 10.3), (-56, 10.5), (-60.5, 9.9), (-64, 8.6), (-65.2, 7.8), (-65.2, 0)], knob, 56, 0, (OUT, 0, 0)), lathe('cap', [(-64.6, 7.7), (-65.6, 7.7), (-66.7, 6.6), (-67.2, 4), (-67.3, 0)], lip, 40, 0, (OUT, 0, 0)), lathe('band', [(-40.0, 3), (-40.0, 5.7), (-40.7, 6.5), (-41.6, 6.9), (-41.6, 3)], lip, 40, 0, (OUT, 0, 0))]
    made['knob'] = join('knob', p, (OUT - 54, 0, 0)); made['knob']['at'] = [(OUT - 54) * .001, -.052, 0]
    return made, {'crank': 'reel', 'knob': 'crank', 'bail': 'rotor'}, {'roller': ('bail', roller), 'wound': ('rotor', [.0116, .0179, .022]),  # where the line leaves the spool: behind the roller as the rotor turns, touching the winding
         'foot': ('', [0, -.0155, .155]), 'hold': ('', [0, 0, .152])}

# ---------------------------------------------------------------- the fly reel, 80 mm, at the very butt
def flyreel(frame, spool, z=5):
    made = {}; R, C = 40, (0, -58, z); on = lambda a, r, x: (x, C[1] + math.cos(a) * r, C[2] + math.sin(a) * r)
    def hole(a, r, size, x0, x1): return tube('hole', [on(a, r, x0), on(a, r, x1)], size, 'dark', 28, (0, 1, 0))
    back = lathe('back', [(10.2, 0), (10.2, R - 1.6), (10.7, R - .6), (11.2, R - .3), (12.6, R - .3), (13.4, R - 1.2), (13.4, R - 4), (12.7, R - 5), (12.7, 14), (13.6, 13), (13.6, 0)], frame, 112, 0, C)
    p = [drill(back, [hole(k * TAU / 7 + .2, 25, 7.2, 8, 16) for k in range(7)] + [hole(k * TAU / 7 + .2 + TAU / 14, 32.2, 2.7, 8, 16) for k in range(7)])]
    p.append(lathe('front', [(-12.4, R - 1.7), (-12.4, R - .7), (-12, R - .2), (-9.4, R - .2), (-9, R - .7), (-9, R - 1.7)], frame, 112, 0, C, loop=True))
    for a in (-.42, .42, 1.75, 2.8, 3.48, 4.53): p.append(tube('pillar', [on(a, R - 1.5, -10), on(a, R - 1.5, 0), on(a, R - 1.5, 11)], lambda t: 1.5 + .7 * abs(2 * t - 1) ** 3, frame, 16, (0, 1, 0)))
    strap = [[(x, y, C[2] + d) for x, y in ((-6, C[1] + math.sqrt(R * R - d * d) - 1.2), (12.6, C[1] + math.sqrt(R * R - d * d) - 1.2), (12.6, C[1] + math.sqrt(R * R - d * d) + .7), (-6, C[1] + math.sqrt(R * R - d * d) + .7))] for d in np.linspace(-15, 15, 13)]
    p.append(loft('strap', strap, frame)); p.append(cast('stand', finely(lambda: [foot(-30, 38, 6.2, 3, 10.4, frame), tube('stem', [(0, -12.5, z - 1), (0, -15, z - 1), (0, -19.4, z - 1)], lambda t: (4.4 + 2 * abs(2 * t - 1), 13 + 4 * abs(2 * t - 1)), frame, 28, power=3)]), frame, 2600, .4, 4))
    for k in (-8, 6): p += screw((0, -17.2, z + k), 1, -1, 1.5)
    p.append(lathe('drag', [(13.4, 0), (13.4, 11.4), (14, 12), (19.4, 12), (20.4, 11.2), (20.8, 9.6), (20.2, 8.6), (20, 0)], frame, 120, 0, C, wave=lambda q, l: -.7 * max(0, math.cos(q * 18)) ** 3 if 13.6 < l < 20.2 else 0, sharp=35)); p.append(lathe('dot', [(19.6, 5), (20.5, 5), (20.8, 4.6), (20.8, 0)], 'gold', 36, 0, C))
    made['reel'] = join('reel', p)
    C0 = C; C = (0, 0, 0); on = lambda a, r, x: (x, math.cos(a) * r, math.sin(a) * r)
    face = lathe('face', [(-13.4, 0), (-13.4, 11), (-12.9, 11.5), (-12.9, 19.2), (-13.5, 19.8), (-13.5, 32.6), (-13.1, 33.2), (-13.1, 33.8), (-14.2, 34.6), (-14.4, 36), (-14.4, 37.4), (-14.2, 40.8), (-13.4, 41.7), (-7.4, 41.7), (-7, 41.3), (-7, 40.7), (-12.7, 40.5), (-12.7, 38.2), (-11.8, 37.6), (-11.8, 0)], spool, 112, 0)
    p = [drill(face, [tube('hole', [(-16, math.cos(a) * 26, math.sin(a) * 26), (-13.2, math.cos(a) * 26, math.sin(a) * 26), (-12.5, math.cos(a) * 26, math.sin(a) * 26), (-9, math.cos(a) * 26, math.sin(a) * 26)], lambda t: 7.4 if t < .5 else 6.3, 'dark', 28, (0, 1, 0)) for a in np.arange(8) * TAU / 8 + TAU / 16] + [tube('hole', [(-16, math.cos(a) * 16, math.sin(a) * 16), (-13.3, math.cos(a) * 16, math.sin(a) * 16), (-12.8, math.cos(a) * 16, math.sin(a) * 16), (-9, math.cos(a) * 16, math.sin(a) * 16)], lambda t: 3.2 if t < .5 else 2.5, 'dark', 20, (0, 1, 0)) for a in np.arange(8) * TAU / 8])]
    if not LIGHT:
        p.append(lathe('edge', [(-14.1, 40.9), (-13.9, 41.45), (-13.35, 41.85), (-13.2, 41.2)], 'silver', 112, 0, loop=True))
        for a in np.arange(4) * TAU / 4 + .4: p += screw((-13.4, math.cos(a) * 9.6, math.sin(a) * 9.6), 0, -1, 1.1)
    p.append(lathe('rear', [(9.6, 12), (9.6, 37.6), (8.4, 37.6), (8.4, 12)], spool, 96, 0, loop=True)); p.append(lathe('arbor', [(-11.8, 14), (-11.8, 17), (8.6, 17), (8.6, 14)], spool, 48, 0, loop=True))
    p.append(lathe('backing', [(-9, 17), (-9, 22.5), (8.3, 22.5), (8.3, 17)], 'backing', 56, 0, loop=True))
    coils = [(-8.8, 33.5), (7.9, 33.5)] if LIGHT else [(-8.8 + k * .5, 33.2 + .5 * abs(math.sin(k * math.pi / 2.2)) + .5 * math.sin(k * .31)) for k in range(34)]
    p.append(lathe('line', [(-8.8, 22)] + coils + [(8.2, 22)], 'flyline', 88, 0, wave=lambda q, l: .22 * math.sin(q * 2 + l * .8), sharp=80))
    p.append(lathe('axle', [(-13.2, 8), (-14.6, 8), (-15.4, 7.2), (-15.4, 3.4), (-14.8, 3), (-14.8, 0)], 'steel', 48, 0)); p.append(lathe('weight', [(-13.2, 4.2), (-15.4, 4.2), (-16, 3.6), (-16, 0)], frame, 28, 0, on(math.pi, 29.5, 0)[0:1] + (29.5, 0)))
    p.append(lathe('post', [(-13.2, 3.6), (-14.8, 3.6), (-15.4, 2.4), (-16.4, 2.4)], 'steel', 24, 0, (0, -29.5, 0)))
    made['crank'] = join('crank', p); made['crank']['at'] = [0, C0[1] * .001, C0[2] * .001]
    p = [lathe('handle', [(-15.8, 1), (-15.8, 3.6), (-16.4, 4.2), (-19, 4.4), (-24, 3.7), (-29, 4.1), (-32, 4.9), (-33, 4.5), (-33.4, 3.4), (-33.4, 0)], 'wood', 32, 0), lathe('end', [(-33.2, 1.9), (-33.8, 1.9), (-34, 1.5), (-34, 0)], 'steel', 20, 0)]
    made['knob'] = join('knob', p, (-24.6, 0, 0)); made['knob']['at'] = [-.0246, -.0295, 0]
    return made, {'crank': '', 'knob': 'crank'}, {'wound': ('', [0, -.0915, .0085]), 'roller': ('', [0, -.0909, .013]),  # off the bottom of the winding, straight for the first guide; both touch the winding, for the slack line ends at the roller
         'foot': ('', [0, -.0155, .005]), 'hold': ('', [0, 0, .152])}

# ---------------------------------------------------------------- blank, guides and their whippings
def taper(way):
    """The blank's radius in mm at z, with the sleeve where a section goes over the one below."""
    z0, z1, r0, r1, power, joints = {'float': (330, 3700, 5.1, .5, 1.08, (1310, 2500)), 'lure': (262, 1990, 4.7, .8, 1.12, (930,)), 'fly': (226, 2695, 3.7, .75, 1.0, (640, 1265, 1935))}[way]
    def r(z):
        t = min(1, max(0, (z - z0) / (z1 - z0))); x = r1 + (r0 - r1) * (1 - t) ** power
        for j in joints: x += .32 * (z >= j) * max(0, 1 - (z - j) / 90)
        return x if z >= z0 else r0 + (z0 - z) * .002
    return r, joints, z1
def whip(r, a, b, over=0, trim=()):
    """Thread from a to b under resin that bulges a little and runs out thin on the blank; `over` lifts it below, where a guide's foot lies. trim: where the bright bands are."""
    parts = []; zs = a + (b - a) * np.array((0, .12, .5, .88, 1))
    def ring(z, extra, low=0): return [(math.cos(q) * (r(z) + extra), math.sin(q) * (r(z) + extra) - low * max(0, -math.sin(q)) ** 3, z) for q in np.arange(n) * TAU / n]
    n = 12 if a < 1700 else 8  # beyond, the blank is a few points wide on the screen
    h = lambda s: .26 * min(1, 9 * min(s, 1 - s)) ** .5
    parts.append(loft('wrap', [ring(z, h((z - a) / (b - a)) + .02, over * math.sin(math.pi * (z - a) / (b - a))) for z in zs], 'thread', False, tile=(1, 6), sharp=80, bend=zs))
    for z in trim: e = np.array((z - .55, z, z + .55)); parts.append(loft('trim', [ring(x, y) for x, y in zip(e, (.2, .34, .2))], 'trim', False, sharp=80, bend=e))
    return parts
def guide(z, ri, H, r, feet=1, bright=True):
    """A ring of radius ri with a hard polished lining, H below the skin of the blank. feet 1: one foot towards the tip; 2: a foot at each end, as on the big ones."""
    y = -(r(z) + H); frame = []; w = .55 + ri * .05; turns, wire = (5, 10) if z < 1700 else (4, 7)
    for s in range(1): frame.append(lathe('lining', [(math.sin(a) * w * 1.15, ri + w * .75 + math.cos(a) * w * .75) for a in np.arange(turns) * TAU / turns], 'insert', 48 if ri > 3 else 28, 2, (0, y, z), True, bend=z, sharp=70))
    ro = ri + w * 1.5; frame.append(lathe('rim', [(-w * .8, ro - .1), (-w * .7, ro + w * .7), (w * .7, ro + w * .7), (w * .8, ro - .1)], 'frame', 48 if ri > 3 else 28, 2, (0, y, z), True, bend=z, sharp=50))
    leg = .5 + ri * .045; reach = 4 + H * .55; ground = lambda q: -(r(q) + .1)
    ends = [(1, True)] + ([(-1, False)] if feet == 2 else [])
    wraps = []
    for d, split in ends:
        tip = z + d * reach
        if split:  # two legs spread from the foot to the sides of the ring
            for s in (-1, 1):
                a = .62; q = smooth([(s * math.sin(1.9) * (ro + .3), y + math.cos(1.9) * (ro + .3), z), (s * math.sin(a) * (ro + .4), y + math.cos(a) * (ro + .4), z + d * .3), (s * .55 * math.sin(a) * ro, (y + ro + ground(tip)) / 2, z + d * reach * .5), (s * .45, ground(tip), tip), (s * .4, ground(tip + d * 3), tip + d * 3)], 5)
                frame.append(tube('leg', q, leg, 'frame', wire, bend=z))
        else: frame.append(tube('leg', smooth([(0, y + ro, z), (0, y + ro + H * .3, z + d * reach * .35), (0, ground(tip), tip), (0, ground(tip + d * 3), tip + d * 3)], 5), leg * 1.15, 'frame', wire, bend=z))
        long_ = 7 + ri * .9; frame.append(tube('foot', [(0, ground(tip) - .05, tip), (0, ground(tip + d * long_ * .5), tip + d * long_ * .5), (0, ground(tip + d * long_) + .1, tip + d * long_)], lambda t: (1.25 * (1 - .5 * t), .42 * (1 - .7 * t) + .08), 'frame', 10, bend=z))
        a, b = sorted((tip + d * .8, tip + d * (long_ + 3))); edge = a if d > 0 else b; wraps += whip(r, a, b, .55, (edge + d * 1.4,) if bright else ())
    return frame + wraps, [0, y * .001, z * .001]
def snake(z, size, r, bright):
    """One bright wire bent into a loop, a foot at each end."""
    pts = [(3.0 * math.sin(2 * math.pi * u) * size, -r(z) - .2 - 8.2 * math.sin(math.pi * u) ** .85 * size, z - 9 * math.cos(math.pi * u) * size) for u in np.linspace(0, 1, 15)]; e = 9 * size
    p = [tube('snake', [(0, -r(z) - .1, z - e - 6), (0, -r(z) - .15, z - e - 2)] + pts + [(0, -r(z) - .15, z + e + 2), (0, -r(z) - .1, z + e + 6)], .42, 'frame', 8, bend=z)]
    for d in (-1, 1): a, b = sorted((z + d * (e + .3), z + d * (e + 8))); p += whip(r, a, b, .45, ((a if d > 0 else b) + d * 1.2,) if bright else ())
    return p, [0, (-r(z) - 5 * size) * .001, z * .001]
def tiptop(z1, ri, r):
    y = -(r(z1) + ri + 1.0); w = .5
    p = [lathe('lining', [(math.sin(a) * w, ri + w * .7 + math.cos(a) * w * .7) for a in np.arange(5) * TAU / 5], 'insert', 24, 2, (0, y, z1), True, bend=z1, sharp=70), lathe('rim', [(-.45, ri + .7), (-.45, ri + 1.15), (.45, ri + 1.15), (.45, ri + .7)], 'frame', 28, 2, (0, y, z1), True, bend=z1),
         lathe('sleeve', [(-11, r(z1) + .05), (-11, r(z1) + .32), (-1, r(z1) + .32), (.6, .3)], 'frame', 16, 2, (0, 0, z1), bend=z1)]
    for s in (-1, 1): p.append(tube('stay', [(s * .4, -r(z1) * .5, z1 - 6), (s * (ri + .9) * .8, y + .5, z1 - .4), (s * (ri + .9), y, z1)], .32, 'frame', 8, bend=z1))
    return p + whip(r, z1 - 17, z1 - 10.4, 0, (z1 - 16,)), [0, y * .001, z1 * .001]
def upper(way, start):
    r, joints, z1 = taper(way); zs = set(np.linspace(start, z1, 70)); [zs.update((j - .01, j, j + 45, j + 90)) for j in joints]; zs = np.array(sorted(zs))
    blank = [loft('blank', [[(math.cos(q) * r(z), math.sin(q) * r(z), z) for q in np.arange(14) * TAU / 14] for z in zs], 'blank', tile=(1, 50), sharp=60, bend=zs)]
    # Far off: a bare blank of few rings, not a thinned one, whose long faces would not bend.
    few = zs[::3] if len(zs) % 3 == 1 else np.append(zs[::3], zs[-1]); far = loft('blank_far', [[(math.cos(q) * r(z), math.sin(q) * r(z), z) for q in np.arange(6) * TAU / 6] for z in few], 'blank', tile=(1, 50), sharp=80, bend=few)
    parts, where = [], []
    for j in joints: blank += whip(r, j + .3, j + 26, 0, (j + 2.5, j + 23)); blank += whip(r, j - 18, j - 6, 0, (j - 7.5,))
    if way == 'float':
        # Many small rings on tall legs: they hold a fine line off a wet blank.
        spec = [(905, 6.5, 19, 2), (1180, 5, 15, 2), (1440, 4, 12, 2), (1690, 3.3, 10, 1), (1925, 2.8, 8.5, 1), (2150, 2.5, 7.5, 1), (2365, 2.2, 6.8, 1), (2580, 2, 6.2, 1), (2775, 1.9, 5.8, 1), (2960, 1.8, 5.4, 1), (3130, 1.7, 5, 1), (3285, 1.6, 4.7, 1), (3425, 1.6, 4.4, 1), (3560, 1.5, 4.2, 1)]
    elif way == 'lure': spec = [(610, 11.5, 27, 2), (840, 7, 18.5, 2), (1060, 4.5, 12.5, 2), (1260, 3.2, 9, 1), (1440, 2.8, 7.4, 1), (1600, 2.6, 6.6, 1), (1745, 2.5, 6, 1), (1880, 2.4, 5.6, 1)]
    else: spec = [(735, 5, 11.5, 2)] + [(z, s, 0, 0) for z, s in ((965, 1.0), (1170, .92), (1365, .85), (1545, .8), (1710, .75), (1865, .7), (2020, .66), (2160, .62), (2290, .59), (2405, .56), (2510, .54), (2605, .52))]
    for z, size, H, feet in spec: p, at = guide(z, size, H, r, feet) if feet else snake(z, size, r, True); parts += p; where.append(at)
    p, at = tiptop(z1, 1.5 if way != 'fly' else 2.1, r); parts += p; where.append(at)
    # The keeper for the hook, before the grip.
    k = {'float': 352, 'lure': 284, 'fly': 246}[way]; e = r(k); parts.append(tube('keeper', smooth([(0, -e, k - 7), (0, -e - .3, k - 4), (0, -e - 4.4, k - 2.6), (0, -e - 4.4, k + 2.6), (0, -e - .3, k + 4), (0, -e, k + 7)], 5), .4, 'frame', 8, bend=k)); parts += whip(r, k - 10, k - 3.6, .3) + whip(r, k + 3.6, k + 10, .3)
    blank += whip(r, k + 14, k + 34, 0, (k + 15.5, k + 18, k + 32.5))
    whips = [p for p in parts if p.data.materials[0].name in ('thread', 'trim')]; stiff = [p for p in parts if p not in whips]
    return join('blank', blank + whips), join('guides', stiff), join('blank_far', [far]), where, [0, (-r(k) - 4) * .001, k * .001]

# ---------------------------------------------------------------- the three
def rigid(way):
    """All but the blank and its guides, and the numbers that go with it."""
    if way == 'float':
        corks = [cork('rear', [(-203, 12.6), (-196, 13.6), (-180, 13.4), (-120, 12.5), (-20, 12.3), (40, 12.7), (70, 12.8), (82, 12.4)]), cork('fore', [(224, 12), (232, 12.6), (250, 12.4), (290, 10.9), (318, 9.2), (328, 8.0)])]
        stiff = seat('black', 'gun') + [lathe('butt', [(-215, 0), (-214.6, 7), (-212.5, 11.4), (-209, 13.6), (-205, 14.1), (-203, 13.9), (-202.6, 12)], 'rubber', 48), lathe('check', [(327.6, 5), (327.6, 8.3), (328.6, 8.6), (331, 7.6), (334, 6), (334.4, 5)], 'gun', 48)]
        stiff += [lathe('end', [(a, 11), (a, 12.7), (a + .5, 13), (a + 2, 13), (a + 2.5, 12.7), (a + 2.5, 11)], 'gun', 48, loop=True) for a in (81.8, 221.6)]
        made, parents, spots = spinner('paint', 'slate', 'black', 'gun', 'gold', 'mono', 'wood', 'black'); start, free = 320, .36
    elif way == 'lure':
        corks = [cork('rear', [(-103, 12.0), (-98, 13.6), (-84, 14.3), (-66, 13.6), (-54, 10.6), (-49, 8.0)]), cork('mid', [(18, 8.0), (24, 9.8), (38, 12.0), (58, 12.8), (74, 12.7), (82, 12.3)]), cork('fore', [(224, 12), (230, 12.4), (242, 11.4), (254, 9.0), (260, 7.4)])]
        stiff = seat('satin', 'black') + [lathe('butt', [(-112, 0), (-111.7, 7), (-110, 11), (-107, 13), (-103.6, 13.2), (-103, 12)], 'rubber', 48), lathe('check', [(259.6, 4.6), (259.6, 7.7), (260.6, 8), (263, 6.8), (266, 5.4), (266.4, 4.6)], 'steel', 48)]
        stiff += [lathe('check', [(a, 5), (a, 8.2), (a + .8, 8.5), (a + 3.2, 7.3), (a + 5, 5.6), (a + 5.2, 5)] if d > 0 else [(a, 5), (a, 8.2), (a - .8, 8.5), (a - 3.2, 7.3), (a - 5, 5.6), (a - 5.2, 5)], 'steel', 48) for a, d in ((-49.4, 1), (18.4, -1))] + [lathe('end', [(a, 11), (a, 12.7), (a + .5, 13), (a + 2, 13), (a + 2.5, 12.7), (a + 2.5, 11)], 'gun', 48, loop=True) for a in (81.8, 221.6)]
        made, parents, spots = spinner('black', 'slate', 'black', 'bronze', 'silver', 'braid', 'eva', 'satin'); start, free = -60, .285
    else:
        corks = [cork('grip', [(52, 12.2), (56, 13.2), (72, 13.5), (96, 13.1), (124, 12.5), (152, 12.7), (172, 12.3), (190, 10.9), (206, 9.4), (217, 7.6), (222, 6.0)])]
        stiff = [lathe('spacer', [(-36, 0), (-36, 10.2), (50, 10.2), (50, 0)], 'wood', 56), lathe('cap', [(-45.5, 0), (-45, 7), (-43.4, 10.4), (-41, 11.6), (-38.6, 11.6), (-38, 11)], 'gun', 56), lathe('screwed', [(-39, 0), (-39, 10.6), (-24, 10.6), (-24, 0)], 'gun', 56),
                 lathe('hood', [(38, 10.2), (38, 13.6), (39, 14.2), (46, 13.8), (51, 12.9), (52.4, 12.2), (52.4, 10.2)], 'gun', 64, loop=True), lathe('slide', [(-26, 10.3), (-26, 12.4), (-25, 13), (-20, 14), (-15.6, 14.2), (-14.8, 13.6), (-14.8, 10.3)], 'gun', 64, loop=True)]
        stiff += [lathe('lock', [(a, 10.5), (a, 12.2), (a + .5, 12.8), (a + 3.6, 12.8), (a + 4.1, 12.2), (a + 4.1, 10.5)], 'gun', 120, loop=True, wave=lambda q, l: .28 * math.cos(q * 40), sharp=30) for a in (-35.4, -30.8)] + [lathe('check', [(221.6, 3.5), (221.6, 6.4), (222.6, 6.6), (225, 5.4), (227, 4.3), (227.2, 3.5)], 'steel', 48)]
        for a in () if LIGHT else np.arange(-38.6, -24, 1.1): stiff.append(torus('thread', (0, 0, a), 10.5, .34, 'gun', 6, 56))
        made, parents, spots = flyreel('satin', 'turned'); start, free = 215, .235
    made['cork'] = join('cork', corks); made['handle'] = join('handle', stiff); return made, parents, spots, start, free
def build(way):
    global LIGHT
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    def placed(made, parents):
        """What is baked, each with its place in the rod as `at`; `own` keeps its place in what carries it."""
        for k, o in made.items(): o['own'] = list(o['at'])
        for k in ('knob', 'bail'):
            if k in made: made[k]['at'] = [a + b for a, b in zip(made[k]['own'], made[parents[k]]['own'])]
        return [made[k] for k in made if k != 'cork']
    LIGHT = False; made, parents = rigid(way)[:2]; fine = whole(placed(made, parents))
    for o in made.values(): bpy.data.objects.remove(o)
    LIGHT = True; made, parents, spots, start, free = rigid(way); baked = placed(made, parents)
    for o in made.values(): tidy(o)
    bare(*[made[k] for k in ('reel', 'handle', 'cork')])
    for k in made:
        if k not in ('reel', 'handle', 'cork'): bare(made[k])
    bake(way, fine, baked)
    for o in made.values(): o['at'] = list(o['own'])
    blank, guides, thin, where, keeper = upper(way, start); made['blank'], made['guides'] = blank, guides; tidy(blank); tidy(guides); bare(blank, guides)
    far = [thin]
    for k in [k for k in made if k not in ('blank', 'guides')]:  # for a rod lying in its rest
        o = made[k].copy(); o.data = made[k].data.copy(); o.name = o.data.name = k + '_far'; scene.collection.objects.link(o); apply(o, 'DECIMATE', ratio=.13); tidy(o, 50); far.append(o)
    o = guides.copy(); o.data = guides.data.copy(); o.name = o.data.name = 'guides_far'; scene.collection.objects.link(o); apply(o, 'DECIMATE', ratio=.2); tidy(o, 50); far.append(o)
    everything = list(made.values()) + far
    print('ROD', way, 'near', sum(len(p.vertices) - 2 for o in made.values() for p in o.data.polygons), 'far', sum(len(p.vertices) - 2 for o in far for p in o.data.polygons))
    for o in everything: print('ROD', way, o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x * 1000, 1) for x in o.dimensions], list(o.data.materials.keys()))
    # One material for all that was baked.
    for o in baked + [f for f in far if f.name not in ('cork_far', 'blank_far', 'guides_far')]: o.data.materials.clear(); o.data.materials.append(material('reel')); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons))
    only(*everything); bpy.ops.export_scene.fbx(filepath=f'{out}/rod_{way}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
    r = taper(way)[0]; tail, left, fork = {'float': (-215, -120, 1040), 'lure': (-112, -80, 950), 'fly': (-45.5, 90, 865)}[way]  # the butt's end, the other hand, where a rod rest takes the blank clear of its guides
    spots |= {'keeper': ('', keeper), 'tail': ('', [0, 0, tail * .001]), 'left': ('', [0, 0, left * .001]), 'fork': ('', [0, -r(fork) * .001, fork * .001])}
    L = where[-1][2]  # `radii`: the blank's, at even steps from free to the tip
    json.dump({'length': L, 'free': free, 'radii': [r(1000 * z) * .001 for z in np.linspace(free, L, 61)], 'parts': [{'name': k, 'parent': parents.get(k, ''), 'at': dict(zip('xyz', o['at'])), 'mesh': True} for k, o in made.items()] + [{'name': k, 'parent': p, 'at': dict(zip('xyz', a)), 'mesh': False} for k, (p, a) in spots.items()],
               'guides': [dict(zip('xyz', g)) for g in where]}, open(f'{out}/rod_{way}.json', 'w'), indent=1)
    if look: show(way, made, far, parents)

# ---------------------------------------------------------------- a quick look in Blender, before Unity
def show(way, made, far, parents):
    for f in far: bpy.data.objects.remove(f)
    def lit(name, d=None, n=None, m=None, colour=(1, 1, 1), metal=0, rough=.3, coat=0):
        x = material(name); x.use_nodes = True; t = x.node_tree; t.nodes.clear(); o = t.nodes.new('ShaderNodeOutputMaterial'); b = t.nodes.new('ShaderNodeBsdfPrincipled'); t.links.new(b.outputs[0], o.inputs[0]); i = b.inputs
        i['Base Color'].default_value = (*colour, 1); i['Metallic'].default_value = metal; i['Roughness'].default_value = rough; i['Coat Weight'].default_value = coat; i['Coat Roughness'].default_value = .06
        def pic(p): q = t.nodes.new('ShaderNodeTexImage'); q.image = bpy.data.images.load(f'{out}/{p}.png', check_existing=False); return q
        if d:
            q = pic(d); mul = t.nodes.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1; mul.inputs[7].default_value = (*colour, 1); t.links.new(q.outputs[0], mul.inputs[6]); t.links.new(mul.outputs[2], i['Base Color'])
        if n: q = pic(n); q.image.colorspace_settings.name = 'Non-Color'; k = t.nodes.new('ShaderNodeNormalMap'); t.links.new(q.outputs[0], k.inputs['Color']); t.links.new(k.outputs[0], i['Normal'])
        if m:
            q = pic(m); q.image.colorspace_settings.name = 'Non-Color'; q.image.alpha_mode = 'CHANNEL_PACKED'; s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(q.outputs[0], s.inputs[0]); t.links.new(s.outputs[0], i['Metallic']); v = t.nodes.new('ShaderNodeMath'); v.operation = 'SUBTRACT'; v.inputs[0].default_value = 1; t.links.new(q.outputs[1], v.inputs[1]); t.links.new(v.outputs[0], i['Roughness'])
    lit('reel', f'reel_{way}_d', f'reel_{way}_n', f'reel_{way}_m'); lit('cork', 'cork_d', 'cork_n', 'cork_m'); lit('blank', 'carbon_d', 'carbon_n', colour=(1, 1, 1), rough=.35, coat=1)
    lit('thread', 'thread_d', 'thread_n', colour={'float': (.02, .05, .035), 'lure': (.03, .03, .035), 'fly': (.10, .055, .02)}[way], rough=.4, coat=1); lit('trim', colour=(.75, .5, .2), metal=1, rough=.25, coat=1); lit('frame', colour=(.2, .2, .21), metal=1, rough=.2); lit('insert', colour=(.03, .03, .035), rough=.05)
    from mathutils import Vector, Matrix
    U = lambda p: Vector((-p[0], -p[2], p[1]))
    for k, o in made.items():
        at, parent = Vector(o['at']), parents.get(k)
        if parent and parent != 'reel': at += Vector(made[parent]['at'])
        o.location = U(at)
    world = scene.world; world.use_nodes = True; t = world.node_tree; t.nodes.clear(); o = t.nodes.new('ShaderNodeOutputWorld'); b = t.nodes.new('ShaderNodeBackground'); g = t.nodes.new('ShaderNodeTexGradient'); c = t.nodes.new('ShaderNodeTexCoord'); mp = t.nodes.new('ShaderNodeMapping'); mp.inputs['Rotation'].default_value = (0, -math.pi / 2, 0); mp.inputs['Location'].default_value = (.5, 0, 0)
    mp.inputs['Scale'].default_value = (.5, .5, .5); r = t.nodes.new('ShaderNodeValToRGB'); e = r.color_ramp.elements; e[0].position, e[0].color = .0, (.05, .055, .04, 1); e[1].position, e[1].color = 1, (.25, .42, .75, 1)
    for q, col in ((.46, (.06, .08, .05, 1)), (.5, (.12, .15, .1, 1)), (.53, (1.0, 1.0, .95, 1)), (.7, (.5, .65, .9, 1))): x = e.new(q); x.color = col
    t.links.new(c.outputs['Generated'], mp.inputs[0]); t.links.new(mp.outputs[0], g.inputs[0]); t.links.new(g.outputs[0], r.inputs[0]); t.links.new(r.outputs[0], b.inputs[0]); t.links.new(b.outputs[0], o.inputs[0]); b.inputs[1].default_value = 1
    sun = bpy.data.lights.new('sun', 'SUN'); sun.energy = 3.5; sun.angle = .01; so = bpy.data.objects.new('sun', sun); scene.collection.objects.link(so); so.rotation_euler = (math.radians(48), math.radians(20), math.radians(35))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.clip_start = .01; cam.data.sensor_fit = 'VERTICAL'
    scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 48; scene.cycles.use_denoising = True; scene.render.resolution_x, scene.render.resolution_y = 1280, 720; scene.view_settings.view_transform = 'AgX'
    def shot(name, eye, to, fov):
        eye, to = U(eye), U(to); cam.location = eye; cam.rotation_euler = (to - eye).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle_y = math.radians(fov); scene.render.filepath = f'{look}/{way}_{name}.png'; bpy.ops.render.render(write_still=True)
    os.makedirs(look, exist_ok=True); middle = (0, -.055, .165) if way != 'fly' else (0, -.03, .06)
    shot('side', (-.42, .02, .20), middle, 28); shot('eye', (-.2, .3, -.16), (0, -.02, .25), 50); shot('front', (.26, -.02, .46), middle, 26)
    z = {'float': 1.18, 'lure': .61, 'fly': .735}[way]; shot('guide', (-.13, -.02, z - .1), (0, -.01, z), 30)

if not os.path.exists(f'{out}/cork_d.png') or 'pictures' in args: pictures()
for w in ways: build(w)
print('RODS DONE')
