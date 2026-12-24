"""Blender: steaks for the hot stone, cut across from our own fish (fish-art's trout and crucian), 3 cm thick, to lie flat on a cut face as
trout and salmon steaks do in every pan. Two from each fish: one from behind the head, one from nearer the tail, both before the vent, so the
belly is open like a horseshoe with two thin flaps (the gut cavity), smaller in the one behind. Skin only on the wall round the section.
Axes as Heat.hlsl wants a cut piece: its thickness along x (the two cut faces look along +x and -x), the section's height along y, its width along z.
One material, one picture per kind (Tools/make_steak_faces.py): the two steaks' sections side by side below v 0.5 (both cut faces alike), the
skin of their walls above it, as the fillets had. Each steak also comes bitten once and twice, from the belly towards the back where the hand holds it.
Writes <out>/steak_<kind>.fbx and <out>/steak_<kind>.json (the sections' outlines, spines and skin for the picture).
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
    if o.data.shape_keys: o.shape_key_clear()  # its mouth and gills move by shape keys: kept, they undid every later change (a decimate would not apply)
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
        # One outline: the oval up to where the slot leaves it, down the slot through the belly wall (about 1 cm of it), whose ends are rounded
        # (the flaps of the photographs end round and a centimetre thick, nearly together, not in points), and back.
        a, b = 0.22 * gut * W, 0.19 * H * (0.6 + 0.4 * gut)
        zc, gap, r = z0 + 0.12 * H + b, 0.11 * W * (0.5 + 0.5 * gut), 0.09 * W
        t1 = math.pi - math.asin(min(0.99, gap / a))
        n = 48
        shape = [(cx + a * math.sin(t), zc + b * math.cos(t)) for t in (-t1 + 2 * t1 * k / n for k in range(n + 1))]
        for side in (1, -1):  # right then left: down the slot wall, round the flap's end, out below the belly
            arc = [(cx + side * (gap + r - r * math.cos(f * math.pi / 16)), z0 + r - r * math.sin(f * math.pi / 16)) for f in range(9)]
            low = [(cx + side * (gap + r + W), z0 - 0.3 * H)]
            shape += arc + low if side > 0 else (low + arc[::-1])
        A = [cb.verts.new((x, mid - 2 * half, z)) for x, z in shape]
        B = [cb.verts.new((x, mid + 2 * half, z)) for x, z in shape]
        cb.faces.new(A); cb.faces.new(B[::-1])
        for k in range(len(shape)): cb.faces.new((A[k], A[(k + 1) % len(shape)], B[(k + 1) % len(shape)], B[k]))
        bmesh.ops.triangulate(cb, faces=cb.faces[:], quad_method='BEAUTY', ngon_method='EAR_CLIP')
        bmesh.ops.recalc_face_normals(cb, faces=cb.faces); cb.to_mesh(cut); cb.free()
        cut.materials.append(bpy.data.materials.get('lining') or bpy.data.materials.new('lining'))  # the gut's wall: its own dark lining in the picture
        co = bpy.data.objects.new('cavity', cut); bpy.context.scene.collection.objects.link(co)
        m = o.modifiers.new('gut', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = co; m.solver = 'EXACT'; m.use_self = True; m.use_hole_tolerant = True; m.material_mode = 'TRANSFER'
        bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.modifier_apply(modifier='gut')
        bpy.data.objects.remove(co)
        low = [v.co.z for v in o.data.vertices if abs(v.co.x - cx) < gap * 0.5]
        print('GUT', name, len(o.data.polygons), 'faces; section z', round(z0, 4), round(z0 + H, 4), 'x', round(cx, 4), 'W', round(W, 4), '; lowest in the slot', round(min(low), 4) if low else None, 'cavity bottom', round(zc - b, 4))
    tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if tris > 1500:  # before the rim is rounded: decimated after it, the rim came out in dark teeth
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = 1500 / tris
        bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
    # Into metres, its middle at the origin, the thickness along x: the fish's length (y here) becomes x, its width (x) becomes y, height stays z
    # (Blender z is Unity y; the export flips the rest as the chunks' were).
    scale = real / full
    o.data.transform(Matrix.Translation((-cx, -mid, -(z0 + H / 2))))
    o.data.transform(Matrix.Scale(scale, 4))
    o.data.transform(Matrix.Rotation(-math.pi / 2, 4, 'Z'))
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0002)  # welded: the cut left slivers along the rim
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    bm.normal_update()
    cap = lambda f: abs(f.normal.x) > 0.9 and abs(abs(sum(v.co.x for v in f.verts) / 3) - thick / 2) < 0.002
    rim = [e for e in bm.edges if len(e.link_faces) == 2 and cap(e.link_faces[0]) != cap(e.link_faces[1])]
    bmesh.ops.bevel(bm, geom=rim, offset=0.002, segments=3, affect='EDGES', profile=0.5, clamp_overlap=True)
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
    if volume(bm) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])  # the fish's own winding came through the cuts inside out
    bm.normal_update()
    for f in bm.faces: f.smooth = abs(f.normal.x) < 0.9  # the wall and the rounded rim smooth, the cut faces flat
    bm.to_mesh(o.data); bm.free()
    bpy.context.view_layer.update()  # the bounding box (dimensions) is only measured anew then
    print('STEAK', name, sum(len(p.vertices) - 2 for p in o.data.polygons), 'triangles', tuple(round(d * 100, 1) for d in o.dimensions), 'cm')
    o['H'], o['W'], o['T'] = o.dimensions.z, o.dimensions.y, thick
    return o

def volume(bm):
    bm.verts.ensure_lookup_table(); o = bm.verts[0].co
    return sum((f.verts[0].co - o).dot((f.verts[1].co - o).cross(f.verts[2].co - o)) for f in bm.faces if len(f.verts) == 3)

def around(co):
    """Where on the wall, 0 to 1 round the section, from the belly's slit (the seam) over the back and down again."""
    return (math.atan2(co.z, co.y) + math.pi / 2) / (2 * math.pi) % 1

