"""Blender: game fish from photogrammetry scans (sources in CREDITS.md). Head towards -Y, back +Z, one metre long.
Tools/blender.sh --factory-startup -b -P Tools/make_fish.py -- <folder with the .glb scans> Assets/Art/Fish [trout minnow char catfish masu lenok mandarin carp crucian smelt taimen eel]"""
import bpy, bmesh, sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fish_slits import slit, LONG, THROAT, FLAP

args = sys.argv[sys.argv.index('--') + 1:]
src, out = (os.path.abspath(p) for p in args[:2])
FISH = {'trout': ('126ba459', 2048), 'minnow': ('44f5bb54', 2048), 'char': ('92713058', 2048), 'catfish': ('c7b7b06d', 2048),
        'masu': ('f1400a8f', 2048), 'lenok': ('4f108304', 2048), 'mandarin': ('448a3538', 2048), 'carp': ('744c5a1c', 2048), 'crucian': ('ccd31440', 2048), 'smelt': ('1e5430e9', 1024), 'taimen': ('126ba459', 2048), 'eel': ('4e32ce89', 2048)}
# Height and width against the scan, where a relative of the fish had to stand in for it.
SLIM = {'carp': 1.12, 'mandarin': .74, 'taimen': .84}
BONES = 9
# Pupils at +x and -x as (from the snout, height, radius): they cloud over after death.
EYES = {'trout': ((.0716, .0251, .0082), (.0696, .0267, .0082)), 'char': ((.063, .0438, .0118), (.066, .0396, .0118)), 'minnow': ((.078, .0211, .0108), (.078, .0222, .0108)), 'catfish': ((.085, .048, .0058), (.0796, .050, .0058)),
        'masu': ((.0765, .0375, .012), (.070, .0375, .0105)), 'lenok': ((.0735, .015, .0125), (.076, .015, .0125)), 'mandarin': ((.103, .0275, .014), (.100, .0275, .013)), 'carp': ((.094, .036, .006), (.086, .036, .006)),
        'crucian': ((.0865, .015, .013), (.0975, .010, .014)), 'smelt': ((.089, .0225, .0125), (.0875, .0225, .0125)), 'taimen': ((.0716, .0251, .0082), (.0696, .0267, .0082)), 'eel': ((.0242, .0089, .0015), (.0242, .0089, .0015))}
# The eye: how far the iris reaches, the pupil's share of it, and the bright and the dark colour of the iris. Photographs of fish in the hand: a large dark pupil, one thin bright ring close round it, the iris dusky metal; pale and even, with a small pupil, it was a doll's.
IRIS = {'trout': (.0145, .55, ((.50, .46, .30), (.10, .09, .06))), 'minnow': (.0208, .50, ((.50, .47, .35), (.17, .10, .06))), 'char': (.0155, .58, ((.42, .37, .24), (.08, .07, .05))), 'catfish': (.0078, .50, ((.40, .34, .20), (.12, .10, .05))),
        'masu': (.0168, .56, ((.46, .38, .23), (.11, .085, .055))), 'lenok': (.0170, .53, ((.52, .47, .31), (.13, .11, .08))), 'mandarin': (.0205, .62, ((.30, .22, .13), (.08, .055, .035))), 'carp': (.0116, .54, ((.48, .40, .24), (.13, .095, .06))),
        'crucian': (.0195, .52, ((.50, .45, .31), (.13, .10, .065))), 'smelt': (.0230, .50, ((.66, .66, .62), (.22, .21, .19))), 'taimen': (.0108, .54, ((.44, .41, .33), (.10, .09, .07))), 'eel': (.0037, .56, ((.52, .33, .16), (.13, .08, .045)))}
# Sheets thinner than this, between here and here, are fins (the fringe round an eel's tail grows out of its skin and stays).
THIN = {'eel': (.006, .1, .3, .010)}
# Fins without colour, which the scan's backdrop made black.
CLEAR = {}
CALM = {'crucian': (.0045, .003), 'eel': (.0035, .0009), 'smelt': (.0075, .0026)}
# How high the light and dark of the scan stand out as relief, in body lengths.
RELIEF = {'carp': .0006, 'crucian': .0006, 'minnow': .0007, 'mandarin': .0004, 'catfish': 0, 'eel': 0, 'smelt': .0003}
scene = bpy.context.scene

def coords(o):
    a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)

def only(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o

def darkness(o):
    """Brightness of the scan at every vertex."""
    me = o.data; light = np.zeros(len(me.vertices)); loops = len(me.loops)
    uv = np.empty(loops * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2) % 1
    vi = np.empty(loops, np.int32); me.loops.foreach_get('vertex_index', vi)
    mi = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get('material_index', mi)
    n = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get('loop_total', n); mi = np.repeat(mi, n)
    for k, m in enumerate(me.materials):
        t = next((x for x in m.node_tree.nodes if x.type == 'TEX_IMAGE'), None)
        if not t: continue
        w, h = t.image.size; p = np.empty(w * h * 4, np.float32); t.image.pixels.foreach_get(p); p = p.reshape(h, w, 4)
        s = mi == k; light[vi[s]] = p[(uv[s, 1] * (h - 1)).astype(int), (uv[s, 0] * (w - 1)).astype(int), :3].mean(1)
    return light

def load(scan):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    small = f'{src}/{scan}-small.blend'  # laid straight and thinned out once: read whole, the carp's two and a half million triangles take over 6 GB each time
    if os.path.exists(small):
        with bpy.data.libraries.load(small) as (there, here): here.objects = there.objects
        o = here.objects[0]; scene.collection.objects.link(o); return o
    bpy.ops.import_scene.gltf(filepath=f'{src}/{scan}.glb')
    parts = [o for o in bpy.data.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join(); o = bpy.context.object
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply()
    size = max(o.dimensions)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=size * 1e-6)
    bpy.ops.mesh.separate(type='LOOSE'); bpy.ops.object.mode_set(mode='OBJECT')  # the colour chart and crumbs
    parts = sorted((x for x in bpy.data.objects if x.type == 'MESH'), key=lambda x: -len(x.data.vertices))
    for x in parts[1:]: bpy.data.objects.remove(x)
    o = parts[0]; n = len(o.data.polygons)
    if n > 700000: only(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = 700000 / n; bpy.ops.object.modifier_apply(modifier='d')  # memory: two and a half million triangles took 9 GB further on
    p = coords(o); p = p - p.mean(0); _, _, axes = np.linalg.svd(p[::11], full_matrices=False)
    q = p @ axes.T  # length, height, width
    a, b = q[:, 0].min(), q[:, 0].max(); L = b - a
    if np.ptp(q[q[:, 0] < a + L * .06, 2]) < np.ptp(q[q[:, 0] > b - L * .06, 2]): q[:, 0] *= -1  # the thin end is the tail
    light = darkness(o); core = np.abs(q[:, 2]) < np.ptp(q[:, 2]) * .1
    mid = core & (np.abs(q[:, 0] - q[:, 0].mean()) < L * .2)
    if np.corrcoef(q[mid, 1], light[mid])[0, 1] > 0: q[:, 1] *= -1  # backs are darker than bellies
    q[:, 0] -= q[:, 0].min(); q /= L
    s, h, w = q.T
    # Take out the sideways bend the animal was lying in.
    bins = np.linspace(.04, .86, 42); mids = []
    for c in bins:
        k = np.abs(s - c) < .012; lo, hi = np.percentile(h[k], (15, 85)); k &= (h > lo) & (h < hi)
        mids.append((w[k].min() + w[k].max()) / 2)
    bend = np.polynomial.Polynomial.fit(bins, mids, 5); w = w - bend(np.clip(s, .03, .9))
    v = np.stack([w, s, h], 1)
    # Reading the axes may have mirrored the animal.
    x = np.stack([p @ axes.T], 0)[0]; flip = np.linalg.det(np.linalg.lstsq(p[::997] , (v[::997] - v[::997].mean(0)), rcond=None)[0]) < 0
    if flip: v[:, 0] *= -1
    o.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); o.data.update(); o.name = 'scan'
    bpy.data.libraries.write(small + '.part', {o}); os.replace(small + '.part', small); return o

def outline(p):
    """Lower and upper edge of the body without fins, where it is at least a fifth of its width thick."""
    cs = np.linspace(.01, .99, 60); lo, hi, wide = [], [], []
    for c in cs:
        k = np.abs(p[:, 1] - c) < .012; w = np.abs(p[k, 0]); t = np.percentile(w, 98); b = p[k, 2][w > t * .3]
        lo.append(np.percentile(b, 1)); hi.append(np.percentile(b, 99)); wide.append(t)
    f = lambda y: np.convolve(np.pad(y, 2, 'edge'), np.ones(5) / 5, 'valid')
    return cs, f(lo), f(hi), f(wide)

def settle(o):
    """Reducing and stretching leave a few slivers standing on edge; each bent the light on the cheek round it into a small step."""
    bm = bmesh.new(); bm.from_mesh(o.data); first = None; sewn = SEWN.get(o.name, ())
    for _ in range(8):
        bm.normal_update(); bad = set()
        for f in bm.faces:
            if any(v.is_boundary or v.index in sewn for v in f.verts): continue
            round_ = sum((g.normal * g.calc_area() for g in {g for v in f.verts for g in v.link_faces} - {f}), f.normal * 0)
            if round_.length and f.normal.dot(round_.normalized()) < (.5 if o.name.startswith('crucian') else .35): bad.update(f.verts)  # the crucian kept one on its nape; as strict with the char, half the line of its mouth was lost
        first = len(bad) if first is None else first
        if not bad: break
        bmesh.ops.smooth_vert(bm, verts=list(bad), factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.to_mesh(o.data); bm.free(); print('SETTLED', o.name, first, 'to', len(bad))

def copy(o, name, faces):
    c = o.copy(); c.data = o.data.copy(); c.name = c.data.name = name; scene.collection.objects.link(c); only(c)
    m = c.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, faces / sum(len(x.vertices) - 2 for x in c.data.polygons)); bpy.ops.object.modifier_apply(modifier='d')
    if not name.startswith('eel'): settle(c)  # its thin fin edge would fall flat
    bpy.ops.object.shade_smooth()
    return c

# --- the catfish: scanned with its mouth wide open, and with barbels too thin to survive the reduction

# Tip, and where it grows from the skin, for the side at +x.
BARBELS = {'whisker': ((.112, .157, .006), (.052, .068, .048)), 'chin': ((.050, .030, -.054), (.031, .045, -.016))}
HINGE, SHUT = np.array((.092, .016)), math.radians(33)

def barbels(high):
    """Follows each barbel from its tip to the skin: middle line and thickness every 4 mm."""
    p = coords(high); found = {}
    for kind, (tip, root) in BARBELS.items():
        for side, letter in ((1, 'L'), (-1, 'R')):
            s = np.array((side, 1, 1)); t, g = np.array(tip) * s, np.array(root) * s
            near = p[(np.abs(p - (t + g) / 2) < np.abs(t - g) / 2 + .02).all(1)]
            away = (near - g) @ ((t - g) / np.linalg.norm(t - g)); far = near[(np.linalg.norm(np.cross(near - g, (t - g) / np.linalg.norm(t - g)), axis=1) < .022)]
            at = far[np.argmax((far - g) @ (t - g))]; way = (g - at) / np.linalg.norm(g - at); line = [at]; thick = [.0007]
            for _ in range(60):
                guess = line[-1] + way * .004; d = near - guess; along = d @ way; off = np.linalg.norm(d - along[:, None] * way, axis=1)
                k = (np.abs(along) < .002) & (off < max(.005, thick[-1] * 2.2))
                if k.sum() < 5: line.append(guess); thick.append(thick[-1]); continue
                c = (near[k].min(0) + near[k].max(0)) / 2; radius = np.percentile(np.linalg.norm((near[k] - c) - ((near[k] - c) @ way)[:, None] * way, axis=1), 70)
                if radius > .0045 or np.linalg.norm(c - g) < .005 or (c - g) @ (t - g) < 0: break
                step = c - line[-1]; way = way * .5 + step / np.linalg.norm(step) * .5; way /= np.linalg.norm(way); line.append(c); thick.append(max(radius, thick[-1]))
            line.append(line[-1] + way * .016); thick.append(thick[-1]); print('BARBEL', kind, letter, len(line), line[0].round(3), line[-1].round(3), np.round(thick, 4)[::4])
            found[f'{kind}_{letter}'] = (np.array(line)[::-1], np.array(thick)[::-1])
    return found

def shave(o, found):
    """Takes the scan's barbels off and closes the skin."""
    import bmesh
    p = coords(o); gone = np.zeros(len(p), bool)
    for line, thick in found.values():
        for c, t in zip(line[2:], thick[2:]): gone |= ((p - c) ** 2).sum(1) < (t * 1.8 + .0035) ** 2
    b = bmesh.new(); b.from_mesh(o.data); b.verts.ensure_lookup_table()
    bmesh.ops.delete(b, geom=[b.verts[i] for i in np.flatnonzero(gone)], context='VERTS')
    bmesh.ops.holes_fill(b, edges=[e for e in b.edges if e.is_boundary and all(v.co.y < .2 for v in e.verts)], sides=400)
    bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 3]); b.to_mesh(o.data); b.free()

def whisker(o, found, sides=7):
    """New barbels along the old ones, each ring bound to the two nearest bones of its chain."""
    for name, (line, thick) in found.items():
        at = np.linspace(0, len(line) - 1, 19 if name[0] == 'w' else 11); q = np.stack([np.interp(at, range(len(line)), line[:, k]) for k in range(3)], 1); t = np.interp(at, range(len(line)), thick)
        V, F = [], []
        for i, c in enumerate(q):
            way = q[min(i + 1, len(q) - 1)] - q[max(i - 1, 0)]; way /= np.linalg.norm(way); u = np.cross(way, (0, 0, 1)); u /= np.linalg.norm(u); w = np.cross(way, u)
            V += [c + (u * math.cos(a) + w * math.sin(a)) * max(t[i], .0009) for a in np.arange(sides) / sides * math.tau]
        for i in range(len(q) - 1): F += [(i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k) for k in range(sides)]
        F.append(tuple(range((len(q) - 1) * sides, len(q) * sides)))
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in V], [], F); part = bpy.data.objects.new(name, me); scene.collection.objects.link(part); me.attributes.new('ray', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', np.tile(np.float32((0, 0, -1)), len(V)))
        for e in me.edges: a, z = sorted(e.vertices); e.use_seam = (a % sides == 0 and z == a + sides) or a >= (len(q) - 1) * sides  # slit along one side and round the tip, to lie flat
        n = 3 if name[0] == 'w' else 2; base = 'head' if name[0] == 'w' else 'jaw'
        for i in range(len(q)):
            s = i / (len(q) - 1) * n + .5; k = int(min(s, n)); f = min(s - k, 1) if k < n else 0; f = f * f * (3 - 2 * f); ring = list(range(i * sides, (i + 1) * sides))
            for bone, w in (((base if k == 0 else f'{name}_{k}'), 1 - f), (f'{name}_{k + 1}', f)):
                if w > 0: (part.vertex_groups.get(bone) or part.vertex_groups.new(name=bone)).add(ring, w, 'REPLACE')
        only(part); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.shade_smooth()
        only(o); part.select_set(True); bpy.ops.object.join()

def lower(p):
    """How far each point belongs to the lower jaw."""
    y, z = p[:, 1], p[:, 2]; lip = .024 + (.06 - np.minimum(y, .06)) * .1
    return (1 - ramp(y, .058, .105)) * (1 - ramp(z, lip - .003, lip + .003 + ramp(y, .052, .075) * .014))

def shut(p, w):
    q = p.copy(); a = -SHUT * w; y, z = p[:, 1] - HINGE[0], p[:, 2] - HINGE[1]
    q[:, 1], q[:, 2] = HINGE[0] + y * np.cos(a) - z * np.sin(a), HINGE[1] + y * np.sin(a) + z * np.cos(a); return q

def put(o, p): o.data.vertices.foreach_set('co', p.astype(np.float32).ravel()); o.data.update()

def eased(line):
    """The same way in one even curve from its first point: the scan's own corners stood in the barbels like the joints of a wire."""
    t = np.linspace(0, 1, len(line))[:, None] ** np.arange(1, 4); return t @ np.linalg.lstsq(t, line, rcond=None)[0]

def catfish(high):
    """Reduced mesh with its own barbels; on both meshes the mouth is closed but for a finger's breadth and lies at height 0."""
    found = barbels(high); hide = coords(high)
    def step(k, root):  # they grow from the corner of the upper lip, before the eye; the scan's torn stumps sat under it
        if k[0] != 'w': return 0
        side = np.sign(root[0]); lip = hide[(np.abs(hide[:, 1] - root[1] + .013) < .003) & (hide[:, 2] > .036) & (hide[:, 2] < .048) & (hide[:, 0] * side < .075)]; at = lip[np.argmax(lip[:, 0] * side)]; print('ROOT', at.round(3), root.round(3)); return at * (.90, 1, 1) - root
    long = {k: (line[0] + step(k, line[0]) + eased(line - line[0]) * (np.array((1.4, 2.1, 1.7)) if k[0] == 'w' else 1), thick) for k, (line, thick) in found.items()}  # torn short in the scan: the upper ones reach the breast fins
    cut = high.copy(); cut.data = high.data.copy(); scene.collection.objects.link(cut); shave(cut, found)
    low, *eyed = build(cut, 'catfish', 13000, EYES['catfish']); bpy.data.objects.remove(cut)
    g = low.vertex_groups.new(name='jaw'); w = lower(coords(low))
    for i in np.flatnonzero(w > .004): g.add([int(i)], float(w[i]), 'REPLACE')
    whisker(low, long); p = coords(low); n = len(w)
    thin = np.zeros(len(p), bool); thin[n:] = True; chin = np.zeros(len(p)); chin[:n] = w
    chins = [x.index for x in low.vertex_groups if x.name.startswith('chin') or x.name == 'jaw']
    for v in low.data.vertices[n:]: chin[v.index] = sum(x.weight for x in v.groups if x.group in chins)
    ph = coords(high); wh = lower(ph); hair = np.zeros(len(ph), bool)
    for name, (line, thick) in found.items():  # the scan's barbels move with their roots, or they would not lie on the new ones
        for c, t in zip(line[1:], thick[1:]): k = ((ph - c) ** 2).sum(1) < (t * 1.5 + .002) ** 2; wh[k] = name[0] == 'c'; hair |= ((ph - c) ** 2).sum(1) < (t * 2 + .005) ** 2
    ph, p = shut(ph, wh), shut(p, chin); skin = ph[~hair]; lift = np.array((0, skin[:, 1].min(), np.median(skin[skin[:, 1] < skin[:, 1].min() + .004, 2])))  # the lip, not the tips of its barbels
    put(high, ph - lift); put(low, p - lift); print('MOUTH AT', lift)
    return low, {k: shut(line, np.full(len(line), float(k[0] == 'c'))) - lift for k, (line, _) in long.items()}, lift, eyed

# --- fins and eyes, made anew: the scans' fins end in shreds, and their eyes are dead

def calm(o, shape, body=.0045, head=.0016):
    """Takes the scan's own noise off the skin, which broke every highlight up; the head keeps its folds, but for its top, which the scan saw worst. Reach in body lengths."""
    p = coords(o); n = len(p); e = np.empty(len(o.data.edges) * 2, np.int32); o.data.edges.foreach_get('vertices', e); e = e.reshape(-1, 2)
    size = np.median(np.linalg.norm(p[e[:, 0]] - p[e[:, 1]], axis=1)); cs, lo, hi, _ = shape; v = (p[:, 2] - np.interp(p[:, 1], cs, lo)) / np.interp(p[:, 1], cs, hi - lo)
    reach = head + (body - head) * np.maximum(ramp(p[:, 1], .2, .27), ramp(v, .84, .95) * ramp(p[:, 1], .02, .06)); turns = (reach / size) ** 2
    many = np.maximum(np.bincount(e.ravel(), minlength=n), 1)
    for k in range(int(np.ceil(turns.max()))):
        w = np.clip(turns - k, 0, 1)[:, None]; q = np.stack([(np.bincount(e[:, 0], p[e[:, 1], i], n) + np.bincount(e[:, 1], p[e[:, 0], i], n)) / many for i in range(3)], 1); p = p + (q - p) * w * .8
    put(o, p)

def bvh(o):
    from mathutils.bvhtree import BVHTree
    return BVHTree.FromPolygons([v.co[:] for v in o.data.vertices], [p.vertices[:] for p in o.data.polygons])

def bare(o, limit, behind, until=2, least=.022):
    """Takes the thin sheets (fins) off a mesh and closes the skin. Returns the points of each fin: (points on it, points of the skin near it)."""
    import bmesh
    tree = bvh(o); me = o.data; n = len(me.vertices); p = coords(o); thick = np.ones(n)
    for v in me.vertices:
        hit = tree.ray_cast(v.co - v.normal * 1e-4, -v.normal, limit * 2)
        if hit[0]: thick[v.index] = hit[3]
    e = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2); many = np.maximum(np.bincount(e.ravel(), minlength=n), 1)
    f = ((thick < limit) & (p[:, 1] > behind) & (p[:, 1] < until)).astype(float)
    for _ in range(6): f = (f + (np.bincount(e[:, 0], f[e[:, 1]], n) + np.bincount(e[:, 1], f[e[:, 0]], n)) / many) / 2
    fin = f > .5; name = np.arange(n); inner = e[fin[e].all(1)]
    while True:  # one number for each connected sheet
        low = name.copy(); np.minimum.at(low, inner[:, 0], name[inner[:, 1]]); np.minimum.at(low, inner[:, 1], name[inner[:, 0]]); low = low[low]
        if (low == name).all(): break
        name = low
    fins, gone = [], np.zeros(n, bool)
    for k in np.unique(name[fin]):
        mine = fin & (name == k); q = p[mine]
        if mine.sum() < 60 or np.sort(np.ptp(q, 0))[1] < least: continue
        near = ~fin & (np.abs(p - (q.min(0) + q.max(0)) / 2) < np.ptp(q, 0) / 2 + .03).all(1); fins.append((q, p[near])); gone |= mine
    b = bmesh.new(); b.from_mesh(me); b.verts.ensure_lookup_table(); bmesh.ops.delete(b, geom=[b.verts[i] for i in np.flatnonzero(gone)], context='VERTS')
    loose = [v for v in b.verts if not v.link_faces]; bmesh.ops.delete(b, geom=loose, context='VERTS')
    bmesh.ops.holes_fill(b, edges=[x for x in b.edges if x.is_boundary], sides=0); bmesh.ops.triangulate(b, faces=[x for x in b.faces if len(x.verts) > 3])
    b.to_mesh(me); b.free(); return fins

def grown(a, r):
    c = blur(a[..., None].astype(np.float32), np.ones(a.shape + (1,), np.float32), r)[..., 0]; return c > 1e-4

