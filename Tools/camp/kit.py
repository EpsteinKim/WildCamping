"""What the camp's makers share: pictures that repeat, meshes, models at three distances, baking, and a look at them under a sky.
Blender's own axes here: z up, y along a log. FBX turns them so that Unity has y up and z along, as Tools/make_camp.py always did."""
import bpy, bmesh, os, math
import numpy as np
from mathutils import Matrix, Vector, noise as perlin

TAU = 2 * math.pi
scene = bpy.context.scene
out = None  # Assets/Art/Camp, set by the maker

def clean():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)

# ---------------------------------------------------------------- pictures: rows run up, all noise repeats at the edges
def blur(a, *r):
    for ax, k in enumerate(r):
        if k: a = np.real(np.fft.ifft(np.fft.fft(a, axis=ax) * np.exp(-2 * (math.pi * k * np.fft.fftfreq(a.shape[ax])) ** 2).reshape([-1 if i == ax else 1 for i in range(a.ndim)]), axis=ax))
    return a
def noise(rng, shape, *r): a = blur(rng.standard_normal(shape), *r); return a / a.std()
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def linear(c): c = np.clip(c, 0, 1); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def mix(a, b, t): t = np.asarray(t)[..., None]; return a * (1 - t) + np.asarray(b, float) * t
def ease(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def picture(path):
    """Pixels as written in the file, rows from the bottom."""
    i = bpy.data.images.load(path); i.colorspace_settings.name = 'Non-Color'; w, h = i.size; a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); bpy.data.images.remove(i); return a.reshape(h, w, 4)
def save(name, a, folder=None):
    a = np.asarray(a, np.float32); a = a[..., None].repeat(3, 2) if a.ndim == 2 else a; h, w = a.shape[:2]; p = np.ones((h, w, 4), np.float32); p[..., :a.shape[2]] = a
    jpg = name.endswith('jpg'); i = bpy.data.images.new('out', w, h, alpha=True); i.alpha_mode = 'CHANNEL_PACKED'; i.colorspace_settings.name = 'Non-Color'
    i.pixels.foreach_set(np.clip(p, 0, 1).ravel()); i.file_format = 'JPEG' if jpg else 'PNG'; i.filepath_raw = f'{folder or out}/{name}'; i.save(quality=93) if jpg else i.save(); bpy.data.images.remove(i)
def bumps(h, mm):
    """Normal picture (green up) of a height in mm on texels of (across, along) mm."""
    dx, dy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * mm[0]), (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * mm[1]); n = np.stack([-dx, -dy, np.ones_like(h)], -1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True) * .5 + .5
def over(n, m):
    """One normal picture laid on another."""
    a, b = n[..., :3] * 2 - 1, m[..., :3] * 2 - 1; c = np.stack([a[..., 0] + b[..., 0], a[..., 1] + b[..., 1], a[..., 2] * b[..., 2]], -1); return c / np.linalg.norm(c, axis=-1, keepdims=True) * .5 + .5
def mask(occlusion, smooth, high=0): z = np.zeros_like(smooth); return np.stack([z, np.broadcast_to(occlusion, smooth.shape), z + high, smooth], -1)
def cells(rng, N, nx, ny, size, jitter=.8):
    """A repeating mosaic, `size` across: distance to the nearest seed, distance to the seam beside it, a number 0..1 for each piece."""
    at = rng.random((ny, nx, 2)) * jitter + (1 - jitter) / 2; own = rng.random((ny, nx)); y, x = (np.mgrid[0:N, 0:N] + .5) / N; x, y = x * nx, y * ny; i, j = np.floor(x).astype(int), np.floor(y).astype(int); one = np.full((N, N), 9e9); two = one.copy(); who = np.zeros((N, N))
    for dj in range(-2, 3):
        for di in range(-2, 3):
            s = at[(j + dj) % ny, (i + di) % nx]; d = np.hypot((i + di + s[..., 0] - x) / nx, (j + dj + s[..., 1] - y) / ny) * size; near = d < one; two = np.where(near, one, np.minimum(two, d)); who = np.where(near, own[(j + dj) % ny, (i + di) % nx], who); one = np.where(near, d, one)
    return one, (two - one) / 2, who
