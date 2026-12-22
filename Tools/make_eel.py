"""Blender: the eel, made by code (there is no scan): a long round body, flatter towards the tail, with one low fin fringe
over the back and under the rear half that runs round the tail, small breast fins, a small eye and a wide mouth.
Laid out as make_fish.py lays the scanned fish, so that BodyBuilder.FishPrefab and Fish.cs take it as they are:
head towards -Y, back +Z, one metre long; bones head, jaw, spine_1..7, tail_1..2; LOD0..2; materials eel and eel_fins.
blender --factory-startup -b -P Tools/make_eel.py -- Assets/Art/Fish"""
import bpy, bmesh, sys, os, math
import numpy as np

out = os.path.abspath(sys.argv[sys.argv.index('--') + 1:][0])
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
BONES = 9
RINGS, ROUND = 170, 28

def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def only(o): bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o

# --- the body: rings along y, each an oval with the fin fringe drawn out of its top and bottom
ys = (1 - np.cos(np.linspace(0, math.pi, RINGS))) / 2  # closer rings at the snout and the tail tip
radius = 0.023 * np.sqrt(ramp(ys, 0, 0.07)) * (1 - 0.8 * ramp(ys, 0.55, 1.0)) + 0.0008
wide = radius * (1 - 0.5 * ramp(ys, 0.4, 1.0))            # flatter from the side towards the tail
high = radius * (1 + 0.15 * ramp(ys, 0.4, 1.0)) * (1 - 0.12 * (1 - ramp(ys, 0, 0.05)))
dorsal = 0.011 * ramp(ys, 0.30, 0.42) * (1 - 0.2 * ramp(ys, 0.9, 1)) # the fringe over the back starts a third along
anal = 0.010 * ramp(ys, 0.48, 0.58) * (1 - 0.2 * ramp(ys, 0.9, 1))
angles = np.linspace(0, 2 * math.pi, ROUND, endpoint=False)
V, F, U, FIN = [], [], [], []
for i, y in enumerate(ys):
    for k, a in enumerate(angles):
        s, c = math.sin(a), math.cos(a)
        crest = math.exp(-((a - math.pi / 2) / 0.09) ** 2) * dorsal[i] + math.exp(-((a - 3 * math.pi / 2) / 0.09) ** 2) * anal[i]
        z = s * (high[i] + crest) - 0.0035 * (1 - ramp(y, 0, 0.04))  # the snout a little low
        V.append((c * wide[i], y, z))
for i in range(RINGS - 1):
    for k in range(ROUND):
        a, b = i * ROUND + k, i * ROUND + (k + 1) % ROUND
        F.append((a, b, b + ROUND, a + ROUND))
        u0, u1 = k / ROUND, (k + 1) / ROUND
        U.append([(ys[i], u0), (ys[i], u1), (ys[i + 1], u1), (ys[i + 1], u0)])
        mid_a = (k + 0.5) / ROUND * 2 * math.pi
        FIN.append(min(abs(mid_a - math.pi / 2), abs(mid_a - 3 * math.pi / 2)) < 0.12 and (dorsal[i] > 0.002 or anal[i] > 0.002))
# Caps at the snout and the tail.
for i, last in ((0, False), (RINGS - 1, True)):
    centre = len(V); V.append((0, ys[i] + (0.0005 if last else -0.0005), -0.0035 if not last else 0))
    for k in range(ROUND):
        a, b = i * ROUND + k, i * ROUND + (k + 1) % ROUND
        F.append((b, a, centre) if not last else (a, b, centre)); U.append([(ys[i], k / ROUND), (ys[i], (k + 1) / ROUND), (ys[i], (k + 0.5) / ROUND)]); FIN.append(last)
