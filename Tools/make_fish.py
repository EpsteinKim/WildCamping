"""Blender: game fish from photogrammetry scans (sources in CREDITS.md). Head towards -Y, back +Z, one metre long.
blender --factory-startup -b -P Tools/make_fish.py -- <folder with the .glb scans> Assets/Art/Fish [trout minnow char catfish masu lenok mandarin carp crucian smelt taimen]"""
import bpy, sys, os, math
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
src, out = (os.path.abspath(p) for p in args[:2])
FISH = {'trout': ('126ba459', 4096), 'minnow': ('44f5bb54', 2048), 'char': ('92713058', 2048), 'catfish': ('c7b7b06d', 2048),
        'masu': ('f1400a8f', 2048), 'lenok': ('4f108304', 2048), 'mandarin': ('448a3538', 2048), 'carp': ('744c5a1c', 2048), 'crucian': ('ccd31440', 2048), 'smelt': ('1e5430e9', 1024), 'taimen': ('126ba459', 2048)}
# Height and width against the scan, where a relative of the fish had to stand in for it.
SLIM = {'mandarin': .8, 'taimen': .84}
BONES = 9
# Pupils at +x and -x as (from the snout, height, radius): they cloud over after death.
EYES = {'trout': ((.0716, .0251, .0082), (.0696, .0267, .0082)), 'char': ((.063, .0438, .0118), (.066, .0396, .0118)), 'minnow': ((.078, .0211, .0108), (.078, .0222, .0108)), 'catfish': ((.085, .048, .0058), (.0796, .050, .0058)),
        'masu': ((.0765, .0375, .012), (.070, .0375, .0105)), 'lenok': ((.0735, .015, .0125), (.076, .015, .0125)), 'mandarin': ((.103, .0275, .014), (.100, .0275, .013)), 'carp': ((.094, .036, .006), (.086, .036, .006)),
        'crucian': ((.0865, .015, .013), (.0975, .010, .014)), 'smelt': ((.089, .0225, .0125), (.0875, .0225, .0125)), 'taimen': ((.0716, .0251, .0082), (.0696, .0267, .0082))}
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
    o = parts[0]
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
    return o

def outline(p):
    """Lower and upper edge of the body without fins, where it is at least a fifth of its width thick."""
    cs = np.linspace(.01, .99, 60); lo, hi, wide = [], [], []
    for c in cs:
        k = np.abs(p[:, 1] - c) < .012; w = np.abs(p[k, 0]); t = np.percentile(w, 98); b = p[k, 2][w > t * .3]
        lo.append(np.percentile(b, 1)); hi.append(np.percentile(b, 99)); wide.append(t)
    f = lambda y: np.convolve(np.pad(y, 2, 'edge'), np.ones(5) / 5, 'valid')
    return cs, f(lo), f(hi), f(wide)

def copy(o, name, faces):
    c = o.copy(); c.data = o.data.copy(); c.name = c.data.name = name; scene.collection.objects.link(c); only(c)
    m = c.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, faces / sum(len(x.vertices) - 2 for x in c.data.polygons)); bpy.ops.object.modifier_apply(modifier='d')
    bpy.ops.object.shade_smooth()
    return c

# --- the catfish: scanned with its mouth wide open, and with barbels too thin to survive the reduction

# Tip, and where it grows from the skin, for the side at +x.
BARBELS = {'whisker': ((.112, .157, .006), (.052, .068, .048)), 'chin': ((.050, .030, -.054), (.031, .045, -.016))}
HINGE, SHUT = np.array((.092, .016)), math.radians(22)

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
            line.append(line[-1] + way * .009); thick.append(thick[-1]); print('BARBEL', kind, letter, len(line), line[0].round(3), line[-1].round(3), np.round(thick, 4)[::4])
            found[f'{kind}_{letter}'] = (np.array(line)[::-1], np.array(thick)[::-1])
    return found

