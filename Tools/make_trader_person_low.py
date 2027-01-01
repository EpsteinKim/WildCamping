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
names = {'poncho': 3450, 'scarf': 700, 'hat': 1700, 'handL': 1500, 'handR': 1500, 'boots': 1500, 'soles': 260, 'trousers': 1650, 'coat': 750, 'face': 2900, 'eyes': 300, 'tally': 150, 'sheet': 40}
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
material(high['coat'], (.20, .175, .14), .92, (500, .12), .0008)
material(high['boots'], (.066, .040, .025), .55, (90, .12), .0008); material(high['soles'], (.028, .024, .021), .85, (80, .15), .0008)
material(high['hat'], None, .9, (400, .06), 0, picture(work + '/hat/textures/fishermans_hat_diff_1k.jpg', (.62, .52, .42)))
material(high['tally'], (.17, .105, .06), .75, (45, .2), .0004); material(high['sheet'], None, .85, (30, .05), 0, painted(high['sheet'], None))
for s in 'LR': material(high['hand' + s], None, .55, (200, .04), .0002, picture(art + '/Hands/skin_d.jpg', (.9, .86, .84)))
only(high['face']); k = high['face'].modifiers.new('s', 'SUBSURF'); k.subdivision_type = 'SIMPLE'; k.levels = 1; bpy.ops.object.modifier_apply(modifier='s') # half a millimetre: strands and wrinkles
c = coords(high['face']); axis = np.array((crown - jaw).normalized()); fore = np.array((0, -1, 0)) - axis * -axis[1]; fore /= np.linalg.norm(fore); r = c - np.array(jaw); u, f = r @ axis, r @ fore # up from the jaw's joint, and forward
me = high['face'].data; k = np.where((abs(c[:, 0] - jaw.x) < .012) & (u > .02))[0]; k = k[f[k].argmax()]; nu, nf = u[k], f[k] # the tip of the nose
from mathutils.bvhtree import BVHTree; from mathutils import noise
def fold(x, line, width): return np.exp(-((x - line) / width) ** 2)
def grain(p, a, b, z=0): return np.array([noise.noise(Vector((v[0] * a, v[1] * a, v[2] * b + z))) for v in p.tolist()])
# the body's mouth stands open 8 mm, down to the throat: how far, by columns; the lower lip and the chin are lifted till it shuts
tree = BVHTree.FromPolygons([v.co[:] for v in me.vertices], [q.vertices[:] for q in me.polygons]); A3, F3 = Vector(axis), Vector(fore); xs = np.arange(-.032, .0321, .002); above, below = [], []
for x in xs:
    deep = [float(h) for h in np.arange(nu - .056, nu - .030, .0005) if (lambda d: not d or d > .3 - nf + .05)(tree.ray_cast(jaw + Vector((x, 0, 0)) + A3 * float(h) + F3 * .3, -F3)[3])]
    above.append(max(deep) if deep else np.nan); below.append(min(deep) if deep else np.nan)
