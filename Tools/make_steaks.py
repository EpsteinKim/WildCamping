"""Blender: steaks for the hot stone, cut across from our own fish (fish-art's trout and crucian), 3 cm thick, to lie flat on a cut face as
trout and salmon steaks do in every pan. Two from each fish: one from behind the head, one from nearer the tail, both before the vent, so the
belly is open like a horseshoe with two thin flaps (the gut cavity), smaller in the one behind. Skin only on the wall round the section.
Axes as Heat.hlsl wants a cut piece: its thickness along x (the two cut faces look along +x and -x), the section's height along y, its width along z.
Materials: 0 'steak' for the cut faces and the skin wall alike (one picture: the section below v 0.5, the skin above, as the fillets had).
blender --factory-startup -b -P Tools/make_steaks.py -- <folder with trout.fbx and crucian.fbx> Assets/Art/Camp [render folder]"""
import bpy, bmesh, sys, os, math, json
from mathutils import Vector, Matrix
args = sys.argv[sys.argv.index('--') + 1:]
src, out = os.path.abspath(args[0]), os.path.abspath(args[1])
shots = os.path.abspath(args[2]) if len(args) > 2 else None

def body(kind):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=f'{src}/{kind}.fbx')
    o = bpy.data.objects[f'{kind}_LOD0']
    for m in list(o.modifiers): o.modifiers.remove(m)  # its rest shape
    me = o.data.copy(); me.transform(o.matrix_world)
    return me

def steak(me, at, thick, real, gut, name):
    """at: where the steak's middle is, as a fraction of the length from the snout; thick: metres; real: the fish's length in metres;
    gut: how wide the belly is open (1 just behind the head, less towards the vent, 0 none)."""
    bm = bmesh.new(); bm.from_mesh(me)
    fin = [i for i, m in enumerate(me.materials) if m and 'fin' in m.name]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in fin], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)  # where the fins sat: closed, so the cut is a solid
    ys = [v.co.y for v in bm.verts]; lo, hi = min(ys), max(ys); full = hi - lo
    near = lambda f: max((abs(v.co.x) for v in bm.verts if abs(v.co.y - (lo + f * full)) < 0.03 * full), default=0)
    head_low = near(0.12) > near(0.88)  # the tail end is narrow
    mid = lo + at * full if head_low else hi - at * full
    half = thick / 2 * full / real
    for y, keep_above in ((mid - half, True), (mid + half, False)):
        r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, y, 0), plane_no=(0, 1, 0), clear_inner=keep_above, clear_outer=not keep_above)
        bmesh.ops.holes_fill(bm, edges=[e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge)], sides=0)
    me2 = bpy.data.meshes.new(name); bm.to_mesh(me2); bm.free()
    print('CUT', name, len(me2.polygons), 'faces, fish', round(full, 3), 'long, steak', round(2 * half, 4))
    o = bpy.data.objects.new(name, me2); bpy.context.scene.collection.objects.link(o)
    xs = [v.co.x for v in me2.vertices]; zs = [v.co.z for v in me2.vertices]
    cx, W, z0, H = (min(xs) + max(xs)) / 2, max(xs) - min(xs), min(zs), max(zs) - min(zs)
    if gut > 0:
        # The gut cavity: an oval low in the section, and a slot from it through the belly, so the flaps hang apart a little.
        cut = bpy.data.meshes.new('cavity'); cb = bmesh.new()
        # One outline: the oval up to where the slot leaves it, down the slot through the belly skin, and back.
        a, b, zc, gap = 0.3 * gut * W, 0.25 * H * (0.6 + 0.4 * gut), z0 + 0.27 * H, 0.15 * W * (0.5 + 0.5 * gut)
        t1 = math.pi - math.asin(min(0.99, gap / a))
        n = 48
        shape = [(cx + a * math.sin(t), zc + b * math.cos(t)) for t in (-t1 + 2 * t1 * k / n for k in range(n + 1))]
        shape += [(cx + gap, z0 - 0.2 * H), (cx - gap, z0 - 0.2 * H)]
        A = [cb.verts.new((x, mid - 2 * half, z)) for x, z in shape]
        B = [cb.verts.new((x, mid + 2 * half, z)) for x, z in shape]
        cb.faces.new(A); cb.faces.new(B[::-1])
        for k in range(len(shape)): cb.faces.new((A[k], A[(k + 1) % len(shape)], B[(k + 1) % len(shape)], B[k]))
        bmesh.ops.triangulate(cb, faces=cb.faces[:], quad_method='BEAUTY', ngon_method='EAR_CLIP')
        bmesh.ops.recalc_face_normals(cb, faces=cb.faces); cb.to_mesh(cut); cb.free()
        co = bpy.data.objects.new('cavity', cut); bpy.context.scene.collection.objects.link(co)
        m = o.modifiers.new('gut', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = co; m.solver = 'EXACT'; m.use_self = True; m.use_hole_tolerant = True
        bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.modifier_apply(modifier='gut')
        bpy.data.objects.remove(co)
        low = [v.co.z for v in o.data.vertices if abs(v.co.x - cx) < gap * 0.5]
        print('GUT', name, len(o.data.polygons), 'faces; section z', round(z0, 4), round(z0 + H, 4), 'x', round(cx, 4), 'W', round(W, 4), '; lowest in the slot', round(min(low), 4) if low else None, 'cavity bottom', round(zc - b, 4))
    # Into metres, its middle at the origin, the thickness along x: the fish's length (y here) becomes x, its width (x) becomes y, height stays z
    # (Blender z is Unity y; the export flips the rest as the chunks' were).
    scale = real / full
    o.data.transform(Matrix.Translation((-cx, -mid, -(z0 + H / 2))))
    o.data.transform(Matrix.Scale(scale, 4))
    o.data.transform(Matrix.Rotation(-math.pi / 2, 4, 'Z'))
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    cap = lambda f: abs(f.normal.x) > 0.9 and abs(abs(sum(v.co.x for v in f.verts) / 3) - thick / 2) < 0.002
    rim = [e for e in bm.edges if len(e.link_faces) == 2 and cap(e.link_faces[0]) != cap(e.link_faces[1])]
    bmesh.ops.bevel(bm, geom=rim, offset=0.0015, segments=2, affect='EDGES', profile=0.5)
    # Only the steak itself: crumbs the cut left (a fin root, a sliver) go.
    parts, seen = [], set()
    for f in bm.faces:
        if f in seen: continue
        part, todo = [], [f]; seen.add(f)
        while todo:
            g = todo.pop(); part.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h not in seen: seen.add(h); todo.append(h)
        parts.append(part)
    parts.sort(key=len)
    bmesh.ops.delete(bm, geom=[f for part in parts[:-1] for f in part], context='FACES')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # UV: the two cut faces on the section's picture (v below 0.5, both alike), the wall round them on the skin's (above 0.5), by its angle
    # round the middle and its place across the thickness.
    uv = bm.loops.layers.uv.verify()
    ys = [v.co.y for v in bm.verts]; zs = [v.co.z for v in bm.verts]
    w, h = max(ys) - min(ys), max(zs) - min(zs); k = min(0.94 / h, 0.47 / w)
    for f in bm.faces:
        if abs(f.normal.x) > 0.7:
            for l in f.loops: l[uv].uv = (0.5 + l.vert.co.z * k, 0.25 + l.vert.co.y * k)
        else:
            us = [math.atan2(l.vert.co.z, l.vert.co.y) / (2 * math.pi) + 0.5 for l in f.loops]
            if max(us) - min(us) > 0.5: us = [u + 1 if u < 0.5 else u for u in us]  # across the seam: the picture repeats
            for l, u in zip(f.loops, us): l[uv].uv = (u, 0.5 + 0.5 * min(1, max(0, l.vert.co.x / thick + 0.5)))
    bm.to_mesh(o.data); bm.free()
    o['k'] = k
    o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get('steak') or bpy.data.materials.new('steak'))
    tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if tris > 2400:
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = 2400 / tris
        bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
    print('STEAK', name, sum(len(p.vertices) - 2 for p in o.data.polygons), 'triangles', tuple(round(d * 100, 1) for d in o.dimensions), 'cm')
    return o