# Breast fins: a small rounded flap behind each gill opening.
for side in (1, -1):
    base = len(V)
    root = np.array((side * wide[np.searchsorted(ys, 0.11)] * 0.9, 0.11, -0.004))
    for p in ((0, 0, 0.004), (0, 0.012, 0.003), (side * 0.016, 0.018, -0.002), (side * 0.014, 0.004, -0.006)):
        V.append(tuple(root + np.array(p)))
    F.append((base, base + 1, base + 2, base + 3) if side > 0 else (base + 3, base + 2, base + 1, base)); U.append([(0.11, 0.98), (0.12, 0.98), (0.13, 0.99), (0.115, 0.99)]); FIN.append(True)

me = bpy.data.meshes.new('eel_LOD0'); me.from_pydata(V, [], F); me.update()
uv = me.uv_layers.new(name='uv')
for poly, uvs in zip(me.polygons, U):
    for li, (u, v) in zip(poly.loop_indices, uvs): uv.data[li].uv = (u, v)
# Faces wound the right way round, all pointing out: built ring by ring they came out pointing in, and the inside of the far wall was drawn, black.
bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.update()
body = bpy.data.objects.new('eel_LOD0', me); scene.collection.objects.link(body); only(body); bpy.ops.object.shade_smooth()
me.materials.append(bpy.data.materials.new('eel')); me.materials.append(bpy.data.materials.new('eel_fins'))
me.polygons.foreach_set('material_index', np.array(FIN, np.int32))

# --- the pictures: u along the body, v round it (0 the right flank, 0.25 the back, 0.75 the belly)
W, H = 2048, 256
v, u = np.mgrid[0:H, 0:W] / np.array((H, W), np.float32)[:, None, None]
rng = np.random.default_rng(4)
def noise(scale_u, scale_v, seed):
    g = np.random.default_rng(seed).random((scale_v + 2, scale_u + 2)); x, y = u * scale_u, v * scale_v; i, j = x.astype(int), y.astype(int); fx, fy = x - i, y - j
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    return (g[j, i] * (1 - fx) + g[j, i + 1] * fx) * (1 - fy) + (g[j + 1, i] * (1 - fx) + g[j + 1, i + 1] * fx) * fy
up = np.sin(v * 2 * math.pi)  # 1 on the back, -1 on the belly
# Nearly plain: near-black olive over the back, through bronze on the flanks, to yellowish under the belly, smoothly; everything here
# is a function of the angle round the body (up), so the picture meets itself where its two edges join (v 0 and 1) without a seam.
back, bronze, belly = np.array((0.035, 0.035, 0.02)), np.array((0.17, 0.15, 0.07)), np.array((0.50, 0.50, 0.44))  # olive-bronze flanks, a dull silver-grey belly with a hint of yellow
down = (1 - up) / 2  # 0 on the back, 1 under the belly
c = np.where((down < 0.5)[..., None], back + (bronze - back) * ramp(down, 0.08, 0.5)[..., None], bronze + (belly - bronze) * ramp(down, 0.5, 0.88)[..., None])
c = c * (0.97 + 0.03 * noise(9, 1, 1)[..., None])  # the faintest unevenness, along the body only
fin = (np.abs(up) > 0.985) & (u > 0.3)
c[fin] = c[fin] * 0.8 + np.array((0.12, 0.1, 0.05)) * 0.2  # the fringe a shade darker, not a stripe
# The eye: small and dark, a fifth of the way up the side, just behind the mouth.
for vc in (0.06, 0.44):
    d = np.hypot((u - 0.045) * 1.0, (v - vc) * 0.14)
    c = np.where((d < 0.0055)[..., None], np.array((0.02, 0.02, 0.02)), np.where((d < 0.0075)[..., None], np.array((0.5, 0.45, 0.3)), c))
# The lateral line, faint, along the middle of each flank.
for vc in (0.0, 0.5, 1.0):
    c = c * (1 - 0.05 * np.exp(-((v - vc) / 0.006) ** 2) * ramp(u, 0.12, 0.2))[..., None]