def seamless(a, wide):
    """A cut-out that repeats: near an edge it fades into itself taken from the other half, along a ragged line."""
    rng = np.random.default_rng(1); h, w = a.shape[:2]; tear = noise(rng, (h, w), 9, 9) * .16
    for ax, n in ((1, w), (0, h)):
        i = np.arange(n); d = np.minimum(i, n - 1 - i) / wide; t = ease(.25, .75, (d[None, :] if ax else d[:, None]) + tear); b = np.roll(a, n // 2, ax); a = a * t[..., None] + b * (1 - t[..., None])
    return a
def sample(a, u, v):
    """Smoothly between texels, repeating."""
    h, w = a.shape[:2]; x, y = np.asarray(u) * w - .5, np.asarray(v) * h - .5; i, j = np.floor(x).astype(int), np.floor(y).astype(int); s, t = x - i, y - j
    if a.ndim > 2: s, t = s[..., None], t[..., None]
    return (a[j % h, i % w] * (1 - s) + a[j % h, (i + 1) % w] * s) * (1 - t) + (a[(j + 1) % h, i % w] * (1 - s) + a[(j + 1) % h, (i + 1) % w] * s) * t

# ---------------------------------------------------------------- meshes, in metres
def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)
def mesh(name, v, f, uv, mats, index=None, sharp=50, second=None):
    """uv: one pair per face corner, in the order of the faces."""
    m = bpy.data.meshes.new(name); m.from_pydata(np.asarray(v, float).tolist(), [], [tuple(int(i) for i in q) for q in f])
    m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.asarray(uv, np.float32).ravel())
    if second is not None: m.uv_layers.new(name='UV2').data.foreach_set('uv', np.asarray(second, np.float32).ravel())
    for n in mats: m.materials.append(material(n))
    if index is not None: m.polygons.foreach_set('material_index', index)
    m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); m.update(); m.set_sharp_from_angle(angle=math.radians(sharp))
    o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o
def only(*objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
def join(name, parts):
    only(*parts)
    if len(parts) > 1: bpy.ops.object.join()
    parts[0].name = parts[0].data.name = name; return parts[0]
def move(o, m): o.data.transform(m); o.data.update(); return o
def copy(o, name=None):
    c = o.copy(); c.data = o.data.copy(); c.name = c.data.name = name or o.name; scene.collection.objects.link(c); return c
def apply(o, kind, **how):
    m = o.modifiers.new(kind, kind)
    for k, x in how.items(): setattr(m, k, x)
    only(o); bpy.ops.object.modifier_apply(modifier=m.name); return o
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def thinned(o, name, n, keep=None):
    """`keep`: weights 0..1 per vertex, 1 for what must not be thinned."""
    c = copy(o, name); m = c.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, n / tris(c)); m.delimit = {'SEAM', 'MATERIAL', 'UV'}
    only(c); bpy.ops.object.modifier_apply(modifier='d'); b = bmesh.new(); b.from_mesh(c.data); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(c.data); b.free(); return c
def tube(path, radii, sides, mat, end=None, tile=.3, round_=1, rough=0, seed=0, caps=True, flat=(1, 1), start=0):
    """A swept bar. radii: a number or one per point. The picture goes round `round_` times and once every `tile` metres along."""
    P = np.array([tuple(p) for p in path], float); n = len(P); R = np.broadcast_to(np.asarray(radii, float), (n,)); V, F, U, I = [], [], [], []
    d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; s = np.cross(d[0], (0, 0, 1) if abs(d[0][2]) < .9 else (1, 0, 0)); far = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]) / tile + start
    for i in range(n):
        s = s - d[i] * s.dot(d[i]); s /= np.linalg.norm(s); u = np.cross(s, d[i])
        for k in range(sides):
            q = s * math.cos(k / sides * TAU) * flat[0] + u * math.sin(k / sides * TAU) * flat[1]; V.append(P[i] + q * R[i] * (1 + (rough * perlin.noise(Vector((P[i] + q * R[i] * 1.5) * 30) + Vector((seed, 0, 0))) if rough else 0)))
    for i in range(n - 1):
        for k in range(sides):
            j = (k + 1) % sides; F.append((i * sides + k, (i + 1) * sides + k, (i + 1) * sides + j, i * sides + j)); I.append(0); U += [(k / sides * round_, far[i]), (k / sides * round_, far[i + 1]), ((k + 1) / sides * round_, far[i + 1]), ((k + 1) / sides * round_, far[i])]
    if caps:
        for e, ring in ((0, range(sides)), (n - 1, range(sides - 1, -1, -1))): F.append([e * sides + k for k in ring]); I.append(1 if end else 0); U += [(.25 + .23 * math.cos(k / sides * TAU), .25 + .23 * math.sin(k / sides * TAU)) for k in ring]
    return mesh('tube', V, F, U, [mat] + ([end] if end else []), I)
