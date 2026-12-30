"""Blender: the trader for the game, from person.blend of make_trader_person.py: three levels, one picture of 2048 for all, three bones (root, chest, head).
Tools/blender.sh --factory-startup -b -P Tools/make_trader_person_low.py -- <folder with person.blend and hat/textures> Assets/Art [look]
Writes Places/trader_man.fbx, trader_man_d.jpg, trader_man_n.png, trader_man_m.png (metal, shade, -, smoothness)."""
import bpy, bmesh, sys, os, numpy as np
from mathutils import Vector, Matrix
args = sys.argv[sys.argv.index('--') + 1:]; work, art = (os.path.abspath(p) for p in args[:2]); N = 2048
bpy.ops.wm.open_mainfile(filepath=work + '/person.blend'); scene = bpy.context.scene; O = bpy.data.objects
def only(*obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
def coords(o): a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
rig = O['rig']; neck, crown = rig.pose.bones['neck'].head.copy(), rig.pose.bones['head'].tail.copy(); jaw = rig.pose.bones['head'].head.copy()
names = {'poncho': 4350, 'scarf': 700, 'hat': 2200, 'handL': 1500, 'handR': 1500, 'boots': 1500, 'soles': 260, 'trousers': 1200, 'coat': 800, 'face': 1800, 'eyes': 220, 'tally': 150, 'sheet': 40}
O[next(o.name for o in O if 'hat' in o.name and o.type == 'MESH')].name = 'hat'
body = next(o for o in O if o.name == 'GEO-body_male_realistic'); body.name = 'face'
b = bmesh.new(); b.from_mesh(body.data); bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.z < neck.z - .05], context='VERTS'); b.to_mesh(body.data); b.free()
eyes = [o for o in O if 'eye' in o.name and o.type == 'MESH' and 'male_realistic' in o.name]; only(*eyes); bpy.ops.object.join(); eyes[0].name = 'eyes'
high = {n: O[n] for n in names}
for o in list(O):
    if o.type == 'MESH' and o not in high.values(): bpy.data.objects.remove(o)

# --- what the things are made of
def material(o, tone, rough, grain=(60, .25), bump=.0, build=None, metal=0):
    m = bpy.data.materials.new('high_' + o.name); m.use_nodes = True; t = m.node_tree; N_ = t.nodes; L = t.links; p = next(n for n in N_ if n.type == 'BSDF_PRINCIPLED'); p.inputs['Metallic'].default_value = metal
    at = N_.new('ShaderNodeTexCoord'); big = N_.new('ShaderNodeTexNoise'); big.inputs['Scale'].default_value = 7; big.inputs['Detail'].default_value = 5; fine = N_.new('ShaderNodeTexNoise'); fine.inputs['Scale'].default_value = grain[0]; fine.inputs['Detail'].default_value = 4
    for n in (big, fine): L.new(at.outputs['Object'], n.inputs['Vector'])
    def math(op, a, b): n = N_.new('ShaderNodeMath'); n.operation = op; [L.new(v, n.inputs[i]) if hasattr(v, 'links') else setattr(n.inputs[i], 'default_value', v) for i, v in enumerate((a, b))]; return n.outputs[0]
    base = build(N_, L, at) if build else None
    if base is None: c = N_.new('ShaderNodeRGB'); c.outputs[0].default_value = (*tone, 1); base = c.outputs[0]
    v = math('ADD', math('MULTIPLY', math('SUBTRACT', big.outputs[0], .5), .9), math('ADD', math('MULTIPLY', math('SUBTRACT', fine.outputs[0], .5), 4 * grain[1]), 1)); s = N_.new('ShaderNodeVectorMath'); s.operation = 'SCALE'; L.new(base, s.inputs[0]); L.new(v, s.inputs['Scale']); L.new(s.outputs[0], p.inputs['Base Color'])
    L.new(math('ADD', rough, math('MULTIPLY', math('SUBTRACT', big.outputs[0], .5), .25)), p.inputs['Roughness'])
    if bump: k = N_.new('ShaderNodeBump'); k.inputs['Distance'].default_value = bump; L.new(fine.outputs[0], k.inputs['Height']); L.new(k.outputs[0], p.inputs['Normal'])
    o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); return m