above, below = np.array(above), np.array(below); ok = ~np.isnan(above); assert ok.sum() > 15, 'the mouth is not where it was'
above, below = np.interp(xs, xs[ok], above[ok]), np.interp(xs, xs[ok], below[ok]); wide = np.where(ok, above - below, 0); wide = np.convolve(np.pad(wide, 2, 'edge'), np.ones(5) / 5, 'valid') * wide.max() / max(np.convolve(wide, np.ones(5) / 5, 'same').max(), 1e-6)
off = c[:, 0] - jaw.x; lips_at = np.interp(off, xs, above); under = np.interp(off, xs, below); lift = np.interp(off, xs, wide); front = ramp(f, nf - .060, nf - .035); chin = ramp(u, under - .055, under - .012); lift = lift * chin + wide.max() * .8 * (1 - chin) * ramp(u, under - .075, under - .050)
lower = u < (lips_at + under) / 2; c = c + axis * (lift * front * lower * 1.06)[:, None]; u = (c - np.array(jaw)) @ axis; lips = float(np.interp(0, xs, above)); print('LOW nose', round(float(nu), 3), 'lips', round(lips, 3), 'were open', round(float(wide.max()), 4))
# an old face: what the years pushed in and what they let hang
wide_ = abs(off); marks = np.zeros(len(c)); push = np.zeros(len(c)); nrm = np.empty(len(c) * 3, np.float32); me.vertices.foreach_get('normal', nrm); nrm = nrm.reshape(-1, 3)
push -= .0045 * np.exp(-((wide_ - .044) / .015) ** 2 - ((u - nu + .016) / .020) ** 2) * front # hollow cheeks
along = np.clip((nu + .002 - u) / .038, 0, 1); smile = fold(wide_, .0185 + .017 * along, .0026) * ramp(nu + .006 - u, 0, .006) * ramp(u, nu - .042, nu - .034) * front; push -= .0022 * smile; marks += smile * .6
only(high['eyes']); k = high['eyes'].modifiers.new('s', 'SUBSURF'); k.levels = 1; bpy.ops.object.modifier_apply(modifier='s'); e = coords(high['eyes']); look = np.zeros(len(e)); balls = []; low_look = fore * np.cos(.27) - axis * np.sin(.27)
for half in (e[:, 0] < jaw.x, e[:, 0] >= jaw.x): ball = (e[half].max(0) + e[half].min(0)) / 2; d = e[half] - ball; look[half] = np.degrees(np.arccos(np.clip(d @ low_look / np.linalg.norm(d, axis=1), -1, 1))); balls.append((ball, np.linalg.norm(d, axis=1).max()))
brow = np.zeros(len(c)); lid = np.zeros(len(c))
for ball, size in balls: # the lids turn on the ball, the upper one down and the lower a little up; over them the brow
    d = c - ball; far = np.linalg.norm(d, axis=1); up, out = d @ axis, d @ fore; tilt = np.degrees(np.arctan2(up, out)); near_ = (1 - ramp(far, size * 1.1, size * 1.45)) * (out > 0); away = np.sign(ball[0] - jaw.x) * d[:, 0]
    by = np.radians(-25 * near_ * ramp(tilt, 2, 16) * (1 - ramp(tilt, 45, 75)) + 14 * near_ * ramp(-tilt, 4, 16) * (1 - ramp(-tilt, 40, 65))); new = np.outer(up * np.cos(by) + out * np.sin(by), axis) + np.outer(out * np.cos(by) - up * np.sin(by), fore); flat = np.outer(up, axis) + np.outer(out, fore); c = c + new - flat
    lid = np.maximum(lid, (1 - ramp(far, size * 1.03, size * 1.16)) * (out > 0))
    arch = size * 1.22 + .0035 * (1 - ((away - .006) / .020) ** 2) - .003 * ramp(away, .008, .024); brow = np.maximum(brow, np.exp(-((up - arch) / (.0050 - .0016 * ramp(away, .004, .024))) ** 2) * ramp(away, -.020, -.012) * (1 - ramp(away, .022, .031)) * (out > 0))
    bag = -size * 1.02 - .0035 + .0042 * (away / .018) ** 2; span = ramp(away, -.018, -.010) * (1 - ramp(away, .012, .020)) * (out > -.004); line = fold(up, bag - .0035, .0014) * span; push += (.0016 * fold(up, bag + .0005, .0028) * span - .0014 * line); marks += .7 * line # the bags
    px, pu = away - .0165, up + .001; rad = np.hypot(px, pu); turn = np.degrees(np.arctan2(pu, px)) # crow's feet from the outer corner
    for deg, deep in ((-38, .7), (-13, 1), (4, .6), (31, .35)): deep *= .75 + .5 * (ball[0] > jaw.x) * (deg < 0); line = deep * np.exp(-(np.radians(turn - deg - 250 * (rad - .012) * np.sign(deg)) * rad / .0014) ** 2) * ramp(rad, .003, .007) * (1 - ramp(rad, .017, .027)) * (px > 0); push -= .0008 * line; marks += .3 * line
    line = fold(wide_, .0055, .0012) * ramp(up, .004, .010) * (1 - ramp(up, .022, .032)) * front; push -= .0006 * line; marks += .25 * line # between the brows