def curve(points, steps=6):
    """A Catmull-Rom curve through the points."""
    p = np.array([tuple(q) for q in points], float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); o = []
    for i in range(1, len(p) - 2):
        for t in np.arange(steps) / steps: a, b, c, d = p[i - 1:i + 3]; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(o + [p[-2]])

def branch(points, r0, r1, seed, sides=14, knots=4, mat='pole', end='split', round_=1, tile=.5):
    """A thin stem along a rough line: thinning, with the scars of its twigs. A sapling sweeps in one or two long bends and kinks only slightly where a twig left."""
    rng = np.random.default_rng(seed); p = curve(points, 14); n = len(p); t = np.linspace(0, 1, n); r = r0 + (r1 - r0) * t; wide = np.linalg.norm(p[-1] - p[0]); q = np.array([[1.3 * perlin.noise(Vector((x * wide * 1.0 + seed + .37, k * 7.3, .4))) + .12 * perlin.noise(Vector((x * wide * 7 + seed, k * 7., 3))) for k in range(3)] for x in t]) * r0 * .75 * np.minimum(1, np.minimum(t, 1 - t) * 6)[:, None]
    r = r * (1 + .07 * np.sin(t * wide * 11 + seed))
    for _ in range(knots): at = rng.uniform(.06, .94); r = r + r0 * rng.uniform(.14, .3) * np.exp(-((t - at) * wide / (r0 * .7)) ** 2)
    parts = [tube(p + q, r, sides, mat, end, tile, round_, .05, seed, start=rng.random())]
    return parts

# ---------------------------------------------------------------- into the game
shown = []
def export(name, lods, **how):
    """The models from near to far, already made. how: more for the FBX exporter."""
    for i, o in enumerate(lods):
        o.name = o.data.name = f'{name}_LOD{i}'
        for p in o.data.polygons: p.use_smooth = o.data.materials[p.material_index].name.split('.')[0] != 'rings'   # the saw leaves a plane: no light bends round its rim
    b = np.array([v.co[:] for v in lods[0].data.vertices]); print('CAMP', name, [tris(o) for o in lods], b.min(0).round(3), b.max(0).round(3), [m.name for m in lods[0].data.materials], flush=True)
    only(*lods); bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, **how)
    for o in lods[1:]: o.hide_render = True
    shown.append(lods[0]); return lods[0]
def distances(name, o, counts):
    made = export(name, [thinned(o, name, n) for n in counts]); bpy.data.objects.remove(o); return made