def picture(path, tint=(1, 1, 1)):
    def f(N_, L, at): i = N_.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(path); m = N_.new('ShaderNodeVectorMath'); m.operation = 'MULTIPLY'; L.new(i.outputs[0], m.inputs[0]); m.inputs[1].default_value = tint; return m.outputs[0]
    return f
def painted(o, tones):
    if tones is not None: a = o.data.color_attributes.new('tone', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.concatenate([tones, np.ones((len(tones), 1))], 1).astype(np.float32).ravel())
    def f(N_, L, at): n = N_.new('ShaderNodeVertexColor'); n.layer_name = 'tone'; return n.outputs[0]
    return f
ramp = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def mix(a, b, t): return np.asarray(a) * (1 - t[:, None]) + np.asarray(b) * t[:, None]
# wool of an undyed brown sheep, two bands of grey near the hem and round the collar
uv = np.zeros((len(high['poncho'].data.vertices), 2)); m = high['poncho'].data; loops = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', loops); q = np.empty(len(m.loops) * 2, np.float32); m.uv_layers[0].data.foreach_get('uv', q); uv[loops] = q.reshape(-1, 2)
hem = uv[:, 1]; band = lambda a, b: ramp(hem, a - .003, a + .003) * (1 - ramp(hem, b - .003, b + .003))
material(high['poncho'], None, .93, (420, .16), .0016, painted(high['poncho'], mix((.118, .084, .058), (.30, .275, .235), np.clip(band(.045, .075) + band(.090, .100), 0, 1) * .85)))
m = high['poncho'].data.materials[0].node_tree; bump = next(n for n in m.nodes if n.type == 'BUMP'); old = bump.inputs['Height'].links[0].from_socket; at = m.nodes.new('ShaderNodeUVMap'); at.uv_map = high['poncho'].data.uv_layers[0].name # the weave: coarse twill, 7 mm, no finer than the picture can hold
tw = m.nodes.new('ShaderNodeTexWave'); tw.inputs['Scale'].default_value = 1 / .0062 / 3.18; tw.inputs['Distortion'].default_value = 2.6; tw.inputs['Detail Scale'].default_value = .35; tw.bands_direction = 'DIAGONAL'; add = m.nodes.new('ShaderNodeMath'); m.links.new(at.outputs[0], tw.inputs['Vector']); half = m.nodes.new('ShaderNodeMath'); half.operation = 'MULTIPLY'; half.inputs[1].default_value = .34; m.links.new(tw.outputs[1], half.inputs[0]); worn = m.nodes.new('ShaderNodeTexNoise'); worn.inputs['Scale'].default_value = 16; m.links.new(at.outputs[0], worn.inputs['Vector']); thin = m.nodes.new('ShaderNodeMath'); thin.operation = 'MULTIPLY'; m.links.new(half.outputs[0], thin.inputs[0]); m.links.new(worn.outputs[0], thin.inputs[1]); m.links.new(thin.outputs[0], add.inputs[0]); m.links.new(old, add.inputs[1]); m.links.new(add.outputs[0], bump.inputs['Height'])
material(high['scarf'], (.125, .118, .082), .95, (300, .22), .0018)
material(high['trousers'], (.075, .070, .064), .9, (500, .12), .0008); material(high['coat'], (.20, .175, .14), .92, (500, .12), .0008)
material(high['boots'], (.066, .040, .025), .55, (90, .12), .0008); material(high['soles'], (.028, .024, .021), .85, (80, .15), .0008)
material(high['hat'], None, .9, (400, .06), 0, picture(work + '/hat/textures/fishermans_hat_diff_1k.jpg', (.62, .52, .42)))
material(high['tally'], (.17, .105, .06), .75, (45, .2), .0004); material(high['sheet'], None, .85, (30, .05), 0, painted(high['sheet'], None))
for s in 'LR': material(high['hand' + s], None, .55, (200, .04), .0002, picture(art + '/Hands/skin_d.jpg', (.9, .86, .84)))
c = coords(high['face']); axis = np.array((crown - jaw).normalized()); fore = np.array((0, -1, 0)) - axis * -axis[1]; fore /= np.linalg.norm(fore); r = c - np.array(jaw); u, f = r @ axis, r @ fore # up from the jaw's joint, and forward
me = high['face'].data; k = np.where((abs(c[:, 0] - jaw.x) < .012) & (u > .02))[0]; k = k[f[k].argmax()]; nu, nf = u[k], f[k] # the tip of the nose
from mathutils.bvhtree import BVHTree; from mathutils import noise
tree = BVHTree.FromPolygons([v.co[:] for v in me.vertices], [q.vertices[:] for q in me.polygons]); A3, F3 = Vector(axis), Vector(fore); probe = []
for h in np.arange(nu - .066, nu - .036, .0005): hit = tree.ray_cast(jaw + A3 * float(h) + F3 * .3, -F3)[3]; probe.append((-(.3 - hit) if hit else -9, float(h)))
lips = min(probe)[1]; gap = [h for q, h in probe if q < np.median([q for q, _ in probe]) - .006]; wide = max(gap) - min(gap) if gap else 0; print('LOW nose', round(float(nu), 3), 'lips', round(lips, 3), 'open by', round(wide, 4)); lips = max(gap) if gap else lips
front = ramp(f, nf - .075, nf - .045); rise = front * ramp(u, lips - .05, lips - wide - .001) * (u < lips - wide * .4); c = c + axis * (rise * wide)[:, None]; u = (c - np.array(jaw)) @ axis # the body's mouth stands open: the chin is lifted till it shuts
wide_ = abs(c[:, 0] - jaw.x); side = ramp(f, nf - .125, nf - .095); ragged = np.array([noise.noise(Vector((v[0] * 55, v[1] * 55, 3))) * .008 + noise.noise(Vector((v[0] * 190, v[1] * 190, 7))) * .005 for v in c.tolist()])
corner = nu - .030; cheek = corner + .062 * np.clip((nf - .034 - f) / .075, 0, 1) ** 1.25; line = np.where(wide_ < .036, np.minimum(nu - .011, nu - .011 + (corner - nu + .011) * ramp(wide_, .012, .036)), cheek) + ragged # from the sideburn aslant down the cheek to the corner of the mouth, and up under the nose
edge = 1 - np.clip((u - line + .015) / .017, 0, 1); hairs = np.array([.5 + .5 * noise.noise(Vector((v[0] * 330, v[1] * 330, v[2] * 110))) for v in c.tolist()]); beard = side * np.clip(edge * 1.9 - hairs * 1.1 * (1 - edge), 0, 1) # a finger's width where it thins out
mouth = np.exp(-((u - lips) / .0045) ** 2) * (wide_ < .024) * front; beard *= 1 - .92 * np.exp(-((u - lips + .001) / .0085) ** 2) * (1 - ramp(wide_, .022, .031)) * front
only(high['eyes']); k = high['eyes'].modifiers.new('s', 'SUBSURF'); k.levels = 1; bpy.ops.object.modifier_apply(modifier='s'); e = coords(high['eyes']); look = np.zeros(len(e)); balls = []; low_look = fore * np.cos(.10) - axis * np.sin(.10)
for half in (e[:, 0] < jaw.x, e[:, 0] >= jaw.x): ball = (e[half].max(0) + e[half].min(0)) / 2; d = e[half] - ball; look[half] = np.degrees(np.arccos(np.clip(d @ low_look / np.linalg.norm(d, axis=1), -1, 1))); balls.append((ball, np.linalg.norm(d, axis=1).max()))
brow = np.zeros(len(c))
for ball, size in balls: # the lids turn on the ball, the upper one down and the lower a little up; over them the brow
    d = c - ball; far = np.linalg.norm(d, axis=1); up, out = d @ axis, d @ fore; tilt = np.degrees(np.arctan2(up, out)); near_ = (1 - ramp(far, size * 1.1, size * 1.45)) * (out > 0)
    by = np.radians(-17 * near_ * ramp(tilt, 2, 16) * (1 - ramp(tilt, 45, 75)) + 9 * near_ * ramp(-tilt, 4, 16) * (1 - ramp(-tilt, 40, 65))); new = np.outer(up * np.cos(by) + out * np.sin(by), axis) + np.outer(out * np.cos(by) - up * np.sin(by), fore); flat = np.outer(up, axis) + np.outer(out, fore); c = c + new - flat
    away = np.sign(ball[0] - jaw.x) * d[:, 0]; arch = size * 1.22 + .0035 * (1 - ((away - .006) / .020) ** 2); brow = np.maximum(brow, np.exp(-((up - arch) / (.0042 - .0016 * ramp(away, .004, .024))) ** 2) * ramp(away, -.020, -.012) * (1 - ramp(away, .020, .028)) * (out > 0))