def sheet(q, skin, seed, px=.0006, step=.0085, fray=.0004, smooth=9, close=14, squat=1, plain=False, least=8, spines=0, fan=1):
    """A clean thin fin in the outline of the scanned one: both sides, thick at the root and like paper at the edge."""
    from mathutils.geometry import delaunay_2d_cdt
    c = q.mean(0); _, _, ax = np.linalg.svd(q - c, full_matrices=False)
    if abs(ax[2, 0]) > .9: ax = np.array(((0, 1., 0), (0, 0, 1.), (1., 0, 0))); 
    if np.linalg.det(ax) < 0: ax[2] *= -1
    A, S = (q - c) @ ax.T, (skin - c) @ ax.T
    terms = lambda x, y: np.stack([np.ones_like(x), x, y, x * x, x * y, y * y, x ** 3, x * x * y, x * y * y, y ** 3], -1); size = np.abs(A[:, :2]).max()
    fit = np.linalg.lstsq(terms(*(A[:, :2] / size).T), A[:, 2], rcond=None)[0]; level = lambda x, y: terms(x / size, y / size) @ fit
    at = A[:, :2].min(0) - .03; W, H = (np.ptp(A[:, :2], 0) + .06) / px + 1; W, H = int(W), int(H)
    def drawn(P, r):
        m = np.zeros((H, W), bool); i = ((P[:, :2] - at) / px).astype(int); k = ((i >= 0) & (i < (W, H))).all(1); m[i[k, 1], i[k, 0]] = 1
        return ~grown(~grown(m, r), r)
    fin = drawn(A, close); near = S[np.abs(S[:, 2] - level(S[:, 0], S[:, 1])) < .03]; body = drawn(near, 9)
    m = fin | (grown(fin, 24) & body); m = blur(m[..., None].astype(np.float32), np.ones((H, W, 1), np.float32), 3)[..., 0] > .5
    # The outline: the sides of all filled cells that border on empty ones, walked round; the longest loop is the fin.
    M = np.pad(m, 1); to = {}
    for dy, dx, a, b in ((-1, 0, (0, 0), (0, 1)), (0, 1, (0, 1), (1, 1)), (1, 0, (1, 1), (1, 0)), (0, -1, (1, 0), (0, 0))):
        for y, x in np.argwhere(M & ~np.roll(M, (-dy, -dx), (0, 1))): to.setdefault((y + a[0], x + a[1]), []).append((y + b[0], x + b[1]))
    best = []
    while to:
        k = next(iter(to)); loop = [k]
        while k in to:
            n = to[k].pop();  to[k] or to.pop(k); k = n; loop.append(k)
        if len(loop) > len(best): best = loop
    line = np.array(best[:-1], float)[:, ::-1] - 1
    for _ in range(3): line = sum(np.roll(line, k, 0) for k in range(-smooth, smooth + 1)) / (2 * smooth + 1)  # torn edges are the scan's, not the fish's
    run = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0, append=line[:1]), axis=1))]; many = max(12, int(run[-1] * px / (step * .45))); s = np.linspace(0, run[-1], many, endpoint=False)
    ring = np.stack([np.interp(s, run, np.r_[line[:, k], line[0, k]]) for k in (0, 1)], 1); free = ~grown(body, 3)[np.clip(ring[:, 1].astype(int), 0, H - 1), np.clip(ring[:, 0].astype(int), 0, W - 1)]
    r = np.random.default_rng(seed); out = np.roll(ring, 1, 0) - np.roll(ring, -1, 0); out = np.stack([-out[:, 1], out[:, 0]], 1) / np.maximum(np.linalg.norm(out, axis=1), 1e-6)[:, None]
    mid = ring.mean(0); out *= np.sign(((ring - mid) * out).sum(1).sum()); ring = ring + out * (free * r.uniform(-1, .25, many) * fray / px)[:, None]
    ring = ring * px + at
    if not plain:
        made = spread(np.c_[ring, np.clip(level(*ring.T), A[:, 2].min(), A[:, 2].max())] @ ax + c, free, squat, least, spines, fan)
        if made: return made
    gx, gy = np.meshgrid(np.arange(at[0], at[0] + W * px, step), np.arange(at[1], at[1] + H * px, step * .87)); gx[1::2] += step / 2; g = np.stack([gx.ravel(), gy.ravel()], 1)
    ij = np.clip(((g - at) / px).astype(int), 0, (W - 1, H - 1)); g = g[m[ij[:, 1], ij[:, 0]]]; g = g[np.sqrt(((g[:, None] - ring[None]) ** 2).sum(-1)).min(1) > step * .5]
    V, _, F, *_ = delaunay_2d_cdt([tuple(v) for v in np.r_[ring, g]], [(k, (k + 1) % many) for k in range(many)], [], 1, 1e-7); V = np.array([v[:] for v in V])
    edge = ring[free] if free.any() else ring; d = np.sqrt(((V[:, None] - edge[None]) ** 2).sum(-1)).min(1); rim = np.sqrt(((V[:, None] - ring[None]) ** 2).sum(-1)).min(1) < 1e-6
    half = np.where(rim, 0, np.clip(.0004 + d * .045, 0, .0024)); base = level(V[:, 0], V[:, 1]); n = len(V)
    # What the cubic makes of the rim beyond the points it was fitted to stays within their range.
    base = np.clip(base, A[:, 2].min(), A[:, 2].max()); P = np.r_[np.c_[V, base + half], np.c_[V, base - half]] @ ax + c; low = np.where(rim, np.arange(n), np.arange(n) + n)
    F = [tuple(f) for f in F] + [tuple(int(low[i]) for i in f[::-1]) for f in F]; own, back = np.unique(np.array(F), return_inverse=True)  # the rim is shared: its second points belong to no face
    return P[own], [tuple(int(i) for i in f) for f in back.reshape(-1, 3)], np.zeros((len(own), 3), np.float32)

def cloth(net, many, u=None):
    """A mesh of one layer from a net of points (first way across the rays, second along them), and for each point its ray, how far out it lies, and the number of rays."""
    n, m = net.shape[:2]; k = np.arange(n * m).reshape(n, m); a, b, c, d = (x.ravel() for x in (k[:-1, :-1], k[1:, :-1], k[1:, 1:], k[:-1, 1:]))
    t, own = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, m), indexing='ij'); own = own if u is None else u
    return net.reshape(-1, 3), [tuple(int(i) for i in f) for f in np.r_[np.c_[a, b, c], np.c_[a, c, d]]], np.stack([t.ravel(), own.ravel(), np.full(n * m, many)], 1).astype(np.float32)