print('LOW eyes', [(np.round(b_, 3).tolist(), round(float(s_), 4)) for b_, s_ in balls], 'brow', round(float(brow.max()), 2))
push -= .0004 * np.abs(grain(c, 260, 260)) * front; c = c + nrm * push[:, None]; marks = np.clip(marks, 0, 1)
# a full grey beard and a moustache over the lip. hang: how a strand runs, down and a little out
side = ramp(f, nf - .125, nf - .095); ragged = grain(c, 55, 55, 3) * .006 + grain(c, 190, 190, 7) * .005; strand = .5 + .5 * grain(c, 420, 55); lock = .5 + .5 * grain(c, 130, 26, 9)
corner = nu - .032; cheek = corner + .066 * np.clip((nf - .034 - f) / .075, 0, 1) ** 1.15; line = np.where(wide_ < .036, np.minimum(nu - .019, nu - .019 + (corner - nu + .021) * ramp(wide_, .016, .036)), cheek) + ragged # from the sideburn aslant down the cheek to the corner of the mouth, and up under the nose
edge = 1 - np.clip((u - line + np.where(wide_ < .034, .003, .012)) / np.where(wide_ < .034, .006, .022), 0, 1); beard = side * np.clip(edge * 2.0 - strand * 1.0 * (1 - edge), 0, 1) * (1 - ramp(f, nf - .026, nf - .020) * ramp(u, nu - .024, nu - .019)); lower_lip = fold(u, lips - .0065, .0045) * (1 - ramp(wide_, .013, .021)) * front; beard *= 1 - .95 * lower_lip
tache = beard * ramp(u, lips - .003, lips + .003) * (1 - ramp(wide_, .030, .042)) * front; root = ramp(nu - .019 + ragged * .4 - u, 0, .016); full = ramp(lips - .008 - u, 0, .030) * ramp(f, nf - .11, nf - .06) # over the lip; and from the chin on
length = beard * (.0026 * (1 - tache * (1 - root)) + .0030 * tache * root + .0125 * full) * (.55 + .6 * lock + .45 * strand); c = c + nrm * (length * (1 - .35 * full))[:, None] - axis * (length * .55 * full + .0060 * tache * root * (.6 + .5 * lock) * (1 - ramp(u, lips + .004, lips + .017)))[:, None] + fore * (.0010 * tache * root)[:, None]
hair = np.maximum(np.maximum(ramp(-f, -.015, .02) * ramp(u, -.005, .02), ramp(u, .12, .14)), ramp(nf - f + ragged, .082, .096) * ramp(u, nu + .012, nu + .030) * ramp(wide_, .045, .055)) # the temples too, down to the beard
c = c + nrm * (.0028 * hair * strand + .0030 * brow * (.4 + strand))[:, None]; me.vertices.foreach_set('co', c.astype(np.float32).ravel()); me.update()
material(high['eyes'], None, .3, (30, .01), 0, painted(high['eyes'], mix(mix((.010, .009, .009), (.070, .046, .028), ramp(look, 11, 14)), (.175, .140, .112), ramp(look, 32, 36)))) # pupil, iris, a white that is not white
blotch = np.clip(.5 + grain(c, 34, 34, 5) * .9 + grain(c, 120, 120) * .5, 0, 1); flush = np.maximum(fold(u, nu, .018) * front, .8 * np.exp(-((wide_ - .034) / .016) ** 2 - ((u - nu - .012) / .014) ** 2) * front)
skin = mix(mix((.385, .222, .145), (.300, .160, .102), blotch), (.360, .125, .080), flush * .6); skin = mix(skin, (.130, .052, .034), np.clip(marks * .6 + lid * .55, 0, .8)); skin = mix(skin, (.27, .105, .08), lower_lip * .8)
grey = mix(mix((.060, .050, .041), (.270, .245, .210), np.clip(strand * 1.7 - .25, 0, 1)), (.170, .135, .100), tache * .55) * (.62 + .55 * lock)[:, None]
material(high['face'], None, .62, (260, .10), .0003, painted(high['face'], mix(mix(skin, grey, np.clip(beard * 1.15, 0, 1)), grey * .72, np.maximum(hair, brow * np.clip(.3 + strand, 0, 1)))))
# single tufts that stand from the chin and the jaw: thin three-sided spikes, so the outline is not a cut edge
spot = np.where((beard > .8) & (u < lips - .034) & (f > nf - .095) & (nrm @ axis < .1))[0]; rnd = np.random.default_rng(4); spot = rnd.choice(spot, min(150, len(spot)), replace=False); vs, fs = [], []; 
for q in spot:
    n_ = nrm[q]; down = -axis - n_ * (-axis @ n_); down /= max(np.linalg.norm(down), 1e-6); a_ = np.cross(n_, down); go = down * .9 - axis * .3 + n_ * rnd.uniform(.0, .14) + a_ * rnd.uniform(-.25, .25); go /= np.linalg.norm(go); w_ = rnd.uniform(.0012, .0022); p0 = c[q] - go * .006 - n_ * .0015; k = len(vs)
    vs += [p0 + a_ * w_, p0 - a_ * w_, p0 + np.cross(go, a_) * w_ * .8, p0 + go * rnd.uniform(.014, .026)]; fs += [(k, k + 1, k + 3), (k + 1, k + 2, k + 3), (k + 2, k, k + 3), (k + 2, k + 1, k)]
