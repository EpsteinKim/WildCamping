"""Blender: the torn-up root plate of a fallen fir, made from nothing but code. Trunk axis +Z (as dead_fir_*), the plate across it around z 0.4,
its earth side (the one that was under ground) towards -Z: a ragged lump of soil, splayed roots broken off past its rim, sinker roots, fine rootlets and stones caught in it.
Materials in this order: rootplate_soil, rootplate_root, rootplate_stone, rootplate_litter (the forest floor that was on top).
blender --factory-startup -b -P Tools/make_rootplate.py -- Assets/Art/Places"""
import bpy, bmesh, sys, os, math
from mathutils import Vector, noise

out = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
R = .5  # plate radius, model units: the fallen firs are scaled 1.9 across, so about 1.9 m wide for a trunk of 0.3 m
rng = __import__('random').Random(7)

def n1(x, y=0.0, z=0.0, scale=1.0):
    return noise.noise(Vector((x, y, z)) * scale)

def rim(a):
    """Radius of the torn edge at angle a: lumpy, with bites out of it."""
    return R * (1 + .16 * n1(math.cos(a), math.sin(a), 0, 1.7) + .07 * n1(math.cos(a), math.sin(a), 3, 5.3))

bm = bmesh.new()
uv = bm.loops.layers.uv.new()
mats = ['rootplate_soil', 'rootplate_root', 'rootplate_stone', 'rootplate_litter']

def face(vs, mat, uvs):
    f = bm.faces.new(vs); f.material_index = mat
    for l, t in zip(f.loops, uvs): l[uv].uv = t
    return f

# ---- the plate: rings out to the rim, a top (litter) and an underside (soil), closed at the rim
RINGS, AROUND = 14, 64
def top(r, a):
    x, y = r * math.cos(a), r * math.sin(a)
    return .42 - .08 * r * r + .02 * n1(x, y, 1, 3) + .008 * n1(x, y, 2, 11)
def under(r, a):
    x, y = r * math.cos(a), r * math.sin(a)
    # The ball of earth hangs below the stump; clods and hollows torn out of it.
    return .42 - .3 * max(0, 1 - r * r) ** .8 - .07 * max(0, 1 - r) * (n1(x, y, 4, 2.2) + .5) - .04 * n1(x, y, 5, 6) - .016 * n1(x, y, 9, 17) - .07 * r * r * max(0, n1(x, y, 6, 1.3))
grid = {}
for side in (0, 1):
    for i in range(RINGS + 1):
        for j in range(AROUND):
            a = j / AROUND * 2 * math.pi; r = i / RINGS * rim(a) * (1 + .03 * side * 0)
            z = top(r / R, a) if side == 0 else under(r / R, a)
            if i == RINGS: z = (top(r / R, a) + under(r / R, a)) / 2 + (.03 if side == 0 else -.03) + .04 * n1(math.cos(a), math.sin(a), 8, 6)
            grid[side, i, j] = bm.verts.new((r * math.cos(a), r * math.sin(a), z))
for side, mat in ((0, 3), (1, 0)):
    for i in range(RINGS):
        for j in range(AROUND):
            k = (j + 1) % AROUND
            q = [grid[side, i, j], grid[side, i + 1, j], grid[side, i + 1, k], grid[side, i, k]]
            if side == 1: q.reverse()
            face(q, mat, [(v.co.x * .7, v.co.y * .7) for v in q])
for j in range(AROUND):  # the torn edge
    k = (j + 1) % AROUND
    q = [grid[0, RINGS, j], grid[1, RINGS, j], grid[1, RINGS, k], grid[0, RINGS, k]]
    face(q, 0, [(j / AROUND * 6, 0), (j / AROUND * 6, .2), ((j + 1) / AROUND * 6, .2), ((j + 1) / AROUND * 6, 0)])

# ---- roots: tapering tubes along a path
def tube(path, r0, r1, sides, mat):
    rings = []
    for t, p in enumerate(path):
        f = t / (len(path) - 1)
        d = (path[min(t + 1, len(path) - 1)] - path[max(t - 1, 0)]).normalized()
        u = d.orthogonal().normalized(); w = d.cross(u)
        rad = r0 + (r1 - r0) * f ** .8
        rings.append([bm.verts.new(p + (u * math.cos(s / sides * 2 * math.pi) + w * math.sin(s / sides * 2 * math.pi)) * rad * (1 + .15 * n1(p.x, p.y, s, 9))) for s in range(sides)])
    length = 0
    for t in range(len(rings) - 1):
        step = (path[t + 1] - path[t]).length
        for s in range(sides):
            q = [rings[t][s], rings[t][(s + 1) % sides], rings[t + 1][(s + 1) % sides], rings[t + 1][s]]
            face(q, mat, [(s / sides, length * 2), ((s + 1) / sides, length * 2), ((s + 1) / sides, (length + step) * 2), (s / sides, (length + step) * 2)])
        length += step
    # The broken end: a ragged cap.
    end = bm.verts.new(path[-1] + (path[-1] - path[-2]).normalized() * r1 * .6)
    for s in range(sides):
        face([rings[-1][s], rings[-1][(s + 1) % sides], end], mat, [(0, 0), (.1, 0), (.05, .1)])