def shave(o, found):
    """Takes the scan's barbels off and closes the skin."""
    import bmesh
    p = coords(o); gone = np.zeros(len(p), bool)
    for line, thick in found.values():
        for c, t in zip(line[2:], thick[2:]): gone |= ((p - c) ** 2).sum(1) < (t * 1.5 + .0022) ** 2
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
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in V], [], F); part = bpy.data.objects.new(name, me); scene.collection.objects.link(part)
        n = 3 if name[0] == 'w' else 2; base = 'head' if name[0] == 'w' else 'jaw'
        for i in range(len(q)):
            s = i / (len(q) - 1) * n + .5; k = int(min(s, n)); f = min(s - k, 1) if k < n else 0; f = f * f * (3 - 2 * f); ring = list(range(i * sides, (i + 1) * sides))
            for bone, w in (((base if k == 0 else f'{name}_{k}'), 1 - f), (f'{name}_{k + 1}', f)):
                if w > 0: (part.vertex_groups.get(bone) or part.vertex_groups.new(name=bone)).add(ring, w, 'REPLACE')
        only(o); part.select_set(True); bpy.ops.object.join()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.shade_smooth()

def lower(p):
    """How far each point belongs to the lower jaw."""
    y, z = p[:, 1], p[:, 2]; lip = .024 + (.06 - np.minimum(y, .06)) * .1
    return (1 - ramp(y, .058, .105)) * (1 - ramp(z, lip - .003, lip + .003 + ramp(y, .052, .075) * .014))

def shut(p, w):
    q = p.copy(); a = -SHUT * w; y, z = p[:, 1] - HINGE[0], p[:, 2] - HINGE[1]
    q[:, 1], q[:, 2] = HINGE[0] + y * np.cos(a) - z * np.sin(a), HINGE[1] + y * np.sin(a) + z * np.cos(a); return q

def put(o, p): o.data.vertices.foreach_set('co', p.astype(np.float32).ravel()); o.data.update()

def catfish(high):
    """Reduced mesh with its own barbels; on both meshes the mouth is closed but for a finger's breadth and lies at height 0."""
    found = barbels(high); cut = high.copy(); cut.data = high.data.copy(); scene.collection.objects.link(cut); shave(cut, found)
    low = copy(cut, 'catfish_LOD0', 13200); bpy.data.objects.remove(cut)
    g = low.vertex_groups.new(name='jaw'); w = lower(coords(low))
    for i in np.flatnonzero(w > .004): g.add([int(i)], float(w[i]), 'REPLACE')
    whisker(low, found); p = coords(low); n = len(w)
    thin = np.zeros(len(p), bool); thin[n:] = True; chin = np.zeros(len(p)); chin[:n] = w
    chins = [x.index for x in low.vertex_groups if x.name.startswith('chin') or x.name == 'jaw']
    for v in low.data.vertices[n:]: chin[v.index] = sum(x.weight for x in v.groups if x.group in chins)
    ph = coords(high); wh = lower(ph)
    for name, (line, thick) in found.items():  # the scan's barbels move with their roots, or they would not lie on the new ones
        for c, t in zip(line[1:], thick[1:]): wh[((ph - c) ** 2).sum(1) < (t * 1.5 + .002) ** 2] = name[0] == 'c'
    ph, p = shut(ph, wh), shut(p, chin); lift = np.array((0, ph[:, 1].min(), np.median(ph[ph[:, 1] < ph[:, 1].min() + .004, 2])))
    put(high, ph - lift); put(low, p - lift); print('MOUTH AT', lift)
    return low, {k: shut(line, np.full(len(line), float(k[0] == 'c'))) - lift for k, (line, _) in found.items()}, lift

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