def export(o):
    o.rotation_euler = (0, 0, 0); o.location = (0, 0, 0)
    o.name = o.data.name = o.name + '_LOD0'
    lo_ = o.copy(); lo_.data = o.data.copy(); lo_.name = lo_.data.name = o.name.replace('_LOD0', '_LOD1'); bpy.context.scene.collection.objects.link(lo_)
    d = lo_.modifiers.new('d', 'DECIMATE'); d.ratio = 0.5
    bpy.context.view_layer.objects.active = lo_; bpy.ops.object.select_all(action='DESELECT'); lo_.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); lo_.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f"{out}/{o.name.replace('_LOD0', '')}.fbx", use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    bpy.data.objects.remove(lo_)

def render(objs, path):
    """Grey form: from above at the cook's angle and from low at the side, under one soft light."""
    scn = bpy.context.scene
    for x in scn.objects: x.hide_render = x not in objs
    scn.render.engine = 'BLENDER_WORKBENCH'
    scn.display.shading.light = 'STUDIO'; scn.display.shading.color_type = 'SINGLE'; scn.display.shading.single_color = (0.6, 0.6, 0.6)
    scn.display.shading.show_cavity = True
    scn.render.resolution_x, scn.render.resolution_y = 1000, 640
    for i, o in enumerate(objs):  # lying flat on a cut face, side by side, each turned a little
        o.rotation_euler = (0, math.pi / 2, 0.5 * i - 0.3); o.location = (0.13 * i - 0.13 * (len(objs) - 1) / 2, 0.04 * (i % 2), 0)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scn.collection.objects.link(cam); scn.camera = cam
    cam.data.lens = 50
    for tag, at, aim in (('above', (0, -0.22, 0.36), (0, 0.01, 0)), ('low', (0, -0.42, 0.1), (0, 0, 0.01)), ('top', (0, -0.001, 0.42), (0, 0, 0))):
        cam.location = at
        cam.rotation_euler = (Vector(aim) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
        scn.render.filepath = f'{path}-{tag}.png'
        bpy.ops.render.render(write_still=True)

made = []
for kind, real, front, back in (('trout', 0.40, 0.31, 0.47), ('crucian', 0.30, 0.36, 0.52)):
    me = body(kind)
    a = steak(me, front, 0.03, real, 1.0, f'steak_{kind}_front')
    b = steak(me, back, 0.03, real, 0.7, f'steak_{kind}_back')
    if shots: render([a, b], f'{shots}/steak_{kind}_grey')
    for o in (a, b): export(o)
