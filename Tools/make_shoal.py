"""The small fish of the shoals (Shoal and Smelt in Assets/Scripts/Wildlife), out of the far model of the pale chub and the smelt that one catches (Tools/make_fish.py).
Tools/blender.sh --factory-startup -b -P Tools/make_shoal.py -- Assets/Art/Fish Assets/Art/Wildlife
Per kind: <kind>.fbx with <kind>_LOD0 and _LOD1, one material, 8.5 cm long, head to -Y, joints root, mid, rear, fin; <kind>.json; <kind>_d.jpg, 512."""
import bpy, json, os, sys
import numpy as np

src, out = (os.path.abspath(a) for a in sys.argv[sys.argv.index('--') + 1:][:2])
LONG, NAMES, AT, REACH = .085, ['root', 'mid', 'rear', 'fin'], [-.018, -.002, .012, .025], [-.02, .003, .016, .03]

for kind in ('minnow', 'smelt'):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{src}/{kind}.fbx')
    far = next(o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith('LOD2')); m = np.array(far.matrix_world); me = far.data
    p = np.array([v.co[:] for v in me.vertices]) @ m[:3, :3].T + m[:3, 3]; p[:, 1] -= (p[:, 1].min() + p[:, 1].max()) / 2; p[:, 2] -= np.median(p[:, 2]); p *= LONG / np.ptp(p[:, 1])
    uv = me.uv_layers[0].data; F, U = [], []
    for f in me.polygons:
        i, u = list(f.vertices), [tuple(uv[l].uv) for l in f.loop_indices]; F.append(i); U.append(u)
        if f.material_index: F.append([len(p) + k for k in i[::-1]]); U.append(u[::-1])  # a fin is one sheet: its other side too, or the whole body would have to be drawn from both
    p = np.concatenate([p, p]); used = np.unique(np.concatenate(F)); new = np.full(len(p), -1); new[used] = np.arange(len(used)); p = p[used]
    arm = bpy.data.armatures.new(kind); rig = bpy.data.objects.new(kind + '_rig', arm); bpy.context.scene.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
    for k, n in enumerate(NAMES): b = arm.edit_bones.new(n); b.head, b.tail = (0, AT[k], 0), (0, AT[k] + .012, 0); b.parent = arm.edit_bones[NAMES[k - 1]] if k else None
    bpy.ops.object.mode_set(mode='OBJECT'); skin, made = bpy.data.materials.new(kind), []
    for lod, most in enumerate((None, 260)):
        name = f'{kind}_LOD{lod}'
        for old in [o for o in bpy.data.objects if o.name == name]: old.name = 'old'
        g = bpy.data.meshes.new(name); g.from_pydata([tuple(v) for v in p], [], [[int(new[i]) for i in f] for f in F]); g.uv_layers.new(name='uv').data.foreach_set('uv', np.array([c for u in U for q in u for c in q], np.float32)); g.materials.append(skin); g.polygons.foreach_set('use_smooth', [True] * len(g.polygons))
        o = bpy.data.objects.new(name, g); bpy.context.scene.collection.objects.link(o); o.parent = rig
        for k, n in enumerate(NAMES):
            w = np.interp(p[:, 1], REACH, np.eye(4)[k]); group = o.vertex_groups.new(name=n)
            for i in np.flatnonzero(w > .001): group.add([int(i)], float(w[i]), 'REPLACE')
        tris = lambda: (g.calc_loop_triangles(), len(g.loop_triangles))[1]
        if most: d = o.modifiers.new('few', 'DECIMATE'); d.ratio = most / tris(); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='few')
        o.modifiers.new('Armature', 'ARMATURE').object = rig; made.append(o); print('MADE', name, tris(), 'tris, size', np.round(np.ptp(p, 0), 4))
    bpy.ops.object.select_all(action='DESELECT')
    for o in [rig] + made: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{kind}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
    json.dump({'bones': NAMES, 'poses': []}, open(f'{out}/{kind}.json', 'w'))
    i = bpy.data.images.load(f'{src}/{kind}_d.jpg'); i.scale(512, 512); a = np.empty(512 * 512 * 4, np.float32); i.pixels.foreach_get(a); a = a.reshape(-1, 4)
    g = a[:, :3].mean(1, keepdims=True); k = np.clip((g - .28) / .34, 0, 1); k = k * k * (3 - 2 * k)
    a[:, :3] = np.clip((.40 + .48 * k) * (1 + .6 * (a[:, :3] / np.maximum(g, .02) - 1)), 0, .93)  # the back no darker than the stones it is seen over, the side like foil: it flashes when one turns over
    j = bpy.data.images.new(kind, 512, 512); j.pixels.foreach_set(a.ravel()); j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{kind}_d.jpg'; j.save(quality=92)