k = bpy.data.meshes.new('tufts'); k.from_pydata([tuple(map(float, v)) for v in vs], [], fs); k.update(); high['tufts'] = bpy.data.objects.new('tufts', k); scene.collection.objects.link(high['tufts']); names['tufts'] = 9999; material(high['tufts'], (.175, .155, .130), .8)

# --- the near level, a part at a time, then one unwrapping for all
low = []
# What may lose more faces than the rest (1) and what less (0): his back is to the water and the thighs are under the cape; cuffs and trouser ends are what one looks at, and had corners in their outline.
ends = np.array([rig.pose.bones['hand' + s_].head[:] for s_ in 'LR']); spare = {
    'poncho': lambda c: .35 + .65 * ramp(c[:, 1], 1.50, 1.58),
    'trousers': lambda c: .05 + .95 * np.maximum(ramp(c[:, 1], 1.20, 1.28), ramp(c[:, 2], .32, .42)),
    'coat': lambda c: .05 + .95 * ramp(np.linalg.norm(c[:, None] - ends[None], axis=2).min(1), .11, .16)}
for n, tris in names.items():
    o = high[n].copy(); o.data = high[n].data.copy(); scene.collection.objects.link(o); o.name = 'low_' + n; only(o)
    if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    many = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if many > tris:
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = tris / many
        if n in spare: d.vertex_group = 'spare'; d.vertex_group_factor = 1; g = o.vertex_groups.new(name='spare'); [g.add([i], float(w), 'REPLACE') for i, w in enumerate(spare[n](coords(o)))]
        bpy.ops.object.modifier_apply(modifier='d')
    for layer in list(o.data.uv_layers): o.data.uv_layers.remove(layer)
    for a in list(o.data.color_attributes): o.data.color_attributes.remove(a)
    o.vertex_groups.clear(); z = coords(o); chest = ramp(z[:, 2], .42, .72) if n in ('poncho', 'coat', 'scarf') else np.zeros(len(z)); head = np.maximum(ramp(z[:, 2], neck.z + .02, neck.z + .09), ramp(jaw.y - z[:, 1], .035, .06)) if n == 'face' else np.full(len(z), float(n in ('hat', 'eyes')))
    if n == 'tufts': head = np.ones(len(z))
    if n == 'face': chest = 1 - head
    for name, w in (('root', 1 - chest - head), ('chest', chest), ('head', head)):
        g = o.vertex_groups.new(name=name)
        for i in np.nonzero(w > .003)[0]: g.add([int(i)], float(w[i]), 'REPLACE')
    k = bpy.data.materials.new('part_' + n); o.data.materials.clear(); o.data.materials.append(k); o.data.uv_layers.new(name='UVMap'); low.append(o)
