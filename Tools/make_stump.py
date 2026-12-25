"""Blender: the rotten stump of a spruce, for the wood's floor, from a scan (ambientCG 3DTreeStump001, CC0): a sawn pine with its bark, roots and a cut face.
Tools/blender.sh --factory-startup -b -P Tools/make_stump.py -- <folder with 3DTreeStump001 and rough_wood> <Assets/Art> <out>
Aged here: the bark stays on a third, the rest is bare wood with upright grain (Poly Haven rough_wood, CC0) and cracks a finger wide; the rim stands up in splinters round a dark hollow. The litter of the scan dives under the floor, so that no rim shows on grass or moss. Colours are lit as the floor's (Wind.hlsl, _Thickness 0.85)."""
import bpy, bmesh, os, sys
import numpy as np
from mathutils import kdtree
src, art, out = (os.path.abspath(a) for a in sys.argv[sys.argv.index('--') + 1:][:3])
SIZE, SCALE, GRAIN, TOP = 1024, 1.75, .62, .38  # scale: the wood's stems are 45 cm thick; metres a picture of the grain covers; how high the tallest splinters reach
rng = np.random.default_rng(5)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
s = bpy.context.scene; scan = src + '/3DTreeStump001/3DTreeStump001_HQ-2K-JPG'
step = lambda lo, hi, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - lo) / (hi - lo), 0, 1))
grey = lambda c: c @ np.array((.2126, .7152, .0722), np.float32)
def waves(a, seed, lo, hi):  # a ragged line round the stump, -1 to 1
    r = np.random.default_rng(seed); return sum(np.sin(a * n + r.uniform(0, 6.283)) / (n - lo + 1) ** .5 for n in range(lo, hi)) / (hi - lo) ** .5