def where(low, size):
    """Object position of every texel."""
    i = image('where', size); t = target(low, i); n = t.nodes
    g, e = n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeEmission'); t.links.new(g.outputs['Position'], e.inputs['Color']); t.links.new(e.outputs[0], next(x for x in n if x.type == 'OUTPUT_MATERIAL').inputs[0])
    only(low); bpy.ops.object.bake(type='EMIT', use_selected_to_active=False, margin=12)
    return read(i)

def save(name, a, kind='PNG'):
    h, w = a.shape[:2]; j = bpy.data.images.new('o', w, h, alpha=kind == 'PNG'); o = np.ones((h, w, 4), np.float32); o[..., :a.shape[2]] = np.clip(a, 0, 1)
    j.colorspace_settings.name = 'Non-Color' if name[-2:] != '_d' else 'sRGB'
    j.pixels.foreach_set(o.ravel()); j.file_format = kind; j.filepath_raw = f'{out}/{name}.' + ('png' if kind == 'PNG' else 'jpg'); j.save(quality=93) if kind == 'JPEG' else j.save()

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
            c = np.cumsum(np.pad(x, [(r + 1, r) if k == ax else (0, 0) for k in range(x.ndim)]), ax, dtype=np.float64)
            x = (np.take(c, range(2 * r + 1, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), ax))
        return x
    return (box(a * mask) / np.maximum(box(mask.astype(np.float64)), 1e-6)).astype(np.float32)

def paint_trout(c, p, used, shape):
    """A rainbow trout's colours on the scan of its Japanese cousin, whose scales, fin rays and head stay."""
    cs, lo, hi, wide = shape; y = p[..., 1]; l, h = np.interp(y, cs, lo), np.interp(y, cs, hi); v = (p[..., 2] - l) / (h - l)
    grey = c.mean(-1); detail = np.clip(grey / np.maximum(blur(grey, used, 60), .02), .45, 1.9)
    n = ripple(p, 60, 1); fine = ripple(p, 380, 2)
    fin = np.maximum(ramp(v, 1.02, 1.1), ramp(-v, .1, .2)); fin = np.maximum(fin, ramp(y, .865, .9))
    up = v + n * .035
    belly, flank, shoulder, back = (np.array(x, np.float32) for x in ((.80, .79, .74), (.60, .62, .58), (.36, .39, .28), (.15, .175, .09)))
    b = mix(belly[None, None], flank, ramp(up, .12, .42)); b = mix(b, shoulder, ramp(up, .56, .78)); b = mix(b, back, ramp(up, .74, .98))
    b = b * (detail ** 1.15)[..., None]
    pink = np.exp(-((v - .53 + n * .02) / .115) ** 2) * ramp(y, .05, .12) * (1 - ramp(y, .84, .9)) * (.72 + .2 * fine * .5 + .15 * n)
    b = mix(b, np.array((.74, .27, .29), np.float32) * (detail ** .9)[..., None], np.clip(pink, 0, 1) * .72)
    # The head keeps the scan: eye, jaw and gill plates are right as they are.
    head = 1 - ramp(y, .15, .215); tint = np.array((1, 1, .9), np.float32)
    b = mix(b, mix(c * tint, b, .3), head)
    ray = c * np.array((1.1, 1.02, .8), np.float32); b = mix(b, ray, fin)
    # Spots: dense on the back, the dorsal and tail fins, thin out below the lateral line.
    s = dots(p, used, v, fine, 5, .4, lambda q, vq: ramp(vq, .4, .85) * (.35 if q[1] < .19 else 1) * (np.hypot(q[1] - .0706, q[2] - .026) >= .021),
             lambda vq: .0105 if vq < 1.05 else .012, lambda q, vq, u: u(.0022, .0044) * (1.15 if vq > 1.02 or q[1] > .87 else .7 if q[1] < .16 else 1))
    return mix(b, np.array((.025, .03, .022), np.float32) * np.clip(detail, .7, 1.4)[..., None], s), s