def spread(ring, free, squat, least, spines=0, fan=1):
    """The fin stretched between its root, its front, its hind edge and its back, as the outline of the scanned one gives them. None if it has no root to stand on."""
    n = len(ring); held = ~free; h = np.r_[held, held, held].astype(int); h = np.convolve(h, np.ones(7, int), 'same') > 3; best = (0, 0); k = n
    while k < 2 * n:  # the root is the longest stretch that touches the body, small gaps in it aside
        e = k
        while e < k + n and h[e]: e += 1
        best = max(best, (e - k, k)); k = max(e, k + 1)
    if not best[0] or best[0] >= n - 5: return None
    b = best[1]
    while h[b - 1] and b > best[1] - n: b -= 1
    many = best[1] + best[0] - b; R, C = ring[[(b + many + i) % n for i in range(n - many)]], ring[[(b + many - 1 - i) % n for i in range(many)]]; tail = R[:, 1].mean() > .85  # both walk from the same end
    if (R[0, 2] < R[-1, 2]) if tail else (R[0, 1] > R[-1, 1]): R, C = R[::-1], C[::-1]
    A, B = R[0], R[-1]; along = B - A; long = np.linalg.norm(along); along = along / max(long, 1e-6)
    off = R - A; off = np.linalg.norm(off - (off @ along)[:, None] * along, axis=1); m = len(R)
    first, last = (int(off[:m // 2].argmax()), m // 2 + int(off[m // 2:].argmax())) if tail else (int((off >= .88 * off.max()).argmax()), m - 1)  # its first corner: a long low fin may be highest far back
    def walk(line, k):
        run = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]; return np.stack([np.interp(np.linspace(0, run[-1], k), run, line[:, i]) for i in range(3)], -1)
    span = np.linalg.norm(np.diff(R[first:last + 1], axis=0), axis=1).sum(); a, b = int(np.clip(span / .008, 14, 44)), int(np.clip(off.max() / .012, 5, 10))
    T, U = np.linspace(0, 1, a)[:, None, None], np.linspace(0, 1, b)[None, :, None]; low, edge, front, back = walk(C, a), walk(R[first:last + 1], a), walk(R[:first + 1], b), walk(R[last:][::-1], b)
    net = (1 - U) * low[:, None] + U * edge[:, None] + (1 - T) ** 4 * (front[None] - (1 - U) * front[0] - U * front[-1]) + T ** 4 * (back[None] - (1 - U) * back[0] - U * back[-1])  # straight rays; only the outermost follow the bow of the edge
    if low[:, 2].mean() > 0 and not tail: net[..., 2] = low[:, None, 2] + (net[..., 2] - low[:, None, 2]) * squat
    if tail: mid = low[:, 2].mean(); net[..., 2] = mid + (net[..., 2] - mid) * (1 - (1 - fan) * U[..., 0])  # spread flat for the scan it stood higher than the body is deep
    if spines and low[:, 2].mean() > 0 and not tail:  # a perch's first dorsal: hard spines, the skin between them cut back
        hard = .62; x = np.r_[np.linspace(0, hard, 6 * spines + 1), np.linspace(hard, 1, 24)[1:]]; k = x * (a - 1); i = np.minimum(k.astype(int), a - 2); w = (k - i)[:, None, None]; net = net[i] * (1 - w) + net[i + 1] * w
        saw = np.abs(2 * np.modf(x / hard * spines)[0] - 1); tall = .072 * np.sin(np.pi * np.clip(.12 + .80 * x / hard, 0, 1)) ** .6 * (1 - .34 * (1 - saw ** 1.6)); lean = np.radians(66 - 16 * x / hard)
        q = np.clip((x - hard) / (1 - hard), 0, 1); soft = ramp(x, hard - .01, hard + .03); tall = tall * (1 - soft) + soft * .092 * np.sin(np.pi * (.20 + .68 * q)) ** .7; lean = lean - np.radians(20) * q  # behind them a round lobe of soft rays
        net = net[:, :1] + np.linspace(0, 1, b)[None, :, None] * (tall[:, None] * np.stack([0 * x, np.cos(lean), np.sin(lean)], 1))[:, None]  # the scan's lies folded flat
    side = np.abs(ring[:, 0]).mean() > .02; rays = 19 if tail else (15 if ring[:, 1].mean() < .36 else 9) if side else 0 if long < .06 and ring[:, 1].mean() > .7 else np.clip(round(long / .018), least, 50)  # an adipose fin has none
    print('RAYS', ring.mean(0).round(2).tolist(), int(rays), round(float(long), 3))
    return cloth(net, rays)

def paired(name, tree, shape):
    """Breast and belly fins folded back along the body, as they lie out of the water; Fish.cs spreads them in it. (points, faces, rays, bone)."""
    from mathutils import Vector
    full = PADDLE[name][0]; rag = 1 - (.012 if name == 'minnow' else .05) * np.random.default_rng(3).random((26, 1))  # round or pointed; no ray ends just where its neighbour does
    (py, pv, pl, *lie), (vy, vl) = PAIRED[name]; lie, drop = lie or (-3, .026); cs, lo, hi, wide = shape; made = []
    t, u = np.linspace(0, 1, 26)[:, None], np.linspace(0, 1, 8)[None, :]; blunt = 1 - .5 * ramp(t, .72, 1.02) ** 2  # its last rays round off into the root
    for sx, tag in ((1, 'l'), (-1, 'r')):
        a = np.radians(lie + (32 + 14 * full) * t + 9 * u ** 2); far = pl * mix((.80 + .20 * ramp(t, -.05, .22)) * (1 - .52 * t ** 1.5), .62 + .38 * np.sin(np.pi * (.12 + .80 * t)), full) * blunt * rag; y = py + .006 * t + u * far * np.cos(a); z = np.interp(py, cs, lo + (hi - lo) * pv) - t * drop - u * far * np.sin(a); x = np.zeros(y.shape)
        for i in range(len(t)):
            last = np.interp(py, cs, wide) * .8
            for k in range(u.shape[1]):
                hit = tree.ray_cast(Vector((sx * .5, y[i, k], z[i, k])), Vector((-sx, 0, 0)))[0]
                if hit and hit.x * sx > 0 and (k == 0 or abs(hit.x * sx - last) < .03): last = hit.x * sx
                x[i, k] = last + (-.002 if k == 0 else .004 + .008 * u[0, k] ** 1.5)
        least = x - .0005
        for _ in range(4): q = np.pad(x, 1, 'edge'); x = np.maximum(x, (q[:-2, 1:-1] + q[2:, 1:-1] + q[1:-1, :-2] + q[1:-1, 2:]) / 4)  # over the bumps, not round them
        x[:, 1:] = np.maximum(x, least)[:, 1:]
        made.append((*cloth(np.stack([sx * x, np.broadcast_to(y, x.shape), np.broadcast_to(z, x.shape)], -1), 65), 'pectoral_' + tag))
        if not vl: continue  # an eel has none on the belly
        a = np.radians(17 - 13 * t); far = vl * (.86 + .14 * ramp(t, -.02, .2)) * (1 - .42 * t ** 1.4) * blunt * rag; x0 = np.interp(vy, cs, wide) * (.38 - .24 * t); z0 = np.array([(lambda h: h.z if h else float(np.interp(vy, cs, lo)))(tree.ray_cast(Vector((sx * float(q), vy, -.5)), Vector((0, 0, 1)))[0]) for q in x0[:, 0]])[:, None]
        net = np.stack([sx * (x0 + u * far * np.sin(a) * .6), vy + .010 * t + u * far * np.cos(a), z0 + .004 - .003 * t - u * far * np.sin(a) * .8], -1); made.append((*cloth(net, 59), 'pelvic_' + tag))
    return made

SOFT = {}
def feelers(tree, line):
    """The carp's four barbels: a short pair on the upper lip (points, faces, rays), and into SOFT one three times as long at the corners of the mouth."""
    from mathutils import Vector
    made = []; s, turn = np.linspace(0, 1, 8)[:, None], np.linspace(0, 2 * np.pi, 7)[:-1]
    y, up, long, thick = .030, .010, .018, .0015  # the short pair lies back along the lip
    for sx in (1, -1):
        at = np.array(tree.ray_cast(Vector((sx * .5, y, line(y) + up)), Vector((-sx, 0, 0)))[0]) - (sx * .0008, 0, 0)
        way = at + long * (s * (sx * .95, .35, -.25) + s ** 2 * (-sx * .45, .05, -.55)); d = np.gradient(way, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); a = np.cross(d, (0, 1, 0)); a /= np.linalg.norm(a, axis=1, keepdims=True); b = np.cross(d, a)
        P = (way[:, None] + thick * (1 - .6 * s[:, None]) * (np.cos(turn)[None, :, None] * a[:, None] + np.sin(turn)[None, :, None] * b[:, None])).reshape(-1, 3); k = lambda i, j: i * 6 + j % 6
        F = [f for i in range(7) for j in range(6) for f in ((k(i, j), k(i, j + 1), k(i + 1, j + 1)), (k(i, j), k(i + 1, j + 1), k(i + 1, j)))] + [(42, 42 + j, 43 + j) for j in range(1, 5)]
        made.append((P, F, np.tile((0, 0, -1), (len(P), 1)).astype(np.float32)))
    # The long pair at the corners of the mouth is soft: whisker() gives it bones, and Fish.Sway lets it hang.
    s = np.linspace(0, 1, 12)[:, None]; long = .056; SOFT.clear()
    for sx, tag in ((1, 'l'), (-1, 'r')):
        at = np.array(tree.ray_cast(Vector((sx * .5, .048, line(.048) + .003)), Vector((-sx, 0, 0)))[0]) - (sx * .0012, 0, 0)
        SOFT['whisker_' + tag] = (at + long * (s * (sx * .30, .42, -.30) + s ** 2 * (-sx * .16, .02, -.42) + (sx * .03, .05, 0) * np.sin(s * 5)), .0027 * (1 - .72 * s[:, 0]))
    return made

def fringe(tree, base, lengths, angles, many, notch, up=1):
    """A courting male's hind fin: long rays that part from one another. Without a notch, the long ribbon under a catfish; with `up` -1, the one along an eel's back."""
    from mathutils import Vector
    fine = 6 if notch else 1; n = many * fine + 1; t = np.linspace(0, 1, n)[:, None]; u = np.linspace(0, 1, 9)[None, :]; g = np.random.default_rng(2); f = np.modf(t * many)[0]; k = np.minimum((t * many).astype(int), many - 1)
    reach = (lengths[0] + (lengths[1] - lengths[0]) * t ** .8) * ((1 + .06 * g.normal(size=many))[k] if notch else ramp(t, -.02, .07 + .15 * (up < 0 or lengths[0] < .03)) * (1 - .5 * ramp(t, .93, 1.02) * (lengths[0] >= .03))); own = u * (1 - notch * (2 * np.abs(f - .5)) ** 1.6); a = angles[0] + (angles[1] - angles[0]) * t; a = np.radians(a + (4 - a) * ramp(t, .93, 1) if lengths[0] < .03 else a);  # an eel's two close round the tip of the tail
    y0 = base[0] + (base[1] - base[0]) * t
    at = lambda x, v: (lambda h: h.z * up if h else 1.)(tree.ray_cast(Vector((float(x), float(v), -.5 * up)), Vector((0, 0, up)))[0]); across = np.zeros(1) if notch else np.linspace(-.05, .05, 26)
    under = np.array([min((at(x, v), abs(x), x) for x in across) for v in y0[:, 0]]); low = under[:, :1] + .008 + (.014 * ramp(t, .30, .62) if up > 0 and not notch else 0); mid = under[:, 2:]
    if not notch: w = np.hanning(17)[1:-1]; low, mid = (np.convolve(np.pad(q[:, 0], 7, 'edge'), w / w.sum(), 'valid')[:, None] for q in (np.minimum(low, .5), mid))  # the scan lies a little bent
    if up > 0 and not notch:  # towards the tail in the middle of the body, not under its lowest shred: it stood 8 mm beside it, and the torn skin showed what is inside
        for i in range(n):
            a_, b_ = (tree.ray_cast(Vector((s_ * .5, float(y0[i, 0]), float(low[i, 0]))), Vector((-s_, 0, 0)))[0] for s_ in (1, -1)); mid[i] += ((a_.x + b_.x) / 2 - mid[i]) * ramp(t[i], .65, .85) if a_ and b_ else 0
    y, z = y0 + own * reach * np.cos(a), low - own * reach * np.sin(a); return cloth(np.stack([mid + .004 * np.sin(k * 2.4 if notch else t * 11) * own, y, z * up], -1), many if notch else many + 50, own)

def fan(q):
    """A small round tail fin on the end of the body q."""
    e = q[:, 1].max(); x = q[q[:, 1] > e - .02, 0].mean(); z = np.percentile(q[q[:, 1] > e - .02, 2], (4, 96)); t = np.linspace(0, 1, 24)[:, None]; u = np.linspace(0, 1, 9)[None, :]; s = 2 * t - 1
    y = e - .016 + u * (1.012 - e) * (1 - .26 * np.abs(s) ** 2.4); return cloth(np.stack([x + .003 * np.sin(t * 7) * u, y, z.mean() + s * np.ptp(z) / 2 * .9 + s * u * .020], -1), 50 + 18)

def sealed(o):
    """Caps every hole with a fan to its middle, also the crossed ones holes_fill leaves: a remesh finds no inside in a leaking skin."""
    import bmesh
    b = bmesh.new(); b.from_mesh(o.data); left = {e for e in b.edges if e.is_boundary}; rims = []
    while left:
        rim, todo = [], [left.pop()]
        while todo:
            e = todo.pop(); rim.append(e)
            for v in e.verts:
                for x in v.link_edges:
                    if x in left: left.remove(x); todo.append(x)
        rims.append(rim)
    for rim in rims:
        own = {v for e in rim for v in e.verts}; c = b.verts.new(sum((v.co for v in own), next(iter(own)).co * 0) / len(own))
        for e in rim:
            l = e.link_loops[0]; b.faces.new((l.link_loop_next.vert, l.vert, c), l.face)
    print('SEALED', sorted(((len(r), [round(x, 2) for x in r[0].verts[0].co]) for r in rims), reverse=True)[:12]); b.to_mesh(o.data); b.free()

SCANNED = {'trout': .0158, 'char': .0208, 'lenok': .0185, 'crucian': .0222, 'masu': .0222, 'minnow': .0235}  # how far the scan's own eye reached where the new one is smaller: photographs have it 13 to 17 % of the head's length
def eyeball(tree, side, y, z, r, rings=7, round_=28):
    """The living eye: a low dome set into the skin. Its picture has a place of its own, (0,0)-(1,1) here, the snout at the left."""
    from mathutils import Vector
    pts = []
    for a in np.arange(12) / 12 * math.tau:
        hit = tree.ray_cast(Vector((side, y + math.cos(a) * r * 1.3, z + math.sin(a) * r * 1.3)), Vector((-side, 0, 0)))
        if hit[0]: pts.append(hit[0][:])
    pts = np.array(pts); c = pts.mean(0); _, _, ax = np.linalg.svd(pts - c); n = ax[2] * np.sign(ax[2][0] * side); n = n * .75 + np.array((side, 0, 0)) * .25; n /= np.linalg.norm(n)
    f = np.array((0, 1., 0)); f -= n * (f @ n); f /= np.linalg.norm(f); u = np.cross(n, f); u *= np.sign(u[2])
    V, U = [c + n * r * .36], [(.5, .5)]
    for i in range(1, rings + 1):
        t = i / rings
        for a in np.arange(round_) / round_ * math.tau: V.append(c + (f * math.cos(a) + u * math.sin(a)) * r * t * 1.04 + n * r * (.46 * math.sqrt(max(0, 1 - (t * .97) ** 2)) - .10)); U.append((.5 + .5 * t * math.cos(a), .5 + .5 * t * math.sin(a)))
    F = [(0, 1 + k, 1 + (k + 1) % round_) for k in range(round_)] + [(1 + i * round_ + k, 1 + (i + 1) * round_ + k, 1 + (i + 1) * round_ + (k + 1) % round_, 1 + i * round_ + (k + 1) % round_) for i in range(rings - 1) for k in range(round_)]
    if np.cross(V[1 + round_ // 4] - V[0], V[1 + round_ // 2] - V[0]) @ n < 0: F = [x[::-1] for x in F]
    return np.array(V), F, U, (c, n)

PATCH, ROOM = .06, .935  # the share of the picture's width an eye takes, and what is left for the rest

def build(o, name, faces, eyes):
    """The game's mesh from the scan: skin without fins, new fins, living eyes."""
    mid = copy(o, 'mid', 90000); fins = bare(mid, *THIN.get(name, (.0125, .2))); print('FINS', name, [(len(q), q.mean(0).round(2).tolist()) for q, _ in fins])
    if name in LIPS or name in MELT:  # muzzle and skin become one closed surface, without folds or loose crumbs
        sealed(mid)
        only(mid); m = mid.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .0016; m.use_smooth_shade = True; bpy.ops.object.modifier_apply(modifier='r')
        if name in SCAR:
            q = coords(mid)
            iron(mid, scar(name, outline(coords(o)), q[:, 1], q[:, 2]), .035)  # a long stub shrinks to a needle with all its points in the tip: only new points let it lie down
            only(mid); m = mid.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .0016; m.use_smooth_shade = True; bpy.ops.object.modifier_apply(modifier='r'); q = coords(mid); iron(mid, scar(name, outline(coords(o)), q[:, 1], q[:, 2]), .035)
            only(mid)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0002); bpy.ops.mesh.separate(type='LOOSE'); bpy.ops.object.mode_set(mode='OBJECT'); own = sorted((x for x in bpy.context.selected_objects), key=lambda x: -len(x.data.vertices)); mid = own[0]; [bpy.data.objects.remove(x) for x in own[1:]]
        q = coords(mid)
        if name == 'catfish': q = coords(mid); iron(mid, 1 - ramp(np.linalg.norm((np.abs(q[:, 0]) - .058, q[:, 1] - .068, q[:, 2] - .034), axis=0), .013, .024), .02)  # shreds at the roots of its barbels
        if name == 'catfish': q = coords(mid); iron(mid, cheeks(q[:, 1], q[:, 2], outline(coords(o))), .03)
        if name in LIPS: q = coords(mid); d = np.abs(q[:, 2] - lipline(name, outline(coords(o)), q[:, 1])); iron(mid, (1 - ramp(q[:, 1], LIPS[name][0] + .02, LIPS[name][0] + .04)) * (1 - ramp(d, .022, .032)) * (.15 + .85 * ramp(d, .005, .010)), .007)
        q = coords(mid); e = q[:, 1].max(); c = q[q[:, 1] > e - .02, 0].mean(); q[:, 0] = c + (q[:, 0] - c) * (1 - .85 * ramp(q[:, 1], e - .05, e)); put(mid, q)  # the stem runs out thin into the tail fin
    if name in ('masu', 'char', 'lenok', 'trout', 'taimen'): fair(mid, .15, .60)
    tree = bvh(mid); balls = [eyeball(tree, side, y, z, IRIS[name][0]) for side, (y, z, _) in zip((1, -1), eyes)]
    p = coords(mid)
    for (c, n), r in zip((b[3] for b in balls), (IRIS[name][0] for _ in eyes)):  # the dead eye sinks below the new one
        d = p - c; h = d @ n; k = 1 - ramp(np.linalg.norm(d - h[:, None] * n, axis=1) / r, .82, 1.0); k *= np.abs(h) < r * 1.5; p -= n * (np.maximum(h + r * .25, 0) * k)[:, None]
    put(mid, p)
    low = copy(mid, f'{name}_LOD0', faces); bpy.data.objects.remove(mid)
    low.data.materials.clear()
    for n in ('skin', 'fin', 'eye'): low.data.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
    low.data.polygons.foreach_set('material_index', [0] * len(low.data.polygons))
    made = []; lost = lambda q: (name in PAIRED and q[:, 1].mean() < .6 and (np.abs(q[:, 0].mean()) > .02 or q[:, 2].mean() < 0)) or (name in FRINGE and q[:, 2].mean() < 0 and .55 < q[:, 1].mean() < .85)
    for k, (q, s) in enumerate(fins):
        if not lost(q): made.append((*sheet(q, s, k, **TORN.get(name, {})), 'dorsal' if name != 'eel' and q[:, 2].mean() > 0 and .25 < q[:, 1].mean() < .7 else None))
    if name in PAIRED: made += paired(name, tree, outline(coords(o)))
    if name in FRINGE: made.append((*fringe(tree, *FRINGE[name]), None))
    if name == 'eel': made.append((*fringe(tree, (.33, .97), (.025, .019), (52, 38), 115, 0, -1), None))
    if name == 'catfish': made.append((*fan(p), None))
    NETS[:] = [(P, R) for P, F, R, g in made if R is not None]
    parts = [(P, F, 1, R, g) for P, F, R, g in made] + [(b[0], b[1], 2, None, None) for b in balls]
    if name == 'carp': parts[:0] = [(P, F, 0, R, None) for P, F, R in feelers(tree, lambda y: lipline(name, outline(coords(o)), y))]
    for P, F, kind, R, bone in parts:
        me = bpy.data.meshes.new('part'); me.from_pydata([tuple(v) for v in P], [], F); x = bpy.data.objects.new('part', me); scene.collection.objects.link(x)
        for n in ('skin', 'fin', 'eye'): me.materials.append(bpy.data.materials[n])
        me.polygons.foreach_set('material_index', [kind] * len(me.polygons))
        if R is not None: me.attributes.new('ray', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', (R / (1, 1, 100)).ravel().astype(np.float32))
        if bone:
            m = int((R[:, 0] == R[0, 0]).sum()); w = np.clip((P[:, 2] - np.repeat(P[::m, 2], m)) / .12, 0, 1) if bone == 'dorsal' else ramp(R[:, 1], .02, .25)  # by its height above the back: moved back and down, the bone lays every ray down from its own root (Fish.Combed)
            g = x.vertex_groups.new(name=bone); [g.add([i], float(k), 'REPLACE') for i, k in enumerate(w) if k > 0]
        only(low); x.select_set(True); bpy.ops.object.join()
    bpy.ops.object.shade_smooth(); return low, balls, len(low.data.vertices) - sum(len(b[0]) for b in balls)

def specks(me):
    """Faces that the unfolding cut off into islands of next to no size: brought to one scale with the rest, a single sliver took a third of the picture."""
    uv = me.uv_layers[0].data; seen, near = {}, [[] for _ in me.polygons]
    for f in me.polygons:
        for l in f.loop_indices:
            k = (me.loops[l].vertex_index, round(uv[l].uv[0], 5), round(uv[l].uv[1], 5)); seen.setdefault(k, []).append(f.index)
    for q in seen.values(): [(near[a].append(q[0]), near[q[0]].append(a)) for a in q[1:]]
    done, small = set(), set()
    for f in me.polygons:
        own, todo = [], [f.index]
        while todo:
            q = todo.pop()
            if q not in done: done.add(q); own.append(q); todo += near[q]
        if own and sum(me.polygons[q].area for q in own) < 2e-5: small |= set(own)
    return small

def lay(low, balls, first):
    """Unfolds it. The eyes have places of their own at the right edge of the picture."""
    only(low)
    while low.data.uv_layers: low.data.uv_layers.remove(low.data.uv_layers[0])
    low.data.uv_layers.new(name='uv')
    # The skin is cut along the back and the belly only: hundreds of small pieces showed as facets on the head. An eel, so long, and a catfish, so broad, are cut across as well.
    me = low.data; half = [(f.center.x > 0, sum(f.center.y > k for k in {'eel': (.47,), 'cat': (.40,)}.get(low.name[:3], ()))) if f.material_index == 0 else -1 for f in me.polygons]; touch = {}
    for f in me.polygons:
        for k in f.edge_keys: touch.setdefault(k, []).append(f.index)
    beside = [[] for _ in half]
    for q in touch.values():
        for a in q: beside[a] += [b for b in q if b != a]
    for _ in range(6):  # two crumbs side by side may trade places the first time
        seen, groups = set(), {}
        for i, h in enumerate(half):  # a crumb of one side that lies in the other would become an island of its own, blown up in the picture
            if h == -1 or i in seen: continue
            own, todo = [], [i]; seen.add(i)
            while todo:
                q = todo.pop(); own.append(q)
                for b in beside[q]:
                    if b not in seen and half[b] == h: seen.add(b); todo.append(b)
            groups.setdefault(h, []).append(own)
        for h, got in groups.items():
            for own in sorted(got, key=len)[:-1]:
                near = [half[b] for q in own for b in beside[q] if half[b] not in (h, -1)]
                for q in own: half[q] = max(set(near), key=near.count) if near else h
    joint = {k: {half[i] for i in q} for k, q in touch.items()}
    for e in me.edges: e.use_seam = e.use_seam or len(joint.get(e.key, ())) > 1
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=.002); bpy.ops.object.mode_set(mode='OBJECT')
    # Neither they nor the eyes, which have their own place, are packed.
    crumbs = specks(me); crumbs |= {f.index for f in me.polygons if f.material_index == 2}; [setattr(f, 'hide', f.index in crumbs) for f in me.polygons]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); best = None
    for form in ('CONCAVE', 'AABB'):  # the packer is moody: the fullest of a few tries
        for way in ('ANY', 'CARDINAL', 'AXIS_ALIGNED'):
            bpy.ops.uv.pack_islands(rotate=True, rotate_method=way, shape_method=form, margin_method='FRACTION', margin=.003); bpy.ops.object.mode_set(mode='OBJECT')
            q = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', q); q = q.reshape(-1, 2); own = [f for f in me.polygons if f.index not in crumbs]; t = np.array([q[f.loop_start:f.loop_start + 3] for f in own]); d, e = t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]
            full = np.abs(d[:, 0] * e[:, 1] - d[:, 1] * e[:, 0]).sum() / 2 / np.prod(t.reshape(-1, 2).max(0)); best = max(best or (0, None), (full, q), key=lambda b: b[0]); print('PACK', form, way, round(float(full), 3)); bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.reveal(); bpy.ops.object.mode_set(mode='OBJECT'); me.uv_layers[0].data.foreach_set('uv', best[1].ravel())
    uv = me.uv_layers[0].data; good = {me.loops[l].vertex_index: tuple(uv[l].uv) for f in me.polygons if f.index not in crumbs for l in f.loop_indices}
    for i in crumbs:
        if me.polygons[i].material_index == 2: continue
        spot = next((good[me.loops[l].vertex_index] for l in me.polygons[i].loop_indices if me.loops[l].vertex_index in good), (0, 0))
        for k, l in enumerate(me.polygons[i].loop_indices): uv[l].uv = (spot[0] + .001 * (k == 1), spot[1] + .001 * (k == 2))  # two pixels wide, not a point
    on = [li for f in me.polygons if f.material_index != 2 for li in f.loop_indices]; wide, tall = (max(uv[i].uv[a] for i in on) for a in (0, 1))
    for i in on: uv[i].uv = (uv[i].uv[0] / wide * ROOM, uv[i].uv[1] / tall * ROOM)
    for f in low.data.polygons:
        if f.material_index != 2: continue
        for li in f.loop_indices:
            i = low.data.loops[li].vertex_index - first; k = i // len(balls[0][0]); u, v = balls[k][2][i % len(balls[0][0])]; uv[li].uv = (ROOM + .003 + u * PATCH, .01 + k * (PATCH + .01) + v * PATCH)
    kinds = np.array([f.material_index == 1 for f in low.data.polygons], np.int32); return kinds

def look(c, wet, normal, name, size):
    """Brings the two eyes to life in their places: a bright iris, the pupil black again."""
    _, share, own = IRIS[name]; w = int(PATCH * size)
    v, u = np.mgrid[0:w, 0:w] / (w - 1) * 2 - 1; r = np.hypot(u, v); a = np.arctan2(v, u); g = np.random.default_rng(3)
    fibre = sum(np.sin(a * k + g.uniform(0, 6)) * g.uniform(.4, 1) for k in (17, 23, 31, 41, 57, 73)) / 3.2; cloud = sum(np.sin(u * g.normal(0, 5) + v * g.normal(0, 5) + g.uniform(0, 6)) for _ in range(6)) / 3
    # A fish's pupil is not quite round: it is drawn out a little towards the snout.
    hole = np.hypot(np.where(u < 0, u * (1 - .09 * np.exp(-(v / .45) ** 2)), u), v) / share
    for k in range(2):
        y, x = int((.01 + k * (PATCH + .01)) * size), int((ROOM + .003) * size); s = np.s_[y:y + w, x:x + w]; e = c[s].copy()
        gold, dusk = (np.array(q, np.float32) for q in own); iris = mix(np.broadcast_to(gold, (w, w, 3)), dusk, np.clip(.92 * ramp(v + .12 * u + .16 * cloud, -.05, .62) + .22 * np.exp(-((hole - 1.45) / .16) ** 2) + .04 * fibre + .16 * cloud, 0, 1))
        iris = mix(iris, np.minimum(gold * 1.25 + .05, .93), .85 * np.exp(-((hole - 1.10) / .038) ** 2)); e = mix(iris, e, ramp(r, .90, .99))
        e = e * (1 - .6 * np.exp(-((r - .95) / .07) ** 2))[..., None]; e = mix(e, np.array((.006, .007, .009), np.float32), 1 - ramp(hole, .97, 1.07))
        c[s] = np.where((r < 1.02)[..., None], e, c[s]); disc = r < .97; wet[s] = np.maximum(wet[s], disc); normal[s] = np.where((r < .97)[..., None], np.array((.5, .5, 1), np.float32), normal[s])
    return c

def behind(p, name, shape):
    """How far behind the edge of the gill cover each point lies (make_gills.py opens it there), and its angle up from the belly."""
    a = np.degrees(np.abs(about(p, shape)))
    if name in FLAP: return p[..., 1] - np.interp(p[..., 2], *FLAP[name]), a
    return p[..., 1] - (np.interp(a, (0, 15, 30, 45, 60, 90), THROAT[name]) - .012 * np.clip((a - 90) / 40, 0, 1.5) ** 2), a

def rimmed(c, normal, p, e, tall, much=1):
    """The rear edge of a gill cover: a pale thin rim and its soft shadow on the skin behind."""
    c = c * (1 + much * tall * (.16 * np.exp(-((e + .0038) / .0028) ** 2) - .55 * (e > 0) * np.exp(-np.maximum(e, 0) / .0035)))[..., None]; normal = normal.copy()
    normal[..., :2] += (slope(tall * .0012 * much * (1 - ramp(e, -.0035, .0005)), p) * .5)[..., :2]; return np.clip(c, 0, .95), normal

def covered(c, normal, silver, film, p, skin, v, name, shape, eyes):
    """The head of a living one: cheek, front cover and gill cover are three plates of wet bone, each a little over the next, the last with a metal sheen and faint rays; then a strip of bare rosy skin before the scales begin. The scans had dried spots and a brown fold of blood; smoothed to one shield it was porcelain."""
    e, a = behind(p, name, shape); tall = skin * ramp(a, 10, 26) * (1 - ramp(a, 112, 128)); flat = np.array((.5, .5, 1), np.float32); ey, ez = np.mean([q[:2] for q in eyes], 0); end = THROAT[name][-1]
    top = ramp(a, 100, 125); head = skin * (1 - ramp(e, -.001 - .02 * top, .001 + .012 * top)) * ramp(p[..., 1], .035, .06); bare = tall * ramp(e, -.001, .001) * (1 - ramp(e, .018, .028)); skin3 = skin[..., None].astype(np.float32)
    c = mix(c, blur(c, skin3, 40 if name == 'masu' else 13), head * (.75 * (1 - ramp(v, .72, .86)) if name == 'masu' else .5)); c = mix(c, blur(c, ((bare < .02) & skin)[..., None].astype(np.float32), 45) * np.array((1.05, .95, .93), np.float32), bare * .85); normal = mix(normal, flat, np.maximum(head * (.9 if name == 'masu' else .55), bare * .85))
    side = head * ramp(a, 28, 42) * (1 - ramp(a, 98, 112)); front = p[..., 1] - (end - .066 + .6 * (p[..., 1] - e - end) + .0012 * ripple(p, 40, 81)); cheek = np.hypot(p[..., 1] - ey, (p[..., 2] - ez) * 1.1) - .050 + .0015 * ripple(p, 34, 82); low = side * (p[..., 2] < ez + .012) * (1 - ramp(p[..., 2], ez, ez + .012)) * ramp(p[..., 1], ey - .025, ey + .012)
    for d, w in ((front, side), (cheek, low * (front < 0))):
        c = c * (1 - w * (.30 * np.exp(-((d - .0008) / .0011) ** 2) - .10 * np.exp(-((d + .0022) / .0018) ** 2)))[..., None]; normal[..., :2] += (slope(w * .0008 * (1 - ramp(d, -.003, .0008)), p) * .5)[..., :2]
    plate = side * ramp(front, 0, .006); turn = np.arctan2(p[..., 2] - ez, p[..., 1] - (end - .068)); rays = (np.sin(turn * 41 + 3 * ripple(p, 24, 83)) + .7 * np.sin(turn * 67 + 2)) * (.5 + .5 * ripple(p, 45, 85)) * plate * ramp(front, .004, .03)
    c = c * (1 + .028 * rays)[..., None]; normal[..., :2] += (slope(rays * .00005, p) * .5)[..., :2]; c = mix(c, c.mean(-1, keepdims=True) * np.array((1.12, 1.02, .76), np.float32) * 1.06, plate * .6 if name != 'masu' else head * (.30 + .15 * ripple(p, 30, 87)) * ramp(v, .10, .35))  # brass; a salmon's whole cheek has it
    c, normal = rimmed(c, normal, p, e, tall); return c, normal, np.where(head > 0, 1 - ramp(e, -.014, -.004), 1) * np.maximum(silver, ramp(v, .08, .3) * np.maximum(head * .22, plate * (.52 + .14 * ripple(p, 26, 84)))), np.maximum(film, head * .8)

def gleam(c, silver, normal, size):
    """The iris is half a mirror. No light point is painted: beside the sun's own there were two."""
    w = int(PATCH * size); vv, uu = np.mgrid[0:w, 0:w] / (w - 1) * 2 - 1; disc = np.hypot(uu, vv) < .93
    for k in range(2):
        y, x = int((.01 + k * (PATCH + .01)) * size), int((ROOM + .003) * size); q = np.s_[y:y + w, x:x + w]; iris = disc * np.clip(c[q].mean(-1) - .15, 0, .5) * .9
        silver[q] = np.maximum(silver[q], iris)

def image(name, size, colour=False):
    i = bpy.data.images.new(name, size, size, float_buffer=True, alpha=True); i.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; return i

def read(i):
    a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); return a.reshape(i.size[1], i.size[0], 4)

def target(o, i):
    m = bpy.data.materials.new('bake'); m.use_nodes = True; t = m.node_tree; n = t.nodes.new('ShaderNodeTexImage'); n.image = i; t.nodes.active = n
    o.data.materials.clear(); o.data.materials.append(m); return t

def bake(kind, low, high, i):
    target(low, i); bpy.ops.object.select_all(action='DESELECT'); high.select_set(True); low.select_set(True); bpy.context.view_layer.objects.active = low
    bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=.006, max_ray_distance=.02, margin=12)
    return read(i)

NETS = []  # the nets of the fins of the fish in work

def fine(low, size, ray, sheets):
    """The rays read off a net four times as fine: on the fin's own few triangles they broke at every edge, like fishnet."""
    V, F, R, n = [], [], [], 0
    for P, Q in NETS:
        m = int((Q[:, 0] == Q[0, 0]).sum())
        if not Q[:, 2].any() or len(P) % m: continue
        g = np.c_[P, Q].reshape(-1, m, 6)
        for axis in (0, 1): k = np.linspace(0, g.shape[axis] - 1, (g.shape[axis] - 1) * 4 + 1); i = np.minimum(k.astype(int), g.shape[axis] - 2); w = np.expand_dims(k - i, (1, 2) if axis == 0 else (0, 2)); g = np.take(g, i, axis) * (1 - w) + np.take(g, i + 1, axis) * w
        a, b = g.shape[:2]; k = np.arange(a * b).reshape(a, b) + n; V.append(g[..., :3].reshape(-1, 3)); R.append(g[..., 3:].reshape(-1, 3)); F.append(np.stack([k[:-1, :-1], k[1:, :-1], k[1:, 1:], k[:-1, 1:]], -1).reshape(-1, 4)); n += a * b
    if not V: return ray
    V, R, F = (np.concatenate(q) for q in (V, R, F)); own = coords(low)[[v for f in low.data.polygons if sheets[f.index] for v in f.vertices]]; V = V + own.min(0) - V.min(0)  # the catfish has been moved since
    me = bpy.data.meshes.new('rays'); me.from_pydata(V.tolist(), [], F.tolist()); o = bpy.data.objects.new('rays', me); scene.collection.objects.link(o); me.attributes.new('ray', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', (R / (1, 1, 100)).ravel().astype(np.float32))
    m = bpy.data.materials.new('rays'); m.use_nodes = True; t = m.node_tree; g, e = t.nodes.new('ShaderNodeAttribute'), t.nodes.new('ShaderNodeEmission'); g.attribute_name = 'ray'; t.links.new(g.outputs['Vector'], e.inputs['Color']); t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0]); me.materials.append(m)
    got = bake('EMIT', low, o, image('fine', size)); bpy.data.objects.remove(o); print('RAYS fine', round(float((got[..., 3] > .5).mean()), 3)); return np.where(got[..., 3:] > .5, got[..., :3], ray)

def where(low, size, kinds=None, named=None):
    """Object position of every texel; with `kinds`, which texels are fins."""
    i = image('where', size); t = target(low, i); n = t.nodes
    g, e = n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeEmission'); t.links.new(g.outputs['Position'], e.inputs['Color'])
    if kinds is not None:
        a = low.data.attributes.get('fin') or low.data.attributes.new('fin', 'FLOAT', 'FACE'); a.data.foreach_set('value', kinds.astype(np.float32)); g = n.new('ShaderNodeAttribute'); g.attribute_name = 'fin'; t.links.new(g.outputs['Fac'], e.inputs['Color'])
    if named: g = n.new('ShaderNodeAttribute'); g.attribute_name = named; t.links.new(g.outputs['Vector'], e.inputs['Color'])
    t.links.new(e.outputs[0], next(x for x in n if x.type == 'OUTPUT_MATERIAL').inputs[0])
    only(low); bpy.ops.object.bake(type='EMIT', use_selected_to_active=False, margin=12)
    return read(i)

def save(name, a, kind='PNG'):
    h, w = a.shape[:2]; j = bpy.data.images.new('o', w, h, alpha=kind == 'PNG'); o = np.ones((h, w, 4), np.float32); o[..., :a.shape[2]] = np.clip(a, 0, 1)
    j.colorspace_settings.name = 'Non-Color' if name[-2:] not in ('_d', '_f') else 'sRGB'; j.alpha_mode = 'STRAIGHT'
    j.pixels.foreach_set(o.ravel()); j.file_format = kind; j.filepath_raw = f'{out}/{name}.' + ('png' if kind == 'PNG' else 'jpg'); j.save(quality=97 if name[-2:] == '_n' else 93) if kind == 'JPEG' else j.save()

def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * (t[..., None] if np.ndim(t) == a.ndim - 1 else t)

def ripple(p, scale, seed):
    """Cheap smooth noise from -1 to 1."""
    r = np.random.default_rng(seed); n = 0
    for _ in range(7): n = n + np.sin(p @ (r.normal(size=3) * scale).astype(np.float32) + r.uniform(0, 6.3))
    return n / 3.2

def blur(a, mask, r):
    def box(x):
        for ax in (0, 1):
            c = np.cumsum(np.pad(x, [(r + 1, r) if k == ax else (0, 0) for k in range(2)]), ax, dtype=np.float64)
            x = (np.take(c, range(2 * r + 1, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), ax))
        return x
    # One colour after the other: all three at once took half a gigabyte for a moment, and the run was stopped for want of memory.
    if a.ndim == 2: return (box(a * mask) / np.maximum(box(mask.astype(np.float64)), 1e-6)).astype(np.float32)
    out = np.empty(a.shape, np.float32); per = mask.shape[-1] > 1; under = None if per else np.maximum(box(mask[..., 0].astype(np.float64)), 1e-6)
    for k in range(a.shape[-1]): m = mask[..., k if per else 0]; out[..., k] = box(a[..., k] * m) / (np.maximum(box(m.astype(np.float64)), 1e-6) if per else under)
    return out

