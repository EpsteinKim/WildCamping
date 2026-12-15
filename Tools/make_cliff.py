"""Blender: the practice cliff, put together from three Poly Haven scans of the same rock, plus piton and carabiner.
blender --factory-startup -b -P Tools/make_cliff.py -- <folder with the .blend sources> Assets/Art/Climb
The face looks along -y, the foot is at z = 0, the resting ledge near z = 5 and the top near z = 11."""
import bpy, sys, os, glob, math
import numpy as np
from mathutils import Matrix, Vector

src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
os.makedirs(out, exist_ok=True)
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

def source(asset, obj):
    with bpy.data.libraries.load(f'{src}/{asset}/{asset}.blend') as (a, b): b.objects = [obj]
    o = b.objects[0]; o.modifiers.clear(); m = bpy.data.materials.new(asset); o.data.materials.clear(); o.data.materials.append(m)
    return o.data

face1, face2 = source('rock_face_01', 'rock_face_01'), source('rock_face_02', 'rock_face_02')
side = source('mountainside', 'mountainside_LOD2')

def place(mesh, at, tilt=0, turn=0, scale=1, keep=None):
    """tilt leans the top towards the climber, turn rotates about the vertical, keep(x, y, z) drops faces."""
    c = bpy.data.objects.new('part', mesh.copy())
    c.data.transform(Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Scale(scale, 4))
    scene.collection.objects.link(c)
    return c

parts = [
    place(face2, (0.3, 0.1, -0.35), tilt=19, scale=1.08),           # lower wall
    place(face1, (0, 1.1, 4.95), tilt=-41, turn=4),                 # ledge
    place(face1, (-0.2, 3.5, 4.7), tilt=31),                        # upper wall
    place(face1, (-0.6, 4.75, 10.45), tilt=-40, turn=-6, scale=1.1),  # top
    place(side, (-6.6, 2.6, -0.9), turn=14, scale=1.12),
    place(side, (6.3, 2.5, -1.1), turn=-12, scale=1.1),
]
bpy.ops.object.select_all(action='DESELECT')
for p in parts: p.select_set(True)
bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join()
cliff = parts[0]; cliff.name = cliff.data.name = 'cliff_LOD0'

# Nobody sees the underside of the flat slabs or what lies buried behind the walls: keep faces that some open direction reaches.
tree_dirs = [Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) for a in np.linspace(-1.5, 1.5, 9) for e in (-.5, -.15, .15, .5, .9, 1.4)]
from mathutils.bvhtree import BVHTree
bvh = BVHTree.FromObject(cliff, bpy.context.evaluated_depsgraph_get())
import bmesh
bm = bmesh.new(); bm.from_mesh(cliff.data); bm.faces.ensure_lookup_table()
seen = {f.index for f in bm.faces if f.calc_center_median().z > -1.2 and any(f.normal.dot(d) > -.2 and bvh.ray_cast(f.calc_center_median() + f.normal * .01 + d * .02, d, 40)[0] is None for d in tree_dirs)}
near = {g.index for f in bm.faces if f.index in seen for v in f.verts for g in v.link_faces}
near |= {g.index for f in bm.faces if f.index in near for v in f.verts for g in v.link_faces}
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in near], context='FACES')
bmesh.ops.triangulate(bm, faces=bm.faces[:])
bm.to_mesh(cliff.data)

def decimated(name, ratio):
    c = bpy.data.objects.new(name, cliff.data.copy()); c.data.name = name; scene.collection.objects.link(c)
    c.modifiers.new('d', 'DECIMATE').ratio = ratio; bpy.context.view_layer.objects.active = c
    bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.ops.object.modifier_apply(modifier='d'); return c

def export(name, objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    print('CLIFF', name, [len(o.data.polygons) for o in objects], [round(x, 2) for x in objects[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

export('cliff', [cliff, decimated('cliff_LOD1', .3), decimated('cliff_LOD2', .06)])

def picture(i, path):
    a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); a[3::4] = 1
    j = bpy.data.images.new('out', *i.size); j.pixels.foreach_set(np.clip(a, 0, 1)); j.file_format = 'JPEG'; j.filepath_raw = path; j.save(quality=90)
for a in ('rock_face_01', 'rock_face_02', 'mountainside'):
    for kind, short in (('diff', 'd'), ('nor_gl', 'n')): picture(bpy.data.images.load(glob.glob(f'{src}/{a}/textures/*{kind}*')[0]), f'{out}/{a}_{short}.jpg')

# Piton: a tapered blade along -z with its eye at the top; the carabiner hangs from the origin along -z.
def ring(name, wide, high, thick, steps=40, sides=10):
    v, f = [], []
    for i in range(steps):
        a = 2 * math.pi * i / steps; c = Vector((math.cos(a) * wide, 0, math.sin(a) * high)); n = Vector((math.cos(a) / wide, 0, math.sin(a) / high)).normalized()
        for k in range(sides): b = 2 * math.pi * k / sides; v.append(c + n * math.cos(b) * thick + Vector((0, math.sin(b) * thick, 0)))
        for k in range(sides): f.append((i * sides + k, i * sides + (k + 1) % sides, (i + 1) % steps * sides + (k + 1) % sides, (i + 1) % steps * sides + k))
    m = bpy.data.meshes.new(name); m.from_pydata(v, [], f); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o
bpy.ops.mesh.primitive_cube_add(size=1); blade = bpy.context.object
for v in blade.data.vertices:
    tip = v.co.z < 0; v.co = Vector((v.co.x * (.016 if tip else .026), v.co.y * (.002 if tip else .006), -.115 if tip else .004))
eye = ring('eye', .016, .016, .0042); eye.location = (0, 0, .016)
bpy.ops.object.select_all(action='DESELECT'); blade.select_set(True); eye.select_set(True); bpy.context.view_layer.objects.active = blade; bpy.ops.object.join()
bpy.ops.object.transform_apply(); blade.name = blade.data.name = 'piton'
bev = blade.modifiers.new('b', 'BEVEL'); bev.width = .0012; bpy.ops.object.modifier_apply(modifier='b')
export('piton', [blade])
clip = ring('carabiner', .026, .05, .005); clip.data.transform(Matrix.Translation((0, 0, -.046)))
for p in clip.data.polygons: p.use_smooth = True
export('carabiner', [clip])
bpy.ops.wm.save_as_mainfile(filepath=f'{src}/cliff_check.blend') if os.environ.get('KEEP') else None