print('LOW eyes', [(np.round(b_, 3).tolist(), round(float(s_), 4)) for b_, s_ in balls], 'brow', round(float(brow.max()), 2)); brow *= np.clip(.55 + .7 * hairs, 0, 1)
material(high['eyes'], None, .2, (30, .01), 0, painted(high['eyes'], mix(mix((.012, .010, .010), (.085, .055, .032), ramp(look, 9, 12)), (.25, .215, .185), ramp(look, 29, 33)))) # pupil, iris, white
hair = np.maximum(np.maximum(ramp(-f, -.015, .02) * ramp(u, -.005, .02), ramp(u, .12, .14)), ramp(nf - f + ragged, .082, .096) * ramp(u, nu + .012, nu + .030) * ramp(wide_, .045, .055)); # the temples too, down to the beard
tuft = np.array([.55 + .5 * noise.noise(Vector((v[0] * 260, v[1] * 260, v[2] * 90))) + .3 * noise.noise(Vector(v) * 60) for v in c.tolist()]) # tufts that hang
nrm = np.array([v.normal for v in me.vertices]); c = c + nrm * (.0045 * beard * tuft + .0016 * brow)[:, None]; me.vertices.foreach_set('co', c.astype(np.float32).ravel()); me.update()
flush = np.exp(-((u - nu) / .018) ** 2) * front * .5; skin = mix(mix((.40, .235, .155), (.42, .17, .115), flush), (.30, .115, .09), mouth * .7)
material(high['face'], None, .6, (260, .10), .0004, painted(high['face'], mix(mix(skin, (.072, .052, .038), beard * np.clip(.65 + .5 * tuft, 0, 1)), (.060, .046, .036), np.maximum(hair, brow * .95))))
# single tufts that stand from the chin and the jaw: thin three-sided spikes, so the outline is not a cut edge
spot = np.where((beard > .8) & (u < lips - .024) & (f > nf - .085) & (nrm @ axis < .35))[0]; rnd = np.random.default_rng(4); spot = rnd.choice(spot, min(64, len(spot)), replace=False); vs, fs = [], []; dense = int(np.where((beard > .95) & (u < lips - .02) & (f > nf - .07) & (f < nf - .035) & (nrm @ axis < .2))[0][0])
for q in spot:
    n_ = nrm[q]; down = -axis - n_ * (-axis @ n_); down /= max(np.linalg.norm(down), 1e-6); a_ = np.cross(n_, down); go = down * .8 + n_ * rnd.uniform(.12, .4) + a_ * rnd.uniform(-.35, .35); go /= np.linalg.norm(go); w_ = rnd.uniform(.0011, .0019); p0 = c[q] - go * .003; k = len(vs)
    vs += [p0 + a_ * w_, p0 - a_ * w_, p0 + np.cross(go, a_) * w_ * .8, p0 + go * rnd.uniform(.008, .015)]; fs += [(k, k + 1, k + 3), (k + 1, k + 2, k + 3), (k + 2, k, k + 3)]