# --- the trousers, for the pictures only: small folds where they bag over the boots, and the felled seam down the outside and the inside of each leg
o = high['trousers']; only(o); k = o.modifiers.new('s', 'SUBSURF'); k.levels = 3; bpy.ops.object.modifier_apply(modifier='s'); me = o.data; c = coords(o); nrm = np.empty(len(c) * 3, np.float32); me.vertices.foreach_get('normal', nrm); nrm = nrm.reshape(-1, 3); dent = np.zeros(len(c)); dark = np.zeros(len(c))
for side, s_ in ((1, 'L'), (-1, 'R')):
    mine = np.nonzero(c[:, 0] * side > 0)[0]; q = c[mine]; shin, thigh = rig.pose.bones['shin' + s_], rig.pose.bones['thigh' + s_]; A, K, H = (np.array(x) for x in (shin.tail, shin.head, thigh.head)); ax = (K - A) / np.linalg.norm(K - A); t = (q - A) @ ax; d = q - A - np.outer(t, ax); d /= np.linalg.norm(d, axis=1)[:, None]
    calf = 1 - ramp(q[:, 2], .30, .40); calf *= 1 - ramp(q[:, 1], 1.20, 1.28); edge = np.exp(-((t - .175) / .022) ** 2)
    a = np.arctan2(d[:, 0], -d[:, 1]); dice = np.random.default_rng(7 + side); v = np.zeros(len(q)) # round the leg, 0 in front
    for _ in range(26): # short folds lying across the leg where the cloth sags on itself: sharp below, easy above, each running out at both ends
        a0, long_, t0, slope, bow, deep = dice.uniform(-np.pi, np.pi), dice.uniform(.35, .95), .178 + .125 * dice.random() ** 1.5, dice.uniform(-.022, .022), dice.uniform(.004, .014), dice.uniform(.45, 1)
        e = (a - a0 + np.pi) % (2 * np.pi) - np.pi; h = t - (t0 + slope * e - bow * (1 - (e / long_) ** 2)); v = np.maximum(v, .0024 * deep * np.clip(1 - (e / long_) ** 2, 0, 1) * np.where(h < 0, np.exp(-(h / .0028) ** 2), np.exp(-(h / .0075) ** 2)))
    v *= calf
    for _ in range(18): # and gathers standing on the edge where it turns in
        a0, wide, tall = dice.uniform(-np.pi, np.pi), dice.uniform(.05, .10), dice.uniform(.016, .034); e = (a - a0 + np.pi) % (2 * np.pi) - np.pi; v = np.maximum(v, .0018 * np.exp(-(e / wide) ** 2) * np.clip(1 - (t - .165) / tall, 0, 1) * calf)
    th = (K - H) / np.linalg.norm(K - H); off = np.where(q[:, 1] < K[1] + .05, d[:, 1] * .065, 9); u = (q - H) @ th; w = q - H - np.outer(u, th); off = np.where((q[:, 1] > K[1] + .05) | (q[:, 2] > K[2]), w[:, 2] + .01, off) # across the seam: fore and aft on the shin, up and down on the thigh
    band = np.exp(-(off / .0055) ** 4); stitch = np.exp(-((np.abs(off) - .0062) / .0016) ** 2); v = v * (1 - .5 * band) - .0011 * band + .0011 * stitch * (.6 + .4 * np.sin(np.where(q[:, 1] < K[1] + .05, t, u) * 2 * np.pi / .012))
    dent[mine] = v; dark[mine] = np.clip(v / .0026, 0, 1) * .18 + stitch * .22
c = c - nrm * dent[:, None]; me.vertices.foreach_set('co', c.astype(np.float32).ravel()); me.update(); o.data.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
material(o, None, .9, (500, .12), .0008, painted(o, np.array((.075, .070, .064)) * (1 - dark)[:, None]))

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
    bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
    share = {'part_face': 1.75, 'part_eyes': 1.75, 'part_handL': 1.2, 'part_handR': 1.2, 'part_poncho': 1.15, 'part_coat': 1.1, 'part_trousers': .9, 'part_boots': .85, 'part_soles': .4}; uv = man.data.uv_layers[0].data # he is looked in the face, not under the cape
    for p in man.data.polygons:
        k = share.get(man.data.materials[p.material_index].name)
        for i in p.loop_indices if k else (): uv[i].uv = uv[i].uv * k
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.pack_islands(rotate=True, shape_method='CONCAVE', margin=.0013); bpy.ops.object.mode_set(mode='OBJECT')
unwrap(None, 1.15)
for turn in range(5): # those are cut out and laid down by themselves
    late, n = twice(man); print('LOW texels claimed twice', n, 'by', len(late))
    if n < 60: break
    unwrap(late, .8)