def save(name, a, kind):
    j = bpy.data.images.new(name, W, H, alpha=True); o = np.ones((H, W, 4), np.float32); o[..., :a.shape[2]] = np.clip(a, 0, 1)
    j.colorspace_settings.name = 'sRGB' if name.endswith('_d') else 'Non-Color'
    j.pixels.foreach_set(o.ravel()); j.file_format = kind; j.filepath_raw = f'{out}/{name}.' + ('jpg' if kind == 'JPEG' else 'png'); j.save(quality=93) if kind == 'JPEG' else j.save()
save('eel_d', c, 'JPEG')
# No scales to speak of: the normal is flat but for a soft unevenness of the skin.
h = np.zeros_like(u)  # skin without scales, smooth: a flat normal (any noise across v would show the seam where the picture wraps)
save('eel_n', np.stack([np.full_like(h, 0.5), np.full_like(h, 0.5), np.ones_like(h)], -1), 'JPEG')
# Mask: no metal, no occlusion, slime: smooth all over, a little less on the fins.
save('eel_m', np.stack([np.zeros_like(h), np.ones_like(h), np.zeros_like(h), np.where(fin, 0.75, 0.93)], -1), 'PNG')  # slime: very glossy

# --- LODs and the rig, as make_fish.py does
def copy(o, name, faces):
    c2 = o.copy(); c2.data = o.data.copy(); c2.name = c2.data.name = name; scene.collection.objects.link(c2); only(c2)
    m = c2.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, faces / sum(len(x.vertices) - 2 for x in c2.data.polygons)); bpy.ops.object.modifier_apply(modifier='d')
    return c2
lods = [body, copy(body, 'eel_LOD1', 3000), copy(body, 'eel_LOD2', 800)]

arm = bpy.data.objects.new('eel', bpy.data.armatures.new('eel')); scene.collection.objects.link(arm); only(arm); bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
start, end = 0.12, 0.96
cuts = np.linspace(start, end, BONES + 1)
def bone(n, f, t, parent): b = eb.new(n); b.head, b.tail, b.parent = f, t, parent; b.roll = 0; return b
skull = bone('head', (0, start, 0), (0, 0.02, 0), None)
bone('jaw', (0, 0.05, -0.008), (0, 0.008, -0.009), skull)
last = skull
for k in range(BONES): last = bone(f'spine_{k + 1}' if k < BONES - 2 else f'tail_{k - BONES + 3}', (0, cuts[k], 0), (0, cuts[k + 1], 0), last)
names = ['head'] + [f'spine_{k + 1}' for k in range(BONES - 2)] + ['tail_1', 'tail_2']
bpy.ops.object.mode_set(mode='OBJECT')
for o in lods:
    p = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', p); p = p.reshape(-1, 3)
    s = np.clip((p[:, 1] - start) / (end - start) * BONES + 0.5, 0, BONES - 1e-4); k = s.astype(int); t = s - k; t = t * t * (3 - 2 * t)
    jaw = (1 - ramp(p[:, 1], 0.03, 0.055)) * (1 - ramp(p[:, 2], -0.006, -0.002))  # the lower lip
    groups = {n: o.vertex_groups.new(name=n) for n in names + ['jaw']}
    for i in range(len(p)):
        if jaw[i] > 0: groups['jaw'].add([i], float(jaw[i]), 'REPLACE')
        groups[names[k[i]]].add([i], float((1 - t[i]) * (1 - jaw[i])), 'REPLACE')
        if t[i] > 0 and k[i] < BONES: groups[names[k[i] + 1]].add([i], float(t[i] * (1 - jaw[i])), 'REPLACE')
    o.parent = arm; m = o.modifiers.new('rig', 'ARMATURE'); m.object = arm

bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)
for o in lods: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{out}/eel.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False)
print('EEL', [sum(len(f.vertices) - 2 for f in o.data.polygons) for o in lods], [b.name for b in arm.data.bones])
