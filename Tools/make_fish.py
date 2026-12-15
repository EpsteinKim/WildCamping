"""Blender: game fish from photogrammetry scans (sources in CREDITS.md). Head towards -Y, back +Z, one metre long.
blender --factory-startup -b -P Tools/make_fish.py -- <folder with the .glb scans> Assets/Art/Fish [trout minnow char]"""
import bpy, sys, os, math
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
src, out = (os.path.abspath(p) for p in args[:2])
FISH = {'trout': ('126ba459', 4096), 'minnow': ('44f5bb54', 2048), 'char': ('92713058', 2048)}
BONES = 9
# Pupils at +x and -x as (from the snout, height, radius): they cloud over after death.
EYES = {'trout': ((.0716, .0251, .0082), (.0696, .0267, .0082)), 'char': ((.063, .0438, .0118), (.066, .0396, .0118)), 'minnow': ((.078, .0211, .0108), (.078, .0222, .0108))}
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
    r = np.random.default_rng(5); ok = np.argwhere(used & (v > .4)); pick = ok[r.integers(len(ok), size=26000)]; at = p[pick[:, 0], pick[:, 1]]; va = v[pick[:, 0], pick[:, 1]]
    flat = np.flatnonzero(used); order = flat[np.argsort(y.ravel()[flat])]; ys = y.ravel()[order]; pts = p.reshape(-1, 3)[order]; dark = np.zeros(len(order), np.float32); done = np.zeros((0, 3))
    wob = fine.ravel()[order]
    for q, vq in zip(at, va):
        if r.random() > ramp(vq, .4, .85) * (.35 if q[1] < .19 else 1) or q[1] < .05 or np.hypot(q[1] - .0706, q[2] - .026) < .021: continue
        gap = .0105 if vq < 1.05 else .012
        if len(done) and (np.abs(done - q).max(1) < gap).any() and (((done - q) ** 2).sum(1) < (gap * r.uniform(.8, 1.5)) ** 2).any(): continue
        done = np.vstack([done, q]); rad = r.uniform(.0022, .0044) * (1.15 if vq > 1.02 or q[1] > .87 else .7 if q[1] < .16 else 1)
        i, j = np.searchsorted(ys, (q[1] - rad * 1.7, q[1] + rad * 1.7)); d = np.sqrt(((pts[i:j] - q) ** 2 * (1, .8, 1)).sum(1)) / rad + wob[i:j] * .4
        dark[i:j] = np.maximum(dark[i:j], (1 - ramp(d, .62, 1.12)) * r.uniform(.75, .97))
    s = np.zeros(y.size, np.float32); s[order] = dark; s = s.reshape(y.shape); print('SPOTS', len(done))
    return mix(b, np.array((.025, .03, .022), np.float32) * np.clip(detail, .7, 1.4)[..., None], s), s

def rig(lods, name, p):
    """Skull, jaw and a chain of BONES bones back to the tail."""
    a = bpy.data.objects.new(name, bpy.data.armatures.new(name)); scene.collection.objects.link(a); only(a); bpy.ops.object.mode_set(mode='EDIT')
    cs, lo, hi, _ = outline(p); mid = lambda s: float(np.interp(s, cs, (lo + hi) / 2)); e = a.data.edit_bones
    start, end = .2, .93; cuts = np.linspace(start, end, BONES + 1)
    def bone(n, f, t, parent): b = e.new(n); b.head, b.tail, b.parent = f, t, parent; b.roll = 0; return b
    skull = bone('head', (0, start, mid(start)), (0, .04, mid(.06)), None)
    hinge = (0, .105, mid(.1) - .012); bone('jaw', hinge, (0, .02, mid(.04) - .02), skull)
    last = skull
    for k in range(BONES): last = bone(f'spine_{k + 1}' if k < BONES - 2 else f'tail_{k - BONES + 3}', (0, cuts[k], mid(cuts[k])), (0, cuts[k + 1], mid(cuts[k + 1])), last)
    names = ['head'] + [b.name for b in e if b.name[:5] in ('spine', 'tail_')]
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in lods:
        v = coords(o); s = np.clip((v[:, 1] - start) / (end - start) * BONES + .5, 0, BONES - 1e-4); k = s.astype(int); t = s - k; t = t * t * (3 - 2 * t)
        # The jaw: in front of the hinge and below the mouth.
        gape = mid(.06) + MOUTH[name][0] + (v[:, 1] - .06) * MOUTH[name][1]; j = (1 - ramp(v[:, 1], .075, .115)) * (1 - ramp(v[:, 2], gape - .003, gape + .003))
        groups = {n: o.vertex_groups.new(name=n) for n in names + ['jaw']}
        for i in range(len(v)):
            if j[i] > 0: groups['jaw'].add([i], float(j[i]), 'REPLACE')
            groups[names[k[i]]].add([i], float((1 - t[i]) * (1 - j[i])), 'REPLACE')
            if t[i] > 0 and k[i] < BONES: groups[names[k[i] + 1]].add([i], float(t[i] * (1 - j[i])), 'REPLACE')
        o.parent = a; m = o.modifiers.new('rig', 'ARMATURE'); m.object = a
    return a