def dots(p, used, v, rough, seed, low, chance, gap, radius, many=26000, edge=.4):
    """Dark spots over the skin, none nearer to another than its `gap` allows."""
    y = p[..., 1]; r = np.random.default_rng(seed); ok = np.argwhere(used & (v > low)); pick = ok[r.integers(len(ok), size=many)]; at = p[pick[:, 0], pick[:, 1]]; va = v[pick[:, 0], pick[:, 1]]
    flat = np.flatnonzero(used); order = flat[np.argsort(y.ravel()[flat])]; ys = y.ravel()[order]; pts = p.reshape(-1, 3)[order]; dark = np.zeros(len(order), np.float32); done = np.zeros((0, 3))
    wob = rough.ravel()[order]
    for q, vq in zip(at, va):
        if r.random() > chance(q, vq) or q[1] < .05: continue
        g = gap(vq)
        if len(done) and (np.abs(done - q).max(1) < g * 1.5).any() and (((done - q) ** 2).sum(1) < (g * r.uniform(.8, 1.5)) ** 2).any(): continue
        done = np.vstack([done, q]); rad = radius(q, vq, r.uniform)
        i, j = np.searchsorted(ys, (q[1] - rad * 1.7, q[1] + rad * 1.7)); d = np.sqrt(((pts[i:j] - q) ** 2 * (1, .8, 1)).sum(1)) / rad + wob[i:j] * edge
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
    b, v, n, detail, fin = ground(c, p, used, shape, ((.74, .68, .56), (.50, .42, .28), (.27, .235, .135), (.13, .12, .07)), ((.1, .4), (.5, .8), (.78, 1)), 14)
    y = p[..., 1]; fine = ripple(p, 380, 2); bars = np.clip(ripple(p * np.array((.2, 1, .25), np.float32), 75, 8), 0, 1) * np.exp(-((v - .45) / .22) ** 2) * ramp(y, .2, .3) * (1 - ramp(y, .8, .88))
    b = mix(b, np.array((.42, .17, .15), np.float32) * detail[..., None], bars * .5)
    head = 1 - ramp(y, .16, .22); b = mix(b, c * np.array((.92, .84, .68), np.float32), head * .85); b = mix(b, c * np.array((.92, .62, .5), np.float32), fin)
    s = dots(p, used, v, fine, 9, .36, lambda q, vq: ramp(vq, .36, .7) * (.3 if q[1] < .2 else 1) * (np.hypot(q[1] - .075, q[2] - .015) >= .03) * (vq < 1.5), lambda vq: .02, lambda q, vq, u: u(.0042, .0068) * (.6 if q[1] < .2 else 1), edge=.2)
    return mix(b, np.array((.035, .03, .022), np.float32) * detail[..., None], s), s

def paint_taimen(c, p, used, shape):
    """Long and grey, almost without pattern: small dark specks, sparse below, and rust on the tail and the fins under it."""
    b, v, n, detail, fin = ground(c, p, used, shape, ((.78, .75, .68), (.50, .49, .43), (.27, .28, .235), (.12, .13, .105)), ((.12, .42), (.5, .8), (.78, 1)), 30)
    y = p[..., 1]; fine = ripple(p, 600, 2); head = 1 - ramp(y, .14, .22); b = mix(b, c * np.array((.72, .7, .6), np.float32), head * .75)
    b = mix(b, c * .9, fin); rust = np.maximum(ramp(y, .82, .95), fin * (v < 0) * ramp(y, .5, .6)); b = mix(b, np.array((.42, .16, .10), np.float32) * detail[..., None], rust * .62)
    s = dots(p, used, v, fine, 11, .3, lambda q, vq: ramp(vq, .3, .95) * .8 * (np.hypot(q[1] - .0706, q[2] - .022) >= .02) * (vq < 1.15), lambda vq: .021, lambda q, vq, u: u(.0018, .0034), many=14000, edge=.5)
    return mix(b, np.array((.03, .03, .025), np.float32), s), s