def pixels(i): a = np.empty(i.size[0] * i.size[1] * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(i.size[1], i.size[0], 4)[..., :3]
def load(path, raw=False):
    i = bpy.data.images.load(path)
    if raw: i.colorspace_settings.name = 'Non-Color'
    a = pixels(i); return a if raw else np.where(a < .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
def look(a, u, v): return a[(v * a.shape[0]).astype(np.int64) % a.shape[0], (u * a.shape[1]).astype(np.int64) % a.shape[1]]

# The scan, cut free and stood on its foot
bpy.ops.wm.obj_import(filepath=scan + '.obj'); high = bpy.context.selected_objects[0]; me = high.data; me.transform(high.matrix_world); high.matrix_world.identity()
def places(m): p = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', p); return p.reshape(-1, 3)
def ways(m): n = np.empty(len(m.vertices) * 3, np.float32); m.vertex_normals.foreach_get('vector', n); return n.reshape(-1, 3)
p, n = places(me), ways(me); mid = p[p[:, 2] > .19, :2].mean(0)
face = (p[:, 2] > .19) & (n[:, 2] > .8)
for k in range(30):  # the cut slopes: its plane, grown from its highest edge
    fit = np.linalg.lstsq(np.c_[p[face, :2], np.ones(face.sum())], p[face, 2], rcond=None)[0]; face = (n[:, 2] > .8) & (np.abs(p[:, 2] - p[:, :2] @ fit[:2] - fit[2]) < .008) & (np.hypot(*(p[:, :2] - mid).T) < .06 + .01 * k); mid = (np.percentile(p[face, :2], 1, 0) + np.percentile(p[face, :2], 99, 0)) / 2
print('STUMP cut', mid, p[face].min(0), p[face].max(0))
b = bmesh.new(); b.from_mesh(me); bmesh.ops.delete(b, geom=[v for v in b.verts if (v.co.x - mid[0]) ** 2 + (v.co.y - mid[1]) ** 2 > (.95 / SCALE) ** 2], context='VERTS'); b.to_mesh(me); b.free()
p = (places(me) - (*mid, 0)) * SCALE; n = ways(me)
r, az = np.hypot(p[:, 0], p[:, 1]), np.arctan2(p[:, 1], p[:, 0]); ring = (r > .36) & (r < .45)
for _ in range(4): fit = np.linalg.lstsq(np.c_[p[ring, :2], np.ones(ring.sum())], p[ring, 2], rcond=None)[0]; lie = p[:, :2] @ fit[:2] + fit[2]; slope = fit; ring &= np.abs(p[:, 2] - lie) < .04  # it stood on a slope, among sticks
p[:, 2] -= lie; h = p[:, 2]; face = (n[:, 2] > .8) & (h > .1) & (r < .3)
for _ in range(6): fit = np.linalg.lstsq(np.c_[p[face, :2], np.ones(face.sum())], h[face], rcond=None)[0]; lies = p[:, :2] @ fit[:2] + fit[2]; face = (n[:, 2] > .8) & (np.abs(h - lies) < .03) & (r < .3)
tall = float(np.median(h[face])); level = np.where(h > 0, tall / np.clip(lies, .5 * tall, 2 * tall), 1); p[:, 2] *= level; h = p[:, 2]  # the saw went aslant
cut = (n[:, 2] > .75) & (np.abs(h - tall) < .03) & (r < .32); bins = ((az / 6.2832 + .5) * 72).astype(int) % 72
rim = np.array([np.percentile(r[here], 97) if (here := cut & (bins == i)).sum() > 20 else np.nan for i in range(72)]); ok = ~np.isnan(rim); rim = np.interp(np.arange(72), np.flatnonzero(ok), rim[ok], period=72)
rim = np.median([np.roll(rim, k) for k in range(-2, 3)], 0); rim = (np.roll(rim, 1) + 2 * rim + np.roll(rim, -1)) / 4
R = np.interp(az, (np.arange(72) + .5) / 72 * 6.2832 - np.pi, rim, period=6.2832); q = r / R; round_ = rim.mean()
print('STUMP scan', len(p), 'height %.2f, the ground slopes %.2f %.2f, the rim every 20 degrees' % (tall, *slope[:2]), rim[::4].round(2))

# Its wall, without the bark: the mean outline by height, less the bark, grooved by the grain and by cracks
stands = (h > .05) & (h < .14) & (r < .36); foot = np.array([np.percentile(r[here], 92) if (here := stands & (bins == i)).sum() > 9 else np.nan for i in range(72)]); ok = ~np.isnan(foot); foot = np.interp(np.arange(72), np.flatnonzero(ok), foot[ok], period=72)
for _ in range(6): foot = (np.roll(foot, 1) + 2 * foot + np.roll(foot, -1)) / 4
# Its roots: which way each leaves, how far beyond the wall it runs, how high its back lies there, how much it bends. The scan has one, its earth is shaped into them.
ROOTS = ((-2.50, .52, .11, .45), (-1.35, .30, .07, -.30), (-.20, .58, .13, .50), (.95, .36, .08, .35), (2.20, .44, .10, -.50))
def beyond(a, far): return np.maximum(0, far - np.interp(a, (np.arange(72) + .5) / 72 * 6.2832 - np.pi, foot, period=6.2832))
def rooted(a, far, off):  # height and width go to nothing together: where the back fell 7 cm within a hand, the root ended before the eye as a blunt stub. The nearest root's height over the ground, how far beside its axis, and where that stands
    top, nearest, beside, axis = np.full(np.shape(a), -9.), np.full(np.shape(a), 9.), np.zeros(np.shape(a)), np.zeros(np.shape(a))
    for c, l, back, bend in ROOTS:
        t = off / l; ax = c + bend * t; d = ((a - ax + np.pi) % 6.2832 - np.pi) * far; wide = .018 + .077 * np.clip(1 - t, 0, 1) ** 1.4 + .03 * np.exp(-off / .06) + .008 * np.sin(off * 23 + c * 5)
        z = ((back + .03) * np.clip(1 - t, 0, 1) ** 1.3 + .07 * np.exp(-off / .07) + .05) * np.clip(1 - (d / wide) ** 2, 0, 1) ** .75 - .05 - .007 * step(.2, .5, t) * (1 + np.sin(off * 19 + c * 7)) - .3 * step(.95, 1.3, t) - .3 * step(.95, 1.6, np.abs(d) / wide)
        near = np.abs(d) < nearest; nearest = np.where(near, np.abs(d), nearest); top = np.maximum(top, z); beside = np.where(near, d / np.maximum(far, 1e-6) * (round_ + off), beside); axis = np.where(near, ax, axis)
    return top, beside, axis
def downwards(z, off): return z - off * (1 - step(.06, .2, z))  # down the wall, then out along the root; higher up the wall leans over, and there height and way out cancelled each other: the picture was drawn out into slanting planks
def thread(x, y, z):  # the grain runs down the wall and on along the root
    a, far = np.arctan2(y, x), np.hypot(x, y); off = beyond(a, far); _, beside, axis = rooted(a, far, off); return (axis * round_ + beside) / GRAIN, downwards(z, off) / GRAIN
off = np.maximum(0, beyond(az, r) - .6 * np.clip(h, 0, .2))  # a bulge of the wall is not yet the ground
wall = (h > .03) & (r < .34) & (q > .9) & ~cut; hi = np.clip((h / tall * 20).astype(int), 0, 19); ai = ((az / 6.2832 + .5) * 120).astype(int) % 120
sums, count = np.zeros((20, 120)), np.zeros((20, 120)); np.add.at(sums, (hi[wall], ai[wall]), r[wall]); np.add.at(count, (hi[wall], ai[wall]), 1)
for k in range(24): sums, count = ((sums + .5 * (np.roll(sums, 1, 1) + np.roll(sums, -1, 1)) + .25 * (np.vstack((sums[:1], sums[:-1])) + np.vstack((sums[1:], sums[-1:])))) for sums in (sums, count))
mean = sums / np.maximum(count, 1e-9)
def peeled(): turn = np.abs((az - .1 + np.pi) % 6.2832 - np.pi) * round_; return step(-.008, .008, turn - .23 - .05 * waves(h * 40, 3, 1, 5) - .10 * step(.12, .02, h)) * step(.02, .05, h + .025 * waves(az, 4, 5, 14)) * wall  # turn: how far from the middle of the bark, metres
bare = peeled(); e = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2); links = np.maximum(np.bincount(e.ravel(), minlength=len(p)), 1)[:, None]
for _ in range(80):  # its flakes are ironed out first: where one hung over, the drawn wall lay double and black
    pull = np.zeros_like(p, dtype=np.float64); np.add.at(pull, e[:, 0], p[e[:, 1]]); np.add.at(pull, e[:, 1], p[e[:, 0]]); p += ((pull / links - p) * .7 * bare[:, None]).astype(p.dtype)
r, az, h = np.hypot(p[:, 0], p[:, 1]), np.arctan2(p[:, 1], p[:, 0]), p[:, 2]; R = np.interp(az, (np.arange(72) + .5) / 72 * 6.2832 - np.pi, rim, period=6.2832); q = r / R
fa = (az / 6.2832 + .5) * 120 - .5; fh = np.clip(h / tall * 20 - .5, 0, 18.999); a0, h0 = np.floor(fa).astype(int), np.floor(fh).astype(int); ta, th = fa - a0, fh - h0
even = (mean[h0, a0 % 120] * (1 - ta) + mean[h0, (a0 + 1) % 120] * ta) * (1 - th) + (mean[h0 + 1, a0 % 120] * (1 - ta) + mean[h0 + 1, (a0 + 1) % 120] * ta) * th
def coarse(a, k=4): return a.reshape(a.shape[0] // k, k, a.shape[1] // k, k, -1).mean((1, 3))  # as many points a centimetre as the stump's own picture, or it glitters
grain = grey(coarse(load(src + '/rough_wood/rough_wood_disp_2k.jpg', True))); deep = 1 - look(grain, az * round_ / GRAIN, h / GRAIN)
cracks = np.zeros(len(p))
for c in np.sort(rng.uniform(-np.pi, np.pi, 34)):
    along = (az - c - .09 * np.sin(h * rng.uniform(9, 20) + rng.uniform(0, 6)) + np.pi) % 6.2832 - np.pi; wide, ends = rng.uniform(.008, .019), rng.uniform(-.4, .7) * tall
    cracks = np.maximum(cracks, step(wide, .25 * wide, np.abs(along) * round_) * step(ends, ends + .10, h))
cracks *= np.where(cut, 0, 1); shape = even - .016 - .036 * cracks - .022 * step(.25, .8, deep); r2 = np.where(wall, r + (shape - r) * bare, r)

# Its head: splinters in two rows, and the hollow. Every point is let down to the lid over it
def teeth(seed, lo, hi, most):
    g = np.random.default_rng(seed); w = [0]
    while w[-1] < 6.2832 * round_: w.append(w[-1] + lo + (hi - lo) * g.uniform() ** 2)
    w = np.array(w) * 6.2832 / w[-1] - np.pi; i = np.clip(np.searchsorted(w, az, 'right') - 1, 0, len(w) - 2); t = (az - w[i]) / (w[i + 1] - w[i]); tip = g.uniform(.1, .9, len(w))[i]
    return most * g.uniform(0, 1, len(w))[i] ** 2 + np.where(t < tip, (tip - t) / tip, (t - tip) / (1 - tip)) * (g.uniform(.1, 1, len(w)) ** 2)[i] * .09 + .006 * waves(az, seed + 1, 25, 60)  # blunt blocks, slanting, and few sharp ones
h2 = np.where(h > 0, h * TOP / tall, h); lean = .06 * (1 + np.cos(az - 2.6)) * .8 + .025 * (1 + waves(az, 6, 2, 6))  # one side broke lower
inner = .80 + .05 * waves(az, 7, 3, 9); hole = .58 + .08 * waves(az, 8, 2, 7); crumbs = .012 * waves(p[:, 0] * 90, 9, 1, 5) * waves(p[:, 1] * 90, 10, 1, 5)
lid = TOP - lean - np.where(q > inner, teeth(11, .02, .15, .09), .03 + teeth(12, .02, .13, .12)) - .21 * step(hole + .10, hole - .16, q) + crumbs * step(hole + .05, hole - .1, q)
head = (r < R + .07) & (h > .05); h2 = np.where(head, np.minimum(h2, np.maximum(lid, .06)), h2)
p[:, 0], p[:, 1], p[:, 2] = r2 * np.cos(az), r2 * np.sin(az), h2
me.vertices.foreach_set('co', p.astype(np.float32).ravel()); me.update()
marks = me.attributes.new('marks', 'FLOAT_COLOR', 'POINT'); marks.data.foreach_set('color', np.stack((bare, cut, np.maximum(cracks, .85 * step(.3, .8, deep)) * bare, np.ones(len(p))), 1).astype(np.float32).ravel())
gone = (off > .012 + .1 * step(.08, .16, h2)) | (h2 < -.16); b = bmesh.new(); b.from_mesh(me); b.verts.ensure_lookup_table();
bmesh.ops.delete(b, geom=[b.verts[i] for i in np.flatnonzero(gone)], context='VERTS')
seen, whole = set(), []
for v in b.verts:  # only what hangs together with the stem: crumbs of the scan's earth kept the light copies from getting light
    if v in seen: continue
    seen.add(v); part = [v]
    for u in part: part += (more := [k for e in u.link_edges if (k := e.other_vert(u)) not in seen]); seen.update(more)
    whole = max(whole, part, key=len)
whole = set(whole); print('STUMP crumbs', len(b.verts) - len(whole)); bmesh.ops.delete(b, geom=[v for v in b.verts if v not in whole], context='VERTS')
# Its foot, a net of its own that begins within the wall: between the roots the wall goes down aslant, the roots run out and dive (the scan's earth lies folded under sticks there)
net_a, net_o = np.meshgrid(np.linspace(-np.pi, np.pi, 300, endpoint=False), np.r_[-.09, -.05, -.02, np.linspace(0, .50, 47)]); deep_ = net_o.clip(0); reach = np.interp(net_a, (np.arange(72) + .5) / 72 * 6.2832 - np.pi, foot, period=6.2832) + net_o
top, *_ = rooted(net_a, reach, deep_); net_z = np.maximum(.07 * np.exp(-deep_ / .03) - .02 - .4 * step(.0, .15, deep_), top) - .5 * np.maximum(0, -net_o); net_x, net_y = reach * np.cos(net_a), reach * np.sin(net_a)
gu, gv = thread(net_x, net_y, net_z); net_z = net_z - .016 * step(.2, .8, 1 - look(grain, gu, gv)) * step(-.03, .05, net_z) + .006 * waves(deep_ * 45, 31, 1, 5)
shade, below = b.verts.layers.float_color['marks'], b.verts.layers.float.new('net'); corner = np.full(net_z.shape, None)
for i in np.ndindex(net_z.shape): v = corner[i] = b.verts.new((net_x[i], net_y[i], net_z[i])); v[shade] = (1, 0, 0, 1); v[below] = 1
for i, k in np.ndindex(net_z.shape[0] - 1, net_z.shape[1]):
    four = [(i, k), (i, (k + 1) % 300), (i + 1, (k + 1) % 300), (i + 1, k)]
    if max(net_z[c] for c in four) > -.10: b.faces.new([corner[c] for c in reversed(four)])
bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS')
own = b.loops.layers.uv.new('grain'); scanned = b.loops.layers.uv[0]; scanned_name = scanned.name
b.verts.ensure_lookup_table(); xyz = np.array([v.co[:] for v in b.verts]); b.verts.index_update(); gu, gv = thread(*xyz.T)
for f in b.faces:
    a = [gu[l.vert.index] for l in f.loops]; torn = max(a) - min(a) > .5  # where one root's grain meets the next one's
    for l in f.loops: l[own].uv = (a[0] if torn else gu[l.vert.index], gv[l.vert.index])
b.to_mesh(me); b.free(); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))