def skin_of(o):
    """The fish's own picture along the wall (its UVs from the fish, before they are replaced): for the skin strip of the atlas."""
    me = o.data; uv = me.uv_layers.active.data; got = []
    for p in me.polygons:
        n = p.normal
        if abs(n.x) > 0.7: continue
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            got.append((round(around(co), 4), round(min(1, max(0, co.x / o['T'] + 0.5)), 3), round(uv[li].uv[0], 4), round(uv[li].uv[1], 4)))
    return sorted(got)

def bitten(o, deep, name):
    """A copy with a bite out of it from the belly up to `deep` of the height: two jaws' worth side by side, the edge a little torn.
    The exact boolean sometimes tears or empties the steak where the cut runs through its own vertices: then again, a hair further on."""
    for tries in range(8):
        b = bite_once(o, deep + 0.0007 * tries, name, 0.6 * tries)
        bm = bmesh.new(); bm.from_mesh(b.data)
        faces, gaps = len(bm.faces), sum(len(e.link_faces) != 2 for e in bm.edges)
        bm.free()
        if faces > 200 and gaps == 0 and faces < len(o.data.polygons):
            print('BITTEN', name, faces, 'faces', 'after', tries + 1, 'tries')
            return b
        bpy.data.objects.remove(b)
    raise RuntimeError('no clean bite for ' + name)

