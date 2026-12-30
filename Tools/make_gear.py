"""Blender: the hatchet (a scan, its edge honed) and the sleeping bag with its pillow (blown up and sewn down by simulation, its folds baked).
blender --factory-startup -b -P Tools/make_gear.py -- <folder of Tools/camp/fetch.py> Assets/Art/Camp [hatchet] [bag] [cup] [look <folder>]"""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; src, kit.out = os.path.abspath(args[0]), os.path.abspath(args[1]); clean()

def painted(o, weights, size):
    """A number per vertex as a picture on the model's own layout."""
    m = material('bake_paint'); m.use_nodes = True; t = m.node_tree; a = o.data.attributes.new('w', 'FLOAT', 'POINT'); a.data.foreach_set('value', np.asarray(weights, np.float32)); n = t.nodes.new('ShaderNodeAttribute'); n.attribute_name = 'w'; e = t.nodes.new('ShaderNodeEmission'); t.links.new(n.outputs['Fac'], e.inputs[0]); t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0])
    i = bpy.data.images.new('w', size, size, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; p = t.nodes.new('ShaderNodeTexImage'); p.image = i; t.nodes.active = p; o.data.materials.clear(); o.data.materials.append(m); scene.render.engine = 'CYCLES'; scene.cycles.samples = 1; only(o); bpy.ops.object.bake(type='EMIT', margin=6); a = np.empty(size * size * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(size, size, 4)[..., 0]

if 'hatchet' in args:
    folder = src + '/wooden_axe_02'; clean()
    with bpy.data.libraries.load(folder + '/wooden_axe_02.blend') as (a, b): b.objects = a.objects
    o = next(x for x in b.objects if x and x.type == 'MESH'); scene.collection.objects.link(o); bpy.context.view_layer.update(); o.data.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix(); P = np.array([v.co[:] for v in o.data.vertices])
    # 42 cm long once the game has enlarged it by 1.35; the hand holds it at (0, 0, -.035), two fingers' breadth above its end.
    k = .42 / 1.35 / (P[:, 2].max() - P[:, 2].min()); lift = -.078 - P[:, 2].min() * k; grip = np.abs(P[:, 2] * k + lift + .035) < .02; mid = (P[grip].min(0) + P[grip].max(0)) / 2 * k; move(o, Matrix.Translation((-mid[0], -mid[1], lift)) @ Matrix.Scale(k, 4)); o.data.materials.clear(); o.data.materials.append(material('hatchet'))
    fine = copy(o, 'fine'); s = fine.modifiers.new('s', 'SUBSURF'); s.subdivision_type = 'SIMPLE'; s.levels = 3; only(fine); bpy.ops.object.modifier_apply(modifier='s'); Q = np.array([v.co[:] for v in fine.data.vertices]); head = Q[:, 1] < -.012; z = np.round(Q[:, 2] / .002).astype(int); low = {h: Q[z == h, 1].min() for h in np.unique(z)}; far = Q[:, 1] - np.array([low[h] for h in z]); blade = Q[:, 1].min(); w = np.where((Q[:, 1] < blade + .036), np.clip(1 - far / .026, 0, 1), 0)
    N = 2048; edge = painted(fine, w, N); bpy.data.objects.remove(fine); T = folder + '/textures/wooden_axe_02_'; c = linear(picture(T + 'diff_2k.jpg')[..., :3]); n = picture(T + 'nor_gl_2k.exr')[..., :3]; rough = picture(T + 'rough_2k.exr')[..., 0]; metal = picture(T + 'metal_2k.exr')[..., 0]; rng = np.random.default_rng(2)
    c = mix(c, c * 3.4 + .015, metal)   # worn iron sends back about a third of the light; the scan's was near black
    ragged = edge + .05 * noise(rng, (N, N), 5, 5); honed = np.maximum(ease(.5, .58, ragged), .55 * ease(.0, .5, ragged) * (edge > .01));   # the ground bevel, and the cheeks above it rubbed bright by wood
    steel = np.array((.46, .455, .44)) * (1 + .1 * noise(rng, (N, N), 1, 14) + .08 * noise(rng, (N, N), 14, 1))[..., None]; c = mix(c, steel, honed * .92); smooth = np.clip(1 - rough, 0, 1); smooth = smooth * (1 - honed) + honed * np.clip(.62 + .06 * noise(rng, (N, N), 1, 14), .3, .8)
    k = mask(np.ones((N, N)), smooth); k[..., 0] = np.maximum(metal, honed); save('hatchet_d.jpg', srgb(c)); save('hatchet_n.jpg', n); save('hatchet_m.png', k); distances('hatchet', o, (4200, 1000, 220))

# ---------------------------------------------------------------- the sleeping bag
ZIP = (1.00, 1.42)   # where its zip lies in the picture, 24 mm by 40 cm, beside it a spot of brass
WIDE, LONG, LAYOUT = .80, 1.98, 2.06   # the picture is LAYOUT metres wide and high: the top, beside it the underside, then the pillow
def sewn(name, wide, long, step, seams, blow, shape, spare, frames, floor_, at, mat, u0, v0, under):
    """Two sheets sewn round the rim and along the seams, then filled."""
    nx, ny = round(wide / step), round(long / step); V, F, U, E = [], [], [], []; W = nx + 1; size = W * (ny + 1)
    for k in range(2):
        for j in range(ny + 1):
            for i in range(W):
                x, y = (i / nx - .5) * wide, (j / ny - .5) * long; q = shape(x, y); V.append((q[0], q[1], .014 * (k - .5) * (0 if i in (0, nx) or j in (0, ny) else 1) + .001 * perlin.noise(Vector((x * 9, y * 9, k * 5)))))
                if i < nx and j < ny:
                    c = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; c = c if k else c[::-1]; F.append([k * size + b * W + a for a, b in c]); U += [((a * step + (u0 if k else under[0])) / LAYOUT, (b * step + (v0 if k else under[1])) / LAYOUT) for a, b in c]
    rows = [round(ny * s) for s in seams]; E = [(j * W + i, size + j * W + i) for j in rows for i in range(1, nx)]
    weld = lambda i: i - size if i >= size and ((i - size) % W in (0, nx) or (i - size) // W in (0, ny)) else i; F = [[weld(i) for i in f] for f in F]
    m = bpy.data.meshes.new(name); m.from_pydata(V, E, F); m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(U, np.float32).ravel()); m.materials.append(material(mat)); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); o.location = at
    bpy.ops.mesh.primitive_plane_add(size=6, location=(0, 0, floor_)); ground = bpy.context.object; ground.modifiers.new('c', 'COLLISION'); ground.collision.thickness_outer = .002; ground.collision.cloth_friction = 20
    c = o.modifiers.new('cloth', 'CLOTH'); s = c.settings; s.quality = 8; s.mass = .02; s.tension_stiffness = s.compression_stiffness = 12; s.shear_stiffness = 3; s.bending_stiffness = .03; s.air_damping = 2; s.effector_weights.gravity = .5; s.use_pressure = True; s.uniform_pressure_force = blow; s.use_sewing_springs = True; s.sewing_force_max = 40; s.shrink_min = -spare; c.collision_settings.distance_min = .003; c.point_cache.frame_end = frames
    for i in range(1, frames + 1): scene.frame_set(i)
    b = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); b.transform(o.matrix_world); low = np.percentile([v.co.z for v in b.vertices], 12)
    for v in b.vertices: v.co.z = floor_ + max(v.co.z - low, 0)   # pressed flat where it lies
    r = bpy.data.objects.new(name, b); scene.collection.objects.link(r)
    P = np.array([v.co[:] for v in b.vertices])
    for x in (o, ground): bpy.data.objects.remove(x)
    g = bmesh.new(); g.from_mesh(b); [g.edges.remove(e) for e in list(g.edges) if not e.link_faces]; [g.verts.remove(v) for v in list(g.verts) if not v.link_faces]; g.to_mesh(b); g.free(); b.polygons.foreach_set('use_smooth', [True] * len(b.polygons)); print('SEWN', name, P.min(0).round(3), P.max(0).round(3), flush=True); return r, P[:size].reshape(ny + 1, W, 3), rows