image = lambda n, data: (lambda i: (setattr(i.colorspace_settings, 'name', 'Non-Color' if data else 'sRGB'), i)[1])(bpy.data.images.new(n, N, N, float_buffer=False))
pics = {'d': image('d', False), 'n': image('n', True), 'r': image('r', True), 'ao': image('ao', True)}; pics['ao'].generated_color = (1, 1, 1, 1) # what is not baked is open to the sky: black there could not be told from a deep fold, and folds came out as bright lines
target = {}
for m in man.data.materials: m.use_nodes = True; i = m.node_tree.nodes.new('ShaderNodeTexImage'); target[m.name] = i; m.node_tree.nodes.active = i
scene.render.engine = 'CYCLES'; k = scene.render.bake; k.margin = 4; k.use_clear = False
def aim(p):
    for i in target.values(): i.image = pics[p]
aim('ao'); scene.cycles.samples = 48
for o in high.values(): o.hide_render = True
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 1.5, .161)); seat = bpy.context.object; seat.scale = (1.05, .4, .04) # the thwart he sits on shades the cloth that lies on it
only(man); bpy.ops.object.bake(type='AO', use_selected_to_active=False); bpy.data.objects.remove(seat)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT'); parts = list(bpy.context.selected_objects); scene.cycles.samples = 6
for o in parts: o.hide_render = True
fuzz, skin_ = (next(o for o in parts if any(x and x.name == 'part_' + n and any(p.material_index == i for p in o.data.polygons[:1]) for i, x in enumerate(o.data.materials))) for n in ('tufts', 'face')) # too thin for texels of their own: they wear a spot painted for them on the crown, under the hat
z = coords(skin_); near_ = int(np.linalg.norm(z - np.array(crown), axis=1).argmin()); f_ = next(p for p in skin_.data.polygons if near_ in p.vertices[:]); spot = np.mean([skin_.data.uv_layers[0].data[i].uv[:] for i in f_.loop_indices], axis=0)
for i, l in enumerate(fuzz.data.uv_layers[0].data): l.uv = spot + np.array(((0, 1.5), (-1.3, -.8), (1.3, -.8))[i % 3]) / N
for o in parts:
    n = next(m.name for m in o.data.materials if m and any(p.material_index == i for i, x in enumerate(o.data.materials) if x == m for p in o.data.polygons[:1]))[5:]
    if n == 'tufts': continue
    h = high[n]; h.hide_render = o.hide_render = False
    for p, kind in (('d', 'DIFFUSE'), ('n', 'NORMAL'), ('r', 'ROUGHNESS')):
        aim(p); only(h, o); bpy.context.view_layer.objects.active = o
        bpy.ops.object.bake(type=kind, pass_filter={'COLOR'} if kind == 'DIFFUSE' else set(), use_selected_to_active=True, cage_extrusion=.012 if n in ('poncho', 'coat', 'trousers', 'scarf') else .005, max_ray_distance=.03, normal_space='TANGENT', margin=4)
    if n == 'eyes': # deep between the lids they went black as holes: a wet ball throws back what little there is
        q = next(x for x in o.data.materials if x and x.name == 'part_eyes').node_tree; e = q.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (.45, .45, .45, 1); q.links.new(e.outputs[0], next(x for x in q.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0]); aim('ao'); only(o); bpy.ops.object.bake(type='EMIT', use_selected_to_active=False, margin=2)
    h.hide_render = o.hide_render = True; print('BAKE', n)
only(*parts); bpy.ops.object.join(); man = bpy.context.view_layer.objects.active; man.name = man.data.name = 'trader_man_LOD0'
A = lambda p: np.array(pics[p].pixels[:], np.float32).reshape(N, N, 4)
def save(a, name, srgb=False):
    i = bpy.data.images.new(name, N, N, alpha=a.shape[2] == 4); i.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; i.pixels = (a if a.shape[2] == 4 else np.concatenate([a, np.ones((N, N, 1), np.float32)], 2)).astype(np.float32).ravel()
    i.filepath_raw = f'{art}/Places/{name}'; i.file_format = 'JPEG' if name.endswith('jpg') else 'PNG'; i.save()
