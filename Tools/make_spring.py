"""Blender: the bather's boots and legs, and what hangs in the spill of the hot spring and turns to stone. Adds to Assets/Art/Spring.
blender --factory-startup -b -P Tools/make_spring.py -- <folder with Poly Haven rubber_boots_1k.fbx and textures/> Assets/Art [--look picture.jpg]"""
import bpy, sys, os, math
import numpy as np
from mathutils import Matrix, Vector, noise

args = sys.argv[sys.argv.index('--') + 1:]
src, art = (os.path.abspath(p) for p in args[:2])
out = art + '/Spring'; os.makedirs(out, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
scene = bpy.context.scene
shown = []

def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def alone(*parts):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]

def join(*parts):
    alone(*parts)
    if len(parts) > 1: bpy.ops.object.join()
    return parts[0]

def apply(o, kind, **how):
    m = o.modifiers.new('m', kind)
    for k, v in how.items(): setattr(m, k, v)
    alone(o); bpy.ops.object.modifier_apply(modifier='m')
    return o

def export(name, *parts):
    for i, o in enumerate(parts): o.name = o.data.name = f'{name}_LOD{i}' if len(parts) > 1 else name
    alone(*parts)
    for o in parts: o.data.calc_loop_triangles(); print('SPRING', o.name, len(o.data.loop_triangles), tuple(round(v, 3) for v in o.dimensions), [m.name for m in o.data.materials])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    for o in parts[1:]: o.hide_render = True
    shown.append(parts[0])

def tube(path, radius, around, skin, caps=True, wrinkle=None, scale=(0.35, 0.35)):
    """A skin round a line. radius(t, angle) in metres."""
    path = [Vector(p) for p in path]; n = len(path); verts = []; faces = []; uvs = []; up = Vector((0, 0, 1)); gone = 0
    for i, p in enumerate(path):
        way = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized()
        a = way.cross(up)
        a = a.normalized() if a.length > 0.05 else way.cross(Vector((0, 1, 0))).normalized()
        b = way.cross(a).normalized()
        if i: gone += (p - path[i - 1]).length
        for s in range(around + 1):
            turn = s * 2 * math.pi / around; off = a * math.cos(turn) + b * math.sin(turn)
            r = radius(i / (n - 1), turn % (2 * math.pi))
            q = p + off * r
            if wrinkle: q += off * wrinkle(i / (n - 1), q)
            verts.append(q); uvs.append((s / around * scale[0], gone * scale[1] * 2))
    w = around + 1
    for i in range(n - 1):
        for s in range(around): k = i * w + s; faces.append((k, k + 1, k + w + 1, k + w))
    m = bpy.data.meshes.new('t'); m.from_pydata(verts, [], faces); layer = m.uv_layers.new(name='UVMap')
    for l in m.loops: layer.data[l.index].uv = uvs[l.vertex_index]
    m.materials.append(material(skin)); m.polygons.foreach_set('use_smooth', [True] * len(m.polygons))
    o = bpy.data.objects.new('t', m); scene.collection.objects.link(o)
    alone(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    return o

def curve(points, steps):
    """A smooth line through the points."""
    p = [Vector(q) for q in points]; line = []
    for i in range(len(p) - 1):
        a, b, c, d = p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, len(p) - 1)]
        for k in range(steps):
            t = k / steps; line.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return line + [p[-1]]

def ball(at, size, turn=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, location=at, rotation=turn); o = bpy.context.object; o.scale = size
    alone(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); o.data.materials.clear(); return o

def merged(parts, voxel, smooth, faces, skin):
    o = join(*parts); apply(o, 'REMESH', mode='VOXEL', voxel_size=voxel); apply(o, 'SMOOTH', factor=0.6, iterations=smooth)
    o.data.calc_loop_triangles(); apply(o, 'DECIMATE', ratio=min(1, faces / len(o.data.loop_triangles)))
    o.data.materials.clear(); o.data.materials.append(material(skin)); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons))
    return o

