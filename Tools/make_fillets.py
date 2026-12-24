"""Blender: fillets for the hot stone cut from our own fish (fish-art's trout and crucian): one flank between the head and the tail, its fins off,
the cut faces closed, so the skin keeps that fish's own picture and spots and only the flesh is drawn (FoodBuilder.Flesh paints it).
Per fish: fillet_<kind>.fbx with fillet_<kind>_100, _64 and _34 (what is left after bites from the head end), about 1,000 triangles,
and fillet_<kind>_atlas.png / fillet_<kind>_atlas_n.png, 512 x 512: below the middle the flesh (colour left to FoodBuilder), above it the fish's own
skin picture squeezed to half its height. Alpha says how far in from the edge a place lies (0 at the rim): there it browns first (Heat.hlsl).
UV: flesh u 0 at the tail end to 1 at the head end, t = 0.25 + 0.235 v, v -1 belly to 1 back; skin: its island of the fish's own UV, turned so that its length runs along u, in the upper half.
FoodBuilder turns them into its own frame (flesh to -x, skin to +x, head to +z) and adds the cooked shape.
blender --factory-startup -b -P Tools/make_fillets.py -- <folder with trout.fbx, trout_d.jpg, trout_n.jpg, crucian...> Assets/Art/Camp"""
import bpy, bmesh, sys, os
import numpy as np
from mathutils import Vector, Matrix
args = sys.argv[sys.argv.index('--') + 1:]
src, out = os.path.abspath(args[0]), os.path.abspath(args[1])
SIZE = 512

def body(kind):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=f'{src}/{kind}.fbx')
    o = bpy.data.objects[f'{kind}_LOD0']  # LOD1 squeezes half of a flank's UV into thin strips
    for m in list(o.modifiers): o.modifiers.remove(m)  # its rest shape
    me = o.data.copy(); me.transform(o.matrix_world)
    fins = [i for i, m in enumerate(me.materials) if m and 'fin' in m.name]
    return me, fins

def cut(bm, co, no, keep_front):
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    r = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=co, plane_no=no, clear_inner=keep_front, clear_outer=not keep_front)
    edges = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
    for f in bmesh.ops.holes_fill(bm, edges=edges, sides=0)['faces']: f.material_index = 1
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if f.material_index == 1 and len(f.verts) > 3], quad_method='BEAUTY', ngon_method='BEAUTY')

def mend(bm):
    """No face without area, and none whose UV is a point or a line (check_asset): the caps at the cuts got one u all over (flesh_uv runs along
    the length). Such a face gets a tiny flat mapping of its own round the UV it had, so it still samples the same texels."""
    bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')  # judged as triangles (check_asset)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_area() <= 1e-6 * max(e.calc_length() for e in f.edges)], context='FACES')  # needles too, as check_asset counts them (here before scaling)
    uv = bm.loops.layers.uv.active
    mended = 0
    for f in bm.faces:
        q = [l[uv].uv.copy() for l in f.loops]
        area = abs(sum(q[i].x * q[i - 1].y - q[i - 1].x * q[i].y for i in range(len(q)))) / 2
        if area > 1e-7: continue
        c = sum(q, Vector((0, 0))) / len(q)
        for l, o in zip(f.loops, ((0, 0), (0.001, 0), (0, 0.001))): l[uv].uv = (c.x + o[0], c.y + o[1])  # a sliver of a texel, never flat
        mended += 1
    return mended