# The wall unrolled, and below it the roots, that get more room the further out
grid = np.linspace(-np.pi, np.pi, 721); grid_ = np.cumsum(1 + 14 * sum(np.exp(-(((grid - c - bend / 2 + np.pi) % 6.2832 - np.pi) / .17) ** 2) for c, _, _, bend in ROOTS)); grid_ = (grid_ - grid_[0]) / (grid_[-1] - grid_[0]) * 6.2832 - np.pi
def sheet_at(a, z, off): turn = np.floor((a + np.pi) / 6.2832) * 6.2832; w = downwards(z, off); return .5 + .97 * (a + (np.interp(a - turn, grid, grid_) + turn - a) * step(-.02, -.25, w)) / 6.2832, .01 + .885 * np.clip((w + .60) / (TOP + .62), 0, 1)

# Its light copies
def lighter(m, part, want):  # the stem (0) or the net of its roots (1), each with its own share: together the roots were torn off to spare the splinters
    b = bmesh.new(); b.from_mesh(m); of = b.verts.layers.float['net']; bmesh.ops.triangulate(b, faces=b.faces[:]); bmesh.ops.delete(b, geom=[v for v in b.verts if (v[of] > .5) != part or not v.link_faces], context='VERTS'); bmesh.ops.delete(b, geom=[e for e in b.edges if not e.link_faces], context='EDGES'); m = bpy.data.meshes.new('part'); b.to_mesh(m); b.free()
    o = bpy.data.objects.new('part', m); s.collection.objects.link(o); bpy.context.view_layer.objects.active = o
    g = o.vertex_groups.new(name='head'); [g.add([v.index], min(.5, max(0, (v.co.z - .1) / .3)) if part == 0 else .3 * (v.co.z > -.03), 'REPLACE') for v in m.vertices]
    for _ in range(30):
        if len(m.polygons) <= 1.03 * want: break
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = max(.3 if len(m.polygons) > 20000 else .6, want / len(m.polygons)); d.vertex_group = 'head'; d.invert_vertex_group = True; d.vertex_group_factor = 1; bpy.ops.object.modifier_apply(modifier='d')
    o.vertex_groups.clear(); bpy.data.objects.remove(o); return m