def about(p, shape):
    """The angle round the body's own axis: 0 at the belly, pi at the back, below 0 on its right side."""
    return np.arctan2(p[..., 0], np.interp(p[..., 1], shape[0], (shape[1] + shape[2]) / 2) - p[..., 2])

def over(c, p, shape, good):
    """The skin's colour on the unrolled body, read from the good places only and carried over the others. In the picture itself neighbours on the fish lie far apart: filling there left square blots."""
    n, m = 200, 96; Y = np.clip(p[..., 1] * n, 0, n - 1.001); A = (about(p, shape) / (2 * np.pi) + .5) * m; k = (Y[good].astype(int) * m + A[good].astype(int) % m); many = np.bincount(k, minlength=n * m).reshape(n, m).astype(np.float64)
    got = np.stack([np.bincount(k, c[..., i][good], n * m).reshape(n, m) for i in range(3)], -1); out = np.broadcast_to(c[good].mean(0), got.shape).copy()
    def soft(q, r):
        w = np.exp(-.5 * (np.arange(-3 * r, 3 * r + 1) / r) ** 2); w /= w.sum(); g = len(w) // 2; q = np.pad(q, [(g, g), (0, 0)] + [(0, 0)] * (q.ndim - 2)); q = np.apply_along_axis(lambda v: np.convolve(v, w, 'valid'), 0, q)
        return np.apply_along_axis(lambda v: np.convolve(np.pad(v, g, 'wrap'), w, 'valid'), 1, q)
    full = np.median(many[many > 0])
    for r in (16, 8, 4, 2):
        w = soft(many, r); out = mix(out, soft(got, r) / np.maximum(w, 1e-9)[..., None], np.clip(w / (.3 * full), 0, 1))
    y0 = Y.astype(int); a0 = np.floor(A - .5).astype(int); fy, fa = (Y - y0)[..., None], (A - .5 - a0)[..., None]; y1 = np.minimum(y0 + 1, n - 1)
    return ((out[y0, a0 % m] * (1 - fa) + out[y0, (a0 + 1) % m] * fa) * (1 - fy) + (out[y1, a0 % m] * (1 - fa) + out[y1, (a0 + 1) % m] * fa) * fy).astype(np.float32)

def paint_trout(c, p, used, shape):
    """A rainbow trout's colours on the scan of its Japanese cousin, whose scales, fin rays and head stay."""
    cs, lo, hi, wide = shape; y = p[..., 1]; l, h = np.interp(y, cs, lo), np.interp(y, cs, hi); v = (p[..., 2] - l) / (h - l)
    grey = c.mean(-1); detail = np.clip(grey / np.maximum(blur(grey, used, 60), .02), .45, 1.9)
    n = ripple(p, 60, 1); fine = ripple(p, 380, 2)
    up = v + n * .035
    belly, flank, shoulder, back = (np.array(x, np.float32) for x in ((.88, .88, .87), (.68, .70, .735), (.37, .385, .31), (.165, .175, .11)))
    b = mix(belly[None, None], flank, ramp(up, .12, .42)); b = mix(b, shoulder, ramp(up, .56, .78)); b = mix(b, back, ramp(up, .74, .98))
    b = b * (detail ** .85)[..., None]
    pink = np.exp(-((v - .53 + n * .02) / .115) ** 2) * ramp(y, .05, .12) * (1 - ramp(y, .84, .9)) * (.72 + .2 * fine * .5 + .15 * n)
    b = mix(b, np.array((.66, .37, .43), np.float32) * (detail ** .6)[..., None], np.clip(pink, 0, 1) * .72)
    # The head keeps the scan: eye, jaw and gill plates are right as they are.
    head = 1 - ramp(y, .15, .215); tint = np.array((1, 1, .9), np.float32)
    b = mix(b, mix(c * tint, b, .3), head); rosy = ramp(y, .115, .145) * (1 - ramp(y, .185, .21)) * np.exp(-((v - .50 + .05 * n) / .17) ** 2); b = mix(b, np.array((.66, .27, .29), np.float32) * detail[..., None], rosy * .55)  # the gill cover of a living one is the reddest of all
    # Spots: dense on the back, the dorsal and tail fins, thin out below the lateral line.
    s = dots(p, used, v, fine, 5, .4, lambda q, vq: max(ramp(vq, .4, .85), .8 * ramp(q[1], .87, .90)) * (.35 if q[1] < .19 else 1) * (np.hypot(q[1] - .0706, q[2] - .026) >= .021),
             lambda vq: .0075 if vq < 1.05 else .010, lambda q, vq, u: (.0012 + .0022 * u(0, 1) ** 1.6) * (1.3 if vq > 1.02 or q[1] > .87 else .8 if q[1] < .16 else 1), many=40000, edge=.55)  # small and many, few of them large
    return mix(b, np.array((.025, .03, .022), np.float32) * np.clip(detail, .7, 1.4)[..., None], s), s

def dots(p, used, v, rough, seed, low, chance, gap, radius, many=26000, edge=.4):
    """Dark spots over the skin, none nearer to another than its `gap` allows."""
    y = p[..., 1]; r = np.random.default_rng(seed); ok = np.argwhere(used & (v > low)); pick = ok[r.integers(len(ok), size=many)]; at = p[pick[:, 0], pick[:, 1]]; va = v[pick[:, 0], pick[:, 1]]
    flat = np.flatnonzero(used); order = flat[np.argsort(y.ravel()[flat])]; ys = y.ravel()[order]; pts = p.reshape(-1, 3)[order]; dark = np.zeros(len(order), np.float32); reach = 1.2 + 1.5 * edge; done = np.zeros((0, 3))
    wob = rough.ravel()[order]
    for q, vq in zip(at, va):
        if r.random() > chance(q, vq) or q[1] < .05: continue
        g = gap(vq)
        if len(done) and (np.abs(done - q).max(1) < g * 1.5).any() and (((done - q) ** 2).sum(1) < (g * r.uniform(.8, 1.5)) ** 2).any(): continue
        done = np.vstack([done, q]); rad = radius(q, vq, r.uniform)
        i, j = np.searchsorted(ys, (q[1] - rad * reach, q[1] + rad * reach)); d = np.sqrt(((pts[i:j] - q) ** 2 * (1, .8, 1)).sum(1)) / rad + wob[i:j] * edge
        dark[i:j] = np.maximum(dark[i:j], (1 - ramp(d, .62, 1.12)) * r.uniform(.75, .97))
    s = np.zeros(y.size, np.float32); s[order] = dark; print('SPOTS', len(done)); return s.reshape(y.shape)

def ground(c, p, used, shape, colours, steps, fine_r):
    """The body in new colours from belly to back, with the light and dark of the scan's own scales on it; also height on the body, scale pattern, fins."""
    cs, lo, hi, _ = shape; y = p[..., 1]; l, h = np.interp(y, cs, lo), np.interp(y, cs, hi); v = (p[..., 2] - l) / (h - l); n = ripple(p, 60, 1)
    grey = c.mean(-1); detail = np.clip(grey / np.maximum(blur(grey, used, fine_r), .02), .6, 1.25); up = v + n * .04
    b = np.broadcast_to(np.array(colours[0], np.float32), c.shape)
    for colour, (f, t) in zip(colours[1:], steps): b = mix(b, np.array(colour, np.float32), ramp(up, f, t))
    fin = np.maximum(np.maximum(ramp(v, 1.02, 1.1), ramp(-v, .1, .2)), ramp(y, .865, .9))
    return b * detail[..., None], v, n, detail, fin

def paint_lenok(c, p, used, shape):
    """Bronze, with round dark spots on the upper half and a purple flush along the side; the fins keep the red of the scan."""
    b, v, n, detail, fin = ground(c, p, used, shape, ((.83, .85, .83), (.61, .64, .585), (.35, .37, .30), (.15, .16, .115)), ((.1, .4), (.5, .8), (.78, 1)), 14)
    y = p[..., 1]; fine = ripple(p, 380, 2); bars = np.clip(ripple(p * np.array((.2, 1, .25), np.float32), 46, 8) + .25 * ripple(p, 120, 9), 0, 1) * np.exp(-((v - .47) / .24) ** 2) * ramp(y, .2, .3) * (1 - ramp(y, .8, .88))
    b = mix(b, np.array((.62, .37, .34), np.float32) * detail[..., None], bars * .55)
    head = 1 - ramp(y, .16, .22); from_ = np.hypot(y - .0745, p[..., 2] - .015); ring = used & (from_ > .027) & (from_ < .033)
    if ring.any(): c = mix(c, np.broadcast_to(np.median(c[ring], 0) * .9, c.shape), used * (from_ > .0183) * (1 - ramp(from_, .0225, .0265)))  # its eye is smaller than the scanned one's, whose rim stood round it
    b = mix(b, mix(c, c.mean(-1, keepdims=True) * np.array((.98, 1.0, .90), np.float32), .82), head * .85)
    s = dots(p, used, v, fine, 9, .36, lambda q, vq: ramp(vq, .36, .7) * (.3 if q[1] < .2 else 1) * (np.hypot(q[1] - .075, q[2] - .015) >= .03) * (vq < 1.5), lambda vq: .0145, lambda q, vq, u: u(.0016, .0053) * (.7 if q[1] < .2 else 1), edge=.30)
    s = blur(s[..., None], np.ones_like(s)[..., None], 2)[..., 0] * np.clip(.88 + .14 * ripple(p, 90, 9) + .10 * fine, .5, 1); return mix(b, np.array((.060, .050, .034), np.float32) * detail[..., None], s), s  # they sit in the skin, none as dark as the next

def parr(c, silver, guanine, p, skin, v, off, sheets, shape, runs):
    """The mark of a cherry salmon of the brook: some nine upright dark ovals along the flank, small round ones below between them. On the scanned fish they had run into clouds. And its tail is olive grey, as dark as the end of the body: dark red, it stood behind a pale stump."""
    y, deep = p[..., 1], np.interp(p[..., 1], shape[0], shape[2] - shape[1]); flank = skin * ramp(y, .225, .26) * (1 - ramp(y, .84, .89)) * ramp(v, .12, .26) * (1 - ramp(v, .64, .76)); g = np.random.default_rng(12); mark = np.zeros(y.shape, np.float32)
    skin3 = skin[..., None].astype(np.float32); own = (c / np.maximum(blur(c, skin3, 5), .02)).clip(.7, 1.35); c = mix(c, blur(c, skin3, 45) * own, flank * .85); wob = .16 * ripple(p, 70, 91) + .07 * ripple(p, 210, 92)  # the light and dark of its scales stay
    for k, at in enumerate(np.linspace(.275, .80, 9)):
        at, wide, tall, mid = at + g.uniform(-.006, .006), (.0175 - .0006 * k) * g.uniform(.85, 1.1), .20 * g.uniform(.85, 1.1), .50 + g.uniform(-.03, .03)
        mark = np.maximum(mark, 1 - ramp(np.hypot((y - at) / wide, (v - mid) / tall) + wob, .55, 1.3) * g.uniform(.75, 1))
        if k < 8: at, r = at + .036 + g.uniform(-.005, .005), g.uniform(.0055, .0085); mark = np.maximum(mark, .8 * (1 - ramp(np.hypot(y - at, (v - g.uniform(.20, .29)) * deep) / r + wob, .5, 1.3)))
    mark = mark * skin; c = mix(c, c * np.array((.38, .42, .41), np.float32), mark * .85); far = sheets & (y > .84); grey = c.mean(-1, keepdims=True); c = mix(c, np.minimum(grey * 1.25, .5) * np.array((1.10, 1.0, .78), np.float32), sheets * ramp(y, .79, .82) * (1 - runs) * .75)
    c = mix(c, np.median(c[far & (runs < .05)], 0) * (.75 + .25 * v.clip(0, 1) ** .5)[..., None] * 1.15, np.maximum(skin * (y > .7) * (1 - ramp(off, .004, .060)) * .4, runs) * .35)  # skin and the skin over the fin's root alike, or the seam shows
    return c, silver * (1 - .6 * mark), guanine * (1 - .7 * mark)

def paint_masu(c, p, used, shape):
    """The scanned fish had gone dull: its belly white and its flank silver again, with the breath of pink along the middle. Its marks are its own."""
    v = (p[..., 2] - np.interp(p[..., 1], shape[0], shape[1])) / np.interp(p[..., 1], shape[0], shape[2] - shape[1]); y = p[..., 1]; back = ramp(y, .13, .25)
    g = c.mean(-1, keepdims=True); c = mix(c, g * mix(np.broadcast_to(np.array((.98, 1.0, 1.02), np.float32), c.shape), np.array((1.0, 1.06, .80), np.float32), ramp(v, .58, .92)), .85); c = c * np.interp(v, (0, .3, .6, .8, 1), (1.42, 1.36, 1.36, 1.42, 1.40))[..., None]; c = c / (1 + (c / .80) ** 4) ** .25
    pink = np.exp(-((v - .50 + .03 * ripple(p, 30, 6)) / .12) ** 2) * back * ramp(g[..., 0], .26, .46); return np.clip(c * mix(np.ones_like(c), np.array((1.18, .88, .84), np.float32), pink * .6), 0, .93), np.zeros(y.shape, np.float32)

def paint_carp(c, p, used, shape):
    """The broad colour alone, from the back to the belly: its bruises and the blood along the gill cover stay behind, grain() lays scales and head on it again."""
    body = used[..., None].astype(np.float32); c = blur(over(c, p, shape, used), body, 50); red = np.clip(c[..., 0] - c[..., 1] - .13, 0, 1) * used; return c - red[..., None] * np.array((.8, 0, 0), np.float32), np.zeros(used.shape, np.float32)

def paint_eel(c, p, used, shape):
    """Olive brown above, bronze on the side, the belly pale and yellowish, one passing softly into the next: with a dark side cut off hard from the belly it was a leather strap."""
    v = (p[..., 2] - np.interp(p[..., 1], shape[0], shape[1])) / np.interp(p[..., 1], shape[0], shape[2] - shape[1]); y = p[..., 1]; g = c.mean(-1); near = blur(g[..., None], used[..., None].astype(np.float32), 30)[..., 0]
    under, low, side, back = (np.array(k, np.float32) for k in ((.86, .84, .73), (.70, .67, .53), (.37, .335, .225), (.215, .19, .125)))
    up = v + .012 * ripple(p, 60, 6) + .022 * ripple(p, 260, 7) + .16 * ramp(y, .55, .95) * (1 - ramp(v, .3, .7)) + .60 * ramp(y, .78, .96);  # the belly's pale narrows and is lost in the brown of the tail
    b = mix(under[None, None], low, ramp(up, .12, .36)); b = mix(b, side, ramp(up, .32, .64)); b = mix(b, back, ramp(up, .58, .90))
    cloud = 1 + .035 * np.clip(ripple(p, 190, 8), -1, 1) * ramp(up, .2, .5)
    return b * (np.clip(g / np.maximum(near, .02), .65, 1.35) ** .3 * cloud)[..., None], np.zeros(v.shape, np.float32)

def slime(normal, at, skin):
    """An eel's skin: low lumps drawn out along the body, so that the gleam runs down it in long broken lines. Low, or a fire from the side makes it the grain of a split log. No folds across: they were the joints of a bamboo pole."""
    n = slope(.00020 * ripple(at * np.array((1, .16, 1), np.float32), 300, 44) + .00003 * ripple(at * np.array((1, .3, 1), np.float32), 1000, 45), at)
    return np.where(skin[..., None], np.clip(normal + np.concatenate([n[..., :2] * .5, np.zeros_like(n[..., :1])], -1), 0, 1), normal)

def thinned(o):
    """The body ends as a thin plate between the halves of the tail fin, not as a round stump."""
    q = coords(o); skin = np.zeros(len(q), bool); skin[[v for f in o.data.polygons if f.material_index == 0 for v in f.vertices]] = True
    off, _ = stump(q, skin); near = skin & (q[:, 1] > .7) & (off < .07); least = 0; mid = np.median(q[near, 0]); t = ramp(off, .004, .07)  # flat where it meets the fin: rounded off in the last centimetre it caught the light as a step
    fin = q[np.setdiff1d([v for f in o.data.polygons if f.material_index == 1 for v in f.vertices], np.flatnonzero(skin)).astype(int)]; fin = fin[fin[:, 1] > .8]
    if len(fin) > 20:  # into the middle of the fin as it stands there: beside it, the edge of the body lay on the fin as a rounded rim
        d = ((q[near][:, None, 1:] - fin[None, :, 1:]) ** 2).sum(-1); w = 1 / (d + 1e-5); w = np.where(d <= np.partition(d, 12, 1)[:, 12:13], w, 0); own = (w * fin[None, :, 0]).sum(1) / w.sum(1); least = ((w * np.abs(fin[None, :, 0] - own[:, None])).sum(1) / w.sum(1) + .0008) * (1 - ramp(off[near], .02, .05)); mid = mid + (own - mid) * (1 - ramp(off[near], .02, .07)); print('FIN MIDDLE', o.name, np.round(np.quantile(mid, (0, .5, 1)), 4), np.round(np.quantile(least, (0, .5, 1)), 4))
    out = q[near, 0] - mid; q[near, 0] = mid + np.sign(out) * np.maximum(np.abs(out) * t[near], np.minimum(least, np.abs(out)))  # a hair over the fin all along: going in and out of it, it ended in splinters
    o.data.vertices.foreach_set('co', q.astype(np.float32).ravel()); o.data.update()

def edged(o):
    """The narrow edge of that plate gets a shading of its own: shared, it turned the skin beside it away from the eye, a dark line round the end of the body. So does the inside of the mouth: its lips mirrored the sky, white and blue."""
    bm = bmesh.new(); bm.from_mesh(o.data); end = max(v.co.y for f in bm.faces if not f.material_index for v in f.verts)
    sharp = [e for e in bm.edges if len(e.link_faces) == 2 and not any(f.material_index for f in e.link_faces) and min(v.co.y for v in e.verts) > end - .05 and e.calc_face_angle(0) > .9]
    uv = bm.loops.layers.uv.active; within = lambda f: all(GULLET[0] - 1e-4 <= l[uv].uv.x <= GULLET[0] + GULLET[2] + 1e-4 and GULLET[1] - 1e-4 <= l[uv].uv.y <= GULLET[1] + GULLET[3] + 1e-4 for l in f.loops)
    lined = {f for f in bm.faces if not f.material_index and within(f)}; sharp = list({*sharp, *(e for e in bm.edges if len(e.link_faces) == 2 and (e.link_faces[0] in lined) != (e.link_faces[1] in lined))})
    bmesh.ops.split_edges(bm, edges=sharp); bm.to_mesh(o.data); bm.free(); o.data.update(); print('EDGED', o.name, len(sharp))

def hemmed(o):
    """The catfish's skin ends open above its long fin: through the gap the inside of its other flank mirrored the sky, a white broken seam. Its edge goes on down into the fin, both sides towards the middle."""
    bm = bmesh.new(); bm.from_mesh(o.data); ys = [v.co.y for v in bm.verts]
    rim = [e for e in bm.edges if e.is_boundary and not e.link_faces[0].material_index and .40 < (e.verts[0].co.y + e.verts[1].co.y) / 2 < .95 and max(v.co.z for v in e.verts) < -.02]
    new = {v for v in bmesh.ops.extrude_edge_only(bm, edges=rim)['geom'] if isinstance(v, bmesh.types.BMVert)}
    fin = np.array([v.co[:] for f in bm.faces if f.material_index == 1 for v in f.verts if v.co.z < -.02 and v.co.y > .38]); order = np.argsort(fin[:, 1])
    for v in new: v.co.x += (float(np.interp(v.co.y, fin[order, 1], fin[order, 0])) - v.co.x) * .8; v.co.z -= .004
    print('HEM', len(rim), 'edges'); bm.to_mesh(o.data); bm.free(); o.data.update()

def rounded(o, line):
    """The scanned eel had sunk in: in life it is as broad as high as far as the vent, thick behind the jaws, and flat only towards the tail."""
    v = coords(o); y = v[:, 1]; v[:, 0] *= np.interp(y, (0, .05, .10, .16, .26, .36, .46, .56, .66, .76, .88, .95), (1, 1.10, 1.22, 1.20, 1.24, 1.30, 1.36, 1.32, 1.25, 1.18, 1.05, 1)); v[:, 2] *= np.interp(y, (0, .05, .10, .16, .22, .40, .60, .9), (1, 1.08, 1.17, 1.12, 1.07, 1.03, 1, 1))
    # Thickest a third of the way back, then evenly thinner, into a tail like a paddle with a round tip (there the scan's own fins are part of its skin); before .2 it stays, there the hand holds it. Its fins keep their height, so that they close round the tip. `line`: middle and half height of the near model.
    at = (.21, .26, .31, .36, .41, .46, .51, .56, .61, .66, .71, .76, .81, .86, .91, .96, .985); y = v[:, 1]
    v[:, 0] *= np.interp(y, at, (1, 1.11, 1.10, 1.08, 1.04, 1.02, 1, .97, .925, .87, .84, .80, .77, .765, .79, .85, .8))
    mid, half = (np.interp(y, line[0], k) for k in line[1:]); d = v[:, 2] - mid; a = np.abs(d); v[:, 2] = mid + np.sign(d) * (np.minimum(a, half) * np.interp(y, at, (1, 1.09, 1.09, 1.06, 1.04, .98, .945, .925, .895, .855, .81, .77, .745, .75, .80, .82, .66)) + np.maximum(a - half, 0)); put(o, v)

def paint_smelt(c, p, used, shape):
    """After photographs of fresh ones: the back almost black with an uneven lower edge that runs out in dots along the scale rows, below it a breath of violet blue, then tin foil; the snout is dark as well."""
    y = p[..., 1]; v = (p[..., 2] - np.interp(y, shape[0], shape[1])) / np.interp(y, shape[0], shape[2] - shape[1]); g = c.mean(-1, keepdims=True)
    v = v + .035 * ripple(p, 70, 81) + .02 * ripple(p, 300, 82); dots = ramp(ripple(p, 620, 83), .9, 1.5) * ramp(v, .46, .62) * (1 - ramp(v, .72, .8))
    c = g * np.array((.99, 1.0, 1.0), np.float32); c = mix(c, g * np.array((.90, .92, 1.10), np.float32), np.exp(-((v - .60) / .10) ** 2) * ramp(y, .2, .26) * .8)
    dark = np.maximum(ramp(v, .60, .84), .75 * ramp(v, .48, .70) * (1 - ramp(y, .028, .055))); c = mix(c, (.55 * g + .10) * np.array((.36, .35, .27), np.float32), dark * .93)
    c = mix(c, np.array((.86, .87, .86), np.float32) * np.clip(g / np.maximum(blur(g, used[..., None].astype(np.float32), 20), .01), .85, 1.15), used * (1 - ramp(v, .10, .44)) * ramp(y, .06, .16) * .7)  # a white belly
    return c * (1 - .6 * dots[..., None]), np.zeros(v.shape, np.float32)