WOOL, WIDTH = (.92, .09, .70, .80), (1.45, 1.55)   # where the blanket lies in the picture (the bag's underside, which is cut away), and its true size
def thrown(bag):
    """A wool blanket thrown over the foot of the bag. By simulation it crimped like paper (two tries); so it is laid over the measured heights of what lies below, pushed together into thick round folds that run aslant, fork and die away."""
    from mathutils.bvhtree import BVHTree
    nx, ny = 100, 110; below = BVHTree.FromPolygons([v.co.copy() for v in bag.data.vertices], [tuple(q.vertices) for q in bag.data.polygons]); step = .015; gx, gy = np.arange(-.8, .8, step), np.arange(-1.4, .4, step); H = np.full((len(gy), len(gx)), .004)
    for j, y in enumerate(gy):
        for i, x in enumerate(gx): hit = below.ray_cast(Vector((x, y, 1)), Vector((0, 0, -1)))[0]; H[j, i] = max(hit.z if hit else .004, .034 if abs(x) < .35 and y > -1.03 else .004)
    k = np.exp(-(np.arange(-9, 10) / 2.6) ** 2 / 2); k /= k.sum(); wide = np.max([np.roll(H, (a, b), (0, 1)) for a in (-2, -1, 0, 1, 2) for b in (-2, -1, 0, 1, 2)], 0)   # stiff as it is it bridges every hollow
    near = H.copy()   # where it ends over the bag it hangs into the seams: stiff there too, its hem stood in the air
    for ax in (0, 1): near = np.apply_along_axis(lambda q: np.convolve(np.pad(q, 9, mode='edge'), k, 'valid'), ax, near)
    for ax in (0, 1): wide = np.apply_along_axis(lambda q: np.convolve(np.pad(q, 9, mode='edge'), k, 'valid'), ax, wide)
    flat = np.clip((-.02 - gy) / .16, 0, 1)[:, None]; wide = wide - flat * np.maximum(0, wide - .045) * .6   # and weighs the filling down; as high as the bag puffs up it looked like somebody lying there
    top = np.clip((gy + .10) / .16, 0, 1)[:, None]; wide = wide * (1 - top) + near * top
    def ground(x, y): a, b = np.clip((x - gx[0]) / step, 0, len(gx) - 1.001), np.clip((y - gy[0]) / step, 0, len(gy) - 1.001); i, j = int(a), int(b); a, b = a - i, b - j; return (wide[j, i] * (1 - a) + wide[j, i + 1] * a) * (1 - b) + (wide[j + 1, i] * (1 - a) + wide[j + 1, i + 1] * a) * b
    P, F, U = np.zeros((ny + 1, nx + 1, 3)), [], []; pn = lambda *q: perlin.noise(Vector(q))
    for j in range(ny + 1):
        for i in range(nx + 1):
            u, v = i / nx - .5, j / ny - .5; x, y = u * 1.10 * (1 - .10 * v) + .045 * pn(v * 3, 1.3, 2) + .02 * pn(v * 9, 4.3, 2), v * 1.16 + .09 * pn(u * 2.6, 7.1, 4) + .02 * pn(u * 8, 2.1, 4); round_ = max(0, abs(u) - .42) * max(0, abs(v) - .42) / .0064; x, y = x * (1 - .06 * round_), y * (1 - .06 * round_); a = .13; x, y = x * math.cos(a) - y * math.sin(a) - .03, x * math.sin(a) + y * math.cos(a) - .50
            fold = 0
            for turn, much, seed, tight in ((.62, .058, 3, 2.8), (1.25, .044, 11, 3.4)):
                t = turn + .5 * pn(x * 1.3, y * 1.3, seed); q, l = math.sin(turn) * x + math.cos(turn) * y + .08 * (t - turn), math.cos(turn) * x - math.sin(turn) * y; n = pn(q * tight, l * .8, seed + .5); some = min(1, max(0, .75 + 1.7 * pn(x * 1.7, y * 1.7, seed + 40))); fold = max(fold, much * some * math.exp(-(n / .085) ** 2)) + .25 * min(fold, much * some * math.exp(-(n / .085) ** 2))
            fold += .012 * pn(x * 5, y * 5, 9) + .004 * pn(x * 13, y * 13, 9); hem = min(.5 - abs(u), .5 - abs(v)) * 1.1; fold *= .12 + .88 * float(ease(0, .13, hem))
            fold += .018 * float(ease(.355, .385, v + .012 * pn(u * 4, 3, 3))) * float(ease(.505, .47, v)) # turned over once at the top
            P[j, i] = x, y, max(ground(x, y) + .009 - .006 * float(ease(.40, .49, v)) + fold, .013)
            if i < nx and j < ny: F.append((j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i)); U += [((WOOL[0] + WOOL[2] * p / nx) / LAYOUT, (WOOL[1] + WOOL[3] * r / ny) / LAYOUT) for p, r in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
    w = mesh('wool', P.reshape(-1, 3), F, U, ['bag'], sharp=180); print('WOOL', P.min((0, 1)).round(3), P.max((0, 1)).round(3), flush=True)
    # The rim is hemmed, the cloth folded over in itself: 2 cm thick and round.
    loop = np.concatenate([P[::2, 0], P[-1, ::2], P[::-2, -1], P[0, ::-2]]); loop = np.array([p for i, p in enumerate(loop) if i == 0 or np.linalg.norm(p - loop[i - 1]) > .004]); rim = tube(loop, .0105, 6, 'bag', caps=False, flat=(1.4, .8)); [setattr(q, 'uv', ((WOOL[0] + .3 + .02 * (q.uv[0] % 1)) / LAYOUT, (WOOL[1] + .4 + .02 * (q.uv[1] % 1)) / LAYOUT)) for q in rim.data.uv_layers[0].data]
    return w, rim

if 'bag' in args:
    clean(); scene.frame_set(1); n = 9; seams = [i / n for i in range(1, n)]; stir = lambda x, y, k: perlin.noise(Vector((x * 2.4, y * 1.9, k)))   # nobody lays it out straight: the seams wander
    narrow = lambda x, y: (x * (1 - .26 * max(0, -y / (LONG / 2)) ** 1.6 - .06 * max(0, y / (LONG / 2) - .7)) + .020 * stir(0, y, 3.), y + .022 * math.sin(x * 4) * max(0, y) + .055 * stir(x, y, 7.) * (1 - (2 * abs(y) / LONG) ** 6))
    bag, rim, rows = sewn('bag', WIDE, LONG, .0110, seams, 5, narrow, .10, 80, .012, (0, 0, .03), 'bag', .02, .03, (.86, .03))
    # Its upper layer is thrown back towards the foot at the head: below the fold the filling is two layers thick, above it one, and nobody shakes it out evenly.
    FOLD, BACK, SLANT = .46, .36, -.17; settle = lambda x, y, z: .012 + (z - .012) * (1 - .42 * float(ease(FOLD - .05, FOLD + .04, y - SLANT * x))) * (1 + .42 * perlin.noise(Vector((x * 3.1, y * 3.3, 8))) + .25 * perlin.noise(Vector((x * 7, y * 6, 2)))) * (1 - .22 * math.exp(-(x / .17) ** 2) * float(ease(.5, .1, abs(y + .1)))) if z > .012 else z   # and flatter where one lay
    # A zip and its tape hold the sides nearly straight: a filled bag of cloth alone draws in at every seam and gets a rim like a leaf's.
    pull = []
    for col, way in ((0, -1), (-1, 1)):
        ys, xs = rim[:, col, 1].copy(), rim[:, col, 0].copy(); k = np.exp(-(np.arange(-40, 41) / 15.) ** 2 / 2); even = np.convolve(np.pad(xs, 40, mode='reflect', reflect_type='odd'), k / k.sum(), 'valid'); o_ = np.argsort(ys); pull.append((way, ys[o_], xs[o_], (.95 * (even - xs))[o_]))
    def straight(q):
        for way, ys, xs, d in pull:
            if q[0] * way > 0: side = np.interp(q[1], ys, xs + d); q[0] += np.interp(q[1], ys, d) * min(1, abs(q[0] / np.interp(q[1], ys, xs))) ** 4; q[0] = way * min(way * q[0], way * side)   # and no puff hangs over it
    for v in bag.data.vertices: straight(v.co); v.co.z = settle(*v.co)
    for q in rim.reshape(-1, 3): straight(q); q[2] = settle(*q)
    # The seams hold two layers of filling together, they do not reach the ground: smoothed along the bag they stay grooves, and the tubes no longer end in points at its sides.
    nx, ny = rim.shape[1] - 1, rim.shape[0] - 1; size = (nx + 1) * (ny + 1); top_ = [bag.data.vertices[size + (j - 1) * (nx - 1) + i - 1] for j in range(1, ny) for i in range(1, nx)]; G = rim[..., 2].copy(); G[1:ny, 1:nx] = np.array([v.co.z for v in top_]).reshape(ny - 1, nx - 1)
    k = np.exp(-(np.arange(-24, 25) / 8.) ** 2 / 2); k /= k.sum(); level = np.apply_along_axis(lambda q: np.convolve(np.pad(q, 24, mode='edge'), k, 'valid'), 0, G); share = np.clip(np.minimum(np.arange(nx + 1), nx - np.arange(nx + 1)) / 2., 0, 1)[None, :]; G2 = G + (level - G) * .62 * share
    for v, z in zip(top_, G2[1:ny, 1:nx].ravel()):
        x, y = v.co.x, v.co.y; w = abs(perlin.noise(Vector((x * 9 + y * 3, y * 15, 1)))) + .6 * abs(perlin.noise(Vector((x * 21, y * 26 - x * 7, 4)))); v.co.z = z + (.007 - .019 * w) * min(1, max(0, z - .02) / .04)   # crumpled: folds a few centimetres long, sharp in their valleys
    def cut(o, gone):
        b = bmesh.new(); b.from_mesh(o.data); uv = b.loops.layers.uv.active; bmesh.ops.delete(b, geom=[f for f in b.faces if gone(f, sum((l[uv].uv for l in f.loops), Vector((0, 0))) / len(f.loops) * LAYOUT)], context='FACES'); b.to_mesh(o.data); b.free()
    cut(bag, lambda f, at: .90 < at.x < .82 + WIDE and .07 < at.y < LONG - .01)   # the side it lies on, which nobody sees
    flap, turned, _ = sewn('flap', WIDE - .10, BACK, .0110, [1 / 3, 2 / 3], 7, lambda x, y: (x, y + .015 * math.sin(x * 5 + 1)), .05, 60, 0, (0, 0, .02), 'bag', .91, .95, (.91, .95)); half_ = round((WIDE - .10) / .0110) * round(BACK / .0110); cut(flap, lambda f, at: f.index < half_)
    from mathutils.bvhtree import BVHTree
    under_ = BVHTree.FromPolygons([v.co.copy() for v in bag.data.vertices], [tuple(q.vertices) for q in bag.data.polygons]); spots = [(a, b) for a in (-.04, 0, .04) for b in (-.05, -.02, .02, .05)]
    def drape(x, y):
        # Whoever got out took the corner by the zip and threw it across: folded over a slanting line, the cloth above it is mirrored in that line and hangs over the far side.
        v = .5 - y / BACK; way = Vector((1, SLANT)).normalized(); q = Vector((x, (FOLD + SLANT * x) * (1 - v) + (FOLD + BACK) * v - FOLD)); q = 2 * q.dot(way) * way - q; x, y = q.x, q.y + FOLD
        hits = [under_.ray_cast(Vector((x + a, min(y + b, FOLD + SLANT * x - .06), 1)), Vector((0, 0, -1)))[0] for a, b in spots]; z = [h.z for h in hits if h is not None] or [.012]; side = float(ease(.27, .33, abs(x))); z = np.mean(z) * (1 - side) + max(z) * side - .010 * (1 - side) + .004 * side   # along its sides it lies on top of the tubes, or they come through
        loose = float(ease(.02, .25, v)); z += .020 * loose * max(0, perlin.noise(Vector(((x + y) * 3.2, (x - y) * 9, 2)))) # it fell as it would: a few slack folds run aslant
        over_ = float(ease(.39, .49, abs(x))); return x, y, z * (1 - over_) + .012 * over_
    for o_ in ([v.co for v in flap.data.vertices], turned.reshape(-1, 3)):
        for q in o_: x, y, z = drape(q[0], q[1]); q[0] = x; q[1] = y; q[2] = q[2] * .8 + z
    top = max(v.co.z for v in bag.data.vertices if abs(v.co.y - .8) < .14)
    pillow, piped, _ = sewn('pillow', .30, .44, .0095, [], 9, lambda x, y: (x, y), .03, 60, 0, (0, 0, .02), 'pillow', 1.72, .05, (1.72, .55))
    for v in pillow.data.vertices: d = math.hypot(v.co.x / .10, v.co.y / .12); v.co.z -= .022 * math.exp(-d * d) * (v.co.z > .03)   # where the head lay
    seam_ = np.concatenate([piped[::2, 0], piped[-1, ::2], piped[::-2, -1], piped[0, ::-2]]); seam_ = np.array([p for i, p in enumerate(seam_) if i == 0 or np.linalg.norm(p - seam_[i - 1]) > .004]); piping = tube(seam_, .0032, 5, 'pillow', caps=False); [setattr(q, 'uv', ((1.76 + .2 * (q.uv[0] % 1)) / LAYOUT, (.10 + .2 * (q.uv[1] % 1)) / LAYOUT)) for q in piping.data.uv_layers[0].data]; piping.data.transform(Matrix.Translation((0, .80, top - .030)) @ Matrix.Rotation(.10, 4, 'X') @ Matrix.Rotation(math.pi / 2 + .06, 4, 'Z'))
    move(pillow, Matrix.Translation((0, .80, top - .030)) @ Matrix.Rotation(.10, 4, 'X') @ Matrix.Rotation(math.pi / 2 + .06, 4, 'Z'))
    # Binding round the rim, a zip's slider with its cord.
    loop = np.concatenate([rim[::2, 0], rim[-1, ::2], rim[::-2, -1], rim[0, ::-2]]); loop = np.array([p for i, p in enumerate(loop) if i == 0 or np.linalg.norm(p - loop[i - 1]) > .004]); band = tube(loop, .0052, 6, 'bag', caps=False, flat=(1, .7)); [setattr(q, 'uv', ((1.74 + .1 * (q.uv[0] % 1)) / LAYOUT, (1.90 + .1 * (q.uv[1] % 1)) / LAYOUT)) for q in band.data.uv_layers[0].data]
    hem = np.concatenate([turned[::-2, 0], turned[0, ::2], turned[::2, -1]]); hem = np.array([p for i, p in enumerate(hem) if i == 0 or np.linalg.norm(p - hem[i - 1]) > .004]); edge = tube(hem, .0052, 6, 'bag', caps=False, flat=(1, .7)); [setattr(q, 'uv', ((1.74 + .1 * (q.uv[0] % 1)) / LAYOUT, (1.90 + .1 * (q.uv[1] % 1)) / LAYOUT)) for q in edge.data.uv_layers[0].data]; band = join('band', [band, edge, piping])
    # The zip: from the fold down one side and round the foot, its tape flat outside the rim; the slider stands where the bag was opened.
    down = round((FOLD + SLANT * WIDE / 2 - .05 + LONG / 2) / .0110); way = np.concatenate([rim[down:0:-2, -1], rim[0, ::-2][:22]]); way = np.array([p for i, p in enumerate(way) if i == 0 or np.linalg.norm(p - way[i - 1]) > .006]); d = np.gradient(way, axis=0); out_ = np.stack([-d[:, 1], d[:, 0], 0 * d[:, 0]], -1); out_ /= np.linalg.norm(out_, axis=1)[:, None]; far = np.r_[0, np.cumsum(np.linalg.norm(np.diff(way, axis=0), axis=1))]
    V = np.stack([way + out_ * w + np.array((0, 0, z)) for w, z in ((-.004, .001), (.010, .0035), (.022, -.002))], 1).reshape(-1, 3); V[:, 2] = np.maximum(V[:, 2], .004); F, U = [], []
    for i in range(len(way) - 1):
        base = math.floor(far[i] / .4) * .4
        for k, (a, b) in enumerate(((0, .012), (.012, .024))): F.append((i * 3 + k, i * 3 + k + 1, i * 3 + k + 4, i * 3 + k + 3)); U += [((ZIP[0] + a_) / LAYOUT, (ZIP[1] + f - base) / LAYOUT) for a_, f in ((a, far[i]), (b, far[i]), (b, far[i + 1]), (a, far[i + 1]))]
    tape = mesh('zip', V, F, U, ['bag'], sharp=180); at = way[0] + out_[0] * .010 + np.array((0, 0, .006)); t_ = d[0] / np.linalg.norm(d[0]); lug = lambda q: ((ZIP[0] + .05 + .01 * q[0]) / LAYOUT, (ZIP[1] + .02 + .01 * q[1]) / LAYOUT)
    slide = tube([at - t_ * .010, at - t_ * .006, at + t_ * .004, at + t_ * .009], [.0045, .0075, .0065, .004], 8, 'bag', flat=(1, .5)); hang = tube(curve([at + t_ * .004 + np.array((0, 0, .003)), at + out_[0] * .014 + np.array((0, 0, .002)), at + out_[0] * .036 - t_ * .008 + np.array((0, 0, -.004)), at + out_[0] * .052 + t_ * .006 + np.array((0, 0, -.009))], 3), .0021, 5, 'bag')
    for o_, to in ((slide, lug), (hang, lambda q: ((1.76 + .02 * (q[0] % 1)) / LAYOUT, (1.92 + .02 * (q[1] % 1)) / LAYOUT))): [setattr(q, 'uv', to(q.uv)) for q in o_.data.uv_layers[0].data]
    band = join('band', [band, tape, slide, hang])
    wool, woolrim = thrown(bag); band = join('band', [band, woolrim])
    # What lies under it nobody sees: its triangles are the blanket's now.
    over_all = BVHTree.FromPolygons([v.co.copy() for v in wool.data.vertices], [tuple(q.vertices) for q in wool.data.polygons]); hid = lambda q: all(over_all.ray_cast(Vector((q.x + a, q.y + b, -1)), Vector((0, 0, 1)))[0] is not None for a in (-.05, .05) for b in (-.05, .05))
    for v in bag.data.vertices:
        up = over_all.ray_cast(Vector((v.co.x, v.co.y, -1)), Vector((0, 0, 1)))[0]
        if up is not None: v.co.z = min(v.co.z, up.z - .008)   # pressed down by it, nowhere through it
    for o_ in (bag, band):
        b = bmesh.new(); b.from_mesh(o_.data); uv = b.loops.layers.uv.active; own = lambda f: o_ is band and WOOL[0] <= f.loops[0][uv].uv.x * LAYOUT <= WOOL[0] + WOOL[2] and WOOL[1] <= f.loops[0][uv].uv.y * LAYOUT <= WOOL[1] + WOOL[3]
        bmesh.ops.delete(b, geom=[f for f in b.faces if not own(f) and hid(f.calc_center_median())], context='FACES'); b.to_mesh(o_.data); b.free()
    high = join('high', [copy(bag, 'h1'), copy(pillow, 'h2'), copy(flap, 'h3'), copy(wool, 'h4')]); bag = join('bag', [bag, flap]); lows = [join('bag', [thinned(bag, 'bag', 2400), thinned(wool, 'w', 2800)]), thinned(pillow, 'p', 1000)]; low = join('low', [copy(q) for q in lows]); N = 2048; made = bake(low, high, 'bag', N, .006); [bpy.data.objects.remove(x) for x in (high, low)]
    # Colours: rust nylon with a soft sheen, darker where hands and mud reach, pale on the puffs; the pillow in undyed flannel.
    rng = np.random.default_rng(5); j, i = (np.mgrid[0:N, 0:N] + .5) / N * LAYOUT; m = lambda *r: noise(rng, (N, N), *r); on = i > 1.71; band_ = on & (j > 1.85); y = (j - .03) / LONG; mm = (LAYOUT * 1000 / N,) * 2
    c = np.where(on[..., None], linear(np.array((166, 156, 134)) / 255), linear(np.array((112, 74, 52)) / 255)) * np.ones((N, N, 1)); line = np.zeros((N, N)); 
    for r in rows:
        d = (j - .03 - r * .0110); t = np.exp(-(d / .0016) ** 2) * (~on); line = np.maximum(line, t * (np.abs((i / .0075) % 1 - .5) * 2 < .62))
    # The lining: old checked flannel.
    lining = ~on & ((j > .03 + LONG / 2 + FOLD - .03 + SLANT * np.where(i < .84, i - .42, 0)) | ((i > .87) & (j > .93) & (j < .97 + BACK))); weft = lambda t: ease(.018, .015, np.abs((t / .085) % 1 - .5) * .085); fine_ = lambda t: ease(.0016, .0010, np.abs(((t / .085) + .5) % 1 - .5) * .085)
    check = linear(np.array((158, 138, 104)) / 255) * np.ones((N, N, 1)); red = linear(np.array((104, 44, 34)) / 255); dark = linear(np.array((52, 56, 48)) / 255)
    for t in (i, j): check = mix(check, red, weft(t) * .5); check = mix(check, dark, fine_(t) * .55)
    c = np.where(lining[..., None], check, c); line = line * ~lining
    ao = np.where(band_, 1, np.clip(made['AO'][..., 0], 0, 1)); c = mix(c, c * 1.32, np.clip((ao - .75) * 1.6 + .12 * m(60, 60), 0, .7)); c = c * (1 + .012 * m(1.2, 1.2) + .02 * m(12, 12))[..., None]; c = mix(c, c * np.array((.62, .56, .5)), np.clip(.12 * m(110, 110) + .04 * m(25, 25) + .25 * ease(.22, 0, y) * ~on, 0, .6)); c = mix(c, linear(np.array((188, 140, 98)) / 255), line * .6)
    c = np.where(band_[..., None], np.array((.028, .024, .021)) * (1 + .1 * m(2, 2))[..., None], c); wr = -1.1 * np.abs(m(16, 11)) - .5 * np.abs(m(6, 5)); near = np.exp(-(np.abs(((j - .03) / LONG * 9 + .5) % 1 - .5) / .16) ** 2) * ~on; height = wr * .4 + near * m(26, 3.4) * .55 - 1.1 * line
    height -= on * (1.3 * np.abs(m(30, 9)) ** .7 + .8 * np.abs(m(8, 22)) ** .7)
    # Thin cloth sewn down over down: crisp little creases run out from the seams across every tube.
    height -= (.12 + 1.0 * near) * ~on * (1.5 * np.abs(m(24, 5)) ** .7 + .7 * np.abs(m(11, 2.4)) ** .7)
    # Tape and teeth of brass, 5 mm apart, one side's between the other's.
    zu, zv = i - ZIP[0], j - ZIP[1]; zone = (zu > -.01) & (zu < .036) & (zv > -.02) & (zv < .46); spot = (np.abs(zu - .05) < .013) & (np.abs(zv - .02) < .03); row_ = np.abs(((zv + .0025 * (zu > .012)) / .005) % 1 - .5) < .30; teeth = zone & (np.abs(zu - .012) < .0042) & row_; brass = teeth | spot
    c = np.where(zone[..., None], np.array((.030, .025, .021)) * (1 + .2 * m(.8, 2))[..., None], c); c = np.where(brass[..., None], np.array((.44, .31, .14)) * (1 + .18 * m(2, 2))[..., None], c); ao = np.where(zone | spot, np.where(teeth | ~(np.abs(zu - .012) < .0046), 1, .35), ao); height = np.where(zone | spot, 1.2 * teeth, height)
    # The blanket: grey fulled wool of undyed yarns, two dark bands at each end, whipped round with dark yarn, napped and pilled; no shine.
    wu, wv = (i - WOOL[0]) / WOOL[2], (j - WOOL[1]) / WOOL[3]; woolen = (wu > -.012) & (wu < 1.012) & (wv > -.012) & (wv < 1.012); g = linear(np.array((122, 113, 98)) / 255) * (1 + .06 * m(1, 1) + .03 * m(2.5, 2.5) + .05 * m(.6, 9) + .05 * m(9, .6) + .07 * m(50, 50))[..., None]; end = np.minimum(wv, 1 - wv) * WIDTH[1] + .0012 * m(30, 30)
    stripe = ease(.119, .121, end) * ease(.191, .189, end) + ease(.214, .216, end) * ease(.241, .239, end); g = mix(g, linear(np.array((70, 34, 30)) / 255) * (1 + .12 * m(1, 1))[..., None], np.clip(stripe, 0, 1) * .9); g = mix(g, g * np.array((.72, .66, .58)), np.clip(.15 + .25 * m(70, 70), 0, .5)); g = mix(g, g * 1.5, ease(1.9, 2.8, m(1.2, 1.2)) * .5)
    c = np.where(woolen[..., None], g * (.55 + .45 * ao)[..., None], c); height = np.where(woolen, .22 * m(1, 1) + .16 * m(2.2, 2.2) + .3 * m(9, 9), height)
    save('bag_d.jpg', srgb(c)); save('bag_n.jpg', over(made['NORMAL'], bumps(height, mm))); k = mask(ao, np.where(brass, .5, np.clip(.29 + .04 * m(20, 20) - .15 * (on | lining) - .24 * woolen, .05, .5))); k[..., 0] = brass; k[..., 2] = 1; save('bag_m.png', k)
    # A mat of closed foam, worn round at its corners, curling a little at the foot.
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=8, y_subdivisions=24, size=2); mat = bpy.context.object; mat.data.materials.append(material('mat')); move(mat, Matrix.Diagonal((.34, 1.02, 1, 1))); b = bmesh.new(); b.from_mesh(mat.data); bmesh.ops.bevel(b, geom=[v for v in b.verts if len(v.link_faces) == 1], offset=.07, segments=6, profile=.5, affect='VERTICES'); b.to_mesh(mat.data); b.free(); apply(mat, 'SOLIDIFY', thickness=.014, offset=-1)
    apply(mat, 'BEVEL', width=.004, segments=2, limit_method='ANGLE')
    for v in mat.data.vertices: v.co.z += .0125 + .020 * max(0, (v.co.y - .9) / .12) ** 2 + .005 * perlin.noise(v.co * 5)
    for p in mat.data.polygons:
        for l in p.loop_indices: v = mat.data.vertices[mat.data.loops[l].vertex_index].co; mat.data.uv_layers[0].data[l].uv = (v.x + v.z, v.y + v.z)
    mat.data.polygons.foreach_set('use_smooth', [True] * len(mat.data.polygons)); thin = lambda a, b, d, e: join('bag', [join('bag', [thinned(bag, 'bag', a * .45), thinned(wool, 'w', a * .55)]) if a != 5600 else copy(lows[0], 'bag'), thinned(pillow, 'p', b) if b != 1000 else copy(lows[1], 'p'), thinned(band, 'b', d), thinned(mat, 'm', e)])
    lods = [thin(5600, 1000, 2150, 450), thin(2600, 420, 500, 200), thin(480, 110, 60, 40)]; lods[2].data.set_sharp_from_angle(angle=math.radians(70)); [bpy.data.objects.remove(x) for x in (bag, wool, pillow, band, mat, *lows)]; export('bag', lods)

