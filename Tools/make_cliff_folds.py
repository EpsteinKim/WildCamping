"""Blender: irons out the practice cliff's scans where their triangles are folded over by more than a right angle. Overhead and in the hollows, where the scanner saw little, they stood up in splinters like broken glass.
Tools/blender.sh --factory-startup -b -P Tools/make_cliff_folds.py -- <cliff.fbx> <cliff.fbx to write>          last, after make_cliff_plate.py ... again
Only under overhangs: everywhere at once it blunted the edges the hands hold, and the upper pitch had no way up any more (ClimbBuilder.Check).
Only points at such folds move, towards the middle of their neighbours, and no further than two thirds of the way to them or 10 cm; open edges, plates and the closing body stay."""
import bpy, sys, numpy as np
src, out = sys.argv[-2:]; BENT = -.05
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.fbx(filepath=src, colors_type='LINEAR'); lods = sorted((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: o.name)
for o in lods:
    o.data.transform(o.matrix_world); o.matrix_world.identity(); me = o.data; me.calc_loop_triangles(); c = me.color_attributes[0].data; red = np.array([x.color[0] for x in c])
    v = np.array([x.co[:] for x in me.vertices]); t = np.array([x.vertices[:] for x in me.loop_triangles]); scan = red[np.array([x.loops[:] for x in me.loop_triangles])].max(1) > .05
    _, first, same = np.unique(np.round(v, 4), axis=0, return_index=True, return_inverse=True); same = same.ravel(); f = same[t]; at = v[first]; was = at.copy(); m = len(at)
    e = np.sort(np.concatenate([f[:, :2], f[:, 1:], f[:, ::2]]), 1); who = np.tile(np.arange(len(f)), 3); k = np.lexsort((e[:, 1], e[:, 0])); e, who = e[k], who[k]; two = np.flatnonzero((e[1:] == e[:-1]).all(1)); p, q, line = who[two], who[two + 1], e[two]
    ok = scan[p] & scan[q]; p, q, line = p[ok], q[ok], line[ok]; u, count = np.unique(e, axis=0, return_counts=True); fixed = np.zeros(m, bool); fixed[u[count != 2]] = True; fixed[f[~scan]] = True
    many = np.bincount(u.ravel(), minlength=m)[:, None]; size = np.zeros(m); [np.add.at(size, u[:, i], np.linalg.norm(at[u[:, 0]] - at[u[:, 1]], axis=1)) for i in (0, 1)]; far = np.minimum(.67 * size / np.maximum(many[:, 0], 1), (.10, .16, .25)[lods.index(o)])
    def flat():
        n = np.cross(at[f[:, 1]] - at[f[:, 0]], at[f[:, 2]] - at[f[:, 0]]); return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12), n
    lie = np.zeros((m, 3)); big = flat()[1]; [np.add.at(lie, f[:, i], big) for i in range(3)]
    for _ in range(3): wide = lie.copy(); np.add.at(wide, u[:, 0], lie[u[:, 1]]); np.add.at(wide, u[:, 1], lie[u[:, 0]]); lie = wide / (np.linalg.norm(wide, axis=1, keepdims=True) + 1e-12)
    fixed |= lie[:, 2] > -.15
    for turn in range(25):
        n = flat()[0]; bent = (n[p] * n[q]).sum(1) < BENT
        if turn == 0: before = bent.sum()
        s = np.zeros(m); s[f[np.unique(np.concatenate([p[bent], q[bent]]))]] = .5; s[line[bent]] = .7; s[fixed] = 0
        mid = np.zeros((m, 3)); np.add.at(mid, u[:, 0], at[u[:, 1]]); np.add.at(mid, u[:, 1], at[u[:, 0]]); mid /= np.maximum(many, 1); at += (mid - at) * s[:, None]
        d = at - was; w = np.linalg.norm(d, axis=1); over = w > far; at[over] = was[over] + d[over] * (far[over] / w[over])[:, None]
    n, big = flat(); after = ((n[p] * n[q]).sum(1) < BENT).sum(); moved = np.linalg.norm(at - was, axis=1); touched = moved > .001; near = np.zeros(m, bool); near[f[touched[f].any(1)]] = True
    N = np.zeros((m, 3)); g = f[scan]; [np.add.at(N, g[:, i], big[scan]) for i in range(3)]; N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    normal = np.empty(len(me.loops) * 3); me.corner_normals.foreach_get('vector', normal); normal = normal.reshape(-1, 3); corner = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', corner); corner = same[corner]; new = near[corner] & ~fixed[corner]; normal[new] = N[corner[new]]
    me.vertices.foreach_set('co', (v + (at - was)[same]).astype(np.float32).ravel()); me.update(); me.normals_split_custom_set(normal.tolist())
    print('FOLDS', o.name, 'folded edges', before, 'left', after, 'points moved', touched.sum(), 'of', m, 'cm', (np.percentile(moved[touched], (50, 90, 100)) * 100).round(1), flush=True)
bpy.ops.object.select_all(action='DESELECT')
for o in lods:
    o.select_set(True)
    for m in o.data.materials: m.name = m.name.split('.')[0]
print('FOLDS wrote', [len(o.data.polygons) for o in lods])
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, colors_type='LINEAR')