k = bpy.data.meshes.new('tufts'); k.from_pydata([tuple(map(float, v)) for v in vs], [], fs); k.update(); high['tufts'] = bpy.data.objects.new('tufts', k); scene.collection.objects.link(high['tufts']); names['tufts'] = 9999; material(high['tufts'], (.060, .044, .033), .8)

# --- the near level, a part at a time, then one unwrapping for all
low = []
for n, tris in names.items():
    o = high[n].copy(); o.data = high[n].data.copy(); scene.collection.objects.link(o); o.name = 'low_' + n; only(o)
    if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    many = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if many > tris: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = tris / many; bpy.ops.object.modifier_apply(modifier='d')
    for layer in list(o.data.uv_layers): o.data.uv_layers.remove(layer)
    for a in list(o.data.color_attributes): o.data.color_attributes.remove(a)
    o.vertex_groups.clear(); z = coords(o); chest = ramp(z[:, 2], .42, .72) if n in ('poncho', 'coat', 'scarf') else np.zeros(len(z)); head = np.maximum(ramp(z[:, 2], neck.z + .02, neck.z + .09), ramp(jaw.y - z[:, 1], .035, .06)) if n == 'face' else np.full(len(z), float(n in ('hat', 'eyes')))
    if n == 'tufts': head = np.ones(len(z))
    if n == 'face': chest = 1 - head
    for name, w in (('root', 1 - chest - head), ('chest', chest), ('head', head)):
        g = o.vertex_groups.new(name=name)
        for i in np.nonzero(w > .003)[0]: g.add([int(i)], float(w[i]), 'REPLACE')
    k = bpy.data.materials.new('part_' + n); o.data.materials.clear(); o.data.materials.append(k); o.data.uv_layers.new(name='UVMap'); low.append(o)
