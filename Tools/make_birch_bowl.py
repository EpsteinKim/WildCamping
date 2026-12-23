"""Blender: the eating bowl, turned from pale birch-like wood (Poly Haven white_maple_veneer, CC0): a simple profile turned round its axis, 13.5 cm
across, a rim 4.5 mm thick, a foot ring, a little out of round; the grain runs across it, so its two sides show end grain. Inside darker from soup.
The burl bowl from Poly Haven read as papier-mache. Its inside meets the broth disc Kettle.Level shows (its radius follows inner()).
Writes bowl.fbx (bowl_LOD0..2, material 'bowl'), bowl_d.jpg, bowl_n.jpg, bowl_m.png into Assets/Art/Camp; left half of the pictures the outside, right half the inside.
blender --factory-startup -b -P Tools/make_birch_bowl.py -- <folder with white_maple_veneer_diff_1k.jpg, _nor_gl_1k.jpg, _rough_1k.jpg> Assets/Art/Camp"""
import bpy, bmesh, sys, os, math
import numpy as np
src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
WIDE = 0.14  # metres the pictures span across

def inner(h):
    """Radius of the inside at height h over the foot: a round bowl, flat-ish below and steep at the rim (not a flower pot). Kettle.Level follows it."""
    return 0.0645 * math.sqrt(max(h - 0.004, 0) / 0.056)

# (radius, height, inside?) from the middle of the foot, out and up the outside, over the rim, down the inside to its middle.
# A low foot (2 mm) and a round belly: the wall swells out between foot and rim as a wooden bowl's does (a straight cone read as a rice bowl).
profile = [(0.0, 0.0018, 0), (0.026, 0.0018, 0), (0.028, 0.0, 0), (0.033, 0.0, 0), (0.035, 0.002, 0)]
profile += [(inner(h) + 0.0045 + 0.005 * (1 - h / 0.06) ** 2 + 0.0055 * math.sin(math.pi * min(h / 0.06, 1)) ** 1.5 + (0.006 if h < 0.01 else 0) * (1 - h / 0.01), h, 0) for h in np.linspace(0.005, 0.057, 11)]
profile += [(inner(0.06) + 0.0042, 0.0598, 0), (inner(0.06) + 0.0022, 0.0606, 0), (inner(0.06) + 0.0002, 0.0598, 1)]
profile += [(inner(h), h, 1) for h in np.linspace(0.056, 0.0075, 9)] + [(0.0, 0.007, 1)]

def turned(sides, name):
    V, F, U, inside = [], [], [], []
    rng = np.random.default_rng(3)
    wob = rng.normal(0, 1, 4)
    for r, z, ins in profile:
        for k in range(sides):
            a = k / sides * math.tau
            rr = r * (1 + 0.006 * (wob[0] * math.cos(2 * a) + wob[1] * math.sin(3 * a)))  # a little out of round, as wood that has dried after turning
            zz = z + (0.0006 * (wob[2] * math.cos(a) + wob[3] * math.sin(2 * a)) if z > 0.05 else 0)
            V.append((rr * math.cos(a), rr * math.sin(a), zz))
    for i in range(len(profile) - 1):
        for k in range(sides):
            b = (k + 1) % sides
            F.append((i * sides + k, i * sides + b, (i + 1) * sides + b, (i + 1) * sides + k)); inside.append(profile[i][2] and profile[i + 1][2])
    m = bpy.data.meshes.new(name)
    bm = bmesh.new()
    ins_layer = bm.faces.layers.int.new('inside'); uv = bm.loops.layers.uv.new('UVMap')
    vs = [bm.verts.new(v) for v in V]
    for f, i in zip(F, inside):
        if len({V[j] for j in f}) < 3: continue
        face = bm.faces.new([vs[j] for j in f]); face[ins_layer] = int(i)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bm.normal_update()
    for f in bm.faces:
        ins = f[ins_layer]
        n = f.normal
        for l in f.loops:
            x, y, z = l.vert.co
            # Projected as the plank lay: from above (floor, rim, foot) the grain runs across x; on the walls facing +-y it lies along them, on the
            # walls facing +-x they cut across it and its lines stand upright, as end grain shows.
            uu, vv = (x, y) if abs(n.z) > 0.7 else (x, z - 0.03) if abs(n.y) >= abs(n.x) else (y, z - 0.03)
            # Four parts of the picture: the outside, the inside (soaked with soup), the end grain on the two sides, the worn rim.
            part = 3 if z > 0.0585 else 2 if abs(n.z) <= 0.7 and abs(n.x) > abs(n.y) else ins
            l[uv].uv = (0.25 * part + 0.25 * min(max(uu / WIDE + 0.5, 0.01), 0.99), min(max(vv / WIDE + 0.5, 0), 1))
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for e in bm.edges: e.smooth = e.calc_face_angle(0) < 0.9
    bm.to_mesh(m); bm.free()
    for p in m.polygons: p.use_smooth = True
    mat = bpy.data.materials.get('bowl') or bpy.data.materials.new('bowl'); m.materials.append(mat)
    o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
    print('BOWL', name, len(m.polygons), 'triangles', tuple(round(d, 4) for d in o.dimensions))
    return o

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
lods = [turned(s, f'bowl_LOD{i}') for i, s in enumerate((40, 20, 10))]
bpy.ops.object.select_all(action='DESELECT')
for o in lods: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{out}/bowl.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE', add_leaf_bones=False)