def paint_taimen(c, p, used, shape):
    """Long and grey, almost without pattern: small dark specks, sparse below, and rust on the tail and the fins under it."""
    b, v, n, detail, fin = ground(c, p, used, shape, ((.82, .81, .79), (.57, .56, .53), (.27, .265, .24), (.085, .088, .075)), ((.10, .40), (.46, .74), (.72, .96)), 30)
    y = p[..., 1]; fine = ripple(p, 600, 2); head = 1 - ramp(y, .14, .22); from_ = np.hypot(y - .0706, p[..., 2] - .022); ring = used & (from_ > .021) & (from_ < .028)
    if ring.any(): c = mix(c, np.broadcast_to(np.median(c[ring], 0) * .95, c.shape), used * (from_ > .0106) * (1 - ramp(from_, .0175, .0215)))  # its eye is smaller than the scanned trout's, whose rim stood round it
    b = mix(b, mix(c, c.mean(-1, keepdims=True), .55) * np.array((.70, .70, .63), np.float32), head * .75)  # grey like the back: the scan's gold ended at the nape as a patch
    b = mix(b, c * .9, fin); b = mix(b, b * np.array((1.14, .93, .89), np.float32), ramp(y, .20, .5) * np.exp(-((v - .5) / .32) ** 2) * .3)  # a breath of copper along the side, stronger to the rear
    rust = np.maximum(np.maximum(ramp(y, .80, .93), .30 * ramp(y, .60, .86)), fin * (v < 0) * ramp(y, .5, .6)); b = mix(b, np.array((.40, .19, .15), np.float32) * detail[..., None], rust * .52)
    s = dots(p, used, v, fine, 11, .3, lambda q, vq: ramp(vq, .3, .95) * .8 * (np.hypot(q[1] - .0706, q[2] - .022) >= .02) * (vq < 1.15), lambda vq: .015, lambda q, vq, u: .0010 + .0016 * u(0, 1) ** 1.5, many=16000, edge=.6)
    return mix(b, np.array((.03, .03, .025), np.float32), s), s

def paint_mandarin(c, p, used, shape):
    """Olive gold over a pale belly, the upper two thirds packed with dark leopard marks no two alike, finer on the head, and rows of specks on the fins."""
    b, v, n, detail, fin = ground(c, p, used, shape, ((.84, .82, .74), (.74, .70, .56), (.60, .54, .37), (.33, .29, .185)), ((.06, .30), (.36, .66), (.74, 1.0)), 16)
    y = p[..., 1]; fine = ripple(p, 230, 6) + .5 * ripple(p, 520, 10); head = 1 - ramp(y, .22, .29); socket = np.exp(-(np.hypot(y - .1015, p[..., 2] - .021) / .034) ** 4)
    b = mix(b, np.clip(c * np.array((2.3, 2.1, 1.6), np.float32), 0, .7), head * .45 * (1 - socket)); ray = np.clip(c * np.array((2.25, 2.0, 1.5), np.float32), 0, .6) * .6 + np.array((.14, .11, .045), np.float32); b = mix(b, ray, fin)
    clear = lambda q: np.hypot(q[1] - .1015, q[2] - .021) >= .027; low = lambda q, vq: ramp(vq, .2, .48) * (vq < 1.03) * (q[1] < .9) * clear(q)
    s = dots(p, used, v, fine, 13, .2, lambda q, vq: low(q, vq) * (.25 if q[1] < .27 else .95), lambda vq: .0215, lambda q, vq, u: u(.0082, .0128) * (.62 if q[1] < .27 else 1), many=26000, edge=.34); s = s * (1 - .45 * ramp(blur(s[..., None], used[..., None].astype(np.float32), 9)[..., 0], .58, .84))  # a leopard's: each mark darker at its rim, a pale net between them; run together they were camouflage
    s = np.maximum(s, dots(p, used, v, fine, 14, .2, lambda q, vq: low(q, vq) * (1 if q[1] < .27 else .3), lambda vq: .0092, lambda q, vq, u: u(.0022, .0044), many=26000, edge=.6) * .85)
    s = s * (.72 + .28 * np.clip(.5 + n * .8 + .4 * ripple(p, 32, 6), 0, 1)) * ramp(v + n * .06, .20, .66) * (1 - .35 * ramp(y, .55, .9)) * (.70 + .30 * ramp(v, .45, .85))
    specks = dots(p, used, np.where(fin > .5, 1., 0.), fine, 15, .5, lambda q, vq: 1, lambda vq: .0105, lambda q, vq, u: u(.0024, .0042), many=14000) * fin; s = np.maximum(s * .86, specks * .8)
    return mix(b, np.array((.085, .062, .032), np.float32) * detail[..., None], s * .92), s

def paint_catfish(c, p, used, shape):
    """Dark olive above, paler and greyer down the flank, a dull white belly, with the cloudy marbling a living one has; the scan gives the grain."""
    cs, lo, hi, _ = shape; y = p[..., 1]; l, h = np.interp(y, cs, lo), np.interp(y, cs, hi); v = (p[..., 2] - l) / (h - l)
    warp = p + np.stack([ripple(p, 55, k) for k in (21, 22, 23)], -1) * .012; cloud = ripple(warp * np.array((1, .7, 1), np.float32), 95, 24) + .45 * ripple(warp, 260, 25)
    burnt = ramp(p[..., 2] + .45 * (y - .025), .002, .007) * ramp(y, .02, .028) * (1 - ramp(y, .08, .11)) * ramp(c.mean(-1), .26, .40); c = mix(c, np.array((.17, .155, .115), np.float32)[None, None] * np.clip(c.mean(-1) / .45, .7, 1.3)[..., None], burnt * .9)  # the lamp again
    lip = (1 - ramp(y, .05, .10)) * ramp(p[..., 2] + .008 * ripple(p, 70, 29), -.034, -.012); c = mix(c, np.array((.20, .18, .13), np.float32) * np.clip(c.mean(-1) / .5, .6, 1.3)[..., None], lip * .82)  # the lower jaw is dark to its rim, as the back is: pale it was a pig's nose
    up = v + .035 * ripple(p, 40, 27) + .22 * ramp(y, .34, .46) * (1 - ramp(v, .2, .6)) + .28 * ramp(y, .70, .82); under, low, flank, back = (np.array(x, np.float32) for x in ((.72, .70, .64), (.47, .44, .36), (.235, .22, .155), (.085, .080, .055)))
    b = mix(under[None, None], low, ramp(up, .10, .30)); b = mix(b, flank, ramp(up, .26, .52)); b = mix(b, back, ramp(up, .56, .88)); g = c.mean(-1); detail = np.clip(g / np.maximum(blur(g[..., None], used[..., None].astype(np.float32), 40)[..., 0], .02), .6, 1.6); detail = mix(detail, np.ones_like(detail), scar('catfish', shape, y, p[..., 2]))
    b = b * np.exp((ripple(p, 1500, 12) + ripple(p, 600, 13)) * .05)[..., None]; b = b * (detail ** .7 * (1 + (.16 * np.clip(cloud, -1, 1) + .30 * (ramp(ripple(warp, 48, 26) + .5 * cloud, -.25, .45) - .5)) * ramp(up, .12, .35)))[..., None]; b = mix(b, mix(c, g[..., None] * np.array((1.03, 1, .88), np.float32), .55), 1 - ramp(y, .10, .22))  # the head as it was photographed, but for the lamp's yellow
    return b, np.zeros(y.shape, np.float32)

def iron(o, w, reach):
    """Draws the skin smooth where w is above 0, over folds up to reach wide."""
    p = coords(o); e = np.empty(len(o.data.edges) * 2, np.int32); o.data.edges.foreach_get('vertices', e); e = e.reshape(-1, 2); near = w[e].max(1) > 0; e = e[near]
    own, back = np.unique(e, return_inverse=True); e = back.reshape(-1, 2); P, W, n = p[own], w[own][:, None], len(own); many = np.maximum(np.bincount(e.ravel(), minlength=n), 1); size = np.median(np.linalg.norm(P[e[:, 0]] - P[e[:, 1]], axis=1))
    for _ in range(int(min(900, (reach / size) ** 2))): Q = np.stack([(np.bincount(e[:, 0], P[e[:, 1], i], n) + np.bincount(e[:, 1], P[e[:, 0], i], n)) / many for i in range(3)], 1); P = P + (Q - P) * W * .8
    p[own] = P; put(o, p)

def fair(o, start, end):
    """The line of the belly without the steps left where the scan's fins were cut off: the skin near it moves with the evened line."""
    p = coords(o); ys = np.arange(0, 1, .005); near = np.abs(p[:, 0]) < .012
    line = np.array([np.percentile(p[near & (np.abs(p[:, 1] - y) < .004), 2], 2) if (near & (np.abs(p[:, 1] - y) < .004)).any() else np.nan for y in ys]); ok = ~np.isnan(line); line = np.interp(ys, ys[ok], line[ok])
    w = np.exp(-.5 * (np.arange(-24, 25) / 9) ** 2); even_ = np.convolve(np.pad(line, 24, 'edge'), w / w.sum(), 'valid'); by = (even_ - line) * ramp(ys, start, start + .06) * (1 - ramp(ys, end - .05, end))
    high = p[:, 2] - np.interp(p[:, 1], ys, line); p[:, 2] += np.interp(p[:, 1], ys, by) * (1 - ramp(high, .006, .055)); put(o, p); print('FAIRED by', np.abs(by).max().round(4))

def scar(name, shape, y, z):
    h = (z - np.interp(y, shape[0], shape[1])) / np.interp(y, shape[0], shape[2] - shape[1]); own = SCAR[name]
    return np.max([ramp(y, a - .01, a + .005) * (1 - ramp(y, b, b + .02)) * ramp(h, u - .04, u) * (1 - ramp(h, v, v + .04)) for a, b, u, v in (own if isinstance(own, list) else [own])], 0)

def cheeks(y, z, shape):
    """Where the scanned catfish had sunk in behind the eyes: the dents flashed like foil."""
    v = (z - np.interp(y, shape[0], shape[1])) / np.interp(y, shape[0], shape[2] - shape[1]); return ramp(y, .095, .125) * (1 - ramp(y, .27, .32)) * ramp(v, .34, .46) * (1 - ramp(v, .90, .99))

def mouth(high, name, shape):
    """Shuts the lower jaw and draws one skin over the torn, gaping lips; two soft lips stand along the line where they meet. The line is painted dark (lips), so that it opens as a dark mouth."""
    corner, turn, split = LIPS[name]; split = split or MOUTH[name]; p = coords(high); y, z = p[:, 1], p[:, 2]; cs, lo, hi, _ = shape; mid = lambda s: float(np.interp(s, cs, (lo + hi) / 2)); gape = mid(.06) + split[0] + (y - .06) * split[1]
    j = (1 - ramp(y, .075, .115)) * (1 - ramp(z, gape - .003, gape + .003)); q = -math.radians(turn) * j; hy, hz = .105, mid(.1) - .012
    p = np.stack([p[:, 0], hy + (y - hy) * np.cos(q) - (z - hz) * np.sin(q), hz + (y - hy) * np.sin(q) + (z - hz) * np.cos(q)], 1); y, z = p[:, 1], p[:, 2]
    w = (1 - ramp(y, corner + .004, corner + .02)) * (1 - ramp(np.abs(z - gape), .012, .024))
    if name == 'minnow': w = np.maximum(w, .9 * ramp(y, .02, .04) * (1 - ramp(y, .145, .16)) * (1 - ramp(z, np.interp(y, cs, lo + (hi - lo) * .40), np.interp(y, cs, lo + (hi - lo) * .48))))  # the horny plate on its cheek, melted by the scan
    w = np.maximum(w, .9 * (1 - ramp(y, .11, .13)) * (1 - ramp(np.abs(z - gape), .006, .016)))  # the turned jaw's own fold
    if name == 'smelt': w = (1 - ramp(y, corner, corner + .010)) * (1 - ramp(np.abs(z - gape), .003, .008))  # its blunt nose stays: ironed as far as the others', it was drawn out into a beak
    if name in SCAR: w = np.maximum(w, .95 * scar(name, shape, y, z))
    if name == 'crucian': w = np.maximum(w, .95 * ramp(y, .024, .032) * (1 - ramp(y, .050, .058)) * ramp(z, np.interp(y, cs, hi) - .016, np.interp(y, cs, hi) - .010))  # a thorn of the scan on its nose
    put(high, p); iron(high, w, .006 if name == 'smelt' else .018)
    closed(high, corner, lambda y: mid(.06) + MOUTH[name][0] + (y - .06) * MOUTH[name][1])