only(*low); bpy.ops.object.join(); man = low[0]; man.name = 'man'; bpy.ops.object.shade_smooth()
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
from mathutils.bvhtree import BVHTree
b = bmesh.new(); b.from_mesh(man.data); tree = BVHTree.FromBMesh(b); rnd = np.random.default_rng(1); ways = rnd.normal(size=(90, 3)); ways /= np.linalg.norm(ways, axis=1)[:, None]; ways = [Vector(w) for w in ways] # what no ray leaves is seen from nowhere: the inside of cloth, the body under it
def seen(f):
    for p in [f.calc_center_median()] + [v.co.lerp(f.calc_center_median(), .15) for v in f.verts]:
        if any(w.dot(f.normal) > .05 and tree.ray_cast(p + f.normal * .0008, w, 2)[0] is None for w in ways): return True
    return False
wool = next(i for i, m in enumerate(man.data.materials) if m.name == 'part_poncho') # keeps all: where its folds touch, holes would show
shown = {f for f in b.faces if f.material_index == wool or seen(f)}; shown |= {g for f in shown for v in f.verts for g in v.link_faces}
gone = [f for f in b.faces if f not in shown]; print('LOW unseen', len(gone), 'of', len(b.faces)); bmesh.ops.delete(b, geom=gone, context='FACES'); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(man.data); b.free()
def twice(o): # the faces that lay claim to texels of another: there one would wear the other's colour
    me = o.data; me.calc_loop_triangles(); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2) * N; taken = np.zeros((N + 1, N + 1), bool); late, many = set(), 0
    for t in me.loop_triangles:
        a, b_, c = uv[list(t.loops)]; lo, hi = np.floor(np.minimum(np.minimum(a, b_), c)).astype(int), np.ceil(np.maximum(np.maximum(a, b_), c)).astype(int); x, y = np.meshgrid(np.arange(lo[0], hi[0]) + .5, np.arange(lo[1], hi[1]) + .5)
        side = lambda p, q: (q[0] - p[0]) * (y - p[1]) - (q[1] - p[1]) * (x - p[0]); e = np.stack([side(a, b_), side(b_, c), side(c, a)]); mine = (e > 1e-3).all(0) | (e < -1e-3).all(0); here = taken[lo[1]:hi[1], lo[0]:hi[0]]; k = int((mine & here).sum()); many += k; here |= mine
        if k: late.add(t.polygon_index)
    return late, many