def paint_mandarin(c, p, used, shape):
    """Golden brown with the dark blotches of a leopard, and rows of specks on the fins."""
    b, v, n, detail, fin = ground(c, p, used, shape, ((.74, .69, .55), (.52, .42, .235), (.36, .275, .135), (.18, .135, .065)), ((.08, .3), (.45, .75), (.8, 1.02)), 16)
    y = p[..., 1]; fine = ripple(p, 150, 2); head = 1 - ramp(y, .24, .33)
    b = mix(b, np.clip(c * np.array((2.5, 2.15, 1.6), np.float32), 0, .7), head * .5); ray = np.clip(c * np.array((2.3, 2.05, 1.3), np.float32), 0, .6) * .6 + np.array((.14, .11, .045), np.float32); b = mix(b, ray, fin)
    s = dots(p, used, v, fine, 13, .1, lambda q, vq: ramp(vq, .1, .4) * (vq < 1.03) * (q[1] < .88) * (np.hypot(q[1] - .1015, q[2] - .022) >= .03), lambda vq: .026, lambda q, vq, u: u(.008, .0165) * (.7 if q[1] < .25 else 1), many=9000, edge=.55)
    hole = dots(p, used, v, fine, 14, .2, lambda q, vq: .5 * (vq < 1) * (.25 < q[1] < .85), lambda vq: .03, lambda q, vq, u: u(.003, .0055), many=5000); s = s * (1 - .65 * hole)  # some blotches are rings
    specks = dots(p, used, np.where(fin > .5, 1., 0.), fine, 15, .5, lambda q, vq: 1, lambda vq: .0115, lambda q, vq, u: u(.0028, .0046), many=12000) * fin; s = np.maximum(s, specks * .85)
    return mix(b, np.array((.075, .048, .026), np.float32) * detail[..., None], s * .93), s

PAINT = {'trout': paint_trout, 'lenok': paint_lenok, 'taimen': paint_taimen, 'mandarin': paint_mandarin}
# Light and colour of the photographs against life: lamps burnt out bellies, and a fish out of water turns yellow.
TINT = {'carp': (.80, .80, .72), 'crucian': (.84, .85, .76), 'smelt': (.86, .88, .86), 'masu': (.90, .90, .86)}
SILVER = {'trout': .5, 'minnow': .55, 'char': .15, 'catfish': 0, 'masu': .42, 'lenok': .22, 'mandarin': .06, 'carp': .2, 'crucian': .3, 'smelt': .62, 'taimen': .4}

