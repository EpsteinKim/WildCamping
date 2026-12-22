"""Blender: driftwood worn silver by the water, with its own picture, and river cobbles; three and two levels each. Everything is made here, from no source.
blender --factory-startup -b -P Tools/make_shore.py -- Assets/Art/Shore [picture to look at]"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector, Quaternion, noise

args = sys.argv[sys.argv.index('--') + 1:]
out = os.path.abspath(args[0]); os.makedirs(out, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

# ---------------------------------------------------------------- the grain: u round the trunk, v along it, repeats both ways
W, H = 512, 1024
rng = np.random.default_rng(12)
def cloud(nx, ny, seed):
    """Smooth, repeating."""
    g = np.random.default_rng(seed).random((ny, nx)); y, x = np.meshgrid(np.arange(H) * ny / H, np.arange(W) * nx / W, indexing='ij')
    i, j = y.astype(int), x.astype(int); f, e = y - i, x - j; f, e = f * f * (3 - 2 * f), e * e * (3 - 2 * e)
    at = lambda a, b: g[(i + a) % ny, (j + b) % nx]
    return (at(0, 0) * (1 - e) + at(0, 1) * e) * (1 - f) + (at(1, 0) * (1 - e) + at(1, 1) * e) * f
wave = ((cloud(4, 3, 1) - .5) * 40 + (cloud(9, 7, 2) - .5) * 14).astype(int)  # fibres wander
def fibres(nx, ny, seed):
    a = cloud(nx, ny, seed); return np.take_along_axis(a, (np.arange(W)[None] + wave) % W, 1)
grain = fibres(128, 6, 3) * .5 + fibres(256, 14, 4) * .3 + fibres(60, 3, 5) * .2
crack = np.clip((fibres(44, 5, 6) - .80) / .1, 0, 1) * np.clip((cloud(7, 5, 7) - .35) / .2, 0, 1)
tone = cloud(5, 4, 8) * .6 + cloud(17, 9, 9) * .4
c = np.array([.60, .56, .50])[None, None] * (.62 + .62 * grain)[..., None]
c = c * (1 - .35 * np.clip((tone - .5) * 2, 0, 1)[..., None] * np.array([.6, .85, 1.1])) * (1 - .78 * crack)[..., None]
height = grain * 1.2 - crack * 2.2
gx, gy = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 1.6, (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 1.6
n = np.dstack([-gx, -gy, np.ones_like(gx)]); n = n / np.linalg.norm(n, axis=-1, keepdims=True) * .5 + .5
def save(name, a):
    i = bpy.data.images.new(name, W, H); i.pixels.foreach_set(np.dstack([np.clip(a, 0, 1), np.ones((H, W))]).astype(np.float32).ravel()); i.file_format = 'JPEG'; i.filepath_raw = f'{out}/{name}.jpg'; i.save(quality=92)
save('drift_d', c); save('drift_n', n)

# ---------------------------------------------------------------- models; z is up
scene = bpy.context.scene
def solid(name, v, f, uv):
    m = bpy.data.meshes.new(name); m.from_pydata(v, [], f)
    l = m.uv_layers.new(name='UVMap')
    for loop, at in zip(l.data, [c for face in uv for c in face]): loop.uv = at
    m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); m.update()
    b = bmesh.new(); b.from_mesh(m); bmesh.ops.recalc_face_normals(b, faces=b.faces[:]); b.to_mesh(m); b.free()
    o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o

def limb(v, f, uv, spine, radius, seed, sides, fray=0):
    """A round stem along `spine`: hollows between raised strands of grain, ends torn (`fray`) or worn round."""
    n = len(spine); up = Vector((.13, .2, 1)).normalized(); first = len(v); run = 0
    for i, p in enumerate(spine):
        d = (spine[min(i + 1, n - 1)] - spine[max(i - 1, 0)]).normalized(); a = d.cross(up).normalized(); b = a.cross(d); t = i / (n - 1)
        for s in range(sides + 1):
            w = s % sides / sides * math.tau; way = a * math.cos(w) + b * math.sin(w)
            strand = noise.noise(Vector((math.cos(w) * 1.9 + seed, math.sin(w) * 1.9, t * 2.2 + seed * 3))) * .3 + noise.noise(Vector((math.cos(w) * 4 + seed, math.sin(w) * 4, t * 3))) * .16
            r = radius(t) * (1 + strand)
            tear = fray * noise.noise(Vector((math.cos(w) * 3, math.sin(w) * 3, seed + 9))) * (1 if i == n - 1 else 0)
            v.append(p + way * r + d * tear)
    for i in range(n - 1):
        long = (spine[i + 1] - spine[i]).length
        for s in range(sides):
            k = first + i * (sides + 1) + s; q = (k, k + 1, k + sides + 2, k + sides + 1); u0, u1 = s / sides, (s + 1) / sides
            f.append(q); uv.append([(u0, run), (u1, run), (u1, run + long), (u0, run + long)])
        run += long
    for ring, flip in ((0, True), (n - 1, False)):
        k = first + ring * (sides + 1); mid = len(v); v.append(sum((Vector(v[k + s]) for s in range(sides)), Vector()) / sides)
        for s in range(sides):
            q = (mid, k + s + 1, k + s) if flip else (mid, k + s, k + s + 1)
            f.append(q); uv.append([(.5, .5)] + [(.5 + .1 * math.cos(x), .5 + .05 * math.sin(x)) for x in (s, s + 1)])

def drift(kind, long, thick, bend, stubs, root):
    levels = []
    for level, (rings, sides) in enumerate(((34, 14), (14, 8), (6, 5))):
        v, f, uv = [], [], []
        way = lambda t: Vector(((t - .5) * long, bend * math.sin(t * 2.6 + kind) * long, .5 * thick + .045 * long * abs(math.sin(t * 3.3 + kind * 1.7)) * bend * 4))
        def radius(t):
            flare = root * math.exp(-t * 9); return thick * .5 * (1 - .55 * t + flare) * min(1, .55 + 6 * (1 - t))
        limb(v, f, uv, [way(i / (rings - 1)) for i in range(rings)], radius, kind * 7.3, sides, .12 * long * thick * 4)
        for k, (t, turn, reach) in enumerate(stubs):
            if level == 2 and reach < .3: continue
            p = way(t); d = (way(t + .02) - p).normalized(); a = Quaternion(d, math.radians(turn)) @ d.cross(Vector((0, 0, 1))).normalized()
            aim = (a + d * .6).normalized(); m = max(3, (9, 5, 3)[level])
            path = [p + aim * reach * (j / (m - 1)) + d * .12 * reach * (j / (m - 1)) ** 2 for j in range(m)]
            limb(v, f, uv, path, lambda s, r=radius(t): r * (.62 - .4 * s), kind * 3.1 + k * 5, max(5, sides // 2 + 1), .04)
        levels.append(solid(f'drift_{kind}_LOD{level}', v, f, uv))
    return levels

def cobble(kind, shape):
    levels = []
    for level, cuts in enumerate((3, 2)):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=cuts, radius=.5); o = bpy.context.object; o.name = o.data.name = f'cobble_{kind}_LOD{level}'
        for p in o.data.vertices:
            q = p.co * 2; r = 1 + .3 * noise.noise(q * .9 + Vector((kind * 9, 3, 1))) + .09 * noise.noise(q * 2.3 + Vector((5, kind * 7, 2)))
            q = Vector((math.copysign(abs(q.x) ** .86, q.x), math.copysign(abs(q.y) ** .86, q.y), math.copysign(abs(q.z) ** .8, q.z)))
            p.co = Vector((q.x * shape[0], q.y * shape[1], q.z * shape[2])) * r * .5
        l = o.data.uv_layers.active or o.data.uv_layers.new()
        for face in o.data.polygons:  # laid on from the side it faces most
            m = max(range(3), key=lambda i: abs(face.normal[i]))
            for i in face.loop_indices:
                c = o.data.vertices[o.data.loops[i].vertex_index].co; l.data[i].uv = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][m][0] * .22 + kind * .21, [(c.y, c.z), (c.x, c.z), (c.x, c.y)][m][1] * .22 + kind * .37
            face.use_smooth = True
        levels.append(o)
    return levels

def export(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    print('SHORE', name, [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs], [round(x, 2) for x in obs[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

shown = []
for k, (long, thick, bend, stubs, root) in enumerate((
        (2.6, .19, .07, ((.3, 40, .34), (.52, 200, .5), (.74, 100, .22)), 1.1),
        (1.7, .12, .1, ((.42, 150, .4), (.66, 20, .3)), .5),
        (1.05, .07, .13, ((.35, 80, .3), (.6, 250, .22)), .2),
        (3.4, .27, .035, ((.45, 60, .3), (.62, 170, .45), (.8, 300, .35)), 1.5))):
    d = drift(k, long, thick, bend, stubs, root); export(f'drift_{k}', d); shown.append(d)
for k, shape in enumerate(((1, .78, .46), (1, .66, .5), (.9, .85, .38), (1, .72, .62))): c = cobble(k, shape); export(f'cobble_{k}', c); shown.append(c)

if len(args) > 1:
    for k, d in enumerate(shown):
        for level, o in enumerate(d): o.location = (level * 3.3, (k * .9 if k < 4 else 3.4), 0) if k < 4 else ((k - 4) * 1.4 + level * .0, 4.2 + level, .3)
    wood, stone = bpy.data.materials.new('w'), bpy.data.materials.new('s')
    for m, pic in ((wood, f'{out}/drift_d.jpg'), (stone, f'{out}/../Ground/rock_d.jpg')):
        m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(pic); b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); m.node_tree.links.new(t.outputs['Color'], b.inputs['Base Color'])
    for k, d in enumerate(shown):
        for o in d: o.data.materials.append(wood if k < 4 else stone)
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 4; s.rotation_euler = (.7, .3, .4); scene.collection.objects.link(s)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam
    cam.location = (3.4, -5, 6.2); cam.rotation_euler = (Vector((3.3, 2.0, 0)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = 1.05
    scene.world = scene.world or bpy.data.worlds.new('w'); scene.world.use_nodes = True
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 24; scene.render.resolution_x, scene.render.resolution_y = 1400, 900; scene.render.filepath = os.path.abspath(args[1]); scene.render.image_settings.file_format = 'JPEG'; bpy.ops.render.render(write_still=True)