def crusted(o, thick, seed, faces):
    """Grown over with stone: thicker, knobbly, with the drips it was laid down by."""
    o.data.materials.clear()
    apply(o, 'REMESH', mode='VOXEL', voxel_size=0.0012)
    alone(o); bpy.ops.object.shade_smooth()
    m = o.data; normals = [v.normal.copy() for v in m.vertices]
    for v, n in zip(m.vertices, normals):
        p = v.co * 1
        lumps = noise.noise(p * 70 + Vector((seed, 0, 0))) * 0.6 + noise.noise(p * 190 + Vector((0, seed, 0))) * 0.4
        under = max(0, -n.z) * max(0, noise.noise(Vector((p.x * 160, p.y * 160, seed)))) * 2.2
        v.co += n * thick * (1 + 0.75 * lumps) + Vector((0, 0, -thick * under * 1.5))
    apply(o, 'REMESH', mode='VOXEL', voxel_size=0.0015); apply(o, 'SMOOTH', factor=0.4, iterations=2)
    o.data.calc_loop_triangles(); apply(o, 'DECIMATE', ratio=min(1, faces / len(o.data.loop_triangles)))
    o.data.materials.clear(); o.data.materials.append(material('crust')); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons))
    return o

# --- boots: the muddy pair, one standing, the other leaning a little
had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=src + '/rubber_boots_1k.fbx')
pair = []
for o in [o for o in bpy.data.objects if o not in had]:
    if 'dirt' not in o.name: bpy.data.objects.remove(o); continue
    o.data.transform(o.matrix_world); o.matrix_world = Matrix()
    c = np.array([v.co for v in o.data.vertices]); mid = Vector(((c[:, 0].min() + c[:, 0].max()) / 2, (c[:, 1].min() + c[:, 1].max()) / 2, c[:, 2].min()))
    side = -1 if len(pair) == 0 else 1
    o.data.transform(Matrix.Translation((side * 0.068, 0.02 * side, 0)) @ Matrix.Rotation(math.radians(9 * side), 4, 'Z') @ Matrix.Translation(-mid)); pair.append(o)
boots = join(*pair); boots.data.materials.clear(); boots.data.materials.append(material('boots')); boots.data.polygons.foreach_set('material_index', [0] * len(boots.data.polygons))
far = boots.copy(); far.data = boots.data.copy(); scene.collection.objects.link(far); apply(far, 'DECIMATE', ratio=0.1); apply(boots, 'DECIMATE', ratio=0.5)
export('boots', boots, far)
def picture(name):
    i = bpy.data.images.load(f'{src}/textures/{name}'); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); return i.size[:], a.reshape(-1, 4)
def save(name, size, a):
    j = bpy.data.images.new('o', *size, alpha=name.endswith('png')); j.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); j.file_format = 'PNG' if name.endswith('png') else 'JPEG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92) if name.endswith('jpg') else j.save()
for kind in ('diff', 'nor_gl'): size, a = picture(f'rubber_boots_dirty_{kind}_1k.png'); save(f'boots_{kind[0]}.jpg', size, a)
size, rough = picture('rubber_boots_dirty_rough_1k.png'); m = np.zeros_like(rough); m[:, 1] = 1; m[:, 3] = 1 - rough[:, 0]; save('boots_m.png', size, m)