if 'cup' in args:
    # The flask's cup: steel outside, cream enamel within and over its rolled rim, by which one knows it for a cup from where one stands.
    clean(); turn = [(0, 0), (.026, 0), (.029, .002), (.0345, .050), (.0353, .0532), (.0366, .0542), (.0373, .0561), (.0367, .0579), (.0352, .0585), (.0339, .0577), (.0330, .0556), (.0325, .050), (.027, .004), (.0255, .0032), (0, .003)]; K = 40
    V = [(r * math.cos(k / K * math.tau), r * math.sin(k / K * math.tau), z) for r, z in turn for k in range(K)]; F = [(i * K + k, i * K + (k + 1) % K, (i + 1) * K + (k + 1) % K, (i + 1) * K + k) for i in range(len(turn) - 1) for k in range(K)]
    cup = mesh('cup', V, F, [(a / K, b / 14) for i in range(len(turn) - 1) for k in range(K) for a, b in ((k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1))], ['steel', 'enamel'], [int(i > 2) for i in range(len(turn) - 1) for k in range(K)])
    b = bmesh.new(); b.from_mesh(cup.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(cup.data); b.free(); distances('cup', cup, (900, 400, 120))

if 'look' in args:
    clean(); [bpy.data.meshes.remove(m) for m in list(bpy.data.meshes)]; folder = args[args.index('look') + 1]; sky((.8, 0, .9), 4.2)
    for n, at, turn in (('hatchet', (.62, -.5, .09), 0), ('bag', (0, 0, 0), 0)):
        was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{kit.out}/{n}.fbx')
        for o in set(bpy.data.objects) - was:
            o.hide_render = not o.name.endswith('LOD0')
            if o.name.endswith('LOD0'): w = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix.Translation(at) @ Matrix.Scale(1.35 if n == 'hatchet' else 1, 4) @ w
    dress({'pillow': ('bag', (1, 1, 1), 1), 'mat': (None, (.07, .1, .12), .3)}); shoot(folder + '/bag.jpg', (1.2, -2.3, 1.3), (0, -.3, .05), 50); shoot(folder + '/bag-near.jpg', (.75, .35, .75), (.05, .72, .1), 46); shoot(folder + '/hatchet.jpg', (1.12, -.78, .4), (.62, -.5, .16), 36)
print('GEAR DONE')
