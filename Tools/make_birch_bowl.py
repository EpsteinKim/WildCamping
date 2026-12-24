"""Blender: the eating bowl, turned from birch: a simple profile turned round its axis, 13.9 cm across, a rim 4.5 mm thick, a low foot ring, a round
belly, a little out of round. Its picture is not projected (a plank's picture laid on a round thing drew seams): every point of it is coloured by its
distance from the axis of the log it was cut from, lying level some 9 cm below the rim and a little askew, so the rings come out as ovals inside and
arcs on two sides, as on any wooden bowl. Inside darker from soup, the rim worn darker. The burl bowl from Poly Haven read as papier-mache.
Its inside meets the broth disc Kettle.Level shows (its radius follows inner()).
UV: around the bowl along u, along the profile (outside, rim, inside) along v. Writes bowl.fbx (bowl_LOD0..2, material 'bowl'), bowl_d.jpg, bowl_n.jpg,
bowl_m.png (1024 x 256) into Assets/Art/Camp.
blender --factory-startup -b -P Tools/make_birch_bowl.py -- <unused> Assets/Art/Camp"""
import bpy, bmesh, sys, os, math
import numpy as np
src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])

def inner(h):
    """Radius of the inside at height h over the foot: a round bowl, flat-ish below and steep at the rim (not a flower pot). Kettle.Level follows it."""
    return 0.0645 * math.sqrt(max(h - 0.004, 0) / 0.056)

# (radius, height, inside?) from the middle of the foot, out and up the outside, over the rim, down the inside to its middle.
# A low foot (2 mm) and a round belly: the wall swells out between foot and rim as a wooden bowl's does (a straight cone read as a rice bowl).
profile = [(0.0, 0.0018, 0), (0.026, 0.0018, 0), (0.028, 0.0, 0), (0.033, 0.0, 0), (0.035, 0.002, 0)]
profile += [(inner(h) + 0.0045 + 0.005 * (1 - h / 0.06) ** 2 + 0.0055 * math.sin(math.pi * min(h / 0.06, 1)) ** 1.5 + (0.006 if h < 0.01 else 0) * (1 - h / 0.01), h, 0) for h in np.linspace(0.005, 0.057, 11)]
profile += [(inner(0.06) + 0.0042, 0.0598, 0), (inner(0.06) + 0.0022, 0.0606, 0), (inner(0.06) + 0.0002, 0.0598, 1)]
profile += [(inner(h), h, 1) for h in np.linspace(0.056, 0.0075, 9)] + [(0.0, 0.007, 1)]

# Where along the profile each of its points lies, 0 at the middle of the foot to 1 at the middle of the inside.
_arc = np.concatenate([[0], np.cumsum([math.hypot(profile[i + 1][0] - profile[i][0], profile[i + 1][1] - profile[i][1]) for i in range(len(profile) - 1)])])
along = list(_arc / _arc[-1])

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
    kl = bm.verts.layers.int.new('k'); il = bm.verts.layers.int.new('i')
    vs = []
    for idx, v in enumerate(V):
        vert = bm.verts.new(v); vert[kl] = idx % sides; vert[il] = idx // sides; vs.append(vert)
    for f, i in zip(F, inside):
        if len({V[j] for j in f}) < 3: continue
        face = bm.faces.new([vs[j] for j in f]); face[ins_layer] = int(i)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    # Around (u) and along the profile (v): unique, so the picture can be baked point by point. The last column closes the circle at u 1.
    for f in bm.faces:
        for l in f.loops:
            k, i = l.vert[kl], l.vert[il]
            u = k / sides
            if any(l2.vert[kl] == sides - 1 for l2 in f.loops) and k == 0: u = 1.0
            l[uv].uv = (u, along[i])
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

S = 4  # worked out 4 x 4 finer and averaged: thin rings sampled once a pixel broke into dotted lines