def bite_once(o, deep, name, turn):
    H, W, T = o['H'], o['W'], o['T']
    zc, rz = -H / 2 + deep - 0.16 * H, 0.16 * H
    out = [(-W, -H), (W, -H), (W, zc)]
    for cy in (0.22 * W, -0.22 * W):
        a = 0.42 * W
        t0 = 0.0 if cy > 0 else math.acos(max(-1, min(1, (0 - cy) / a)))
        t1 = math.acos(max(-1, min(1, (0 - cy) / a))) if cy > 0 else math.pi
        for k in range(0 if cy > 0 else 1, 17):  # the two jaws meet once, not twice in one point
            t = t0 + (t1 - t0) * k / 16
            r = 1 + 0.025 * math.sin(t * 17 + cy * 300) + 0.015 * math.sin(t * 41)  # teeth marks, not a saw
            out.append((cy + a * math.cos(t) * r, zc + rz * math.sin(t) * r))
    out.append((-W, zc))
    cut = bpy.data.meshes.new('bite'); cb = bmesh.new()
    A = [cb.verts.new((-T, y, z)) for y, z in out]; B = [cb.verts.new((T, y, z)) for y, z in out]
    cb.faces.new(A); cb.faces.new(B[::-1])
    for k in range(len(out)): cb.faces.new((A[k], A[(k + 1) % len(out)], B[(k + 1) % len(out)], B[k]))
    bmesh.ops.triangulate(cb, faces=cb.faces[:], quad_method='BEAUTY', ngon_method='EAR_CLIP')
    bmesh.ops.recalc_face_normals(cb, faces=cb.faces)
    bmesh.ops.rotate(cb, verts=cb.verts, cent=(0, 0, zc), matrix=Matrix.Rotation(math.radians(turn), 3, 'X'))
    cb.to_mesh(cut); cb.free()
    cut.materials.append(bpy.data.materials.get('bite') or bpy.data.materials.new('bite'))
    co = bpy.data.objects.new('bite', cut); bpy.context.scene.collection.objects.link(co)
    b = o.copy(); b.data = o.data.copy(); b.name = b.data.name = name; bpy.context.scene.collection.objects.link(b)
    if 'bite' not in [m.name for m in b.data.materials if m]: b.data.materials.append(bpy.data.materials.get('bite') or bpy.data.materials.new('bite'))
    m = b.modifiers.new('bite', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = co; m.solver = 'EXACT'; m.material_mode = 'TRANSFER'
    bpy.context.view_layer.objects.active = b; bpy.ops.object.select_all(action='DESELECT'); b.select_set(True); bpy.ops.object.modifier_apply(modifier='bite')
    bpy.data.objects.remove(co)
    bm = bmesh.new(); bm.from_mesh(b.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    bm.to_mesh(b.data); bm.free()
    return b

def lay_uv(o, slot, k):
    """Cut faces and bitten faces on the section's picture of this slot (u 0.5 wide, v below 0.5), the wall on its skin strip above."""
    bite = [i for i, m in enumerate(o.data.materials) if m and m.name.startswith('bite')]
    lining = [i for i, m in enumerate(o.data.materials) if m and m.name.startswith('lining')]
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        if abs(f.normal.x) > 0.7:
            for l in f.loops: l[uv].uv = (0.25 + 0.5 * slot + l.vert.co.z * k, 0.25 + l.vert.co.y * k)
        elif f.material_index in lining:  # the gut's wall: the dark lining patch in the picture's corner
            for l in f.loops: l[uv].uv = (0.975 + 0.015 * (l.vert.co.x / o['T']), 0.015 + 0.01 * (l.vert.co.z * k))
        elif f.material_index in bite:  # the bitten face stands across the section: the flesh where it stood, spread over its depth
            for l in f.loops: l[uv].uv = (0.25 + 0.5 * slot + (l.vert.co.z + 0.4 * l.vert.co.x) * k, 0.25 + (l.vert.co.y + 0.4 * l.vert.co.x) * k)
        else:
            us = [around(l.vert.co) for l in f.loops]
            if max(us) - min(us) > 0.5: us = [max(us)] * len(us)  # the face over the seam: one colour
            for l, u in zip(f.loops, us): l[uv].uv = (0.5 * slot + 0.5 * min(0.999, u), 0.5 + 0.5 * min(1, max(0, l.vert.co.x / o['T'] + 0.5)))
        f.material_index = 0
    bm.to_mesh(o.data); bm.free()
    while len(o.data.materials) > 1: o.data.materials.pop()
    o.data.materials[0] = bpy.data.materials.get('steak') or bpy.data.materials.new('steak')

def caps_of(o):
    """The section's triangles in UV, for the picture's mask."""
    me = o.data; uv = me.uv_layers.active.data
    return [[[round(uv[li].uv[0], 5), round(uv[li].uv[1], 5)] for li in p.loop_indices] for p in me.polygons if p.normal.x > 0.7]

def export(objs, path):
    """All of a kind in one file: each whole steak with a LOD at half (for the check; the stone draws LOD0 only) and its two bitten shapes."""
    sel = []
    for o in objs:
        o.rotation_euler = (0, 0, 0); o.location = (0, 0, 0); sel.append(o)
        if o.name.endswith('_LOD0'):
            lo_ = o.copy(); lo_.data = o.data.copy(); lo_.name = lo_.data.name = o.name.replace('_LOD0', '_LOD1'); bpy.context.scene.collection.objects.link(lo_)
            d = lo_.modifiers.new('d', 'DECIMATE'); d.ratio = 0.5
            bpy.context.view_layer.objects.active = lo_; bpy.ops.object.select_all(action='DESELECT'); lo_.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
            sel.append(lo_)
    bpy.ops.object.select_all(action='DESELECT')
    for o in sel: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE', add_leaf_bones=False)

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

for kind, real, front, back, spine in (('trout', 0.40, 0.31, 0.47, 0.62), ('crucian', 0.30, 0.36, 0.52, 0.56)):
    me = body(kind)
    pair = [steak(me, front, 0.03, real, 1.0, f'steak_{kind}_front'), steak(me, back, 0.03, real, 0.7, f'steak_{kind}_back')]
    k = min(0.47 / max(o['H'] for o in pair), 0.47 / max(o['W'] for o in pair))
    info = {'kind': kind, 'k': k, 'slots': []}
    shapes = []
    for slot, o in enumerate(pair):
        skin = skin_of(o)
        b1, b2 = bitten(o, 0.34 * o['H'], o.name + '_bite1'), bitten(o, 0.58 * o['H'], o.name + '_bite2')
        for x in (o, b1, b2): lay_uv(x, slot, k)
        info['slots'].append({'name': o.name, 'cap': caps_of(o), 'spine': [0.25 + 0.5 * slot + (spine - 0.5) * o['H'] * k, 0.25], 'skin': skin,
                              'size_cm': [round(o['T'] * 100, 1), round(o['W'] * 100, 1), round(o['H'] * 100, 1)]})
        print('BITES', o.name, [sum(len(p.vertices) - 2 for p in x.data.polygons) for x in (o, b1, b2)], 'triangles')
        o.name = o.data.name = o.name + '_LOD0'
        shapes += [o, b1, b2]
    if shots: render(shapes[0::3], f'{shots}/steak_{kind}_grey'); render([shapes[1], shapes[2]], f'{shots}/steak_{kind}_bites')
    export(shapes, f'{out}/steak_{kind}.fbx')
    json.dump(info, open(f'{out}/steak_{kind}.json', 'w'))