made = []
for level, wants in enumerate(((1700, 1290), (680, 490), (230, 190))):
    b = bmesh.new(); [b.from_mesh(lighter(made[0].data if made else me, part, want)) for part, want in enumerate(wants)]; want = sum(wants)
    m = bpy.data.meshes.new(f'stump_0_LOD{level}'); o = bpy.data.objects.new(m.name, m); s.collection.objects.link(o)
    if not made:
        [b.loops.layers.uv.remove(b.loops.layers.uv[0]) for _ in range(len(b.loops.layers.uv))]; b.verts.layers.float_color.remove(b.verts.layers.float_color['marks'])
    b.faces.ensure_lookup_table()
    for _ in range(4 if level < 2 else 0):  # where the decimation folded a face over, its corners are drawn together
        b.normal_update(); bad = [f for f in b.faces if any(f.normal.dot(k.normal) < -.9 for e in f.edges for k in e.link_faces if k is not f)]
        if not bad: break
        bmesh.ops.smooth_vert(b, verts=list({v for f in bad for v in f.verts if not v.is_boundary}), factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bmesh.ops.dissolve_degenerate(b, edges=b.edges[:], dist=1e-4); bmesh.ops.triangulate(b, faces=b.faces[:]);
    for _ in range(4): bmesh.ops.delete(b, geom=[f for f in b.faces if any(e.is_boundary for e in f.edges) and f.calc_area() < (.003, .003, .008)[level] * max(e.calc_length() for e in f.edges)], context='FACES')  # hairs at the roots' ends
    bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(m); b.free()
    # Its picture in two sheets: the wall unrolled, the head a disc with room for the hollow's side. By place alone, so that the light copies fit it as well
    b = bmesh.new(); b.from_mesh(m); tree = kdtree.KDTree(len(p)); [tree.insert(x, i) for i, x in enumerate(p)]; tree.balance(); sheet = b.loops.layers.uv.get('uv') or b.loops.layers.uv.new('uv')
    head = {f: bool(cut[tree.find(f.calc_center_median())[1]]) for f in b.faces}
    for _ in range(12): head = {f: (vote := sum(head[k] for e in f.edges for k in e.link_faces if k is not f)) > 1 or (vote == 1 and head[f]) for f in b.faces}
    for f in b.faces:
        c = f.calc_center_median(); c = np.arctan2(c.y, c.x)
        for l in f.loops:
            v = l.vert.co; a = np.arctan2(v.y, v.x); q = np.hypot(v.x, v.y) / np.interp(a, (np.arange(72) + .5) / 72 * 6.2832 - np.pi, rim, period=6.2832); a = c + (a - c + np.pi) % 6.2832 - np.pi; k = .12 * (.5 * q + .5 * step(.42, .68, q))
            l[sheet].uv = (.82 + k * np.cos(a), .875 + k * np.sin(a)) if head[f] else sheet_at(a, v.z, float(beyond(np.arctan2(v.y, v.x), np.hypot(v.x, v.y))))
    b.to_mesh(m); b.free()
    m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); turned = [f.index for f in m.polygons if any(m.corner_normals[k].vector.dot(f.normal) < .1 for k in f.loop_indices)]
    for k in turned: m.polygons[k].use_smooth = False  # splinters so thin that the rounded shading would turn away from the face
    made.append(o); print('STUMP', level, len(m.polygons), [round(x, 2) for x in o.dimensions]); assert .5 * want < len(m.polygons) < 1.3 * want