x, y = (int(v * N) for v in spot); own = np.s_[max(y - 3, 0):y + 4, max(x - 3, 0):x + 4]; colour = A('d'); colour[own] = (.47, .44, .40, 1)
n = A('n'); n[own] = (.5, .5, 1, 1); empty = n[..., :3].sum(2) < .05; n[empty, :3] = (.5, .5, 1); r, ao = A('r')[..., 0], A('ao')[..., 0]; ao = np.maximum(ao, .2); ao[own] = .8; r[own] = .85
save(colour[..., :3], 'trader_man_d.jpg', True); save(n[..., :3], 'trader_man_n.png'); save(np.stack([r * 0, ao, r * 0, 1 - np.where(empty, .9, r)], 2), 'trader_man_m.png')

# --- one material, levels, bones
m = bpy.data.materials.new('trader_man'); man.data.materials.clear(); man.data.materials.append(m); man.data.polygons.foreach_set('material_index', [0] * len(man.data.polygons)); man.data.update()
levels = [man]
# Blender's decimation joins over the seams of the picture: stripes of the cape broke and black bits of empty picture stood in it from four metres off. Here a corner only ever moves onto its neighbour, with the place in the picture and
# the normal that one has, and a corner on a seam only along the seam.
import heapq
only(man); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.mesh.delete_loose(); bpy.ops.object.mode_set(mode='OBJECT')
me = man.data; P = coords(man).astype(float); loops = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', loops); tri = loops.reshape(-1, 3); uv = np.empty(len(loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); way = np.array([tuple(c.vector) for c in me.corner_normals])
_, first, wedge = np.unique(np.column_stack([loops, np.round(uv * N * 4).astype(int)]), axis=0, return_index=True, return_inverse=True); wedge = wedge.ravel().reshape(-1, 3); W = uv[first].astype(float) # a wedge: a corner with its place in the picture
faces = {f: [(int(tri[f, k]), int(wedge[f, k])) for k in range(3)] for f in range(len(tri))}; at = [set() for _ in P]
for f, t in faces.items():
    for v, _ in t: at[v].add(f)
Q = np.zeros((len(P), 4, 4)); size = np.sqrt(np.linalg.norm(np.cross(P[tri[:, 1]] - P[tri[:, 0]], P[tri[:, 2]] - P[tri[:, 0]]), axis=1).sum() / np.abs(np.cross(W[wedge[:, 1]] - W[wedge[:, 0]], W[wedge[:, 2]] - W[wedge[:, 0]])).sum()) # metres to the width of the picture
def plane(n, p, k): q = np.append(n, -n @ p); return np.outer(q, q) * k
def sides(u, v): return [(f, dict(faces[f])) for f in at[u] & at[v]]
def torn(u, v): s_ = sides(u, v); return len(s_) != 2 or s_[0][1][u] != s_[1][1][u] or s_[0][1][v] != s_[1][1][v]
def near_(u): return {v for f in at[u] for v, _ in faces[f]} - {u}
for f, t in faces.items():
    a, b, c_ = (P[v] for v, _ in t); n = np.cross(b - a, c_ - a); area = np.linalg.norm(n)
    if area < 1e-12: continue
    n /= area
    for v, _ in t: Q[v] += plane(n, a, area)
    for (u, _), (v, _) in zip(t, t[1:] + t[:1]):
        if torn(u, v): e = P[v] - P[u]; w = np.cross(e, n); k = plane(w / max(np.linalg.norm(w), 1e-9), P[u], 2 * (e @ e)); Q[u] += k; Q[v] += k