def unwrap(faces, angle):
    only(man); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
    for p in man.data.polygons: p.select = faces is None or p.index in faces
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.smart_project(angle_limit=angle, island_margin=.0025, area_weight=.3)
    bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, shape_method='CONCAVE', margin=.0013); bpy.ops.object.mode_set(mode='OBJECT')
unwrap(None, 1.15)
for turn in range(5): # those are cut out and laid down by themselves
    late, n = twice(man); print('LOW texels claimed twice', n, 'by', len(late))
    if n < 60: break
    unwrap(late, .8)
image = lambda n, data: (lambda i: (setattr(i.colorspace_settings, 'name', 'Non-Color' if data else 'sRGB'), i)[1])(bpy.data.images.new(n, N, N, float_buffer=False))
pics = {'d': image('d', False), 'n': image('n', True), 'r': image('r', True), 'ao': image('ao', True)}
target = {}
for m in man.data.materials: m.use_nodes = True; i = m.node_tree.nodes.new('ShaderNodeTexImage'); target[m.name] = i; m.node_tree.nodes.active = i
scene.render.engine = 'CYCLES'; k = scene.render.bake; k.margin = 4; k.use_clear = False
def aim(p):
    for i in target.values(): i.image = pics[p]
aim('ao'); scene.cycles.samples = 48
for o in high.values(): o.hide_render = True
only(man); bpy.ops.object.bake(type='AO', use_selected_to_active=False)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT'); parts = list(bpy.context.selected_objects); scene.cycles.samples = 6
for o in parts: o.hide_render = True
fuzz, skin_ = (next(o for o in parts if any(x and x.name == 'part_' + n and any(p.material_index == i for p in o.data.polygons[:1]) for i, x in enumerate(o.data.materials))) for n in ('tufts', 'face')) # too thin for texels of their own: they wear a spot of the full beard
z = coords(skin_); near_ = int(np.linalg.norm(z - c[dense], axis=1).argmin()); f_ = next(p for p in skin_.data.polygons if near_ in p.vertices[:]); spot = np.mean([skin_.data.uv_layers[0].data[i].uv[:] for i in f_.loop_indices], axis=0)
for i, l in enumerate(fuzz.data.uv_layers[0].data): l.uv = spot + np.array(((0, 1.5), (-1.3, -.8), (1.3, -.8))[i % 3]) / N
for o in parts:
    n = next(m.name for m in o.data.materials if m and any(p.material_index == i for i, x in enumerate(o.data.materials) if x == m for p in o.data.polygons[:1]))[5:]
    if n == 'tufts': continue
    h = high[n]; h.hide_render = o.hide_render = False
    for p, kind in (('d', 'DIFFUSE'), ('n', 'NORMAL'), ('r', 'ROUGHNESS')):
        aim(p); only(h, o); bpy.context.view_layer.objects.active = o
        bpy.ops.object.bake(type=kind, pass_filter={'COLOR'} if kind == 'DIFFUSE' else set(), use_selected_to_active=True, cage_extrusion=.012 if n in ('poncho', 'coat', 'trousers', 'scarf') else .005, max_ray_distance=.03, normal_space='TANGENT', margin=4)
    h.hide_render = o.hide_render = True; print('BAKE', n)