# Its pictures, from the carved scan onto the first copy
s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = 4
stuff = bpy.data.materials.new('high'); stuff.use_nodes = True; t = stuff.node_tree; t.nodes.clear(); new = t.nodes.new; link = t.links.new
end, shine, geo, skin, mark = new('ShaderNodeOutputMaterial'), new('ShaderNodeEmission'), new('ShaderNodeNewGeometry'), new('ShaderNodeTexImage'), new('ShaderNodeVertexColor')
mark.layer_name = 'marks'; skin.image = bpy.data.images.load(scan + '_Color.jpg'); at = new('ShaderNodeUVMap'); at.uv_map = scanned_name; link(at.outputs[0], skin.inputs[0])
body, rough, relief, split, bump, at2, wood = new('ShaderNodeBsdfDiffuse'), new('ShaderNodeTexImage'), new('ShaderNodeNormalMap'), new('ShaderNodeSeparateColor'), new('ShaderNodeBump'), new('ShaderNodeUVMap'), new('ShaderNodeTexImage')
rough.image = bpy.data.images.load(scan + '_NormalGL.jpg'); rough.image.colorspace_settings.name = 'Non-Color'; link(at.outputs[0], rough.inputs[0]); link(rough.outputs[0], relief.inputs['Color']); relief.uv_map = scanned_name; link(mark.outputs[0], split.inputs[0])
less = new('ShaderNodeMath'); less.operation = 'SUBTRACT'; less.inputs[0].default_value = 1; link(split.outputs[0], less.inputs[1]); link(less.outputs[0], relief.inputs['Strength'])
at2.uv_map = 'grain'; plank = coarse(load(src + '/rough_wood/rough_wood_diff_2k.jpg')); wood.image = bpy.data.images.new('grain', *plank.shape[1::-1], float_buffer=True); wood.image.colorspace_settings.name = 'Non-Color'; wood.image.pixels.foreach_set(np.concatenate((plank ** .45, np.ones_like(plank[..., :1])), 2).astype(np.float32).ravel()); link(at2.outputs[0], wood.inputs[0]); link(wood.outputs[0], bump.inputs['Height']); bump.inputs['Distance'].default_value = .012; link(relief.outputs[0], bump.inputs['Normal'])
most = new('ShaderNodeMath'); most.operation = 'MAXIMUM'; link(split.outputs[0], most.inputs[0]); link(split.outputs[1], most.inputs[1]); link(most.outputs[0], bump.inputs['Strength']); link(bump.outputs[0], body.inputs['Normal'])
me.materials.clear(); me.materials.append(stuff); low = made[0]
card = bpy.data.materials.new('stump'); card.use_nodes = True; hold = card.node_tree.nodes.new('ShaderNodeTexImage'); card.node_tree.nodes.active = hold; [(o.data.materials.clear(), o.data.materials.append(card)) for o in made]
[o.hide_set(True) for o in made[1:]]
def bake(what, start):
    i = bpy.data.images.new(what, SIZE, SIZE, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; hold.image = i
    for l in list(end.inputs[0].links): t.links.remove(l)
    if start: [t.links.remove(l) for l in list(shine.inputs[0].links)]; link(start, shine.inputs[0]); link(shine.outputs[0], end.inputs[0])
    else: link(body.outputs[0], end.inputs[0])
    bpy.ops.object.select_all(action='DESELECT'); high.select_set(True); low.select_set(True); bpy.context.view_layer.objects.active = low
    bpy.ops.object.bake(type='EMIT' if start else 'NORMAL', use_selected_to_active=True, cage_extrusion=.05, max_ray_distance=.13, margin=10); return pixels(i)
place, up, bark, m3, relief2 = bake('place', geo.outputs['Position']), bake('up', geo.outputs['Normal'])[..., 2], bake('bark', skin.outputs[0]), bake('marks', mark.outputs[0]), bake('normal', None)
used = np.abs(place).sum(-1) > 0;  # what no ray met is left black
x, y, z = (np.where(used, place[..., k], 0) for k in range(3)); bare, cut, split2 = (np.where(used, m3[..., k], 0) for k in range(3)); a = np.arctan2(y, x); far = np.hypot(x, y)
R = np.interp(a, (np.arange(72) + .5) / 72 * 6.2832 - np.pi, rim, period=6.2832)
def own(l, power, most=2.6):  # light and dark of a picture, without its pale and dark sides
    soft = l.copy()
    for k in range(2, 7): soft = (soft + np.roll(soft, 2 ** k, 0) + np.roll(soft, -2 ** k, 0) + np.roll(soft, 2 ** k, 1) + np.roll(soft, -2 ** k, 1)) / 5
    return np.clip(l / np.maximum(soft, .004), .1, most)[..., None] ** power
gu, gv = thread(x, y, z); off = beyond(a, far); outside = step(.0, .05, off)
pic = plank; g = look(own(grey(pic), 2), gu, gv); pale = look(pic, gu, gv); inside = np.maximum(cut, 0) * step(.92, .78, far / R)
flat = (step(.55, .9, up) * cut)[..., None]; g = g * (1 - flat) + own(grey(np.where(used[..., None], bark, .1)), 1.5, 1.5) * .8 * flat  # there the grain is seen from its end: the scan's rings
wood = g * np.array((.0144, .0114, .0088)) * (.65 + .7 * step(.02, .06, grey(pale)))[..., None] * (1 + .5 * step(TOP - .12, TOP, z) * (1 - inside))[..., None]
rot = g * np.array((.0080, .0052, .0034)); wood = wood * (1 - inside[..., None]) + rot * inside[..., None]
wood = wood * (1 - .93 * split2)[..., None] * (1 - .85 * inside * step(TOP - .10, TOP - .24, z))[..., None]
skin2 = own(grey(np.where(used[..., None], bark, .1)), 1.3) * np.array((.0084, .0065, .0050)); old = np.maximum(bare, cut)[..., None]; c = skin2 * (1 - old) + wood * old
green = np.clip(step(1.0, .55, bark[..., 2] / np.maximum(bark[..., 0], 1e-4)) * step(.02, -.02, bark[..., 0] - bark[..., 1]) * (1 - old[..., 0]) + .8 * step(.3, .9, up) * step(.5, 1.4, waves(x * 22, 21, 1, 5) + waves(y * 22, 22, 1, 5) + .8 * np.cos(a - 2.6)) * step(.03, .10, z) * (1 - inside) + .75 * outside * step(.45, .85, up) * step(-.6, .5, waves(x * 30, 24, 1, 5) + waves(y * 30, 25, 1, 5)) + outside * step(.02, -.03, z + .02 * waves(a, 23, 4, 16)), 0, 1)[..., None]  # moss climbs over the ends of the roots: of litter they were blunt red stubs on a green floor
moss = (own(grey(np.where(used[..., None], bark, .1)), .8) * (1 - outside[..., None]) + look(own(grey(load(art + '/Ground/moss.png', True)), 1), x / 1.2, y / 1.2) * outside[..., None]) * np.array((.0095, .0122, .0030)); c = c * (1 - .85 * green) + .85 * green * moss
f = load(art + '/Ground/forest_d.jpg'); litter = np.where(up[..., None] > .6, look(f, x / 1.6, y / 1.6), look(f, a * round_ / 1.6, z / 1.6)) * np.array((.24, .175, .125)); lies = np.clip(step(-.03, -.07, z + .02 * waves(a, 23, 4, 16)) * (1 - outside) + .7 * step(.6, .95, up) * inside * step(TOP - .1, TOP - .2, z), 0, 1)[..., None]
c = c * (1 - lies) + litter * lies * (1 - .6 * inside[..., None]); c = c * (1 - .55 * step(.10, 0, z) * (1 - .4 * lies[..., 0]))[..., None]  # earth has splashed on its foot
l = grey(c)[used]; print('STUMP lum of wood, darkest to palest', *(round(float(v), 4) for v in np.percentile(l, (2, 10, 50, 90, 98))), 'bare %.2f moss %.2f' % (old[used].mean(), green[used].mean())); assert np.percentile(l, 90) > 4 * np.percentile(l, 10)  # black cracks to grey-brown wood
def save(a, name):
    i = bpy.data.images.new(name, SIZE, SIZE); i.colorspace_settings.name = 'Non-Color'; w = np.ones((SIZE, SIZE, 4), np.float32); w[..., :3] = a; i.pixels.foreach_set(w.ravel()); i.filepath_raw = f'{out}/{name}.jpg'; i.file_format = 'JPEG'; i.save(quality=92)
c = np.where(used[..., None], np.clip(c, 0, 1), c[used].mean(0)); save(np.where(c < .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055), 'stump_d'); save(np.where((used & (relief2[..., 2] > .6))[..., None], relief2, (.5, .5, 1)), 'stump_n')  # where the wall folds the rays met its back: black spots
for o in made: o.hide_set(False); o.data.attributes.remove(o.data.attributes['net']); v = o.data.uv_layers[0].data; w = np.empty(len(v) * 2, np.float32); v.foreach_get('uv', w); w[::2] -= 1; v.foreach_set('uv', w)  # a picture to the left: by that Wind.hlsl tells it from floor_d.png, whose browns it dyes and whose corner it takes for bark
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in made]
bpy.ops.export_scene.fbx(filepath=f'{out}/stump_0.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); print('STUMP DONE')