def bake(low, high, name, size, reach=.02, kinds=('NORMAL', 'AO'), samples=48):
    """What the fine model has and the light one has not, on the light one's own picture."""
    scene.render.engine = 'CYCLES'; scene.cycles.samples = samples; scene.cycles.device = 'CPU'; made = {}
    m = material('bake_' + name); m.use_nodes = True; was = list(low.data.materials); low.data.materials.clear(); low.data.materials.append(m); node = m.node_tree.nodes.new('ShaderNodeTexImage'); m.node_tree.nodes.active = node
    # Anything else would shade what is baked, worst of all the original of a copy, which lies in the very same place.
    shown = [o for o in scene.objects if o not in (low, high) and not o.hide_render]
    for o in shown: o.hide_render = True
    for kind in kinds:
        i = bpy.data.images.new(kind, size, size, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; node.image = i
        if high is low: only(low)
        else: only(low, high)
        bpy.ops.object.bake(type=kind, use_selected_to_active=high is not low, cage_extrusion=reach, max_ray_distance=reach * 2.5, margin=12, normal_space='TANGENT')
        a = np.empty(size * size * 4, np.float32); i.pixels.foreach_get(a); made[kind] = a.reshape(size, size, 4)[..., :3]
    for o in shown: o.hide_render = False
    low.data.materials.clear()
    for w in was: low.data.materials.append(w)
    return made

def hearth_floor(x, y):
    """The ashes of the hearth over the ground under them: a low heap in the middle, banked against the feet of the stones, run out to nothing between them."""
    a = np.arctan2(y, x); d = np.hypot(x, y); r = d + .022 * np.sin(3 * a + 1) + .012 * np.sin(5 * a); bank = .012 * (1 + .5 * np.sin(4 * a + 2) + .3 * np.sin(9 * a)) * ease(.30, .42, r)
    h = .034 * (1 - (d / .5) ** 2) + .012 * np.exp(-(r / .15) ** 2) + bank + .004 * np.array([perlin.noise(Vector((p * 9, q * 9, 2))) for p, q in zip(np.ravel(x), np.ravel(y))]).reshape(np.shape(x)); t = ease(.43, .60, r); return h * (1 - t) + .005 * t

# ---------------------------------------------------------------- a look at it
def dress(tints={}, folder=None):
    """Every material with its pictures as Unity will show them. tints: name to (colour picture, linear tint, smoothness)."""
    folder = folder or out
    for m in bpy.data.materials:
        if m.name.startswith('bake_') or m.get('dressed'): continue
        m['dressed'] = True; pic, tint, smooth = tints.get(m.name.split('.')[0], (m.name.split('.')[0], (1, 1, 1), 1)); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
        def image(kind, colour):
            p = next((f'{folder}/{pic}_{kind}.{e}' for e in ('jpg', 'png') if pic and os.path.exists(f'{folder}/{pic}_{kind}.{e}')), None)
            if not p: return None
            n = t.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(p, check_existing=True); n.image.alpha_mode = 'CHANNEL_PACKED'; n.image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; return n
        d, n, k = image('d', True), image('n', False), image('m', False)
        if d: x = t.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; t.links.new(d.outputs[0], x.inputs[6]); x.inputs[7].default_value = (*tint, 1); t.links.new(x.outputs[2], b.inputs['Base Color'])
        else: b.inputs['Base Color'].default_value = (*tint, 1)
        if n: x = t.nodes.new('ShaderNodeNormalMap'); t.links.new(n.outputs[0], x.inputs['Color']); t.links.new(x.outputs[0], b.inputs['Normal'])
        if k: x = t.nodes.new('ShaderNodeMath'); x.operation = 'MULTIPLY_ADD'; x.inputs[1].default_value = -smooth; x.inputs[2].default_value = 1; t.links.new(k.outputs[1], x.inputs[0]); t.links.new(x.outputs[0], b.inputs['Roughness']); s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(k.outputs[0], s.inputs[0]); t.links.new(s.outputs[0], b.inputs['Metallic'])
        else: b.inputs['Roughness'].default_value = 1 - smooth
def sky(sun=(.85, 0, .6), power=3.2, floor=True, ground=(.16, .14, .115)):
    w = scene.world = bpy.data.worlds.new('w'); w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.42, .55, .8, 1); bg.inputs[1].default_value = .7
    l = bpy.data.lights.new('sun', 'SUN'); l.energy = power; l.angle = .01; l.color = (1, .93, .82); o = bpy.data.objects.new('sun', l); o.rotation_euler = sun; scene.collection.objects.link(o)
    if floor:
        bpy.ops.mesh.primitive_plane_add(size=40); p = bpy.context.object; g = material('floor'); g.use_nodes = True; g['dressed'] = True; next(n for n in g.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (*ground, 1); p.data.materials.append(g)
def shoot(path, eye, at, lens=60, size=(1500, 850), samples=40):
    """lens: degrees up and down, as the game counts them."""
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(c); c.location = eye; c.rotation_euler = (Vector(at) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); c.data.sensor_fit = 'VERTICAL'; c.data.angle_y = math.radians(lens); c.data.clip_start = .02
    scene.camera = c; scene.render.engine = 'CYCLES'; scene.cycles.samples = samples; scene.cycles.use_denoising = True; scene.view_settings.view_transform = 'AgX'; scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.image_settings.file_format = 'JPEG'; scene.render.image_settings.quality = 92; scene.render.filepath = path; bpy.ops.render.render(write_still=True); bpy.data.objects.remove(c)