def fillet(kind, head_cut, tail_cut):
    me, fins = body(kind)
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in fins], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    for f in bm.faces: f.material_index = 0
    ys = [v.co.y for v in bm.verts]; lo, hi = min(ys), max(ys); full = hi - lo
    near = lambda f: max((abs(v.co.x) for v in bm.verts if abs(v.co.y - (lo + f * full)) < 0.03 * full), default=0)
    head_low = near(0.12) > near(0.88)  # the tail end is the narrow one
    sign = 1 if head_low else -1
    head = lo + head_cut * full if head_low else hi - head_cut * full
    tail = lo + tail_cut * full if head_low else hi - tail_cut * full
    # Behind the gill cover the knife goes in on a slant, the back further forward than the belly (photographs of trout fillets), not square.
    zs0 = [v.co.z for v in bm.verts]; zc0 = (min(zs0) + max(zs0)) / 2
    cut(bm, (0, head, zc0), (0, sign * 0.94, -0.34), True)   # the normal points to the tail: keep behind the head
    cut(bm, (0, tail, 0), (0, sign, 0), False)  # keep before the tail
    mid = [v.co.x for v in bm.verts]; cx = (min(mid) + max(mid)) / 2
    cut(bm, (cx + 0.01 * full, 0, 0), (1, 0, 0), True)  # one flank, cut 3 mm off the middle line, clear of the holes where the fins sat: through them the edge was a saw, closed they stood up as plates
    # Only the fillet itself: a scrap of the crucian's fin root, left loose by the cuts, stood up beside it as a thin plate.
    islands, seen = [], set()
    for f in bm.faces:
        if f in seen: continue
        part, todo = [], [f]; seen.add(f)
        while todo:
            g = todo.pop(); part.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h not in seen: seen.add(h); todo.append(h)
        islands.append(part)
    islands.sort(key=len)
    bmesh.ops.delete(bm, geom=[f for part in islands[:-1] for f in part], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    print('ISLANDS', kind, [len(p) for p in islands])
    zs = [v.co.z for v in bm.verts]; zmid, zhalf = (min(zs) + max(zs)) / 2, (max(zs) - min(zs)) / 2
    uv = bm.loops.layers.uv.active
    def flesh_uv(f, uv=uv):
        for l in f.loops:
            u = (l.vert.co.y - tail) / (head - tail); v = (l.vert.co.z - zmid) / zhalf
            l[uv].uv = (min(max(u, 0), 1), 0.25 + 0.235 * min(max(v, -1), 1))
    # The skin keeps its own UV island, cut out of the fish's picture and turned so that its length runs along u (twice the texels along it).
    # By the UV area: a few faces at the seams along the back and the belly are squeezed into strips across the other islands.
    pts, wts = [], []
    for f in bm.faces:
        if f.material_index: continue
        q = [l[uv].uv for l in f.loops]
        area = abs(sum(q[i].x * q[i - 1].y - q[i - 1].x * q[i].y for i in range(len(q)))) / 2
        pts += [(p.x, p.y) for p in q]; wts += [area] * len(q)
    pts, wts = np.array(pts), np.array(wts)
    def share(x, at):
        o = np.argsort(x); c = np.cumsum(wts[o]); return x[o][np.searchsorted(c, at * c[-1])]
    u0, u1, v0, v1 = share(pts[:, 0], 0.01), share(pts[:, 0], 0.99), share(pts[:, 1], 0.01), share(pts[:, 1], 0.99)
    pad = 0.03 * max(u1 - u0, v1 - v0); box = (max(u0 - pad, 0), min(u1 + pad, 1), max(v0 - pad, 0), min(v1 + pad, 1))
    for f in bm.faces:
        if f.material_index == 1: flesh_uv(f)
        else:
            for l in f.loops:
                u, v = l[uv].uv
                l[uv].uv = (min(max((v - box[2]) / (box[3] - box[2]), 0), 1), 0.5 + 0.5 * min(max((u - box[0]) / (box[1] - box[0]), 0), 1))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    print('OPEN EDGES', kind, sum(1 for e in bm.edges if e.is_boundary))
    # Down to about 1,100 triangles (the rim kept by a vertex group drew long flaps; the saw came from the cut through the fin bases, now off the middle).
    rim = [v.index for v in bm.verts if len({f.material_index for f in v.link_faces}) > 1]
    m = bpy.data.meshes.new('whole'); bm.to_mesh(m); bm.free()
    o = bpy.data.objects.new('whole', m); bpy.context.scene.collection.objects.link(o)
    tris = sum(len(p.vertices) - 2 for p in m.polygons)
    d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, 1100 / tris); d.use_collapse_triangulate = True
    # The rim between skin and flesh decimated with the rest went zig-zag (a saw along a crucian's belly): it keeps its points.
    free = o.vertex_groups.new(name='free'); free.add(list(range(len(m.vertices))), 1.0, 'REPLACE'); free.add(rim, 0.0, 'REPLACE'); d.vertex_group = 'free'
    bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
    bm = bmesh.new(); bm.from_mesh(o.data); bpy.data.objects.remove(o)
    uv = bm.loops.layers.uv.active
    print('MENDED', kind, mend(bm))
    atlas(kind, bm, uv, box)
    objs = []
    full_len = abs(head - tail)
    for left in (1.0, 0.64, 0.34):
        b = bm.copy()
        if left < 1:
            cut(b, (0, tail + (head - tail) * left, 0), (0, sign, 0), True)
            for f in b.faces:
                if f.material_index == 1: flesh_uv(f, b.loops.layers.uv.active)
            mend(b)
        name = f'fillet_{kind}_{round(left * 100)}'
        m = bpy.data.meshes.new(name); b.to_mesh(m); b.free()
        # At the size it has in the game (FoodBuilder.FilletLong, 16.5 cm for the whole one): FoodBuilder scales it so anyway, and check_asset
        # reads the picture's density at this size.
        m.transform(Matrix.Scale(0.165 / full_len, 4))
        o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); objs.append(o)
        print('FILLET', name, sum(len(p.vertices) - 2 for p in m.polygons), 'triangles', tuple(round(d, 3) for d in o.dimensions))
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/fillet_{kind}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    bm.free()