def rig(lods, name, p, whiskers={}):
    """Skull, jaw and a chain of BONES bones back to the tail."""
    a = bpy.data.objects.new(name, bpy.data.armatures.new(name)); scene.collection.objects.link(a); only(a); bpy.ops.object.mode_set(mode='EDIT')
    cs, lo, hi, _ = outline(p); mid = lambda s: float(np.interp(s, cs, (lo + hi) / 2)); e = a.data.edit_bones
    start, end = .2, .93; cuts = np.linspace(start, end, BONES + 1)
    def bone(n, f, t, parent): b = e.new(n); b.head, b.tail, b.parent = f, t, parent; b.roll = 0; return b
    skull = bone('head', (0, start, mid(start)), (0, .04, mid(.06)), None)
    hinge = (0, .105, mid(.1) - .012); bone('jaw', hinge, (0, .02, mid(.04) - .02), skull)
    last = skull
    for k in range(BONES): last = bone(f'spine_{k + 1}' if k < BONES - 2 else f'tail_{k - BONES + 3}', (0, cuts[k], mid(cuts[k])), (0, cuts[k + 1], mid(cuts[k + 1])), last)
    for w, line in whiskers.items():
        n = 3 if w[0] == 'w' else 2; parent = skull if w[0] == 'w' else e['jaw']; at = [line[int(round(k * (len(line) - 1) / n))] for k in range(n + 1)]
        for k in range(n): parent = bone(f'{w}_{k + 1}', at[k], at[k + 1], parent)
    names = ['head'] + [b.name for b in e if b.name[:5] in ('spine', 'tail_')]
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in lods:
        v = coords(o); s = np.clip((v[:, 1] - start) / (end - start) * BONES + .5, 0, BONES - 1e-4); k = s.astype(int); t = s - k; t = t * t * (3 - 2 * t)
        own = {g.index for g in o.vertex_groups}  # set before the reduction, as on the catfish
        taken = np.array([min(1, sum(g.weight for g in x.groups if g.group in own)) for x in o.data.vertices]) if own else np.zeros(len(v))
        # The jaw: in front of the hinge and below the mouth.
        gape = mid(.06) + MOUTH[name][0] + (v[:, 1] - .06) * MOUTH[name][1]; j = taken if own else (1 - ramp(v[:, 1], .075, .115)) * (1 - ramp(v[:, 2], gape - .003, gape + .003))
        groups = {n: o.vertex_groups.get(n) or o.vertex_groups.new(name=n) for n in names + ['jaw']}
        for i in range(len(v)):
            if own and j[i] > .996: continue
            if j[i] > 0 and not own: groups['jaw'].add([i], float(j[i]), 'REPLACE')
            groups[names[k[i]]].add([i], float((1 - t[i]) * (1 - j[i])), 'REPLACE')
            if t[i] > 0 and k[i] < BONES: groups[names[k[i] + 1]].add([i], float(t[i] * (1 - j[i])), 'REPLACE')
        o.parent = a; m = o.modifiers.new('rig', 'ARMATURE'); m.object = a
    return a

# Height of the mouth against the middle of the head, and how steeply it runs back.
MOUTH = {'trout': (-.008, -.25), 'minnow': (-.02, .1), 'char': (-.018, -.1), 'catfish': (0, 0),
         'masu': (-.036, -.5), 'lenok': (-.022, -.28), 'mandarin': (-.034, -.6), 'carp': (-.0235, -.2), 'crucian': (-.022, -.1), 'smelt': (-.027, -.5), 'taimen': (-.008, -.25)}