def save(px, name, kind):
    px = px.reshape(px.shape[0] // S, S, px.shape[1] // S, S, 4).mean((1, 3))
    h, w = px.shape[:2]
    im = bpy.data.images.new(name, w, h, alpha=True, is_data=kind != 'colour'); im.pixels.foreach_set(px.astype(np.float32).ravel())
    im.filepath_raw = f'{out}/{name}'; im.file_format = 'PNG' if name.endswith('png') else 'JPEG'; im.save(); bpy.data.images.remove(im)

W, H = 1024 * S, 256 * S  # saved as 1024 x 256: 24 px/cm round the bowl, 16 along the profile: held, 20 asked
u = (np.arange(W) + 0.5) / W; v = (np.arange(H) + 0.5) / H
A = u * math.tau
R = np.interp(v, along, [q[0] for q in profile]); Z = np.interp(v, along, [q[1] for q in profile]); inside = np.interp(v, along, [q[2] for q in profile]) > 0.5
P = np.stack([np.cos(A)[None, :] * R[:, None], np.sin(A)[None, :] * R[:, None], np.broadcast_to(Z[:, None], (H, W))], -1)

def wave(p, scale, seed):
    """A smooth wavering, a few crossed sines."""
    rng = np.random.default_rng(seed); out_ = np.zeros(p.shape[:-1])
    for _ in range(6):
        d = rng.normal(0, 1, 3); d /= np.linalg.norm(d); out_ += np.sin(p @ d * scale * rng.uniform(0.6, 1.4) + rng.uniform(0, 6.3))
    return out_ / 6

# The log lies level, 9 cm under the rim, turned 12 degrees and tilted 4 off the bowl's own across.
axis = np.array([math.cos(math.radians(12)), math.sin(math.radians(12)), math.sin(math.radians(4))]); axis /= np.linalg.norm(axis)
centre = np.array([0.0, 0.004, 0.06 - 0.09])
off = P - centre
rho = np.linalg.norm(off - (off @ axis)[..., None] * axis, axis=-1)
rho = rho + 0.0012 * wave(P, 60, 1) + 0.00015 * wave(P, 300, 2)  # the rings waver (finer, they broke into dashes)
# Uneven rings, 1.5 to 4 mm: the width itself drifts with the radius.
phase = rho / 0.0026 + 2.2 * np.sin(rho * 140) + 0.8 * np.sin(rho * 410 + 1.3)
f = phase % 1
late = np.clip((f - 0.7) / 0.2, 0, 1) * np.clip((1.0 - f) / 0.1, 0, 1)  # a faint soft band of late wood at each ring's end, whole
birch = np.array([0.82, 0.72, 0.56])
col = birch[None, None, :] * (1 - 0.2 * late[..., None]) * (0.97 + 0.03 * wave(P, 90, 3))[..., None]  # no fine crossed sines: they made a dotted grid like pores
# No pores: birch has none to see (dotted late wood read as oak or ash).
# Inside, darker from soup, most in the floor; the rim worn darker and a little grey.
floor = np.clip(1 - R / 0.05, 0, 1)
col *= np.where(inside[:, None, None], (0.86 - 0.1 * floor[:, None, None]) * np.array([1, 0.96, 0.9]), 1)
rim = np.clip((Z - 0.057) / 0.003, 0, 1)
col = col * (1 - 0.22 * rim[:, None, None]) + 0.02 * rim[:, None, None]
colour = np.concatenate([np.clip(col, 0, 1), np.ones((H, W, 1))], -1)
# Its picture's rows run from the bottom: v 0 is row 0.
normal = np.zeros((H, W, 4)); normal[..., :] = (0.5, 0.5, 1, 1)
normal[..., 0] += 0.04 * late * np.cos(A)[None, :]; normal[..., 1] += 0.04 * late  # the late wood stands a hair proud, sanded
mask = np.ones((H, W, 4)); mask[..., 0] = 0; mask[..., 2] = 0; mask[..., 3] = 0.45 - 0.15 * late  # oiled, matt
save(colour, 'bowl_d.jpg', 'colour'); save(normal, 'bowl_n.jpg', 'normal'); save(mask, 'bowl_m.png', 'mask')
print('BOWL PICTURES', colour.shape, 'rings across the rim', int(rho.max() / 0.0026))