def raster(bm, uv, which):
    """Mask of the UV triangles of faces with material `which`, SIZE x SIZE, row 0 at v 0."""
    mask = np.zeros((SIZE, SIZE), bool)
    for f in bm.faces:
        if f.material_index != which: continue
        p = [Vector(l[uv].uv) * SIZE for l in f.loops]
        for i in range(1, len(p) - 1):
            a, b, c = p[0], p[i], p[i + 1]
            x0, x1 = int(max(min(a.x, b.x, c.x) - 1, 0)), int(min(max(a.x, b.x, c.x) + 1, SIZE - 1))
            y0, y1 = int(max(min(a.y, b.y, c.y) - 1, 0)), int(min(max(a.y, b.y, c.y) + 1, SIZE - 1))
            if x1 < x0 or y1 < y0: continue
            X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y)
            if abs(d) < 1e-9: continue
            l1 = ((b.y - c.y) * (X - c.x) + (c.x - b.x) * (Y - c.y)) / d
            l2 = ((c.y - a.y) * (X - c.x) + (a.x - c.x) * (Y - c.y)) / d
            inside = (l1 >= -0.02) & (l2 >= -0.02) & (1 - l1 - l2 >= -0.02)
            mask[y0:y1 + 1, x0:x1 + 1] |= inside
    return mask

def inward(mask):
    """How far each texel lies inside the mask, 0 at its rim to 1 at its middle (chamfer distance)."""
    big = 1e6
    d = np.where(mask, big, 0.0)
    for _ in range(SIZE // 2):
        nd = d.copy()
        nd[1:, :] = np.minimum(nd[1:, :], d[:-1, :] + 1); nd[:-1, :] = np.minimum(nd[:-1, :], d[1:, :] + 1)
        nd[:, 1:] = np.minimum(nd[:, 1:], d[:, :-1] + 1); nd[:, :-1] = np.minimum(nd[:, :-1], d[:, 1:] + 1)
        nd = np.where(mask, nd, 0.0)
        if np.array_equal(nd, d): break
        d = nd
    d[d >= big] = 0
    return d / max(d.max(), 1)

def picture(path, box, w, h, normal):
    """The box (u0, u1, v0, v1) of a picture, turned (its v along the new u), w x h."""
    im = bpy.data.images.load(path); W, H = im.size
    px = np.array(im.pixels[:], dtype=np.float32).reshape(H, W, 4)
    bpy.data.images.remove(im)
    part = px[int(box[2] * H):int(box[3] * H), int(box[0] * W):int(box[1] * W)].transpose(1, 0, 2).copy()
    if normal: part[..., [0, 1]] = part[..., [1, 0]]  # turned: what sloped along u now slopes along v
    t = bpy.data.images.new('t', part.shape[1], part.shape[0], alpha=True, float_buffer=True)
    t.pixels.foreach_set(part.ravel()); t.scale(w, h)
    out = np.array(t.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(t)
    return out

def save(px, path, linear):
    h, w = px.shape[:2]
    im = bpy.data.images.new(os.path.basename(path), w, h, alpha=True, float_buffer=False, is_data=linear)
    im.pixels.foreach_set(px.astype(np.float32).ravel())
    im.filepath_raw = path; im.file_format = 'PNG'; im.save()
    bpy.data.images.remove(im)

def atlas(kind, bm, uv, box):
    colour = np.zeros((SIZE, SIZE, 4), np.float32); normal = np.zeros((SIZE, SIZE, 4), np.float32)
    normal[...] = (0.5, 0.5, 1, 1)
    colour[SIZE // 2:] = picture(f'{src}/{kind}_d.jpg', box, SIZE, SIZE // 2, False)
    normal[SIZE // 2:] = picture(f'{src}/{kind}_n.jpg', box, SIZE, SIZE // 2, True)
    # Browns first within a quarter of the way in from the rim, as the old drawn fillet did (its edge over |v| 0.45 to 1).
    near = np.zeros((SIZE, SIZE), np.float32)
    for which in (0, 1):
        m = raster(bm, uv, which)
        if os.environ.get('FILLET_DEBUG'): save(np.dstack([m, m, m, np.ones_like(m)]).astype(np.float32), f'{os.environ["FILLET_DEBUG"]}/mask_{kind}_{which}.png', True)
        near = np.maximum(near, np.clip(inward(m) / 0.6, 0, 1) * m)
    near = near ** 0.7
    colour[..., 3] = near
    print('ATLAS', kind, 'skin texels', int((near[SIZE // 2:] > 0).sum()), 'flesh texels', int((near[:SIZE // 2] > 0).sum()))
    save(colour, f'{out}/fillet_{kind}_atlas.png', False)
    save(normal, f'{out}/fillet_{kind}_atlas_n.png', True)

fillet('trout', 0.24, 0.90)  # on to where the tail narrows: the belly edge curves up to it, not a plank with ruled edges
fillet('crucian', 0.30, 0.86)  # long as a fillet is; the anal fin's base is closed now (holes_fill), no grey notch