def closed(high, corner, line):
    """Fills the hollow mouth with a solid muzzle that follows the outermost skin, seen round an upright axis behind the lips; build() melts the two into one."""
    back = corner + .035; p = coords(high); d = p[:, 2] - line(p[:, 1]); a, r = np.arctan2(p[:, 0], back - p[:, 1]), np.hypot(p[:, 0], back - p[:, 1])
    A, D = np.linspace(-1.5, 1.5, 61), np.linspace(-.020, .020, 41); got = np.full((61, 41), np.nan); front = (p[:, 1] < back) & (np.abs(d) < .022); a, r, d = a[front], r[front], d[front]
    for i, x in enumerate(A):
        m = np.abs(a - x) < .06; got[i] = [np.percentile(q, 90) if len(q) > 3 else np.nan for q in (r[m & (np.abs(d - y) < .0012)] for y in D)]
        ok = np.isfinite(got[i]); got[i] = np.interp(D, D[ok], got[i][ok]) if ok.any() else np.nan
    ok = np.isfinite(got[:, 0]); got = np.stack([np.interp(A, A[ok], got[ok, k]) for k in range(41)], 1); got = np.minimum(got, got[::-1]) * .5 + got * .25 + got[::-1] * .25
    def soft(q, n): w = np.hanning(n + 2)[1:-1]; return np.apply_along_axis(lambda v: np.convolve(np.pad(v, n // 2, 'edge'), w / w.sum(), 'valid'), 0, q)
    got = soft(soft(got, 9).T, 9).T
    A2, D2 = np.linspace(-1.5, 1.5, 181), np.linspace(-.016, .016, 81); got = np.stack([np.interp(A2, A, got[:, k]) for k in range(41)], 1); got = np.stack([np.interp(D2, D, v) for v in got])
    y = lambda r: back - r * np.cos(A2)[:, None]; on = 1 - ramp(y(got), corner - .010, corner + .002)
    got = got + (np.exp(-((np.abs(D2) - .0048) / .0030) ** 2) * .0020 - np.exp(-(D2 / .0011) ** 2) * .0022) * on + .0004 - .005 * np.maximum(ramp(np.abs(D2), .007, .016)[None], ramp(y(got), corner - .001, corner + .014))
    x, yy = got * np.sin(A2)[:, None], y(got); n, m = got.shape; P = np.stack([x, yy, line(yy) + D2], -1).reshape(-1, 3); k = np.arange(n * m).reshape(n, m); q = [t.ravel() for t in (k[:-1, :-1], k[1:, :-1], k[1:, 1:], k[:-1, 1:])]
    rim = np.r_[k[:, 0], k[-1, 1:], k[-2::-1, -1], k[0, -2:0:-1]]; F = np.stack(q, 1).tolist() + [[int(b), int(a), n * m] for a, b in zip(rim, np.roll(rim, -1))]  # a fan to one point behind closes it
    P = np.r_[P, [[0, back, line(corner) + .012]]]; me = bpy.data.meshes.new('muzzle'); me.from_pydata([tuple(map(float, v)) for v in P], [], F); me.uv_layers.new(name=high.data.uv_layers[0].name); own = bpy.data.materials.new('muzzle'); own.use_nodes = True; me.materials.append(own)  # without a picture it bakes white, and white is filled from the skin around
    o = bpy.data.objects.new('muzzle', me); scene.collection.objects.link(o); only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    only(high); o.select_set(True); bpy.ops.object.join()

def even(c, p, skin, up):
    """The two sides were photographed in different light: along the back and the belly, where they meet, both take the colour between."""
    x, y = p[..., 0], p[..., 1]; ys = np.linspace(.01, .95, 48)
    for part in (up > .5, up <= .5):
        got = []
        for side in (x > 0, x <= 0):
            m = skin & part & side & (np.abs(x) < .014); k = np.clip((y[m] * 50).astype(int), 0, 49); n = np.bincount(k, minlength=50); mean = np.stack([np.bincount(k, c[..., i][m], 50) / np.maximum(n, 1) for i in range(3)], 1); ok = n > 20
            got.append(np.stack([np.convolve(np.pad(np.interp(ys, (np.arange(50)[ok] + .5) / 50, mean[ok, i]), 1, 'edge'), np.ones(3) / 3, 'valid') for i in range(3)], 1))
        for side, own in zip((x > 0, x <= 0), got):
            gain = np.clip((got[0] + got[1]) / 2 / np.maximum(own, .01), .4, 2.5); m = skin & part & side; w = 1 - ramp(np.abs(x[m]), .004, .034)
            c[m] *= 1 + (np.stack([np.interp(y[m], ys, gain[:, i]) for i in range(3)], 1) - 1) * w[:, None]
    return c

def lipline(name, shape, y):
    if name in GAPE: ys, zs = zip(*GAPE[name][1]); return np.interp(y, ys, zs) + np.maximum(y - ys[-1], 0) * (zs[-1] - zs[-2]) / (ys[-1] - ys[-2])
    return np.interp(.06, shape[0], (shape[1] + shape[2]) / 2) + MOUTH[name][0] + (y - .06) * MOUTH[name][1]

def lips(c, normal, p, name, shape, skin):
    """Paints what mouth() formed."""
    corner = (GAPE if name in GAPE else LIPS)[name][0]; cs, lo, hi, _ = shape; y = p[..., 1]; d = p[..., 2] - lipline(name, shape, y); own = skin[..., None].astype(np.float32); calm = blur(c, own, 30)
    near = skin * (1 - ramp(y, corner + .006, corner + .024)) * (1 - ramp(np.abs(d), .014, .026)); c = mix(c, calm, near)
    normal[:] = mix(normal, blur(normal, own, 14), skin * (1 - ramp(y, corner + .02, corner + .03)) * (1 - ramp(np.abs(d), .022, .028)) * np.maximum(ramp(np.abs(d), .0075, .010), ramp(y, corner - .002, corner + .004)))
    if name == 'minnow': low = skin * ramp(y, .02, .05) * (1 - ramp(y, .148, .165)) * (1 - ramp(p[..., 2], np.interp(y, cs, lo + (hi - lo) * .40), np.interp(y, cs, lo + (hi - lo) * .5))); c = mix(c, blur(c, own, 60), low * .9); normal[:] = mix(normal, blur(normal, own, 24), low * .9)
    inside = skin * (1 - ramp(y, corner - .004, corner + .004)); lip = np.exp(-((np.abs(d) - .006) / .004) ** 2) * inside
    c = mix(c, c * np.array((1.12, 1.0, .95), np.float32), lip * .7); return mix(c, np.array((.05, .025, .02), np.float32), inside * np.exp(-(d / .0009) ** 2) * .55)

def paint_plain(c, p, used, shape):
    """The minnow most of them are: a clean silver side under an olive back, a thin dusky gold line where they meet, a breath of blue below it. The scan's own light and dark patches went over the flank like a rubbed photograph: of it only the net of its scales stays."""
    even = np.ones(max(3, int(.16 / max(float(np.mean(np.diff(shape[0]))), 1e-4)) | 1)); smoothly = lambda e: np.convolve(np.pad(e, len(even) // 2, 'edge'), even / len(even), 'valid'); shape = (shape[0], smoothly(shape[1]), smoothly(shape[2]))  # the line runs straight, not along every dent of the belly
    v = (p[..., 2] - np.interp(p[..., 1], shape[0], shape[1])) / np.interp(p[..., 1], shape[0], shape[2] - shape[1]); y = p[..., 1]; own = used * ramp(y, .16, .26); mask = used[..., None].astype(np.float32)
    smooth = blur(c, mask, 20); c = c + (smooth * np.clip(c / np.maximum(smooth, .01), .55, 1.6) - c) * own[..., None]; grey = c.mean(-1, keepdims=True)
    edge = v + .008 * ripple(p, 70, 5) + .008 * ripple(p, 300, 6); even = np.interp(edge, (.0, .30, .56, .66, .78, 1), (.80, .76, .66, .42, .26, .19)); even = even * (1 - .10 * np.exp(-((edge - .655) / .022) ** 2) * ramp(y, .24, .4)); grain = np.clip(grey[..., 0] / np.maximum(blur(grey, mask, 14)[..., 0], .01), .6, 1.4); grey = mix(grey[..., 0], even * grain, own)[..., None]
    tint = mix(np.broadcast_to(np.array((.98, 1.0, 1.02), np.float32), c.shape), np.array((1.0, 1.01, .86), np.float32), ramp(v, .62, .86)); tint = mix(tint, np.array((.82, .95, 1.10), np.float32), np.exp(-((edge - .54) / .07) ** 2) * ramp(y, .24, .42) * .28); tint = mix(tint, np.array((1.16, 1.02, .70), np.float32), np.exp(-((edge - .69) / .022) ** 2) * ramp(y, .2, .35) * .22)
    return mix(c, grey * tint, used * (.82 + .10 * ramp(y, .16, .26))), np.zeros(used.shape, np.float32)

def paint_minnow(c, p, used, shape):
    """A courting male: slate blue flanks with broad pale rosy bars whose edges run along the scales, a grey-olive back that runs into them without a line. Narrow bars of full red were strokes of a brush."""
    v = (p[..., 2] - np.interp(p[..., 1], shape[0], shape[1])) / np.interp(p[..., 1], shape[0], shape[2] - shape[1]); y = p[..., 1]; g = np.random.default_rng(5)
    wave = ripple(p, .05, 3); flank = ramp(y, .225, .26) * (1 - ramp(y, .80, .87)) * ramp(v, .12, .3) * (1 - ramp(v, .6, .9)) * used
    bars = np.zeros(y.shape, np.float32)
    for k, at in enumerate(np.cumsum(g.uniform(.046, .074, 10)) + .225):
        for side in (-1, 1):
            m = at + g.normal(0, .006); lean, thick, foot, top = g.normal(.02, .02), g.uniform(.009, .016), g.uniform(-.1, .12), g.uniform(.62, .80)
            bars = np.maximum(bars, np.exp(-((y - m - lean * (v - .4) - .006 * wave - .0045 * ripple(p, 330, 71)) / (thick * (1.25 - .7 * v))) ** 2) * ramp(v, foot - .1, foot + .1) * (1 - ramp(v, top - .12, top)) * (np.sign(p[..., 0]) == side))
    blue, pink, olive = np.array((.90, 1.0, 1.07), np.float32), np.array((1.26, 1.0, .92), np.float32), np.array((1.04, 1.04, .80), np.float32); own = used * ramp(y, .2, .26)
    smooth = blur(c, used[..., None].astype(np.float32), 20); c = c + (smooth * np.clip(c / np.maximum(smooth, .01), .6, 1.5) - c) * own[..., None]; grey = c.mean(-1, keepdims=True)
    c = mix(c, grey * olive, own * ramp(v, .55, .85) * .85); c = mix(c, grey * blue * .86, flank * .60); c = mix(c, grey * pink, bars * own * .62); return c, np.zeros(used.shape, np.float32)

SEAM = .018  # the body goes this far into the tail fin before it ends
RAWFINS = {'carp', 'crucian', 'masu', 'lenok', 'char'}  # their fins keep the scan's own colour; the others keep only its rays
def grain(c, normal, p, shape, skin, gone, wide=40, back=.225):
    """The fine part of the scan: how much lighter or darker each point is than the skin round it (`wide`: more than half a scale), with half of its shift in hue, and its relief. Where the breast fin lay on the side (`gone`) both are borrowed from as high on the same side, but further `back`."""
    m = (skin & (gone < .02))[..., None].astype(np.float32); near = np.maximum(blur(c, m, wide), .01); g = np.clip(c / near, .30, 1.35); lum = g.mean(-1, keepdims=True); g = lum * (.5 + .5 * g / np.maximum(lum, .01))
    at = np.argwhere(gone * skin > .02)
    if len(at):
        n, k = 1500, 1100; good = np.argwhere(m[..., 0] > 0); place = lambda q, on=0: (np.clip((p[q[:, 0], q[:, 1], 1] + on) * n, 0, n - 1).astype(int), (about(p[q[:, 0], q[:, 1]], shape) / (2 * np.pi) + .5) * k)
        y, a = place(good); net = np.zeros((n, k, 7), np.float32); net[y, a.astype(int) % k] = np.concatenate([g[good[:, 0], good[:, 1]], normal[good[:, 0], good[:, 1]], np.ones((len(good), 1), np.float32)], -1); have = net[..., 6:]; net = np.where(have > 0, net[..., :6], blur(net[..., :6], have, 2))
        w = gone[at[:, 0], at[:, 1]]; got, bent = np.ones((len(at), 3), np.float32), np.broadcast_to(np.float32((.5, .5, 1)), (len(at), 3)).copy()
        for on in (back + .09, back): y, a = place(at, on); new = net[y, a.astype(int) % k]; ok = (new[:, 2] > 0) & (new[:, 5] > .5) & (np.abs(a / k - .5) > .04); got[ok], bent[ok] = new[ok, :3], new[ok, 3:]
        at = tuple(at.T); g[at] = mix(g[at], got, w); normal = normal.copy(); normal[at] = mix(normal[at], bent, w)
    return np.where(skin[..., None], g, 1), normal

# Scales along the side line, rows on a side, how high they stand, how dark their roots are, how far the scan's own marks are smoothed away.
TILED = {'crucian': (30, 15, .6, .20, 22), 'carp': (37, 15, 1, .32, 22), 'minnow': (44, 17, .35, .16, 16), 'smelt': (58, 22, .2, .06, 12)}
def shingled(p, shape, line, rows):
    """Scales that lie like tiles, the one before over the one behind: `line` of them along the side line from gill cover to tail, smaller towards tail and back, 2 * `rows` rows round the body.
    How high each point stands, how far it is from the root of its scale (0, dark) to the free rim (1, pale), and a tone of its own for every scale."""
    t = (p[..., 1] - .22) / .58; y = 2 * line * (.8 * t + .2 * t * t); tall = np.array(p); tall[..., 0] *= 3; a = (about(p, shape) + about(tall, shape)) / 2; a = (a - .15 * np.sin(a)) / (2 * np.pi) * rows  # by the bare angle the rows of a high body were squeezed together on the flank
    h, far, tone, free = *np.zeros((3, *y.shape), np.float32), np.ones(y.shape, bool); own = np.random.default_rng(9).uniform(-1, 1, (3, 97, 2 * rows))
    for k in (-2, -1, 0, 1):
        i = np.floor(y) + k; u = y - i; b = a - .5 * (i % 2); row = np.round(b); w = b - row; d = np.hypot(u / 2, w / .62); here = free & (d < 1) & (u > -.95); r = own[:, i.astype(int) % 97, row.astype(int) % rows + rows * (p[..., 0] > 0)]
        high = (.0008 * u / 2 - .0005 * (w / .62) ** 2 + .0005 * (r[0] * u / 2 + r[1] * w)) * (1 - ramp(d, .72, 1)); h[here] = high[here]; far[here] = ramp(d, .5, .95)[here]; tone[here] = r[2][here]; free &= ~here
    return h, far, tone

def finer(p, draw):
    """What `draw` gives for places p, taken at four spots in every point of the picture: the rims of the scales ran in steps, like teeth."""
    gy, gx = (np.gradient(p, axis=k) for k in (0, 1)); gy, gx = (g * (np.linalg.norm(g, axis=-1, keepdims=True) < .004) for g in (gy, gx))
    return [sum(q) / 4 for q in zip(*(draw((p + gy * a + gx * b).astype(np.float32)) for a, b in ((-.375, -.125), (-.125, .375), (.125, -.375), (.375, .125))))]

def slope(h, p):
    """The normal, in the space of the picture, of a skin that stands up by h."""
    n = np.zeros(p.shape, np.float32); n[..., 2] = 1
    for ax, k in ((1, 0), (0, 1)):
        step = np.linalg.norm(np.gradient(p, axis=ax), axis=-1); n[..., k] = np.where((step > 1e-6) & (step < .004), -np.gradient(h, axis=ax) / np.maximum(step, 2e-4), 0)
    n[..., :2] = np.clip(n[..., :2], -.7, .7); return n / np.linalg.norm(n, axis=-1, keepdims=True)

def stump(p, skin):
    """How far before the end of the body each point lies, at its own height: for the last tenth, where the tail fin grows out of it."""
    y, z = p[..., 1], p[..., 2]; end = skin & (y > np.quantile(y[skin], .999) - .06); lo, hi = np.quantile(z[end], (.01, .99)); at = np.linspace(lo, hi, 15); half = (hi - lo) / 15
    far = np.array([y[end][np.abs(z[end] - h) < half].max(initial=-1) for h in at]); far = np.interp(at, at[far > 0], far[far > 0]); return np.interp(z, at, far) - y, (z - lo) / (hi - lo)

def finned(c, normal, p, ray, sheets, own, tinted, true=False, dense=1.6):
    """Fins as thin skin over rays that fork twice on their way out and are jointed; `own` is how much of the scan's own light and dark stays. `true`: where there is a scan under it, its rays are taken as they are."""
    t, u, many = ray[..., 0], ray[..., 1], np.round(ray[..., 2] * 100); on = sheets & (many > 0); k = sheets[..., None].astype(np.float32); loose = many > 50; many = np.where(loose, many - 50, many)  # above 50: made without a scan under it, so without a colour
    if loose.any() and not tinted: mean = np.median(c[on & ~loose], 0); c = np.where(loose[..., None], mean, c)
    many = np.round(many * np.where(loose, 1.25, dense)); way = t * many + .06 * np.sin(t * many * 1.9 + 1) + .05 * np.sin(t * many * .83 + 2.2); f = np.modf(np.abs(way))[0]; each = np.modf(np.abs(np.sin(np.floor(way) * 91.7 + 3)) * 4375.85)[0]  # no two rays stand alike: evenly ruled it was corrugated card, and winding along their length the grain of wood
    a, b = .25 * ramp(u, .42, .80), .125 * ramp(u, .72, 1.0) * ~loose * (.6 + .6 * each); d = np.min([np.abs(f - .5 - i * a - j * b) for i in (-1, 1) for j in (-1, 1)], 0)  # no finer than the picture can hold: thinner lines broke into dots
    bone = np.exp(-(d / np.where(loose, .17, .12 - .055 * ramp(u, .2, .8))) ** 2); bone = bone * (.80 + .28 * each); lit = np.exp(-((d - .19) / .07) ** 2) * (1 - ramp(u, .55, .85)) * ~loose; joint = .5 + .5 * np.sin(u * 300 + np.floor(way) * 1.7)
    wide = blur(c, k, 36); marks = np.clip(blur(c, k, 1).mean(-1) / np.maximum(wide.mean(-1), .01), .4, 1.8) ** own
    shade = marks * (1.13 + .10 * lit - bone * (.36 - .08 * joint * ramp(u, .3, .5))) * (.70 + .30 * ramp(u, 0, .45)) * (1 + .05 * ripple(p, 90, 12)); root = ramp(u, .0, .06)
    new = np.where(loose[..., None], wide * shade[..., None], mix(c, wide * shade[..., None], root)); n = slope(bone * .00012 * (1 - .6 * u), p) * .5 + .5
    if true: scan = on & ~loose; g = c.mean(-1); m = np.clip(g / np.maximum(blur(g, k[..., 0], 14), .01), .45, 1.7); bone = np.where(scan, np.clip(.35 + (1 - m) * 2.2, 0, 1), bone); c = np.where(scan[..., None], c * (np.minimum(m, 1.15) ** own / m)[..., None], c); on = on & loose  # flecks of dried slime are lighter than any ray
    return np.where(on[..., None], new, c), np.where(on[..., None], n, normal), bone

PAINT = {'carp': paint_carp, 'crucian': paint_carp, 'eel': paint_eel, 'masu': paint_masu, 'smelt': paint_smelt, 'minnow': paint_plain, 'catfish': paint_catfish, 'trout': paint_trout, 'lenok': paint_lenok, 'taimen': paint_taimen, 'mandarin': paint_mandarin}
# Light and colour of the photographs against life: lamps burnt out bellies, and a fish out of water turns yellow.
TINT = {'carp': (.97, .94, .84), 'crucian': (.90, .92, .90), 'smelt': (.86, .88, .86), 'masu': (.93, .94, .93)}
FADED = {'carp': .40, 'crucian': .5, 'smelt': .85}  # share of its colour a living one keeps of the scan's: dead ones brown
# How light a living one is from belly to back, and its fins, read off photographs in shade: the scans are of dead, browned fish under a lamp.
TONE = {'minnow': ((.88, .84, .66, .32), .40), 'carp': ((.88, .76, .54, .23), .29), 'crucian': ((.90, .82, .54, .20), .28), 'trout': (None, .30), 'taimen': (None, .29), 'smelt': ((.80, .74, .56, .15), .40), 'masu': ((.90, .84, .66, .36), .31), 'mandarin': (None, .29), 'lenok': (None, .28), 'char': (None, .29), 'catfish': (None, .27)}
SPECKLED = {'trout': ((.40, .39, .35), (.46, .41, .35)), 'taimen': ((.37, .34, .29), (.43, .41, .37)), 'masu': ((.46, .45, .42), (.60, .53, .43)), 'smelt': ((.66, .66, .61), (.69, .69, .65)), 'mandarin': ((.42, .37, .25), (.47, .39, .25)), 'lenok': ((.40, .37, .32), (.52, .38, .27)), 'char': ((.34, .31, .26), (.52, .43, .32)), 'catfish': ((.21, .20, .16), (.27, .245, .235))}  # the colour of the fins above and of those below; painted with spots, on the fins as well: nothing may smooth them away
SILVER = {'trout': .62, 'minnow': .78, 'char': .26, 'catfish': 0, 'masu': .62, 'lenok': .38, 'mandarin': .06, 'carp': .44, 'crucian': .42, 'smelt': .72, 'taimen': .34, 'eel': 0}

GULLET = (ROOM + .003, .16, PATCH, .10)  # its place in the picture, above the eyes

def gullet(c, wet, size):
    """The inside of the mouth: pale flesh, a little rosier further in, black in the throat. Redder it looked like lipstick from a step away."""
    u, v, w, h = (int(k * size) for k in GULLET); r, a = np.mgrid[0:h + 8, 0:w + 6]; r, a = np.clip((r - 3) / h, 0, 1), a / w; s = np.s_[v - 3:v + h + 5, u - 3:u + w + 3]
    skin = np.stack([np.interp(r, (0, .10, .22, .5, 1), k) for k in ((.52, .54, .46, .22, .02), (.45, .43, .33, .13, .010), (.40, .37, .28, .11, .008))], -1)
    c[s] = skin * (1 + .10 * np.sin(a * 190 + 3 * np.sin(r * 9)) * ramp(r, .1, .3) + .06 * np.sin(a * 61 + r * 40))[..., None]; wet[s] = .8; return s, 1 - .85 * np.interp(r, (0, .04), (.7, 1))

GILLS = (ROOM + .003, .28, PATCH, .10)

def gills(c, wet, size):
    """Under the gill cover: a pale rim, then the comb of the gills, black behind. Dark, as it lies in shade: in its true red the slit looked like a wound."""
    u, v, w, h = (int(k * size) for k in GILLS); r, a = np.mgrid[0:h + 8, 0:w + 6]; r, a = np.clip((r - 3) / h, 0, 1), a / w; s = np.s_[v - 3:v + h + 5, u - 3:u + w + 3]
    skin = np.stack([np.interp(r, (0, .12, .30, .7, 1), k) for k in ((.42, .33, .20, .06, .02), (.33, .20, .08, .02, .008), (.27, .17, .065, .018, .007))], -1)
    c[s] = .55 * skin * (1 + .35 * np.sin(a * 330 + 2 * np.sin(r * 5)) * ramp(r, .08, .2))[..., None]; wet[s] = .8

def gape(lods, name, shape):
    """Parts the lips of the two near models along the line of the mouth, and says how far each point goes with the jaw. Until 2026-12-24 the skin was drawn out over the open mouth like a muzzle. The smelt's stays whole: its picture is too coarse for a throat, it was a black notch in its beak."""
    corner = (GAPE if name in GAPE else LIPS)[name][0]; line = lambda y: lipline(name, shape, y); up = lambda p: p[:, 2] - line(p[:, 1]); cs, lo, hi, wide = shape
    def throat(p): q = p.copy(); q[:, 0] *= .5; q[:, 1] = corner + .022; q[:, 2] = line(q[:, 1]); return q
    def bulge(side, q, r):
        y = q[:, 1]; room = np.interp(y, cs, hi) - line(y) if side > 0 else line(y) - np.interp(y, cs, lo); out_ = np.zeros(q.shape)
        out_[:, 2] = side * (.42 if side > 0 else .30) * np.maximum(room, .002) * np.sqrt(np.clip(1 - (q[:, 0] / np.interp(y, cs, wide)) ** 2, 0, 1)) * math.sin(math.pi * min(r * 1.25, 1)) * (1 if side > 0 else 1 - .85 * np.exp(-(q[:, 0] / np.interp(y, cs, wide) / .42) ** 2)); out_[:, 0] = -q[:, 0] * .4 * min(r * 4, 1) * (name == 'carp'); return out_  # the tongue fills the middle: without it one saw out at the other side
    for k, o in enumerate(lods):
        if name == 'carp':  # the scan's lips are rolled in on themselves: cut as they were, their edge ran up and down in steps and shone below the upper lip like teeth
            bm = bmesh.new(); bm.from_mesh(o.data); was = np.array([v.co[:] for v in bm.verts]); how = (1 - ramp(np.abs(up(was)), .002, .010)) * (1 - ramp(was[:, 1], corner - .004, corner + .006)); near = how > 0; body = {v for f in bm.faces if not f.material_index for v in f.verts}
            for _ in range(6): bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if near[v.index] and v in body and not v.is_boundary], factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
            for v in bm.verts: v.co = was[v.index] + (np.array(v.co) - was[v.index]) * how[v.index]
            bm.to_mesh(o.data); bm.free(); o.data.update()
        got = slit(o, up, lambda p: p[:, 1] < corner, (0, 0, 1), throat, bulge, GULLET, ((.10, .25, .55), (.2,), ())[k]) if k < 2 and name != 'smelt' else None; v = coords(o); y = v[:, 1]
        h, side, deep = got if got is not None else (up(v), np.zeros(len(v)), np.zeros(len(v))); t = ramp(y, corner - .014, corner + .002); skin = np.where((h < 0) | (side < 0), 1 - t + t * ramp(-h, 0, .024), 0)  # the corner itself stays with the skull
        LINED[o.name] = np.flatnonzero(deep > 0)
        SEWN[o.name] = set(np.flatnonzero((side != 0) | (deep > 0)).tolist())
        JAWED[o.name] = (1 - ramp(y, .075, .115)) * np.where(deep > 0, (side < 0) * (1 - deep ** 2), skin * (side <= 0))

# Where the scan's own lips meet, read off its head from the side (metres on a fish 1 m long): the corner, then points from the snout back. The others have LIPS.
GAPE = {'smelt': (.044, ((0, .029), (.012, .025), (.022, .021), (.032, .016), (.042, .011), (.052, .005))),
        'masu': (.072, ((0, .0185), (.010, .0137), (.0195, .007), (.029, .0012), (.040, -.004), (.049, -.0096), (.062, -.016), (.078, -.023))),
        'lenok': (.070, ((0, -.007), (.007, -.012), (.0195, -.0185), (.035, -.0245), (.049, -.0285), (.062, -.034), (.075, -.041))),
        'char': (.085, ((0, .0345), (.0025, .033), (.009, .0305), (.019, .0225), (.030, .016), (.040, .011), (.050, .0075), (.060, .001), (.070, -.0045), (.080, -.010), (.090, -.015))),
        'mandarin': (.100, ((0, -.002), (.007, -.004), (.010, -.0075), (.020, -.0115), (.030, -.0155), (.040, -.0195), (.050, -.0235), (.060, -.029), (.070, -.034), (.080, -.038), (.090, -.0425), (.100, -.047), (.110, -.051)))}
JAWED, SEWN, LINED = {}, {}, {}  # how far each point goes with the jaw; those on the lips and inside the mouth, which stay folded

def rig(lods, name, p, whiskers={}):
    """Skull, jaw and a chain of BONES bones back to the tail."""
    a = bpy.data.objects.new(name, bpy.data.armatures.new(name)); scene.collection.objects.link(a); only(a); bpy.ops.object.mode_set(mode='EDIT')
    cs, lo, hi, _ = outline(p); mid = lambda s: float(np.interp(s, cs, (lo + hi) / 2)); e = a.data.edit_bones
    start, end = SPAN.get(name, (.2, .93)); cuts = np.linspace(start, end, BONES + 1)
    def bone(n, f, t, parent): b = e.new(n); b.head, b.tail, b.parent = f, t, parent; b.roll = 0; return b
    small = .45 if name == 'eel' else 1  # how far back its mouth reaches
    skull = bone('head', (0, start, mid(start)), (0, .04 * small, mid(.06 * small)), None)
    hinge = (0, .105 * small, mid(.1 * small) - .012 * small); bone('jaw', hinge, (0, .02 * small, mid(.04 * small) - .02 * small), skull)
    last = skull
    for k in range(BONES): last = bone(f'spine_{k + 1}' if k < BONES - 2 else f'tail_{k - BONES + 3}', (0, cuts[k], mid(cuts[k])), (0, cuts[k + 1], mid(cuts[k + 1])), last)
    for w, line in whiskers.items():
        n = 3 if w[0] == 'w' else 2; parent = skull if w[0] == 'w' else e['jaw']; at = [line[int(round(k * (len(line) - 1) / n))] for k in range(n + 1)]
        for k in range(n): parent = bone(f'{w}_{k + 1}', at[k], at[k + 1], parent)
    for g in lods[0].vertex_groups:  # the breast and belly fins turn at their roots; their tails point the way the rays lie
        if g.name[:4] not in ('pect', 'pelv', 'dors'): continue
        q = np.array([v.co[:] for v in lods[0].data.vertices if any(x.group == g.index and x.weight > .02 for x in v.groups)]); near = q[q[:, 1] < q[:, 1].min() + .02].mean(0); far = q[q[:, 1] > q[:, 1].max() - .02].mean(0); parent = min((b for b in e if b.name[:5] == 'spine'), key=lambda b: abs(b.head.y - near[1])); bone(g.name, tuple(near), tuple(far), parent)
    names = ['head'] + [b.name for b in e if b.name[:5] in ('spine', 'tail_')]
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in lods:
        v = coords(o); s = np.clip((v[:, 1] - start) / (end - start) * BONES + .5, 0, BONES - 1e-4); k = s.astype(int); t = s - k; t = t * t * (3 - 2 * t)
        paddles = {g.index for g in o.vertex_groups if g.name[:4] in ('pect', 'pelv', 'dors')}; free = np.array([1 - min(1, sum(g.weight for g in x.groups if g.group in paddles)) for x in o.data.vertices])
        own = {g.index for g in o.vertex_groups} - paddles  # set before the reduction, as on the catfish
        taken = np.array([min(1, sum(g.weight for g in x.groups if g.group in own)) for x in o.data.vertices]) if own else np.zeros(len(v))
        if o.name in JAWED: free, own = free * (1 - taken), set()
        # The jaw: in front of the hinge and below the mouth.
        gape = mid(.06) + MOUTH[name][0] + (v[:, 1] - .06) * MOUTH[name][1]; j = taken if own else JAWED[o.name] if o.name in JAWED else (1 - ramp(v[:, 1], .075 * small, .115 * small)) * (1 - ramp(v[:, 2], gape - .003, gape + .003))
        groups = {n: o.vertex_groups.get(n) or o.vertex_groups.new(name=n) for n in names + ['jaw']}
        for i in range(len(v)):
            if own and j[i] > .996: continue
            if free[i] < .004: continue
            if j[i] > 0 and not own: groups['jaw'].add([i], float(j[i] * free[i]), 'REPLACE')
            groups[names[k[i]]].add([i], float((1 - t[i]) * (1 - j[i]) * free[i]), 'REPLACE')
            if t[i] > 0 and k[i] < BONES: groups[names[k[i] + 1]].add([i], float(t[i] * (1 - j[i]) * free[i]), 'REPLACE')
        o.parent = a; m = o.modifiers.new('rig', 'ARMATURE'); m.object = a
    return a

def stretch(lods, a, name, eyes):
    """A longer head than the scanned relative's, after everything is painted and rigged. The eyes move, but stay round."""
    if name not in LONG: return
    old, new = LONG[name]; to = lambda y: np.interp(y, old, new) - np.maximum(y, 0); ey, ez = np.mean([q[:2] for q in eyes], 0); r = IRIS[name][0]; shape = outline(coords(lods[0]))
    v = coords(lods[0]); up = v[:, 2] - lipline(name, shape, v[:, 1]); hs = np.linspace(-.03, .05, 41); mid = np.abs(v[:, 0]) < .012
    tip = np.array([v[mid & (np.abs(up - h) < .003), 1].min(initial=.06) for h in hs]); tip = np.convolve(np.pad(tip, 2, 'edge'), np.ones(5) / 5, 'valid'); ahead = np.clip(.006 + 45 * (hs - .004) ** 2 - tip, -.016, .012) * ramp(hs, -.024, -.012) * (name == 'taimen')  # stretched, its nose stood ahead of the jaws like a beak, or like a shark's: both come to one blunt line
    for o in lods:
        v = coords(o); up = v[:, 2] - lipline(name, shape, v[:, 1]); v[:, 1] += np.interp(up, hs, ahead) * (1 - ramp(v[:, 1] - np.interp(up, hs, tip), 0, np.where(up < 0, .075, .045))) * (1 - ramp(up, .016, .046)); v[:, 1] -= .006 * (name != 'carp') * (1 - ramp(v[:, 1], 0, .1))
        near = 1 - ramp(np.hypot(v[:, 1] - ey, v[:, 2] - ez), r * 1.1, r * 2.2); v[:, 2] += (.0012 if name == 'taimen' else 0) * np.exp(-((v[:, 1] - .010) / .024) ** 2) * ramp(up, .003, .014); v[:, 1] += to(v[:, 1]) * (1 - near) + to(ey) * near; put(o, v)  # a deep blunt nose, not a beak
        settle(o)
    only(a); bpy.ops.object.mode_set(mode='EDIT'); ends = [(b, b.head.copy(), b.tail.copy()) for b in a.data.edit_bones]
    for b, h, t in ends: h.y += float(to(h.y)); t.y += float(to(t.y)); b.head, b.tail = h, t
    bpy.ops.object.mode_set(mode='OBJECT')

def fleshy(lods, name, shape):
    """A carp's blunt nose over thick lips; the scan's ran out into a cone over a slit."""
    for o in lods:
        v = coords(o); n = np.zeros(len(v) * 3, np.float32); o.data.vertices.foreach_get('normal', n); y = v[:, 1]; up = v[:, 2] - lipline(name, shape, y)
        way = v - (0, .040, 0); way[:, 2] = 0; way /= np.maximum(np.linalg.norm(way, axis=1, keepdims=True), 1e-6); near_ = np.exp(-(up / .004) ** 2)[:, None]; n = n.reshape(-1, 3) * (1 - near_) + way * near_  # at the edge straight outwards: along the skin's own slope the edge went up and down
        n[LINED[o.name]] = 0  # the inside of the mouth looks the other way: thickened too, it stood out over the lower lip
        v = v + n * (.0036 * np.exp(-((up - .001) / .0060) ** 2) * (1 - ramp(y, .034, .052)))[:, None]
        v[:, 2] += .0040 * np.exp(-((y - .026) / .024) ** 2) * ramp(up, .006, .030); v[:, 1] += .0050 * (1 - ramp(y, 0, .040)) * np.exp(-((up - .009) / .010) ** 2); put(o, v); settle(o)

def shovel(lods, a, eyes):
    """The scanned catfish has a deep, round muzzle with the jaw turned up to the tip of the nose. Silurus asotus has a wedge: seen from the side it falls from the nape to the mouth, seen from above it is as broad as the body, and the eyes lie behind the corners of the mouth."""
    def moved(p, jaw):
        q = p.copy(); y = p[:, 1]; line = np.interp(y, (0, .068, .2, .3), (0, -.023, -.06, -.07)); d = p[:, 2] - line
        q[:, 0] *= np.interp(y, (0, .04, .07, .11, .16, .22, .26), (1.12, 1.18, 1.20, 1.14, 1.07, 1.02, 1))
        q[:, 1] += np.interp(y, (0, .029, .07, .12), (-.012, -.010, .004, 0)) * (1 - jaw) + np.interp(y, (0, .07, .12), (.012, .009, 0)) * jaw
        q[:, 2] = line - np.interp(y, (0, .04, .07, .11, .16, .22, .26), (.030, .028, .023, .015, .007, .002, 0)) + d * np.where(d < 0, np.interp(y, (0, .07, .11, .16, .22), (.70, .62, .70, .86, 1)), np.interp(y, (0, .07, .16), (1, .95, 1))) - .010 * jaw * np.interp(y, (0, .06), (1, 0)); return q  # and its lower jaw is only a little the longer one, not a scoop
    for o in lods:
        v = coords(o); under = {g.index for g in o.vertex_groups if g.name == 'jaw' or g.name[:4] == 'chin'}; jaw = np.array([min(1, sum(g.weight for g in x.groups if g.group in under)) for x in o.data.vertices]); q = moved(v, jaw)
        for side in (1, -1):  # an eyeball goes as one piece, and stays round
            ey, ez = np.mean([e[:2] for e in eyes], 0); r = IRIS['catfish'][0]; far = np.hypot(v[:, 1] - ey, v[:, 2] - ez); ball = (v[:, 0] * side > .02) & (far < r)
            if not ball.any(): continue
            c = v[ball].mean(0); w = (1 - ramp(np.linalg.norm(v - c, axis=1), r * 1.3, r * 2.6))[:, None]; q += (v + moved(c[None], np.zeros(1))[0] - c - q) * w
        put(o, q); settle(o)
    only(a); bpy.ops.object.mode_set(mode='EDIT')
    for b in a.data.edit_bones:
        jaw = np.ones(2) * (b.name == 'jaw' or b.name[:4] == 'chin'); b.head, b.tail = (tuple(k) for k in moved(np.array([b.head[:], b.tail[:]]), jaw))
    bpy.ops.object.mode_set(mode='OBJECT')

# Height of the mouth against the middle of the head, and how steeply it runs back.
MOUTH = {'trout': (-.008, -.25), 'minnow': (-.0315, -.39), 'char': (-.018, -.1), 'catfish': (0, 0),
         'masu': (-.036, -.5), 'lenok': (-.022, -.28), 'mandarin': (-.034, -.6), 'carp': (-.012, -.32), 'crucian': (-.033, -.6), 'smelt': (-.021, -.58), 'taimen': (-.008, -.25), 'eel': (-.012, 0)}
UPPER = {'masu': (75, 100), 'smelt': (75, 100)}
SCAR = {'minnow': (.165, .48, -.06, .22), 'carp': [(.205, .42, .08, .30), (.425, .55, -.4, .09)], 'crucian': (.245, .41, .14, .36), 'trout': [(.20, .33, -.05, .20), (.48, .56, -.4, .06)], 'taimen': [(.20, .33, -.05, .20), (.48, .56, -.4, .06)], 'masu': [(.175, .27, -.5, .25), (.43, .52, -.5, .30)], 'mandarin': [(.300, .43, .12, .62), (.265, .46, -.6, .10)], 'smelt': [(.036, .28, -.8, .15), (.44, .53, -.5, .14)], 'lenok': [(.165, .27, -.5, .25), (.42, .53, -.5, .30)], 'char': [(.175, .27, -.5, .25), (.43, .50, -.5, .30)], 'catfish': [(.185, .33, .08, .58), (.38, .88, -.9, .06)]}  # where the scan's breast fin lies grown into the side: ironed flat
BLADE = {'trout': (.088, .0052), 'taimen': (.108, .0060), 'masu': (.080, .0074)}  # how far back the upper jaw's bone reaches, half its height
LIPS = {'carp': (.050, 17, (-.0235, -.2)), 'crucian': (.042, 10, None), 'minnow': (.046, 3, None), 'trout': (.074, 19, None), 'taimen': (.088, 19, None), 'smelt': (.027, 16, (-.027, -.5))}  # where the corner of the mouth lies, by how many degrees the scan gapes, and the line that parts its jaws where it is not MOUTH
MELT = {'char', 'catfish', 'masu', 'lenok', 'mandarin'}  # their mouths are shut and whole in the scan
PAIRED = {'carp': ((.222, .26, .175), (.445, .125)), 'crucian': ((.243, .29, .165), (.43, .145)), 'minnow': ((.218, .33, .15), (.44, .12)), 'trout': ((.205, .20, .115, -17, .018), (.505, .085)), 'taimen': ((.205, .20, .105, -17, .016), (.505, .08)), 'masu': ((.21, .20, .12, -17, .018), (.48, .09)), 'lenok': ((.20, .20, .12, -17, .018), (.49, .085)), 'mandarin': ((.305, .40, .13, -10, .024), (.345, .13)), 'smelt': ((.215, .30, .115, -12, .016), (.47, .10)), 'char': ((.192, .22, .125, -17, .018), (.45, .095)), 'catfish': ((.21, .40, .095, -8, .022), (.395, .055)), 'eel': ((.112, .52, .036, -14, .010), (0, 0))}  # breast fin: root along the body, up it, length; belly fin: root, length
# Breast and belly fins: 0 pointed, 1 a round fan; their colour at the root, at the edge, and at the edge of the belly fins. All in one grey they were paddles.
PADDLE = {'carp': (.8, (.40, .31, .18), (.58, .40, .21), (.66, .39, .17)), 'crucian': (.7, (.40, .35, .20), (.54, .47, .28), (.55, .43, .24)), 'minnow': (.1, (.56, .55, .47), (.70, .69, .60), (.72, .70, .60)),
          'trout': (.2, (.42, .38, .28), (.62, .52, .41), (.64, .50, .40)), 'taimen': (.3, (.36, .35, .31), (.52, .47, .41), (.54, .29, .21)), 'masu': (.15, (.55, .47, .32), (.72, .61, .42), (.74, .60, .40)),
          'lenok': (.2, (.46, .35, .20), (.60, .37, .18), (.60, .31, .17)), 'mandarin': (1, (.40, .31, .16), (.56, .45, .25), (.42, .34, .20)), 'smelt': (.1, (.36, .35, .29), (.42, .41, .35), (.42, .41, .35)),
          'char': (.25, (.46, .34, .18), (.62, .43, .21), (.62, .41, .20)), 'catfish': (.9, (.19, .18, .13), (.31, .28, .20), (.31, .28, .20)), 'eel': (.8, (.24, .21, .14), (.37, .31, .20), (.50, .41, .30))}
FRINGE = {'minnow': ((.60, .72), (.145, .085), (34, 18), 10, .10), 'catfish': ((.40, .895), (.058, .044), (62, 38), 78, 0), 'eel': ((.43, .97), (.024, .019), (52, 38), 95, 0)}  # hind fin: from, to; longest and shortest ray, their slopes, how many, how deep they part
TORN = {'eel': dict(plain=True), 'carp': dict(smooth=15, close=30, fan=.80), 'minnow': dict(smooth=15, close=36, squat=.52), 'trout': dict(smooth=13, close=26, least=12), 'taimen': dict(smooth=13, close=26, least=12), 'masu': dict(smooth=13, close=26, least=12), 'lenok': dict(smooth=13, close=26, least=12, squat=.86), 'smelt': dict(smooth=11, close=26, least=11), 'mandarin': dict(spines=12, least=20), 'char': dict(smooth=17, close=30, least=12)}  # fins in shreds in the scan: how wide the bites that are filled
SPAN = {'eel': (.12, .96)}  # where the chain of bones begins and ends

scene.render.engine = 'CYCLES'; scene.cycles.samples = 1; scene.cycles.use_denoising = False
for name in args[2:] or FISH:
    scan, size = FISH[name]; high = load(scan); whiskers = {}; eyes = EYES[name]
    if name in SLIM: k = SLIM[name]; put(high, coords(high) * (k, 1, k)); eyes = [(y, z * k, rad) for y, z, rad in eyes]
    if name == 'catfish': low, whiskers, lift, eyed = catfish(high); eyes = [(y - lift[1], z - lift[2], r) for y, z, r in eyes]
    p = coords(high); shape = outline(p); calm(high, shape, *CALM.get(name, ()))
    if name in LIPS: mouth(high, name, shape); p = coords(high)
    high.data.polygons.foreach_set('use_smooth', [True] * len(high.data.polygons))
    if name != 'catfish': low, *eyed = build(high, name, 13500, eyes)
    if name == 'carp': whisker(low, SOFT); whiskers = {k: line for k, (line, _) in SOFT.items()}
    kinds = lay(low, *eyed)
    for m in high.data.materials:  # colour without light
        t = m.node_tree; i = next((x for x in t.nodes if x.type == 'TEX_IMAGE'), None); e = t.nodes.new('ShaderNodeEmission')
        if i: t.links.new(i.outputs[0], e.inputs[0])
        t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0])
    colour = bake('EMIT', low, high, image('colour', size, True)); used = where(low, size)[..., 3] > .5; c = colour[..., :3]
    # Rays that missed a thin fin edge leave black: grow the colour next to them.
    hit = (colour[..., 3] > .5) & (c.max(-1) > (.016 if name in ('masu', 'lenok', 'smelt', 'taimen', 'trout') else .004))  # these scans end in black shreds
    sheets = where(low, size, kinds)[..., 0] > .5  # on fins the torn, dark ends of the scan are no colour of theirs
    if name in LIPS: hit &= ~grown((c.min(-1) > .995) & (where(low, size)[..., 1] < .13), 2)
    g = c.mean(-1); hit &= ~(sheets & (g < .5 * blur(g[..., None], (used & hit & sheets)[..., None].astype(np.float32), 40)[..., 0]))
    seen = hit.copy()
    for r in (6, 24, 80):
        near = blur(c, hit[..., None], r); fill = ~hit & (near.max(-1) > .004); c = np.where(fill[..., None], near, c); hit |= fill
    for m in high.data.materials:  # the light rims of the scales and the fin rays stand out
        t = m.node_tree; i = next((x for x in t.nodes if x.type == 'TEX_IMAGE'), None); b, d = t.nodes.new('ShaderNodeBump'), t.nodes.new('ShaderNodeBsdfDiffuse')
        if i: t.links.new(i.outputs[0], b.inputs['Height'])
        b.inputs['Distance'].default_value = RELIEF.get(name, .0004); t.links.new(b.outputs[0], d.inputs['Normal']); t.links.new(d.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0])
    normal = bake('NORMAL', low, high, image('normal', size))[..., :3]
    for i in {x.image for m in high.data.materials if m for x in m.node_tree.nodes if x.type == 'TEX_IMAGE' and x.image}: bpy.data.images.remove(i)
    bpy.data.meshes.remove(high.data)  # the scan and its pictures are done with, and the object goes with its mesh
    normal = np.where(normal[..., 2:] > .56, normal, np.array((.5, .5, 1), np.float32))  # missed, or read off the other side of a thin fin
    at = where(low, size)[..., :3]; ray = where(low, size, named='ray')[..., :3]; ray = np.where(sheets[..., None], fine(low, size, ray, kinds), ray)
    w = ramp(blur((used & ~sheets & ~seen)[..., None].astype(np.float32), used[..., None].astype(np.float32), 6)[..., 0], .08, .5) * (used & ~sheets)
    if name != 'eel': c = mix(c, over(c, at, shape, used & ~sheets & seen) * np.exp((ripple(at, 1500, 12) + ripple(at, 600, 13)) * .05)[..., None], w)  # the muzzle made anew, and holes
    if name in CLEAR: colour, share = CLEAR[name]; c = mix(c, np.array(colour, np.float32) * np.clip(c.mean(-1) / np.maximum(blur(c.mean(-1)[..., None], sheets[..., None].astype(np.float32), 24)[..., 0], .02), .7, 1.3)[..., None], sheets * share)
    spots = np.zeros(used.shape, np.float32)
    raw, normal_ = c, normal
    if name in SCAR: w = scar(name, shape, at[..., 1], at[..., 2]) * (used & ~sheets); c = mix(c, over(c, at, shape, used & ~sheets & hit & (w < .02)) * np.exp((ripple(at, 1500, 12) + ripple(at, 600, 13)) * (.09 if name == 'mandarin' else .035))[..., None], np.minimum(1, w * 1.5)); normal = mix(normal, np.array((.5, .5, 1), np.float32), w)
    if name in PAINT: own = c; c, spots = PAINT[name](c, at, used, shape); c = np.where(sheets[..., None], mix(own, own.mean(-1, keepdims=True), .55), c) if name == 'minnow' else np.where(sheets[..., None], own, c) if name in RAWFINS else c
    if name in ('carp', 'crucian'): own, normal = grain(raw, normal_, at, shape, used & ~sheets, w); c = np.where(sheets[..., None], raw, c * (own ** .65 if name == 'crucian' else own))  # at full strength the crucian's wet scales stood in blotches on the shoulder
    if name in SPECKLED and name not in RAWFINS:  # torn and black in the scan
        g = c.mean(-1); rays = np.clip(g / np.maximum(blur(g, sheets.astype(np.float32), 20), .01), .45, 1.6)
        top, under = (np.array(k, np.float32) for k in SPECKLED[name]); fin = mix(np.broadcast_to(under, c.shape), top, np.maximum(ramp(at[..., 2], -.02, .02), ramp(at[..., 1], .82, .86)))
        if name == 'taimen': fin = mix(fin, np.array((.46, .235, .17), np.float32), .75 * np.maximum(ramp(at[..., 1], .80, .90), ramp(at[..., 1], .60, .66) * (at[..., 2] < 0)))  # red behind only
        fin = fin * rays[..., None]; c = np.where(sheets[..., None], mix(fin, fin * .12, spots * np.clip((.72 if name == 'trout' else .3 if name == 'mandarin' else .5) + .4 * ripple(at, 120, 63), .15, 1)), c)  # and no spot on them as dark as the next
    if name == 'catfish': c = np.where((ray[..., 2] < -.005)[..., None], np.array((.21, .185, .13), np.float32) * np.clip(1 + .15 * ripple(at, 200, 28), .7, 1.3)[..., None], c)  # the barbels
    if name == 'crucian': c = c * (1 - .5 * ramp(at[..., 1], .66, .83) * (1 - ramp(at[..., 1], .8, .86)))[..., None]  # the photographs stop short of the tail
    if name == 'eel': loose = sheets & (ray[..., 2] > .5); c = np.where(loose[..., None], np.float32(.3), c); c, normal, bone = finned(c, normal, at, ray, loose, .8, True)
    if name != 'eel': c, normal, bone = finned(c, normal, at, ray, sheets, {'minnow': 0, 'crucian': .15, 'carp': .3, 'masu': .15, 'lenok': .15}.get(name, 1), name in SPECKLED and name not in RAWFINS, name not in ('minnow', 'carp', 'crucian', 'masu', 'lenok'), 1.25 if name in ('carp', 'crucian') else 1.1 if name in ('masu', 'lenok') else 1.6)  # the minnow's own are torn into white shreds, the crucian's were bark
    if name in TONE:
        up = (at[..., 2] - np.interp(at[..., 1], shape[0], shape[1])) / np.interp(at[..., 1], shape[0], shape[2] - shape[1]); g = c.mean(-1); wide = np.ones_like(g)
        for part, want in ((used & ~sheets, TONE[name][0] and np.interp(up, (.05, .35, .7, .98), TONE[name][0])), (used & sheets, TONE[name][1])):
            if want is not None: wide = np.where(part, np.clip(want / np.maximum(blur(g[..., None], part[..., None].astype(np.float32), 45)[..., 0], .03), .5, 4.5), wide)
        if name == 'masu': skin = used & ~sheets; k = np.clip((up * 24).astype(int), 0, 23); light = np.array([np.percentile(g[skin & (k == i)], 60) for i in range(24)]); light = np.convolve(np.pad(light, 1, 'edge'), np.ones(3) / 3, 'valid'); wide = np.where(skin, np.clip(np.interp(up, (.05, .35, .7, .98), TONE[name][0]) / np.interp(up * 24 - .5, range(24), light), .5, 4.5), wide); wide = wide * np.where(skin, np.clip(g * wide / np.interp(up, (.05, .35, .7, .98), TONE[name][0]), .4, 1.1) ** .45, 1)  # by height alone, or its marks are lifted with the shade; and in water they are darker than on the dead one
        c = np.clip(c * wide[..., None], 0, .93)
        if TONE[name][0]: c *= np.where(sheets, 1, np.minimum(1, 1.3 * np.interp(up, (.05, .35, .7, .98), TONE[name][0]) / np.maximum(c.mean(-1), .01)))[..., None]
    if name == 'char': edge = (sheets & (at[..., 2] < 0) & (at[..., 1] < .8)) * (1 - ramp(ray[..., 0], .045, .075)); c = mix(c, np.array((.86, .84, .78), np.float32)[None, None], edge * .95)  # its lower fins have a white front edge
    if name in FADED: grey = c.mean(-1, keepdims=True); c = grey + (c - grey) * FADED[name]
    if name in LIPS: c = lips(c, normal, at, name, shape, used & ~sheets)
    if name in LIPS: c = even(c, at, used & ~sheets, (at[..., 2] - np.interp(at[..., 1], shape[0], shape[1])) / np.interp(at[..., 1], shape[0], shape[2] - shape[1]))
    if name == 'crucian':  # a wild one is dull brass on the flank and olive bronze on the back: golden to the top it was a goldfish; pale all over it was white paper in the sun; only the belly and the lower flank are silver
        up = (at[..., 2] - np.interp(at[..., 1], shape[0], shape[1])) / np.interp(at[..., 1], shape[0], shape[2] - shape[1]); hue = np.stack([np.interp(up, (.05, .3, .65, .95), k) for k in ((1.01, 1.03, 1.08, 1.04), (1.0, 1.0, 1.0, 1.0), (.96, .90, .68, .60))], -1).astype(np.float32); c = mix(c, c.mean(-1, keepdims=True) * hue, np.where(sheets, .6, .85 * ramp(at[..., 1], .02, .07)))
    if name in TINT: c = np.minimum(c, .95) * np.array(TINT[name], np.float32)
    skin = used & ~sheets
    if name == 'carp': c = np.where((ray[..., 2] < -.005)[..., None], np.array((.66, .47, .28), np.float32) * (1 + .1 * ripple(at, 150, 28))[..., None], c)  # its barbels, of the skin of the lips
    if name == 'char': low_ = (1 - ramp(np.abs(about(at, shape)), .5, 1.0)) * ramp(at[..., 1], .16, .22) * skin; c = mix(c, c.mean(-1, keepdims=True) * np.array((1.06, 1.0, .86), np.float32), low_ * .85); c = c / (1 + (c / .82) ** 6) ** (1 / 6)  # the lamp had made its belly yellow
    if name == 'eel': c = mix(c, c.mean(-1, keepdims=True) * np.array((1.04, 1.0, .84), np.float32), skin * (1 - ramp(at[..., 1], .10, .15)) * .8)
    if name in PADDLE:
        base, edge, belly = (k + (k.mean() - k) * .25 for k in np.array(PADDLE[name][1:], np.float32)); loose = sheets & (ray[..., 2] > .5); g = c.mean(-1); marks = np.clip(g / np.maximum(blur(g[..., None], loose[..., None].astype(np.float32), 30)[..., 0], .02), .45, 1.6)
        c = np.where(loose[..., None], mix(np.broadcast_to(base, c.shape), np.where(((at[..., 1] > max(PAIRED[name][1][0], .3) - .03) & (at[..., 2] < 0))[..., None], belly, edge), ramp(ray[..., 1], .1, .9)) * (marks ** np.where(ray[..., 2] > .9, .4, 1.25))[..., None], c)  # in a long ribbon the rays only just show
        if name == 'mandarin': c = np.where(loose[..., None], c * (1 - .35 * ramp(np.sin(ray[..., 1] * 26 + 1.5 * ripple(at, 120, 31)), .25, .8))[..., None], c)  # dusky bars across the rays
        c = mix(c, c.mean(-1, keepdims=True) * belly / belly.mean(), sheets * ~loose * (0 if name == 'masu' else .8 if name == 'crucian' else .9 * (1 - ramp(at[..., 2], -.03, .02)) if name == 'carp' else .55 * (1 - ramp(at[..., 2], -.03, .02))))  # the hind fin and the lower half of the tail have the colour of the belly fins
    ending, runs = np.zeros(used.shape, np.float32), np.zeros(used.shape, np.float32)
    if name != 'eel':  # the scales run out between the rays of the tail in teeth: cut off straight, the fin was stuck on a stump
        off, high_ = stump(at, skin); far = sheets & (at[..., 1] > .84) & (ray[..., 1] > .15) & (ray[..., 1] < .5); teeth = np.abs(np.modf(np.abs(high_ * 9 + .25 * ripple(at, 90, 66)))[0] - .5) * 2
        ending = skin * (at[..., 1] > .7) * (1 - ramp(off + .020 * teeth, .014, .050)); bare = c; c = mix(c, np.median(c[far], 0) * (.92 + .16 * teeth)[..., None], ending * (.10 if name == 'masu' else .45 if name == 'crucian' else 0 if name in RAWFINS else .2)) if far.any() else c; normal = mix(normal, np.array((.5, .5, 1), np.float32), ending * .9)
    if name != 'eel':  # the skin runs out over the root of the tail between its rays, in the colour the end of the body has at that height
        stub = float(np.percentile(at[..., 1][skin > 0], 99.9)); close = ramp(high_, -.30, -.02) * (1 - ramp(high_, 1.02, 1.30)) * (ray[..., 2] <= .5) * ramp(at[..., 1], stub - .05, stub - .015); tail = sheets & (close > 0) & (off < .03); t_, u_ = ray[..., 0], ray[..., 1]; foot_ = tail & (u_ < .12); last = skin & (off > .004) & (off < .035) & (at[..., 1] > .7)
        cut = np.linspace(0, 1, 17); mids = (cut[1:] + cut[:-1]) / 2
        def binned(x, y): k = np.digitize(x, cut) - 1; full = [i for i in range(16) if (k == i).sum() > 20]; return mids[full], np.array([np.median(y[k == i], 0) for i in full])
        if min(np.bincount(np.digitize(q, cut), minlength=2)[1:17].max(initial=0) for q in (t_[foot_], high_[last].clip(0, 1))) > 20:  # a catfish's own small fan has no such foot
            x, y = binned(t_[foot_], high_[foot_]); high2 = np.interp(t_, x, y); x, y = binned(high_[last].clip(0, 1), c[last]); skin2 = np.stack([np.interp(high2, x, y[:, i]) for i in range(3)], -1)
            runs = tail * (1 - ramp(-off + .007 * ripple(np.stack([t_ * 46, t_ * 0, t_ * 0], -1).astype(np.float32), 1, 67), .001, .036)) * close; c = mix(c, .88 * skin2.astype(np.float32) * (c / np.maximum(blur(c, tail[..., None].astype(np.float32), 24), .02)).clip(.6, 1.4), runs)
    if name != 'eel': root = sheets * (1 - ramp(ray[..., 1] + .06 * ripple(at, 260, 65), 0, np.where(ray[..., 2] > .5, .20, .10))) * (1 - close * (runs.max() > 0)); below = over(bare, at, shape, skin); thin = sheets * (ray[..., 2] > .5) * .15 * (1 - ramp(ray[..., 1], .3, .8)); c = mix(mix(c * (1 + .5 * thin)[..., None], below, thin), below, root)  # a fin grows out of the skin, and the pale skin shows through the ones that lie on it
    wet = np.zeros(used.shape, np.float32)
    if name == 'catfish':  # the lamp burnt out the belly, and the fins are torn red where it was held
        c = np.minimum(c, .93) * .86; red = np.clip(c[..., 0] - c[..., 1] - .07, 0, 1) * ramp(at[..., 1], .13, .18); c = c - red[..., None] * np.array((.85, 0, 0), np.float32)
        flat = np.array((.5, .5, 1), np.float32); normal = flat + (blur(normal, np.ones_like(normal), 7) - flat) * ((.30 + .20 * (1 - ramp(at[..., 1], .05, .09))) * (1 - .85 * cheeks(at[..., 1], at[..., 2], shape)))[..., None]  # no scales: what the scan has there is noise
        torn = used * (1 - ramp(np.linalg.norm((np.abs(at[..., 0]) - .046, at[..., 1] - .056, at[..., 2] + .012), axis=0), .011, .020)); c = mix(c, blur(c, used[..., None].astype(np.float32), 26), torn); normal = mix(normal, flat, torn)  # shreds at the corners of the mouth
    if name in BLADE:  # the upper jaw's bone, a blade that lies on the cheek from the lip to behind the eye: without it a trout had a doll's mouth
        end, tall = BLADE[name]; y, z = at[..., 1], at[..., 2]; low_ = float(np.interp(.06, shape[0], (shape[1] + shape[2]) / 2)) + MOUTH[name][0] + (y - .06) * MOUTH[name][1] + tall
        off = np.hypot(np.maximum(y - (end - tall), 0), z - low_) - tall * ramp(y, .01, end - tall); here = skin * ramp(y, .030, .052) * (y < end + .03)
        c = c * (1 - here * (.42 * np.exp(-((off - .0004) / .0010) ** 2) * (1 - .5 * ramp(z - low_, 0, tall)) - .06 * (off < 0)))[..., None]; normal = normal.copy(); normal[..., :2] += (slope(here * .0010 * (1 - ramp(off, -.0016, .0006)), at) * .5)[..., :2]
    if name == 'catfish':  # the fold where the soft skin of the gill cover ends, from above the breast fin forwards under the throat; make_gills.py lifts it there
        u = (at[..., 2] - np.interp(at[..., 1], shape[0], shape[1])) / np.interp(at[..., 1], shape[0], shape[2] - shape[1]) * 2 - 1; e = at[..., 1] - (.218 - .034 * (u + .25) ** 2 - .05 * np.clip(-u - .35, 0, 1) + .0022 * ripple(at, 34, 67)); here = skin * (1 - ramp(u, -.15, .6)) * (.75 + .25 * ripple(at, 40, 68)) * ramp(np.abs(about(at, shape)), .15, .5)
        c = c * (1 - here * (.27 * np.exp(-(e / .0021) ** 2) + .24 * (e > 0) * np.exp(-np.maximum(e, 0) / .007)))[..., None]; normal = normal.copy(); normal[..., :2] += (slope(here * .0011 * (1 - ramp(e, -.0014, .0014)), at) * .5)[..., :2]
    v = (at[..., 2] - np.interp(at[..., 1], shape[0], shape[1])) / np.interp(at[..., 1], shape[0], shape[2] - shape[1]); body = ramp(v, -.04, .03) * (1 - ramp(v, .98, 1.05)) * (1 - ramp(at[..., 1], .86, .9))
    grey = c.mean(-1); silver = body * (ramp(grey, .12, .36) if name in ('smelt', 'minnow', 'taimen', 'masu') else ramp(grey, .22, .6)) * (1 - spots) * SILVER[name]
    guanine = body * skin * ramp(grey, .16, .42) * (1 - spots) * min(1, SILVER[name] / .4) * ramp(v, .02, .16) * (1 - ramp(v, .58, .86))  # the mirror under the scales of the flank, none on the back and the marks: FishSkin.hlsl reads it from the blue of the mask
    fade = 1
    if name != 'eel': fade = 1 - skin * (at[..., 1] > .7) * (1 - ramp(off, SEAM, .055)); silver, guanine = silver * fade, guanine * fade  # up to the tail, whose fin has neither: a bright stump stood before it
    if name in ('masu', 'trout', 'taimen', 'lenok', 'smelt'): silver = silver * (.3 + .7 * ramp(v, .10, .36))  # a white belly: as metal it was grey as the stones below it
    film = skin * ramp(v, .52, .74) * ramp(at[..., 1], .14, .22) * (name not in ('eel', 'catfish', 'smelt')); flat_ = blur(normal, skin[..., None].astype(np.float32), 16)  # water stands over the scales of the back: a broad sheen, not one from every rim
    normal = mix(normal, flat_, film * .3)
    if name in TILED:  # scales laid anew: the crucian's scan has them on its flank only, the smelt's flank had shrunk into ribs
        line, rows, deep_, dark_, soft_ = TILED[name]; w_ = skin * ramp(v, .10, .30) * (ramp(behind(at, name, shape)[0], .008, .022) if name in ('carp', 'crucian') else ramp(at[..., 1], .218, .236)) * (1 - ramp(at[..., 1], .84, .90)); h_, far_, tone_ = finer(at, lambda q: shingled(q, shape, line, rows)); normal = normal.copy()
        if name in ('carp', 'crucian'):  # no scale stands like the next, all lie flatter towards belly and tail, and a few on the flank are mirrors that flash as the fish turns; quiet ones have no gloss of their own
            own = np.clip((tone_ - .05) / .95, 0, 1) ** 2; deep_ = deep_ * (.8 + .4 * tone_) * (1 - .55 * (1 - ramp(v, .12, .40))) * (1 - .45 * ramp(at[..., 1], .55, .80)); flash = w_ * own * ramp(v, .16, .30) * (1 - ramp(v, .72, .90)); film = film * (.25 + .75 * np.maximum(own, .3 * (tone_ > 0)))
            silver = np.maximum(silver * (1 - .35 * w_), flash * .80); guanine = np.clip(guanine * (1 - .35 * w_) + flash * .6, 0, 1)
        normal[..., :2] = .5 + (normal[..., :2] - .5) * (1 - .9 * w_)[..., None] + (slope(h_ * deep_, at)[..., :2] * .5) * w_[..., None]
        c = mix(c, blur(c, skin[..., None].astype(np.float32), soft_), (.85 * w_)[..., None]) * (1 + w_ * (dark_ * (far_ - .6) + (.07 if name in ('carp', 'crucian') else .035) * tone_) + (.22 * flash if name in ('carp', 'crucian') else 0))[..., None]  # its own marks lay across the drawn rows; the edge is a change of tone, not a line
    if name == 'mandarin': normal = mix(normal, flat_, skin * (1 - ramp(v, .18, .42)) * .85)  # its belly was a crust
    low.data.materials.clear()
    for n in (name, name + '_fins'): low.data.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))  # light shines through the fins
    low.data.polygons.foreach_set('material_index', kinds)
    if name == 'catfish': hemmed(low)
    lod = [low, copy(low, f'{name}_LOD1', 4500), copy(low, f'{name}_LOD2', 1100)]
    for o in lod: only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.delete_loose(use_verts=True, use_edges=True, use_faces=False); bpy.ops.object.mode_set(mode='OBJECT')
    if name in SCANNED:  # what is left of the scan's eye round the new one is skin
        old, new = SCANNED[name], IRIS[name][0]
        for side, (ey, ez, _) in zip((1, -1), eyes):
            from_ = np.hypot(at[..., 1] - ey, at[..., 2] - ez); here = skin * (at[..., 0] * side > 0); k = here * (from_ > new * .6) * (1 - ramp(from_, old * 1.05, old * 1.35))
            away = (here > .5) & (from_ > old * 1.3) & (from_ < old * 3); c = mix(c, blur(c, away[..., None].astype(np.float32), int(old * size)) * (c.mean(-1, keepdims=True) / np.maximum(blur(c, skin[..., None].astype(np.float32), 8).mean(-1, keepdims=True), .02)).clip(.85, 1.15), .9 * k); normal = mix(normal, np.array((.5, .5, 1), np.float32), .5 * k)  # it takes the light and dark of the skin on each side: of one colour it was a disc
    if name in ('carp', 'crucian'):  # the back fin: pale grey olive skin between clear dark rays, darker towards the rim; as scanned it was brown bark
        up_ = sheets * (ray[..., 2] <= .5) * ramp(at[..., 2], -.01, .02) * (1 - ramp(at[..., 1], .80, .84)); c = mix(c, ((.50 - .10 * ray[..., 1]) * (1 - .52 * np.clip(bone, 0, 1)) * (1 + .06 * ripple(at, 90, 14)))[..., None] * np.array((1.0, .97, .82) if name == 'carp' else (1.02, 1.0, .84), np.float32) * (.8 if name == 'carp' else 1), up_ * .92)
    if name in ('masu', 'lenok'):  # back fin, and the masu's hind fin: clear dusky skin, darker rays, a dark front; the scan's were dried blood and hair
        fin_ = sheets * (ray[..., 2] <= .5) * (1 - ramp(at[..., 1], .78, .81)) * (1 if name == 'masu' else at[..., 2] > 0); c = mix(c, (((.50 if name == 'masu' else .40) - .08 * ray[..., 1]) * (1 - .45 * np.clip(bone, 0, 1)) * (1 - .25 * np.exp(-ray[..., 0] / .06)) * (1 + .06 * ripple(at, 90, 14)))[..., None] * np.array((1.10, .96, .76) if name == 'masu' else (1.05, .97, .84), np.float32), fin_ * .92)
    flat = np.array((.5, .5, 1), np.float32); normal = normal.copy()
    if IRIS[name][0] > .01:  # the skin lies round the eyeball in a soft fold with a shadow in it: without it the ball was cut out and laid on
        for side, (ey, ez, _) in zip((1, -1), eyes):
            far = np.hypot(at[..., 1] - ey, at[..., 2] - ez) / IRIS[name][0]; here = skin * (at[..., 0] * side > 0)
            c = c * (1 - here * .50 * np.exp(-(np.maximum(far - 1.02, 0) / .055) ** 2))[..., None]; normal = mix(normal, flat, here * .5 * (1 - ramp(far, 1.1, 1.5))); normal[..., :2] += (slope(here * .0004 * np.exp(-((far - 1.14) / .08) ** 2), at) * .5)[..., :2]
    if name == 'masu': c, silver, guanine = parr(c, silver, guanine, at, skin, v, off, sheets, shape, runs)
    if name in ('minnow', 'smelt'): e, a = behind(at, name, shape); k = skin * (1 - ramp(e, -.004, .012)) * ramp(at[..., 1], .02, .04); c = mix(c, blur(c, skin[..., None].astype(np.float32), 30), k * .75); normal = mix(normal, flat, k * .6)  # their heads had dried blotches
    if name in ('carp', 'crucian', 'masu'): c, normal, silver, film = covered(c, normal, silver, film, at, skin, v, name, shape, eyes)
    if name in ('mandarin', 'lenok', 'trout'): e, a = behind(at, name, shape); c, normal = rimmed(c, normal, at, e, skin * ramp(a, 10, 26) * (1 - ramp(a, 118, 135)), .7)
    if name == 'carp':  # barbels of the lips' flesh, neither silver nor smoothed into the cheek
        soft = ray[..., 2] < -.005; c = np.where(soft[..., None], np.array((.64, .47, .32), np.float32) * (1 + .1 * ripple(at, 150, 28))[..., None], c); silver, guanine = (np.where(soft, 0, q) for q in (silver, guanine)); normal = np.where(soft[..., None], flat, normal)
        low_ = sheets * (ray[..., 2] > 0) * np.where(at[..., 1] < .36, .4, 1) * np.maximum(np.where(at[..., 1] > .80, ramp(at[..., 2], .04, -.10), at[..., 2] < 0), 0) * ramp(ray[..., 1], 0, .3); g = c.mean(-1, keepdims=True); c = mix(c, np.minimum(g * 1.35, .5) * np.array((1.50, .86, .38), np.float32), low_ * .75)  # belly, hind and lower tail fin are orange
    c = look(c, wet, normal, name, size); inside, dim = gullet(c, wet, size); gills(c, wet, size); silver *= 1 - wet; guanine *= 1 - wet
    if name == 'minnow': save('minnow_dress_d', np.where((sheets | (wet > 0))[..., None], c, paint_minnow(c.copy(), at, used & ~sheets, shape)[0].clip(0, .95)), 'JPEG')  # a courting male, rare
    if name == 'eel': normal = slime(normal, at, used & ~sheets)
    gleam(c, silver, normal, size)
    if name == 'smelt':  # its thin scales come off in the hand: here they show, there the skin is bare
        there = np.clip(.8 + .5 * ripple(at, 55, 61) + .35 * ripple(at, 170, 62), .08, 1)[..., None]; skin3 = (used & ~sheets)[..., None].astype(np.float32); normal = mix(normal, blur(normal, skin3, 9), (1 - there) * skin3); c = mix(c, blur(c, skin3, 9), (1 - there) * skin3); silver = silver * (.7 + .3 * there[..., 0])
    if not RELIEF.get(name, 1):  # bare wet skin: the picture was so even that JPEG kept only flat squares of 8, and the gleam on the back broke into steps
        pores = np.random.default_rng(5).normal(size=(size, size, 2)).astype(np.float32)
        for ax in (0, 1, 0, 1): pores = (np.roll(pores, 1, ax) + 2 * pores + np.roll(pores, -1, ax)) / 4
        normal = normal.copy(); normal[..., :2] += pores / pores.std() * (.0035 if name == 'catfish' else .009)  # more, and the gleam on the broad back broke up like sand
    rim = (name in ('smelt', 'minnow')) * sheets * (at[..., 1] > .84) * ramp(ray[..., 1], .72, .92); c = c * (1 - .28 * rim)[..., None]  # the dusky hind edge of the tail: clear as glass to the end, the fish seemed cut off
    # The fins once more with how much hides what is behind them: the skin between the rays is like wet paper, and torn at the rim.
    if name == 'eel': seam = sheets & (ray[..., 2] <= .5); c = np.where(seam[..., None], c * (1 - .5 * np.exp(-(ray[..., 1] / .14) ** 2) + .55 * ramp(ray[..., 1], .25, .8) * (1 - ramp(at[..., 1], .62, .90)))[..., None], c).clip(0, .95)  # its long fin is paler than the back and stands in a dark groove: of one colour with the skin it was not seen at all
    out_ = ray[..., 1]; thick = name in ('eel', 'catfish'); clear = np.interp(out_, (0, .12, .5, 1), (1, .98, .93, .8) if thick else (1, .86, .58, .42) if name in ('smelt', 'minnow') else (1, .90, .66, .50) if name in ('carp', 'crucian') else (1, .92, .66, .40)); clear = mix(clear, np.interp(out_, (0, 1), (1, .85)), np.clip(bone * 1.2, 0, 1)); clear = np.maximum(clear, spots * .85)
    clear = clear * (1 - ramp(out_ + .05 * ripple(at, 700, 64), .90, 1.0) * (1 - np.clip(bone * 1.3, 0, 1)) * (.4 if thick else .25 if name in ('masu', 'lenok') else .9)); clear = np.where(sheets & (ray[..., 2] > 0), clear * (.88 + .12 * np.clip(bone * 1.2, 0, 1) if name == 'smelt' else 1), 1); clear = np.maximum(np.maximum(clear, .58 * rim), runs)
    from mathutils import kdtree  # where a fin leaves the body little sky reaches: without this the ridge of the back gleamed through as a white thread, and the fins stood on the skin like paper
    step = size // 512; own_ = at[::step, ::step]; foot = np.argwhere((sheets & (out_ < .07))[::step, ::step]); tree = kdtree.KDTree(len(foot)); [tree.insert(own_[i, k], n) for n, (i, k) in enumerate(foot)]; tree.balance()
    near_ = np.full(own_.shape[:2], 1., np.float32); skin_ = np.argwhere((used & ~sheets)[::step, ::step])
    if len(foot):
        for i, k in skin_: near_[i, k] = tree.find(own_[i, k])[2]
    shade = np.repeat(np.repeat(1 - .85 * np.exp(-(near_ / (.008 if name == 'catfish' else .0055)) ** 2) * (1 - (ramp(own_[..., 1], .94, .98) if name == 'catfish' else ramp(own_[..., 1], .80, .86))), step, 0), step, 1).astype(np.float32); shade = np.where(sheets, np.maximum(np.interp(out_, (0, .16), (.35, 1)), ramp(at[..., 1], .80, .86)), blur(shade[..., None], np.ones_like(shade)[..., None], step)[..., 0])
    if name in GAPE or name in LIPS:  # the skin that turns in at the lips, and the thin end of the body between the rays of the tail, are seen edge on: they mirrored the whole sky, white
        shade = shade * (1 - (.5 if name == 'carp' else .85) * (used & ~sheets) * np.exp(-((at[..., 2] - lipline(name, shape, at[..., 1])) / (.0011 if name == 'smelt' else .0032)) ** 2) * (1 - ramp(at[..., 1], (GAPE if name in GAPE else LIPS)[name][0], (GAPE if name in GAPE else LIPS)[name][0] + .006)))
    if name == 'catfish': shade = shade * (1 - .8 * ending)
    elif name != 'eel': shade = shade + (.8 - shade) * (1 - fade)  # as light as the root of the fin behind it: darker, the end of the body stood out as a rounded rim
    if name == 'catfish':  # where its flank ends over the long fin it is torn, and slivers of skin and fin mirrored the sky as a white seam: a dark groove instead. Measured on the skin itself, `shape` reaches down into the fin
        rest_ = at[used & ~sheets]; ys_ = [y for y in np.arange(.40, .97, .01) if (np.abs(rest_[:, 1] - y) < .008).sum() > 50]; low_ = np.interp(at[..., 1], ys_, [np.percentile(rest_[np.abs(rest_[:, 1] - y) < .008, 2], 1) for y in ys_]); groove = ramp(at[..., 1], .42, .50) * (1 - ramp(at[..., 1], .92, .96)) * np.where(sheets, (at[..., 2] < -.01) * ramp(at[..., 2] - low_, -.006, .001), 1 - ramp(at[..., 2] - low_, .003, .009))
        shade = shade * (1 - .85 * groove); c = c * (1 - .35 * groove)[..., None]  # deeper and wider, the belly behind the hand was black
    shade[inside] = dim  # as wet as it is, a mouth open to the sky was a white plate
    f_ = np.concatenate([np.where(grown(sheets, 10)[..., None], c, c[sheets].mean(0)), clear[..., None]], -1).astype(np.float32); save(f'{name}_f', sum(f_[i::size // 1024, k::size // 1024] for i in range(size // 1024) for k in range(size // 1024)) / (size // 1024) ** 2)
    save(f'{name}_d', c, 'JPEG'); save(f'{name}_n', normal, 'JPEG')
    silver = np.where(sheets, np.where(ray[..., 2] <= .5, 1 - runs, .55 * ramp(ray[..., 1], .25, .9)), silver)  # on fins: how much light passes; breast and belly fins lie on the body and stand off it only at the edge
    save(f'{name}_m', np.stack([silver, shade, guanine, (.11 * ripple(at, 60, 71) + .06 * ripple(at, 240, 72)) * (name == 'catfish') * body + np.maximum(.66 + .14 * body * fade - .10 * ramp(grey, .5, .05), .97 * wet) * np.where(sheets, 1, .35 + .65 * shade) + .10 * film + (.08 * flash if name in ('carp', 'crucian') else 0) + {'catfish': .12, 'eel': .06, 'smelt': -.16, 'minnow': -.10}.get(name, 0) - .22 * sheets * (1 - runs) * (name != 'eel')], -1))
    if name in GAPE or name in LIPS: gape(lod, name, shape)
    if name == 'eel': line = (shape[0], (shape[1] + shape[2]) / 2, (shape[2] - shape[1]) / 2); [rounded(o, line) for o in lod]
    else: [thinned(o) for o in lod]
    a = rig(lod, name, p, whiskers); stretch(lod, a, name, eyes); shovel(lod, a, eyes) if name == 'catfish' else fleshy(lod, name, shape) if name == 'carp' else None; bpy.data.orphans_purge()
    if name != 'eel': [edged(o) for o in lod]  # last: what comes before counts on the order of the points
    bpy.ops.object.select_all(action='DESELECT'); a.select_set(True)
    for o in lod: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False)
    print('FISH', name, [sum(len(f.vertices) - 2 for f in o.data.polygons) for o in lod], np.ptp(coords(low), 0).round(3))
    if os.environ.get('KEEP'): bpy.ops.wm.save_as_mainfile(filepath=f"{os.environ['KEEP']}/{name}.blend")