def bent(start, way, length, droop, wobble, steps):
    pts = []; p = start.copy(); d = way.normalized()
    for t in range(steps + 1):
        pts.append(p.copy())
        d = (d + Vector((n1(p.x, p.y, p.z, 3) * wobble, n1(p.y, p.z, p.x, 3) * wobble, -droop))).normalized()
        p = p + d * length / steps
    return pts

# Main roots: shallow, out along the plate just under its top, past the rim where they snapped.
for i in range(22):
    a = i / 22 * 2 * math.pi + rng.uniform(-.15, .15)
    out_dir = Vector((math.cos(a), math.sin(a), 0))
    start = out_dir * .09 + Vector((0, 0, .36))
    # Most snapped close to the rim; a few were torn out long, and hang.
    reach = rim(a) * (rng.uniform(1.4, 1.8) if i % 5 == 0 else rng.uniform(.98, 1.2))
    path = bent(start, out_dir + Vector((0, 0, -.18)), reach, rng.uniform(.04, .09) if i % 5 == 0 else .03, .55, 12)
    tube(path, rng.uniform(.03, .05), rng.uniform(.005, .012), 7, 1)
    # A fork from the middle of it.
    k = rng.randrange(4, 8); side = out_dir.cross(Vector((0, 0, 1))) * rng.choice((-1, 1))
    tube(bent(path[k], out_dir + side * .9 + Vector((0, 0, -.3)), reach * .45, .05, .7, 6), .015, .004, 5, 1)
# Sinker roots: down out of the soil ball, short and broken.
for i in range(6):
    a = rng.uniform(0, 2 * math.pi); r = rng.uniform(.15, .55)
    start = Vector((r * R * math.cos(a), r * R * math.sin(a), under(r, a) + .03))
    tube(bent(start, Vector((math.cos(a) * .3, math.sin(a) * .3, -1)), rng.uniform(.08, .22), .0, .35, 4), rng.uniform(.02, .035), .008, 6, 1)
# Fine roots hanging out of the earth and the torn edge.
for i in range(70):
    a = rng.uniform(0, 2 * math.pi); edge = rng.random() < .55
    r = rim(a) * (rng.uniform(.95, 1.0) if edge else rng.uniform(.2, .9))
    z = (top(r / R, a) + under(r / R, a)) / 2 if edge else under(r / R, a)
    start = Vector((r * math.cos(a), r * math.sin(a), z))
    way = Vector((math.cos(a), math.sin(a), rng.uniform(-1.5, -.3) if edge else -1)) + Vector((rng.uniform(-.5, .5), rng.uniform(-.5, .5), 0))
    tube(bent(start, way, rng.uniform(.06, .2), .08, .9, 4), rng.uniform(.003, .006), .0015, 4, 4)  # 4: fine, left out of the far LODs, then root

# ---- stones caught in the soil
for i in range(12):
    a = rng.uniform(0, 2 * math.pi); r = rng.uniform(.1, .85)
    size = rng.uniform(.022, .06)
    at = Vector((r * R * math.cos(a), r * R * math.sin(a), under(r, a) + size * .35))
    s = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=size)
    squash = Vector((rng.uniform(.8, 1.3), rng.uniform(.7, 1.1), rng.uniform(.5, .8)))
    for v in s['verts']:
        v.co = Vector((v.co.x * squash.x, v.co.y * squash.y, v.co.z * squash.z)) * (1 + .18 * n1(v.co.x, v.co.y, v.co.z + i, 30)) + at
    for f in {f for v in s['verts'] for f in v.link_faces}:
        f.material_index = 2
        for l in f.loops: l[uv].uv = (l.vert.co.x * 4 + i * .37, l.vert.co.y * 4 + l.vert.co.z * 4)

bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new('root_plate_LOD0'); bm.to_mesh(me); bm.free()
for n in mats: me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
for p in me.polygons: p.use_smooth = True
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
lod0 = bpy.data.objects.new('root_plate_LOD0', me); bpy.context.scene.collection.objects.link(lod0)

def reduced(src, name, ratio, drop_fine):
    o = src.copy(); o.data = src.data.copy(); o.name = o.data.name = name; bpy.context.scene.collection.objects.link(o)
    if drop_fine:  # the rootlets are the first thing a distant eye loses
        b = bmesh.new(); b.from_mesh(o.data); b.faces.ensure_lookup_table()
        thin = [f for f in b.faces if f.material_index == 4]
        bmesh.ops.delete(b, geom=thin, context='FACES'); b.to_mesh(o.data); b.free()
    m = o.modifiers.new('less', 'DECIMATE'); m.ratio = ratio
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='less')
    return o

lods = [lod0, reduced(lod0, 'root_plate_LOD1', .4, True), reduced(lod0, 'root_plate_LOD2', .12, True)]
shadow = reduced(lod0, 'root_plate_shadow', .05, True)
for p in lod0.data.polygons:
    if p.material_index == 4: p.material_index = 1
print('ROOTPLATE', [len(o.data.polygons) for o in lods + [shadow]], tuple(round(x, 2) for x in lod0.dimensions))
bpy.ops.object.select_all(action='DESELECT')
for o in lods + [shadow]: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{out}/root_plate.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