# --- legs of someone sitting: trousers rolled up under the knees, bare shins and feet. The origin lies between the hips.
legs = []
for side in (-1, 1):
    hip, knee, ankle = Vector((side * 0.095, 0.03, 0)), Vector((side * 0.165, -0.43, 0.17)), Vector((side * 0.15, -0.72, -0.27))
    line = curve([hip, hip.lerp(knee, 0.5) + Vector((0, 0, 0.012)), knee.lerp(hip, 0.1) + Vector((0, -0.012, 0.016)), knee + Vector((0, -0.028, -0.06)), knee.lerp(ankle, 0.42) + Vector((0, -0.01, 0))], 16)
    def cloth(t, turn): return 0.094 - 0.034 * min(1, t / 0.7) + 0.006 * max(0, t - 0.75) * 4
    def folds(t, p, seed=side * 9.1):
        bend = math.exp(-((t - 0.66) / 0.16) ** 2) + 0.7 * math.exp(-((t - 0.02) / 0.12) ** 2) + 0.25
        wave = math.sin(t * 46 + 9 * noise.noise(p * 8 + Vector((seed, 0, 0)))) * 0.0026 + noise.noise(p * 14 + Vector((seed, 2, 0))) * 0.013
        hem = 0.007 * math.exp(-((t - 0.965) / 0.022) ** 2) + 0.005 * math.exp(-((t - 0.91) / 0.018) ** 2)
        return wave * bend + hem
    legs.append(tube(line, cloth, 40, 'trousers', wrinkle=folds, scale=(1.1, 1)))
    shin = tube(curve([knee + Vector((0, 0, -0.05)), knee.lerp(ankle, 0.35) + Vector((0, 0.02, 0)), knee.lerp(ankle, 0.75) + Vector((0, 0.004, 0)), ankle, ankle + Vector((0, 0, -0.045))], 8), lambda t, a: 0.052 + 0.006 * math.sin(min(1, t * 1.6) * math.pi) - 0.017 * t, 20, 'skin')
    apply(shin, 'SOLIDIFY', thickness=0.004)
    way = Vector((side * 0.22, -1, 0)).normalized(); across = Vector((-way.y, way.x, 0)) * side; heel = ankle + Vector((0, 0, -0.07))
    turn = (0, 0, math.atan2(way.x, -way.y) * 1)
    def at(forward, aside, up): return heel + way * forward + across * aside + Vector((0, 0, up))
    foot = [shin, ball(ankle, (0.037, 0.04, 0.045)), ball(ankle + Vector((0, 0, -0.035)), (0.034, 0.042, 0.04)), ball(at(-0.025, 0, 0.004), (0.031, 0.036, 0.031), turn), ball(at(0.015, 0, 0.034), (0.033, 0.045, 0.045), turn), ball(at(0.07, -0.004, 0.02), (0.035, 0.07, 0.034), turn), ball(at(0.135, 0.004, 0.002), (0.045, 0.05, 0.023), turn), ball(at(0.14, -0.026, 0.003), (0.023, 0.04, 0.022), turn)]
    for i, (aside, ahead, r) in enumerate([(-0.033, 0.2, 0.0125), (-0.009, 0.202, 0.0092), (0.0085, 0.195, 0.0085), (0.0245, 0.184, 0.008), (0.039, 0.17, 0.0082)]):
        foot += [ball(at(ahead - 0.018, aside, 0.0), (r, r * 2.4, r * 0.95), turn), ball(at(ahead, aside, -0.004), (r * 1.06, r * 1.3, r), turn)]
    legs.append(merged(foot, 0.0034, 14, 5200, 'skin'))
export('legs', join(*legs))

# --- a bleached branch that a flood of snow left over the spill, and what hangs from it
rng = np.random.default_rng(4)
def limb(points, thick, thin, seed): return tube(curve(points, 8), lambda t, a: (thick + (thin - thick) * t) * (1 + 0.13 * noise.noise(Vector((math.cos(a), math.sin(a), t * 9 + seed)))), 12, 'deadwood', scale=(0.25, 0.5))
branch = join(limb([(-1.05, 0.02, -0.04), (-0.6, -0.05, 0.03), (-0.15, 0.03, 0.05), (0.3, -0.02, 0.015), (0.7, 0.05, 0.05), (1.1, 0.02, 0.0)], 0.034, 0.013, 1),
              limb([(-0.42, -0.01, 0.04), (-0.3, -0.12, 0.13), (-0.22, -0.2, 0.17)], 0.016, 0.005, 5), limb([(0.42, 0, 0.02), (0.6, 0.1, 0.12), (0.66, 0.2, 0.22), (0.8, 0.26, 0.25)], 0.013, 0.004, 8), limb([(0.05, 0.02, 0.04), (0.1, 0.07, 0.1)], 0.012, 0.007, 11))
export('branch', branch)

def string(long): return tube([(0.002 * math.sin(i * 1.1), 0.0015 * math.cos(i * 0.9), -long * i / 10) for i in range(11)], lambda t, a: 0.0011, 5, 'string')
def knot(): return tube([(0.02 * math.cos(a) * 0.95, 0.004 * math.sin(a * 0.5), 0.02 * math.sin(a) + 0.018) for a in np.linspace(0, 2 * math.pi, 15)], lambda t, a: 0.0011, 5, 'string')
def bob(long, red='red', white='white'):
    parts = [ball((0, 0, -long - 0.045), (0.025, 0.025, 0.036)), ball((0, 0, -long - 0.035), (0.0245, 0.0245, 0.032)), tube([(0, 0, -long - 0.012), (0, 0, -long + 0.008)], lambda t, a: 0.005, 10, red)]
    for o, name in zip(parts, (white, red, red)): o.data.materials.clear(); o.data.materials.append(material(name)); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons))
    return parts