def move(u, v): # what it costs to lay u on v, and the wedges that go with it; None if that would tear, fold or turn over anything
    shared = sides(u, v); open_ = len(shared) == 1
    if len(shared) not in (1, 2) or len(near_(u) & near_(v)) != len(shared): return
    goes = {}
    for _, t in shared:
        if goes.setdefault(t[u], t[v]) != t[v]: return
    left = [(f, dict(faces[f])[u]) for f in at[u] if dict(faces[f])[u] not in goes]
    if left and not loose: return
    seams = [w for w in near_(u) if torn(u, w)]
    if not loose and (seams and v not in seams or open_ and len(seams) != 2): return
    if not open_ and any(len(sides(u, w)) == 1 for w in seams): return
    cost = 0
    for f, w in left: goes[w] = w; a, b, c_ = (P[x] for x, _ in faces[f]); cost += .3 * np.linalg.norm(np.cross(b - a, c_ - a)) * np.sum((P[u] - P[v]) ** 2) # the last level: over a seam each piece keeps its own place in the picture, which slides a little
    if len(seams) == 2 and v in seams: # how far the picture's edge moves
        w = seams[0] if seams[1] == v else seams[1]
        for _, t in sides(u, w):
            a, b, p = W[t[w]], W[goes[t[u]]], W[t[u]]; e = b - a; d = p - a - e * np.clip((p - a) @ e / max(e @ e, 1e-12), 0, 1); cost += 3 * (d @ d) * size ** 2 * max(np.sum((P[v] - P[w]) ** 2), 1e-6)
    elif seams and not loose: return
    for f in at[u] - at[v]:
        t = faces[f]; old = [P[x] for x, _ in t]; new = [P[v] if x == u else P[x] for x, _ in t]; a, b = np.cross(old[1] - old[0], old[2] - old[0]), np.cross(new[1] - new[0], new[2] - new[0])
        if a @ b < .3 * np.linalg.norm(a) * np.linalg.norm(b) or np.linalg.norm(b) < 1e-9: return
        x, y = [W[w] for _, w in t], [W[goes[w]] if q == u else W[w] for q, w in t]; was_, now = ((z[1][0] - z[0][0]) * (z[2][1] - z[0][1]) - (z[1][1] - z[0][1]) * (z[2][0] - z[0][0]) for z in (x, y))
        if was_ * now <= 0: return
    p = np.append(P[v], 1); return p @ (Q[u] + Q[v]) @ p + cost + 1e-9 * np.sum((P[u] - P[v]) ** 2), goes
age = [0] * len(P); heap = []; loose = False
def offer(u):
    best = None
    for v in near_(u):
        k = move(u, v)
        if k and (best is None or k[0] < best[0]): best = (k[0], v)
    if best: heapq.heappush(heap, (best[0], u, best[1], age[u]))
for i, tris in ((1, 5000), (2, 2000)):
    loose = i == 2; heap.clear()
    for u in range(len(P)):
        if at[u]: offer(u)
    while len(faces) > tris and heap:
        _, u, v, then = heapq.heappop(heap)
        if then != age[u] or not at[u]: continue
        k = move(u, v)
        if not k: age[u] += 1; offer(u); continue
        for f in at[u] & at[v]:
            for x, _ in faces.pop(f): at[x].discard(f)
        for f in list(at[u]): faces[f] = [(v, k[1][w]) if x == u else (x, w) for x, w in faces[f]]; at[v].add(f)
        at[u].clear(); Q[v] += Q[u]
        for x in near_(v) | {v}: age[x] += 1; offer(x)
    kept = sorted({v for t in faces.values() for v, _ in t}); new = {v: n_ for n_, v in enumerate(kept)}; T = list(faces.values()); flat = [w for t in T for _, w in t]
    mesh = bpy.data.meshes.new(f'trader_man_LOD{i}'); mesh.from_pydata(P[kept].tolist(), [], [[new[v] for v, _ in t] for t in T]); mesh.uv_layers.new(name=me.uv_layers[0].name).data.foreach_set('uv', W[flat].astype(np.float32).ravel()); mesh.materials.append(m); mesh.polygons.foreach_set('use_smooth', [True] * len(T)); mesh.update(); mesh.normals_split_custom_set([tuple(way[first[w]]) for w in flat])
    o = bpy.data.objects.new(mesh.name, mesh); scene.collection.objects.link(o); o.matrix_world = man.matrix_world.copy(); levels.append(o)
    for g in man.vertex_groups:
        own_ = o.vertex_groups.new(name=g.name)
        for v in kept:
            for e in me.vertices[v].groups:
                if e.group == g.index: own_.add([new[v]], e.weight, 'REPLACE')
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