# Height of the mouth against the middle of the head, and how steeply it runs back.
MOUTH = {'trout': (-.008, -.25), 'minnow': (-.02, .1), 'char': (-.018, -.1)}

scene.render.engine = 'CYCLES'; scene.cycles.samples = 1; scene.cycles.use_denoising = False
for name in args[2:] or FISH:
    scan, size = FISH[name]; high = load(scan); p = coords(high); shape = outline(p)
    high.data.polygons.foreach_set('use_smooth', [True] * len(high.data.polygons))
    low = copy(high, f'{name}_LOD0', 14000)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(75), island_margin=.003, area_weight=.3); bpy.ops.object.mode_set(mode='OBJECT')
    for m in high.data.materials:  # colour without light
        t = m.node_tree; i = next((x for x in t.nodes if x.type == 'TEX_IMAGE'), None); e = t.nodes.new('ShaderNodeEmission')
        if i: t.links.new(i.outputs[0], e.inputs[0])
        t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0])
    colour = bake('EMIT', low, high, image('colour', size, True)); used = colour[..., 3] > .5; c = colour[..., :3]
    # Rays that missed a thin fin edge leave black: grow the colour next to them.
    hit = c.max(-1) > .004
    for r in (6, 24, 80):
        near = blur(c, hit[..., None], r); grown = near.max(-1) > .004; fill = ~hit & grown; c = np.where(fill[..., None], near, c); hit |= fill
    normal = bake('NORMAL', low, high, image('normal', size))[..., :3]
    normal = np.where(normal.max(-1, keepdims=True) > .1, normal, np.array((.5, .5, 1), np.float32))
    at = where(low, size)[..., :3]
    spots = np.zeros(used.shape, np.float32)
    if name == 'trout': c, spots = paint_trout(c, at, used, shape)
    wet = np.zeros(used.shape, np.float32)
    for side, (y, z, rad) in zip((1, -1), EYES[name]):
        d = np.hypot(at[..., 1] - y, at[..., 2] - z) / rad; near = at[..., 0] * side > 0
        c = mix(c, c * .1, near * (1 - ramp(d, .85, 1.05))); wet = np.maximum(wet, near * (1 - ramp(d, 1.8, 2.3)))
    v = (at[..., 2] - np.interp(at[..., 1], shape[0], shape[1])) / np.interp(at[..., 1], shape[0], shape[2] - shape[1]); body = ramp(v, -.04, .03) * (1 - ramp(v, .98, 1.05)) * (1 - ramp(at[..., 1], .86, .9))
    grey = c.mean(-1); silver = body * ramp(grey, .22, .6) * (1 - spots) * {'trout': .5, 'minnow': .55, 'char': .15}[name]
    lod = [low, copy(low, f'{name}_LOD1', 4500), copy(low, f'{name}_LOD2', 1100)]
    for o in lod:  # the fins get their own material, because light shines through them
        o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name)); o.data.materials.append(bpy.data.materials.get(name + '_fins') or bpy.data.materials.new(name + '_fins'))
        mid = np.empty(len(o.data.polygons) * 3, np.float32); o.data.polygons.foreach_get('center', mid); w, s, h = mid.reshape(-1, 3).T; lo, hi, wide = (np.interp(s, shape[0], x) for x in shape[1:])
        tall = (h - lo) / (hi - lo); fin = (tall > 1.04) | (tall < -.06) | (s > .9) | (np.abs(w) > wide * 1.25); o.data.polygons.foreach_set('material_index', fin.astype(np.int32))
    save(f'{name}_d', c, 'JPEG'); save(f'{name}_n', normal, 'JPEG')
    save(f'{name}_m', np.stack([silver, np.ones_like(grey), np.zeros_like(grey), .66 + .14 * body - .10 * ramp(grey, .5, .05) + .16 * wet], -1))
    a = rig(lod, name, p); bpy.data.objects.remove(high)
    bpy.ops.object.select_all(action='DESELECT'); a.select_set(True)
    for o in lod: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False)
    print('FISH', name, [sum(len(f.vertices) - 2 for f in o.data.polygons) for o in lod], np.ptp(coords(low), 0).round(3))
    if os.environ.get('KEEP'): bpy.ops.wm.save_as_mainfile(filepath=f"{os.environ['KEEP']}/{name}.blend")
