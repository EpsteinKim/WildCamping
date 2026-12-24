"""Blender: pieces for the stew cut from our own fish (fish-art's trout and crucian), so that skin, back, belly and fins come with their real picture
and only the two small cut faces are drawn (steak_d.jpg from make_steak.py). Each piece 4.5 cm long at a 33 cm fish (a crucian at 25 cm), its cut
capped and the rim of the cap rounded by 2 mm; LOD at half. A second shape for when it is cooked: the skin drawn back 2.5 mm from each cut.
Materials: 0 the fish's own skin (its name, e.g. 'trout'), 1 'steak' for the cut faces.
blender --factory-startup -b -P Tools/make_chunks.py -- <folder with trout.fbx and crucian.fbx> Assets/Art/Camp"""
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix
args = sys.argv[sys.argv.index('--') + 1:]
src, out = os.path.abspath(args[0]), os.path.abspath(args[1])

def body(kind, lod=1):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=f'{src}/{kind}.fbx')
    o = bpy.data.objects[f'{kind}_LOD{lod}']  # the pot's small pieces from LOD1; the stone's, seen close and held, from LOD0
    for m in list(o.modifiers): o.modifiers.remove(m)  # its rest shape
    me = o.data.copy(); me.transform(o.matrix_world)
    return me

def piece(kind, me, start, length, real, name, fins=True):
    bm = bmesh.new(); bm.from_mesh(me)
    if not fins:
        # Without its fins: cut across, their stubs stood out as flat paper triangles; the holes where they sat are closed.
        fin = [i for i, m in enumerate(me.materials) if m and 'fin' in m.name]
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in fin], context='FACES')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    ys = [v.co.y for v in bm.verts]; lo, hi = min(ys), max(ys); full = hi - lo
    # Which end is the head: the tail is narrow (the fin is thin).
    near = lambda f: max((abs(v.co.x) for v in bm.verts if abs(v.co.y - (lo + f * full)) < 0.03 * full), default=0)
    head_low = near(0.12) > near(0.88)
    a = lo + start * full if head_low else hi - (start + length) * full
    b = a + length * full
    for y, keep_above in ((a, True), (b, False)):
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        r = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, y, 0), plane_no=(0, 1, 0), clear_inner=keep_above, clear_outer=not keep_above)
        edges = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
        f = bmesh.ops.holes_fill(bm, edges=edges, sides=0)['faces']
        for face in f: face.material_index = 1
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if f.material_index == 1], quad_method='BEAUTY', ngon_method='BEAUTY')
    # Everything to one skin material; fins too (one picture holds both).
    for f in bm.faces:
        if f.material_index != 1: f.material_index = 0
    # Round the rim of each cap by 2 mm.
    rim = [e for e in bm.edges if len(e.link_faces) == 2 and (e.link_faces[0].material_index == 1) != (e.link_faces[1].material_index == 1)]
    scale = real / full
    bmesh.ops.bevel(bm, geom=rim, offset=0.002 / scale, segments=2, affect='EDGES', profile=0.5)
    for f in bm.faces:
        if f.material_index > 1: f.material_index = 1
    # The cut faces show the steak picture: the oval of the cut onto its UV circle.
    uv = bm.loops.layers.uv.active
    xs = [v.co.x for v in bm.verts]; zs = [v.co.z for v in bm.verts]
    cx, cz = (min(xs) + max(xs)) / 2, (min(zs) + max(zs)) / 2; rx, rz = (max(xs) - min(xs)) / 2, (max(zs) - min(zs)) / 2
    for f in bm.faces:
        if f.material_index == 1:
            for l in f.loops: l[uv].uv = (0.5 + 0.455 * (l.vert.co.x - cx) / rx, 0.5 + 0.455 * (l.vert.co.z - cz) / rz)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mid = (a + b) / 2
    for v in bm.verts: v.co = (v.co - Vector((cx, mid, cz))) * scale
    def save(bm, suffix):
        m = bpy.data.meshes.new(name + suffix + '_LOD0'); bm.to_mesh(m)
        for mat in (kind, 'steak'): m.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat))
        o = bpy.data.objects.new(name + suffix + '_LOD0', m); bpy.context.scene.collection.objects.link(o)
        tris = sum(len(p.vertices) - 2 for p in m.polygons)
        if tris > 1100:  # 600 to 1200 triangles
            d0 = o.modifiers.new('d', 'DECIMATE'); d0.ratio = 1100 / tris
            bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
        lo_ = o.copy(); lo_.data = o.data.copy(); lo_.name = lo_.data.name = name + suffix + '_LOD1'; bpy.context.scene.collection.objects.link(lo_)
        d = lo_.modifiers.new('d', 'DECIMATE'); d.ratio = 0.5
        bpy.context.view_layer.objects.active = lo_; bpy.ops.object.select_all(action='DESELECT'); lo_.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); lo_.select_set(True)
        bpy.ops.export_scene.fbx(filepath=f'{out}/{name}{suffix}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
        print('CHUNK', name + suffix, [sum(len(p.vertices) - 2 for p in x.data.polygons) for x in (o, lo_)], 'triangles', tuple(round(d, 3) for d in o.dimensions))
        for x in (o, lo_): bpy.data.objects.remove(x)
    save(bm, '')
    # Cooked: the skin shrinks back 2.5 mm from each cut, so the face stands out a little; the cut face itself stays.
    cap = {v for f in bm.faces if f.material_index == 1 for v in f.verts}
    half = length * real / 2
    for v in bm.verts:
        if v in cap: continue
        d = half - abs(v.co.y)
        if d < 0.004: v.co.y -= math.copysign(0.0025 * (1 - d / 0.004), v.co.y)
    save(bm, '_cooked')
    bm.free()

trout = body('trout')
piece('trout', trout, 0.40, 0.136, 0.33, 'chunk_trout_mid')
piece('trout', trout, 0.66, 0.136, 0.33, 'chunk_trout_tail')
crucian = body('crucian')
piece('crucian', crucian, 0.42, 0.18, 0.25, 'chunk_crucian_mid')
# For the hot stone a fish too long for a row is cut across into two pieces with the skin on, 10 to 11 cm each at a 40 cm trout,
# lying on their flank (HotStone): behind the head and the middle; the tail end goes with the guts.
trout = body('trout', 0)
piece('trout', trout, 0.22, 0.26, 0.40, 'chunk_trout_stone_front', fins=False)
piece('trout', trout, 0.48, 0.26, 0.40, 'chunk_trout_stone_back', fins=False)
crucian = body('crucian', 0)
piece('crucian', crucian, 0.26, 0.30, 0.32, 'chunk_crucian_stone_front', fins=False)
piece('crucian', crucian, 0.56, 0.24, 0.32, 'chunk_crucian_stone_back', fins=False)