scene.render.engine = 'CYCLES'; scene.cycles.samples = 1; scene.cycles.use_denoising = False
for name in args[2:] or FISH:
    scan, size = FISH[name]; high = load(scan); whiskers = {}; eyes = EYES[name]
    if name in SLIM: k = SLIM[name]; put(high, coords(high) * (k, 1, k)); eyes = [(y, z * k, rad) for y, z, rad in eyes]
    if name == 'catfish': low, whiskers, lift = catfish(high); eyes = [(y - lift[1], z - lift[2], r) for y, z, r in eyes]
    p = coords(high); shape = outline(p)
    high.data.polygons.foreach_set('use_smooth', [True] * len(high.data.polygons))
    if name != 'catfish': low = copy(high, f'{name}_LOD0', 14000)
    only(low)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(75), island_margin=.003, area_weight=.3); bpy.ops.object.mode_set(mode='OBJECT')
    for m in high.data.materials:  # colour without light
        t = m.node_tree; i = next((x for x in t.nodes if x.type == 'TEX_IMAGE'), None); e = t.nodes.new('ShaderNodeEmission')
        if i: t.links.new(i.outputs[0], e.inputs[0])
        t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0])
    colour = bake('EMIT', low, high, image('colour', size, True)); used = colour[..., 3] > .5; c = colour[..., :3]
    # Rays that missed a thin fin edge leave black: grow the colour next to them.
    hit = c.max(-1) > (.016 if name in ('masu', 'lenok', 'smelt', 'taimen') else .004)  # these scans end in black shreds
    for r in (6, 24, 80):
        near = blur(c, hit[..., None], r); grown = near.max(-1) > .004; fill = ~hit & grown; c = np.where(fill[..., None], near, c); hit |= fill
    normal = bake('NORMAL', low, high, image('normal', size))[..., :3]
    normal = np.where(normal[..., 2:] > .56, normal, np.array((.5, .5, 1), np.float32))  # missed, or read off the other side of a thin fin
    at = where(low, size)[..., :3]
    spots = np.zeros(used.shape, np.float32)
    if name in PAINT: c, spots = PAINT[name](c, at, used, shape)
    if name == 'crucian': c = c * (1 - .5 * ramp(at[..., 1], .66, .83) * (1 - ramp(at[..., 1], .8, .86)))[..., None]  # the photographs stop short of the tail
    if name in TINT: c = np.minimum(c, .95) * np.array(TINT[name], np.float32)
    wet = np.zeros(used.shape, np.float32)
    for side, (y, z, rad) in zip((1, -1), eyes):
        d = np.hypot(at[..., 1] - y, at[..., 2] - z) / rad; near = at[..., 0] * side > 0
        c = mix(c, c * .1, near * (1 - ramp(d, .85, 1.05))); wet = np.maximum(wet, near * (1 - ramp(d, 1.8, 2.3)))
    if name == 'catfish':  # the lamp burnt out the belly, and the fins are torn red where it was held
        c = np.minimum(c, .93) * .86; red = np.clip(c[..., 0] - c[..., 1] - .07, 0, 1) * ramp(at[..., 1], .13, .18); c = c - red[..., None] * np.array((.85, 0, 0), np.float32)
        flat = np.array((.5, .5, 1), np.float32); normal = flat + (blur(normal, np.ones_like(normal), 2) - flat) * (.45 + .4 * (1 - ramp(at[..., 1], .16, .22)))[..., None]  # no scales: what the scan has there is noise
    v = (at[..., 2] - np.interp(at[..., 1], shape[0], shape[1])) / np.interp(at[..., 1], shape[0], shape[2] - shape[1]); body = ramp(v, -.04, .03) * (1 - ramp(v, .98, 1.05)) * (1 - ramp(at[..., 1], .86, .9))
    grey = c.mean(-1); silver = body * ramp(grey, .22, .6) * (1 - spots) * SILVER[name]
    lod = [low, copy(low, f'{name}_LOD1', 4500), copy(low, f'{name}_LOD2', 1100)]
    for o in lod:  # the fins get their own material, because light shines through them
        o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name)); o.data.materials.append(bpy.data.materials.get(name + '_fins') or bpy.data.materials.new(name + '_fins'))
        mid = np.empty(len(o.data.polygons) * 3, np.float32); o.data.polygons.foreach_get('center', mid); w, s, h = mid.reshape(-1, 3).T; lo, hi, wide = (np.interp(s, shape[0], x) for x in shape[1:])
        tall = (h - lo) / (hi - lo); fin = (tall > 1.04) | (tall < -.06) | (s > .9) | (np.abs(w) > wide * 1.25); o.data.polygons.foreach_set('material_index', fin.astype(np.int32))
    save(f'{name}_d', c, 'JPEG'); save(f'{name}_n', normal, 'JPEG')
    save(f'{name}_m', np.stack([silver, np.ones_like(grey), np.zeros_like(grey), .66 + .14 * body - .10 * ramp(grey, .5, .05) + .16 * wet + (.12 if name == 'catfish' else 0)], -1))
    a = rig(lod, name, p, whiskers); bpy.data.objects.remove(high)
    bpy.ops.object.select_all(action='DESELECT'); a.select_set(True)
    for o in lod: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False)
    print('FISH', name, [sum(len(f.vertices) - 2 for f in o.data.polygons) for o in lod], np.ptp(coords(low), 0).round(3))
    if os.environ.get('KEEP'): bpy.ops.wm.save_as_mainfile(filepath=f"{os.environ['KEEP']}/{name}.blend")