def picture(path):
    im = bpy.data.images.load(path); w, h = im.size
    px = np.array(im.pixels[:], np.float32).reshape(h, w, 4); bpy.data.images.remove(im); return px

def part(px, size):
    """The 14 cm of the 1 m veneer the bowl spans, scaled to size x size."""
    h, w = px.shape[:2]; n = int(w * WIDE)
    t = bpy.data.images.new('t', n, n, alpha=True, float_buffer=True); t.pixels.foreach_set(px[:n, :n].ravel()); t.scale(size, size)
    o = np.array(t.pixels[:], np.float32).reshape(size, size, 4); bpy.data.images.remove(t); return o

def save(px, name, kind):
    h, w = px.shape[:2]
    im = bpy.data.images.new(name, w, h, alpha=True, is_data=kind != 'colour'); im.pixels.foreach_set(px.astype(np.float32).ravel())
    im.filepath_raw = f'{out}/{name}'; im.file_format = 'PNG' if name.endswith('png') else 'JPEG'; im.save(); bpy.data.images.remove(im)

S = 256  # 18 px/cm across the 14 cm: held (20 px/cm asked)
wood = part(picture(f'{src}/white_maple_veneer_diff_1k.jpg'), S); bump = part(picture(f'{src}/white_maple_veneer_nor_gl_1k.jpg'), S); rough = part(picture(f'{src}/white_maple_veneer_rough_1k.jpg'), S)
wood[..., :3] *= np.array([0.97, 0.92, 0.84], np.float32)  # birch is a touch warmer than white maple
yy, xx = np.mgrid[0:S, 0:S] / S - 0.5
stain = np.exp(-(xx ** 2 + yy ** 2) / 0.06)[..., None]  # soup has soaked into the floor of it
# The grain half as strong again as the veneer's, so that it is seen from the eye a metre off.
mean = wood[..., :3].mean(axis=(0, 1)); wood[..., :3] = np.clip(mean + (wood[..., :3] - mean) * 1.5, 0, 1)
within = wood.copy(); within[..., :3] *= (0.86 - 0.12 * stain) * np.array([1, 0.96, 0.9], np.float32)
# End grain: the same lines, darker (it drinks oil and dirt) and denser.
ends = wood[:, ::2].repeat(2, axis=1).copy(); ends[..., :3] *= np.array([0.78, 0.72, 0.64], np.float32)
# The rim, handled and wiped: darker, a little greyed.
rim = wood.copy(); rim[..., :3] = rim[..., :3] * np.array([0.8, 0.75, 0.68], np.float32) + 0.02
colour = np.concatenate([wood, within, ends, rim], axis=1); colour[..., 3] = 1
normal = np.concatenate([bump, bump, bump, bump], axis=1); normal[..., 3] = 1
mask = np.ones((S, 4 * S, 4), np.float32); mask[..., 0] = 0; mask[..., 2] = 0
r = np.concatenate([rough, rough, rough, rough], axis=1)[..., 0]
mask[..., 3] = (1 - r) * 0.6  # oiled, matt: the smoothness the varnished burl had was its glass look
save(colour, 'bowl_d.jpg', 'colour'); save(normal, 'bowl_n.jpg', 'normal'); save(mask, 'bowl_m.png', 'mask')
print('BOWL PICTURES', colour.shape)