only(*parts); bpy.ops.object.join(); man = bpy.context.view_layer.objects.active; man.name = man.data.name = 'trader_man_LOD0'
A = lambda p: np.array(pics[p].pixels[:], np.float32).reshape(N, N, 4)
def save(a, name, srgb=False):
    i = bpy.data.images.new(name, N, N, alpha=a.shape[2] == 4); i.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; i.pixels = (a if a.shape[2] == 4 else np.concatenate([a, np.ones((N, N, 1), np.float32)], 2)).astype(np.float32).ravel()
    i.filepath_raw = f'{art}/Places/{name}'; i.file_format = 'JPEG' if name.endswith('jpg') else 'PNG'; i.save()
n = A('n'); empty = n[..., :3].sum(2) < .05; n[empty, :3] = (.5, .5, 1); r, ao = A('r')[..., 0], A('ao')[..., 0]; ao[ao == 0] = 1
save(A('d')[..., :3], 'trader_man_d.jpg', True); save(n[..., :3], 'trader_man_n.png'); save(np.stack([r * 0, ao, r * 0, 1 - np.where(empty, .9, r)], 2), 'trader_man_m.png')

# --- one material, levels, bones
m = bpy.data.materials.new('trader_man'); man.data.materials.clear(); man.data.materials.append(m); man.data.polygons.foreach_set('material_index', [0] * len(man.data.polygons)); man.data.update()
levels = [man]
for i, tris in ((1, 5000), (2, 1200)):
    o = man.copy(); o.data = man.data.copy(); scene.collection.objects.link(o); o.name = o.data.name = f'trader_man_LOD{i}'; only(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = tris / sum(len(p.vertices) - 2 for p in o.data.polygons); bpy.ops.object.modifier_apply(modifier='d'); levels.append(o)
for o in levels[1:]:
    only(o)
    if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bpy.ops.object.shade_smooth_by_angle(angle=1.2)
for o in levels: only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.delete_loose(); bpy.ops.object.mode_set(mode='OBJECT')
bones = bpy.data.objects.new('trader_bones', bpy.data.armatures.new('trader_bones')); scene.collection.objects.link(bones); only(bones); bpy.ops.object.mode_set(mode='EDIT'); e = bones.data.edit_bones
for name, a, b_, up in (('root', (0, 1.5, .2), (0, 1.5, .36), None), ('chest', (0, 1.5, .40), (0, 1.47, .70), 'root'), ('head', tuple(neck.lerp(jaw, .7)), tuple(crown), 'chest')): x = e.new(name); x.head, x.tail = a, b_; x.parent = e[up] if up else None
bpy.ops.object.mode_set(mode='OBJECT')
for o in levels: o.parent = bones; k = o.modifiers.new('a', 'ARMATURE'); k.object = bones
only(bones, *levels); bpy.ops.export_scene.fbx(filepath=f'{art}/Places/trader_man.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
print('LOW', [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in levels])

# --- the look of it in the boat, by day, under cloud, late, and near
if len(args) > 2:
    m.use_nodes = True; t = m.node_tree; p = next(x for x in t.nodes if x.type == 'BSDF_PRINCIPLED')
    def tex(name, data): i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{art}/Places/{name}'); i.image.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return i
    t.links.new(tex('trader_man_d.jpg', False).outputs[0], p.inputs['Base Color']); x = t.nodes.new('ShaderNodeNormalMap'); t.links.new(tex('trader_man_n.png', True).outputs[0], x.inputs[1]); t.links.new(x.outputs[0], p.inputs['Normal']); y = t.nodes.new('ShaderNodeMath'); y.operation = 'SUBTRACT'; y.inputs[0].default_value = 1; t.links.new(tex('trader_man_m.png', True).outputs[1], y.inputs[1]); t.links.new(y.outputs[0], p.inputs['Roughness'])
    for o in list(O):
        if o.type == 'MESH' and o not in levels: o.hide_render = True
    for i, o in enumerate(levels): o.hide_render = i > 0
    before = set(O)
    for f in ('Boat/boat.fbx', 'Places/trader_cargo.fbx'): bpy.ops.import_scene.fbx(filepath=f'{art}/{f}')
    for o in set(O) - before: o.hide_render = not (o.name.endswith('LOD0') or o.name == 'trader_flag') or o.type != 'MESH'
    for s in (-1, 1): # the oars shipped, as TraderBuilder lays them
        was = set(O); bpy.ops.import_scene.fbx(filepath=f'{art}/Boat/oar.fbx'); w_ = Matrix.Translation((s * .46, 1.0, .24)) @ Matrix.Rotation(-s * .06, 4, 'Z') @ Matrix.Rotation(-.015, 4, 'X') @ Matrix.Rotation(1.5, 4, 'Y')
        for o in set(O) - was: o.hide_render = not o.name.startswith('oar_LOD0'); o.matrix_world = w_ @ o.matrix_world if not o.parent else o.matrix_world
    pic = {'oar': 'Boat/oar_d.jpg', 'trader': 'Places/trader_d.jpg', 'tarp': 'Camp/tarp_d.jpg', 'blanket': 'Camp/blanket_d.jpg'}
    for k in {s.material for o in set(O) - before if o.type == 'MESH' for s in o.material_slots if s.material}:
        k.use_nodes = True; q = next(x for x in k.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); i = k.node_tree.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f"{art}/{pic.get(k.name.split('.')[0], 'Places/planks_grey_d.jpg')}"); k.node_tree.links.new(i.outputs[0], q.inputs['Base Color']); q.inputs['Roughness'].default_value = .8
    w = scene.world or bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; bg = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND')
    sun = O.get('sun') or bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); cam = O.get('cam') or bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    for o in (sun, cam):
        if o.name not in scene.collection.objects: scene.collection.objects.link(o)
    scene.camera = cam; scene.cycles.samples = 48; scene.render.resolution_x, scene.render.resolution_y = 640, 800; mid = Vector((0, 1.3, .55))
    day = ((3.6, (1, .95, .88), (.75, .1, -.6), .55), (.0, (1, 1, 1), (0, 0, 0), 1.1), (2.6, (1, .62, .35), (1.25, 0, -1.1), .25))
    for name, way, far, light in (('front', (.15, -1, .3), 3, 0), ('side', (1, -.05, .2), 3, 0), ('near', (-.35, -1, .55), 1.7, 1), ('back', (-.35, 1, .3), 3, 2), ('shore', (.45, -1, .17), 9, 0)):
        power, tone, turn, sky = day[light]; sun.data.energy = power; sun.data.color = tone; sun.rotation_euler = turn; bg.inputs[0].default_value = (.62, .72, .85, 1); bg.inputs[1].default_value = sky
        cam.data.lens = 60; cam.location = mid + Vector(way).normalized() * far; cam.rotation_euler = (mid - cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{work}/grey_{name}.png'; bpy.ops.render.render(write_still=True)
    head = bones.pose.bones['head']; rest_ = head.matrix.copy()
    for name, nod, yaw, way in (('nod', 11, 0, (.2, -1, .5)), ('nodside', 11, 0, (1, -.2, .1)), ('turn', -3, 52, (.8, -1, .4)), ('turnback', -3, -52, (.8, -1, .4)), ('face', 0, 0, (.12, -1, .02))): # the farthest that Trader.Look bends the neck
        at = rest_.translation; head.matrix = Matrix.Translation(at) @ Matrix.Rotation(np.radians(yaw), 4, 'Z') @ Matrix.Rotation(np.radians(nod), 4, 'X') @ Matrix.Translation(-at) @ rest_; bpy.context.view_layer.update()
        mid = Vector((0, 1.38, .88)); cam.data.lens = 60; cam.location = mid + Vector(way).normalized() * 1.3; cam.rotation_euler = (mid - cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{work}/pose_{name}.png'; bpy.ops.render.render(write_still=True)
print('MAN DONE')
