"""Blender: mends the far shapes (LOD1 and on) of finished props in place, for props whose sources are not at hand: loose points, empty faces, stored normals that decimation left pointing the wrong way, a LOD1 over half of LOD0. LOD0 is written back as it was.
Tools/blender.sh --factory-startup -b -P Tools/mend_lods.py -- <file.fbx> ..."""
import bpy, bmesh, math, sys

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)

for path in sys.argv[sys.argv.index('--') + 1:]:
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
    bpy.ops.import_scene.fbx(filepath=path)
    lods = sorted((o for o in bpy.context.selected_objects if o.type == 'MESH'), key=lambda o: o.name)
    for o in lods:
        o.data.transform(o.matrix_world); o.parent = None; o.matrix_world.identity()
    was = [tris(o) for o in lods]
    for before, o in zip(lods, lods[1:]):
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        if tris(o) * 2 > tris(before):
            m = o.modifiers.new('d', 'DECIMATE'); m.ratio = .49 * tris(before) / tris(o); bpy.ops.object.modifier_apply(modifier='d')
        if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
        b = bmesh.new(); b.from_mesh(o.data)
        bmesh.ops.dissolve_degenerate(b, dist=1e-5, edges=b.edges); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS')
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        left = set(b.faces)
        while left:   # a closed part that decimation folded can still come out inside out: its volume tells
            part, todo = set(), [left.pop()]
            while todo:
                f = todo.pop(); part.add(f)
                for g in {g for e in f.edges for g in e.link_faces} & left: left.discard(g); todo.append(g)
            if all(len(e.link_faces) == 2 for f in part for e in f.edges) and sum(v[0].co.dot(v[i].co.cross(v[i + 1].co)) for f in part for v in [f.verts[:]] for i in range(1, len(v) - 1)) < 0: bmesh.ops.reverse_faces(b, faces=list(part))
        b.to_mesh(o.data); b.free()
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
    for o in list(bpy.context.scene.objects): o.select_set(o in lods)
    print('MENDED', path, was, [tris(o) for o in lods])
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