had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=art + '/Camp/spoon.fbx'); new = [o for o in bpy.data.objects if o not in had]
for o in new: o.data.transform(o.matrix_world); o.matrix_world = Matrix()
spoon = next((o for o in new if o.name.endswith('LOD0')), new[0])
for o in new:
    if o != spoon: bpy.data.objects.remove(o)
c = np.array([v.co for v in spoon.data.vertices]); long_ = int(np.argmax(np.ptp(c, 0))); print('SPRING spoon as it was', np.ptp(c, 0).round(3))
# Upright, the bowl down: it is the wider end.
low = c[c[:, long_] < np.median(c[:, long_])]; high = c[c[:, long_] >= np.median(c[:, long_])]; flip = np.ptp(low, 0).sum() - np.ptp(low, 0)[long_] < np.ptp(high, 0).sum() - np.ptp(high, 0)[long_]
turn = Matrix.Rotation(math.radians(90), 4, 'X') if long_ == 1 else Matrix.Rotation(math.radians(90), 4, 'Y') if long_ == 0 else Matrix()
spoon.data.transform(turn); spoon.data.update(); c = np.array([v.co for v in spoon.data.vertices]); mid = c.mean(0)
top = c[c[:, 2] > mid[2]]; bottom = c[c[:, 2] <= mid[2]]
if np.ptp(top[:, :2], 0).sum() > np.ptp(bottom[:, :2], 0).sum(): spoon.data.transform(Matrix.Rotation(math.pi, 4, 'X'))
c = np.array([v.co for v in spoon.data.vertices]); size = 0.21 / np.ptp(c[:, 2]); spoon.data.transform(Matrix.Translation((0, 0, -0.2)) @ Matrix.Scale(size, 4) @ Matrix.Translation((-c[:, 0].mean(), -c[:, 1].mean(), -c[:, 2].max())))
spoon.modifiers.clear(); spoon.parent = None
export('hung_spoon', join(crusted(spoon, 0.0042, 3.0, 3600), string(0.205), knot()))
export('hung_float', join(*bob(0.27), string(0.265), knot()))
export('hung_float_stone', join(crusted(join(*bob(0.27)), 0.0045, 7.0, 2600), string(0.262), knot()))

if '--look' in args:
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 24; scene.render.resolution_x, scene.render.resolution_y = 1500, 700; scene.render.filepath = os.path.abspath(args[args.index('--look') + 1]); scene.render.image_settings.file_format = 'JPEG'
    scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; scene.world.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.55, 0.6, 1)
    for name, c in dict(trousers=(0.05, 0.06, 0.07), skin=(0.6, 0.36, 0.26), crust=(0.6, 0.55, 0.45), deadwood=(0.4, 0.37, 0.32), red=(0.8, 0.05, 0.02), boots=(0.05, 0.08, 0.04), string=(0.5, 0.45, 0.35)).items():
        m = material(name); m.use_nodes = True; next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (*c, 1)
    place = dict(boots_LOD0=(-1.1, 0, 0, 1), legs=(-0.45, 0.2, 0.35, 1), branch=(0.75, 0.3, 0.75, 0.6), hung_spoon=(0.35, -0.2, 0.55, 2), hung_float=(0.75, -0.2, 0.65, 2), hung_float_stone=(1.1, -0.2, 0.65, 2))
    for o in scene.objects:
        if o.name in place: x, y, z, s = place[o.name]; o.location = (x, y, z); o.scale = (s, s, s); o.hide_render = False
        elif o.type == 'MESH': o.hide_render = True
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(cam); cam.location = (0.2, -3.1, 1.5); cam.rotation_euler = (math.radians(68), 0, math.radians(2)); cam.data.lens = 34; scene.camera = cam
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 3; sun.rotation_euler = (0.8, 0.4, 0.3); scene.collection.objects.link(sun)
    bpy.ops.render.render(write_still=True)
