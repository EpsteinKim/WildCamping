"""Blender: ferns for further off, one bent strip a frond, made from LOD0 of fern_0.fbx and fern_1.fbx in place. LOD0 stays as it is.
Tools/blender.sh --factory-startup -b -P Tools/make_far_ferns.py -- Assets/Art/Cover"""
import bpy, sys, os
import numpy as np
out = os.path.abspath(sys.argv[-1])

def fronds(o):
    """Every loose part as (places, pictures' places), one row a corner."""
    m = o.data; co = np.array([v.co[:] for v in m.vertices]); near = {}; same = np.array([near.setdefault(tuple(np.round(c, 5)), i) for i, c in enumerate(co)]); up = list(range(len(co)))
    def top(i):
        while up[i] != i: up[i] = up[up[i]]; i = up[i]
        return i
    for p in m.polygons:
        for v in p.vertices: up[top(same[v])] = top(same[p.vertices[0]])
    at = np.array([l.vertex_index for l in m.loops]); uv = np.array([d.uv[:] for d in m.uv_layers[0].data]); group = np.array([top(same[i]) for i in at])
    return [(co[at[group == g]], uv[group == g]) for g in np.unique(group)]

def strips(parts, steps, across, wider):
    v, uv, f = [], [], []
    for co, at in parts:
        rows = np.unique(np.round(at[:, 1], 3)); ends = []
        for r in rows:  # the two edges and the middle of the frond, row by row along the picture
            k = np.abs(at[:, 1] - r) < .025; # leaflets slant, no row is quite level
            a, c = at[k], co[k]; ends.append([(c[i], a[i]) for i in (a[:, 0].argmin(), np.abs(a[:, 0] - np.median(a[:, 0])).argmin(), a[:, 0].argmax())])
        b = len(v); keep = np.linspace(0, len(rows) - 1, steps + 1).round().astype(int)
        for r in keep:
            left, middle, right = ends[r]
            for q in ((left, right) if across == 1 else (left, middle, right)): v.append(middle[0] + (q[0] - middle[0]) * wider); uv.append(q[1])
        w = across + 1; f += [(b + j * w + i, b + j * w + i + 1, b + (j + 1) * w + i + 1, b + (j + 1) * w + i) for j in range(steps) for i in range(across)]
    return v, uv, f

for k in (0, 1):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=f'{out}/fern_{k}.fbx'); full = next(o for o in bpy.data.objects if o.name.endswith('LOD0'))
    for o in [o for o in bpy.data.objects if o != full]: bpy.data.objects.remove(o)
    full.data.transform(full.matrix_world); full.matrix_world.identity(); skin = full.data.materials[0]; skin.name = 'fern_02'
    parts = sorted(fronds(full), key=lambda p: -np.ptp(p[0], axis=0).max()); lods = [full]
    for lod, (count, steps, across, wider) in enumerate(((99, 4, 2, 1.1), (12, 2, 1, 1.35)), 1):
        v, uv, f = strips(parts[:count], steps, across, wider); m = bpy.data.meshes.new('m'); m.from_pydata([tuple(c) for c in v], [], f); m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([uv[i] for q in f for i in q], np.float32).ravel()); m.materials.append(skin); m.polygons.foreach_set('use_smooth', [True] * len(f)); m.update()
        # Every face looks up: leaves are lit from both sides, but their normal should be the ground's.
        flip = [p.index for p in m.polygons if p.normal[2] < 0]; import bmesh; b = bmesh.new(); b.from_mesh(m); b.faces.ensure_lookup_table(); bmesh.ops.reverse_faces(b, faces=[b.faces[i] for i in flip]); b.to_mesh(m); b.free()
        o = bpy.data.objects.new(f'fern_{k}_LOD{lod}', m); bpy.context.scene.collection.objects.link(o); lods.append(o)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in lods]
    print('FERN', k, len(parts), 'fronds', [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in lods], [[round(d, 2) for d in o.dimensions] for o in lods])
    bpy.ops.export_scene.fbx(filepath=f'{out}/fern_{k}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
