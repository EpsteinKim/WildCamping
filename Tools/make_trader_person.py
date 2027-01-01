"""Blender: the trader, seated on the stern thwart of the boat (boat's own space, the bow towards -y), from a CC0 body: Blender Studio's Human Base Meshes. The clothes are cloth that fell on it.
Tools/blender.sh --factory-startup -b -P Tools/make_trader_person.py -- <human_base_meshes_bundle.blend> <fishermans_hat.blend> <out folder>   grey pictures only, so far"""
import bpy, bmesh, sys, os, math, numpy as np
from mathutils import Matrix, Vector
body_file, hat_file, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:3])
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(HERE, '../Assets/Art')
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
def link(o): scene.collection.objects.link(o); return o
def only(o): bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
def apply(o, *kinds):
    only(o)
    for m in [m.name for m in o.modifiers if m.type in kinds]: bpy.ops.object.modifier_apply(modifier=m)
def coords(o): a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
def grey(o, tone, rough=.8):
    m = bpy.data.materials.new(o.name); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (tone,) * 3 + (1,); b.inputs['Roughness'].default_value = rough
    o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); return o
def take(file, names):
    with bpy.data.libraries.load(file) as (a, b): b.objects = [n for n in a.objects if names(n)]
    return [link(o) for o in b.objects if o and o.type == 'MESH']

SEAT, REST, HIP = .205, -.055, 1.50   # the stern thwart, the boards the feet stand on, how far back the hips are
# --- the body and its bones
body, *eyes = sorted(take(body_file, lambda n: n.startswith('GEO-body_male_realistic')), key=lambda o: -len(o.data.vertices))
for m in list(body.modifiers): body.modifiers.remove(m)
bpy.context.view_layer.update(); home = body.matrix_world.inverted() # it stands off the middle in its file
for o in (body, *eyes): o.data.transform(home @ o.matrix_world); o.parent = None
for o in (body, *eyes): o.matrix_world = Matrix()
J = {'pelvis': ((0, .01, .92), (0, .02, 1.06)), 'spine': ((0, .02, 1.06), (0, .02, 1.24)), 'chest': ((0, .02, 1.24), (0, 0, 1.42)), 'neck': ((0, 0, 1.42), (0, -.03, 1.51)), 'head': ((0, -.03, 1.51), (0, -.05, 1.69))}
for s, k in (('L', 1), ('R', -1)):
    J |= {f'clav{s}': ((k * .03, -.01, 1.39), (k * .165, .01, 1.37)), f'arm{s}': ((k * .165, .01, 1.37), (k * .295, .005, 1.075)), f'fore{s}': ((k * .295, .005, 1.075), (k * .385, -.075, .85)), f'hand{s}': ((k * .385, -.075, .85), (k * .418, -.112, .775)), f'fing{s}': ((k * .418, -.112, .775), (k * .44, -.15, .71)),
          f'thigh{s}': ((k * .095, 0, .89), (k * .137, 0, .475)), f'shin{s}': ((k * .137, 0, .475), (k * .172, .055, .09)), f'foot{s}': ((k * .172, .055, .09), (k * .215, -.09, .02))}
up = {'spine': 'pelvis', 'chest': 'spine', 'neck': 'chest', 'head': 'neck'} | {f'{a}{s}': b + (s if b != 'chest' and b != 'pelvis' else '') for s in 'LR' for a, b in (('clav', 'chest'), ('arm', 'clav'), ('fore', 'arm'), ('hand', 'fore'), ('fing', 'hand'), ('thigh', 'pelvis'), ('shin', 'thigh'), ('foot', 'shin'))}
rig = link(bpy.data.objects.new('rig', bpy.data.armatures.new('rig'))); only(rig); bpy.ops.object.mode_set(mode='EDIT')
for n, (a, b) in J.items(): e = rig.data.edit_bones.new(n); e.head, e.tail = a, b
for n, p in up.items(): rig.data.edit_bones[n].parent = rig.data.edit_bones[p]
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
loose = [v.index for v in body.data.vertices if not v.groups]; print('WEIGHTS none for', len(loose))
for e in eyes: g = e.vertex_groups.new(name='head'); g.add(range(len(e.data.vertices)), 1, 'REPLACE'); m = e.modifiers.new('a', 'ARMATURE'); m.object = rig
def aim(n, way, roll=0):
    """Turns a bone, with all that hangs on it, so that it points along `way`."""
    p = rig.pose.bones[n]; bpy.context.view_layer.update(); now = (p.tail - p.head).normalized(); way = Vector(way).normalized()
    q = Matrix.Rotation(roll, 4, way) @ now.rotation_difference(way).to_matrix().to_4x4(); at = p.head.copy(); p.matrix = Matrix.Translation(at) @ q @ Matrix.Translation(-at) @ p.matrix; bpy.context.view_layer.update()
p = rig.pose.bones['pelvis']; p.matrix = Matrix.Translation((0, HIP - .01, SEAT + .125 - .92)) @ p.matrix
aim('pelvis', (0, .12, 1)); aim('spine', (0, -.12, 1)); aim('chest', (.02, -.36, 1)); aim('neck', (.01, -.62, 1)); aim('head', (.02, .04, 1)); b = rig.pose.bones['neck']; b.scale = (1, .85, 1)
for c in b.children: c.bone.inherit_scale = 'NONE'
bpy.context.view_layer.update()
def reach(s, k, thigh, foot, elbow, wrist, hand):
    """Two bones to a point, the knee or elbow towards the side it is told."""
    def two(a, b, to, pole):
        bpy.context.view_layer.update(); A = rig.pose.bones[a].head.copy(); la, lb = rig.pose.bones[a].length, rig.pose.bones[b].length; to = Vector(to); d = to - A; L = min(d.length, (la + lb) * .995); d.normalize()
        c = (la * la + L * L - lb * lb) / (2 * la * L); pole = Vector(pole); pole = (pole - d * pole.dot(d)).normalized(); K = A + d * la * c + pole * la * math.sqrt(max(0, 1 - c * c)); aim(a, K - A); aim(b, A + d * L - K); return K
    knee = two(f'thigh{s}', f'shin{s}', foot, thigh); aim(f'foot{s}', (k * .25, -1, -.42)); el = two(f'arm{s}', f'fore{s}', wrist, elbow); aim(f'hand{s}', hand); aim(f'fing{s}', Vector(hand).normalized() + Vector((0, .1, -.9))); print('POSE', s, [round(x, 2) for x in knee], [round(x, 2) for x in el])
reach('L', 1, (.30, -1, 1), (.16, 1.07, REST + .105), (1, .5, -.35), (.281, 1.185, .498), (-.80, -.62, -.24))
reach('R', -1, (-.25, -1, 1), (-.13, 1.02, REST + .105), (-1, .5, -.35), (-.165, 1.165, .555), (.05, -1, -.30))
for o in (body, *eyes): apply(o, 'ARMATURE'); o.parent = None
print('BODY', coords(body).min(0), coords(body).max(0))

# --- the traveller's own hands (Assets/Art/Hands), the fingers together and a little bent, in the place of the body's
def hand(s, k, curl, thumb, up, over=0):
    old = set(scene.objects); bpy.ops.import_scene.fbx(filepath=f'{ART}/Hands/arm_{s}.fbx'); new = [o for o in scene.objects if o not in old]
    a = next(o for o in new if o.type == 'ARMATURE'); skin = next(o for o in new if o.name.startswith('skin'))
    only(a); bpy.ops.object.mode_set(mode='POSE'); W = a.matrix_world.copy()
    def turn(n, axis, deg):
        b = a.pose.bones[n]; bpy.context.view_layer.update(); at = b.head.copy(); m = W.to_3x3().normalized().inverted() @ Vector(axis); b.matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(deg), 4, m) @ Matrix.Translation(-at) @ b.matrix; bpy.context.view_layer.update()
    m = 1 if s == 'L' else -1 # the fbx lies fingers to -y, back up, the thumb of the left to -x
    for f, close, more in (('index', 6, 0), ('middle', -2, 2), ('ring', -8, 5), ('little', -24, 8)):
        turn(f + '_1', (0, 0, 1), m * close)
        for i, c in enumerate(curl): turn(f'{f}_{i + 1}', (1, 0, 0), c + more * (i < 2))
    turn('thumb_1', (0, 0, 1), m * thumb)
    if over: turn('thumb_1', (0, 1, 0), m * over); turn('thumb_2', (0, 1, 0), m * over * -.35)
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.context.view_layer.update()
    e = skin.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = bpy.data.meshes.new_from_object(e); me.transform(skin.matrix_world); o = link(bpy.data.objects.new('hand' + s, me))
    for n in new: bpy.data.objects.remove(n)
    if over: b = bmesh.new(); b.from_mesh(me); bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.y > .030], context='VERTS'); b.to_mesh(me); b.free() # bent at the wrist, the rest of the forearm would stand out of the sleeve
    b = rig.pose.bones['hand' + s]; way = (b.tail - b.head).normalized(); up = Vector(up); up = (up - way * up.dot(way)).normalized(); side = (-way).cross(up)
    o.data.transform(Matrix.Translation(b.head) @ Matrix((side, -way, up)).transposed().to_4x4()); return o
hands = [hand('L', 1, (0, 8, 6), -10, (-.012, .205, -.969), over=-60), hand('R', -1, (20, 16, 10), 8, (-.2, -.25, 1))]

# --- what he wears: the body's own skin, larger, sewn to fall as cloth; the boots smoothed over
weight = {g.index: g.name for g in body.vertex_groups}
part = [weight[max(v.groups, key=lambda g: g.weight).group] if v.groups else 'chest' for v in body.data.vertices]
def shell(name, bones, out_by, extra=lambda i: True):
    o = link(bpy.data.objects.new(name, body.data.copy())); o.data.shape_keys and o.shape_key_clear(); m = o.data; keep = np.array([p.rstrip('LR') in bones and extra(i) for i, p in enumerate(part)])
    n = np.array([v.normal for v in m.vertices]); c = coords(body) + n * out_by; m.vertices.foreach_set('co', c.astype(np.float32).ravel()); m.update()
    import bmesh; b = bmesh.new(); b.from_mesh(m); b.verts.ensure_lookup_table(); bmesh.ops.delete(b, geom=[v for v in b.verts if not keep[v.index]], context='VERTS'); b.to_mesh(m); b.free(); return o
def solid(o, thick=.004, friction=20): only(o); o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = thick; o.collision.cloth_friction = friction
def cloth(o, frames, mass, stiff, bend, grow=0, pin=None):
    k = o.modifiers.new('cloth', 'CLOTH'); s = k.settings; s.quality = 9; s.mass = mass; s.tension_stiffness = s.compression_stiffness = stiff; s.shear_stiffness = stiff * .4; s.bending_stiffness = bend; s.air_damping = 2; s.shrink_min = -grow
    if pin: s.vertex_group_mass = pin
    c = k.collision_settings; c.distance_min = .004; c.collision_quality = 4; c.use_self_collision = True; c.self_distance_min = .004; k.point_cache.frame_end = frames
    for f in range(1, frames + 1): scene.frame_set(f)
    apply(o, 'CLOTH'); scene.frame_set(1)
def subdivide(o, n=1): m = o.modifiers.new('s', 'SUBSURF'); m.levels = n; apply(o, 'SUBSURF')
solid(body, .003)
crate = []
for size, at in (((1.05, .36, .04), (0, 1.5, SEAT - .02)), ((.7, 1.2, .03), (0, 1.0, REST - .015))):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at); b = bpy.context.object; b.scale = size; bpy.ops.object.transform_apply(scale=True, location=True); solid(b, .004); crate.append(b)
rest = coords(body).copy(); TOP = .27 # the shaft's height over the boards
def hull(q, name='hull'):
    k = bpy.data.meshes.new(name); k.from_pydata([tuple(map(float, v)) for v in q], [], []); h = link(bpy.data.objects.new(name, k)); only(h); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.convex_hull(); bpy.ops.object.mode_set(mode='OBJECT'); return h
def boot(side):
    foot = np.array([rest[i] for i, p in enumerate(part) if p == 'foot' + side]); shin = np.array([rest[i] for i, p in enumerate(part) if p == 'shin' + side and rest[i][2] < REST + TOP + .03]); mid = foot.mean(0); foot = mid + (foot - mid) * (1.13, 1.1, 1.05)
    A, K = (np.array(rig.pose.bones['shin' + side].tail), np.array(rig.pose.bones['shin' + side].head)); ax = (K - A) / np.linalg.norm(K - A); t = (shin - A) @ ax; mid = A + t[:, None] * ax; wide = 1.16 + .30 * np.clip(t / TOP, 0, 1)
    pieces = [hull(foot)]; shaft = mid + (shin - mid) * wide[:, None]
    for lo in np.arange(-.02, TOP, .05): q = shaft[(t > lo - .012) & (t < lo + .062)]; pieces += [hull(q)] if len(q) > 6 else []
    bpy.ops.object.select_all(action='DESELECT')
    for h in pieces: h.select_set(True)
    o = pieces[0]; bpy.context.view_layer.objects.active = o; bpy.ops.object.join(); m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .005; f = o.modifiers.new('s', 'SMOOTH'); f.factor = .5; f.iterations = 22; apply(o, 'REMESH', 'SMOOTH')
    c = coords(o); n = np.array([v.normal for v in o.data.vertices]); t = (c - A) @ ax; round_ = np.arctan2((c - A) @ np.cross(ax, (0, -1, 0)), -(c - A)[:, 1]) # creases where the ankle bends, deepest in front, and the shaft sagging on itself
    deep = .0045 * np.exp(-((t - .045) / .045) ** 2) + .0028 * np.exp(-((t - .14) / .05) ** 2); c += n * (deep * np.sin(t * 2 * math.pi / (.026 + .008 * np.sin(round_)) + 1.4 * np.sin(round_ * 2) + (side == 'L')))[:, None]; o.data.vertices.foreach_set('co', c.astype(np.float32).ravel()); o.data.update()
    low = foot[foot[:, 2] < foot[:, 2].min() + .045]; mid = low.mean(0); back = low[:, 1].max(); sole = []
    for y0, y1, z1 in ((-9, back - .085, .012), (back - .075, 9, .024), (back - .1, back - .06, .018)): # the sole, the heel, what joins them
        q = mid + (low - mid) * (1.07, 1.05, 1); q = q[(q[:, 1] > y0) & (q[:, 1] < y1)]; zs = (REST + .012, REST + .026) if z1 == .012 else (REST + .001, REST + .026) if z1 == .024 else (REST + .012, REST + .026); sole.append(hull([(x, y, z) for x, y, _ in q for z in zs], 'sole')) if len(q) > 3 else None
    return o, sole
made = [boot(x) for x in 'LR']; boots = made[0][0]; bpy.ops.object.select_all(action='DESELECT')
for o, _ in made: o.select_set(True)
bpy.context.view_layer.objects.active = boots; bpy.ops.object.join(); boots.name = 'boots'
soles = [h for _, q in made for h in q]; only(soles[0]); [h.select_set(True) for h in soles]; bpy.ops.object.join(); soles = soles[0]; soles.name = 'soles'; m = soles.modifiers.new('b', 'BEVEL'); m.width = .003; apply(soles, 'BEVEL')
for o in (boots, soles): o.data.transform(Matrix.Translation((0, 0, .012)))
def garment(name, bones, by, grow, hold):
    o = shell(name, bones, by); subdivide(o); c = coords(o); g = o.vertex_groups.new(name='pin'); g.add([int(i) for i in np.nonzero(hold(c))[0]], 1, 'REPLACE'); cloth(o, 45, .35, 18, 1.2, grow, 'pin'); print(name, c.min(0), coords(o).min(0)); return o
trousers = garment('trousers', ('thigh', 'shin', 'pelvis', 'spine'), .014, .05, lambda c: c[:, 2] > SEAT + .24)
coat = garment('coat', ('chest', 'spine', 'clav', 'arm', 'fore', 'pelvis'), .024, .05, lambda c: (c[:, 2] > .80) & (abs(c[:, 0]) < .1) | np.any([np.linalg.norm(c - np.array(rig.pose.bones['hand' + x].head), axis=1) < .055 for x in 'LR'], 0)) # held at the neck and the cuffs, or the sleeves creep up the arm
b = bmesh.new(); b.from_mesh(body.data); b.verts.ensure_lookup_table(); bmesh.ops.delete(b, geom=[b.verts[i] for i, n in enumerate(part) if n[:4] in ('hand', 'fing', 'foot')], context='VERTS'); b.to_mesh(body.data); b.free() # what is made anew
b = bmesh.new(); b.from_mesh(trousers.data); bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.z < REST + TOP - .10 and v.co.y < 1.3], context='VERTS')
for v in b.verts: # drawn in and tucked into the boots, bagging a little over their edge
    if v.co.z < REST + TOP + .05 and v.co.y < 1.3:
        q = rig.pose.bones['shin' + 'RL'[v.co.x > 0]]; A, K = q.tail.copy(), q.head.copy(); ax = (K - A).normalized(); mid = A + ax * (v.co - A).dot(ax); t = min(1, max(0, (REST + TOP + .05 - v.co.z) / .06)); v.co = mid + (v.co - mid) * (1 - .32 * t * t * (3 - 2 * t))
b.to_mesh(trousers.data); b.free()
# The tally on the left knee: a thin board and the sheet on it, under the hand.
at = Vector((.135, 1.115, .520)); slope = Matrix.Rotation(-.12, 4, 'Z') @ Matrix.Rotation(.20, 4, 'X')
def slab(name, size, lift, width): bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object; o.name = name; o.data.transform(Matrix.Translation(at) @ slope @ Matrix.Translation((0, 0, lift)) @ Matrix.Diagonal((*size, 1))); m = o.modifiers.new('b', 'BEVEL'); m.width = width; m.segments = 2; apply(o, 'BEVEL'); return o
tally = slab('tally', (.19, .27, .009), 0, .002); bpy.ops.mesh.primitive_grid_add(size=1, x_subdivisions=172, y_subdivisions=245); sheet = bpy.context.object; sheet.name = 'sheet'; c = coords(sheet) * (.172, .245, 1); rows = (c[:, 1] + .1225) / .0165; word = np.sin(c[:, 0] * 170 + np.floor(rows) * 2.3) + .7 * np.sin(c[:, 0] * 71 + np.floor(rows) * 5.1) # faint lines of writing, an empty foot
ink = (abs(rows % 1 - .5) < .17) & (word > -.35) & (abs(c[:, 0]) < .068) & (rows > 4) & (rows < 13.6); a = sheet.data.color_attributes.new('tone', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.where(ink[:, None], (.17, .14, .11, 1), (.52, .45, .34, 1)).astype(np.float32).ravel()); sheet.data.transform(Matrix.Translation(at) @ slope @ Matrix.Translation((0, 0, .0056)) @ Matrix.Diagonal((.172, .245, 1, 1)))
knees = [hull(np.concatenate([coords(hands[0]), coords(tally)])), hull(coords(hands[1]))] # smooth, or the wool hangs itself up on fingers and board
for o in (trousers, boots, coat, *knees): solid(o, .004)
bpy.ops.import_scene.fbx(filepath=f'{ART}/Boat/boat.fbx'); boat = {o.name: o for o in scene.objects if o.name.startswith('boat_')}
for o in boat.values(): o.hide_render = o.name != 'boat_LOD0'
bpy.context.view_layer.update(); w = boat['boat_LOD1'].matrix_world.copy(); boat['boat_LOD1'].parent = None; boat['boat_LOD1'].data.transform(w); boat['boat_LOD1'].matrix_world = Matrix(); solid(boat['boat_LOD1'], .004)

# --- the cape: heavy wool cut as part of a circle, so that it hangs from the shoulders with few folds; open down the front, held at the throat by a toggle. Its uv are metres: along, and in from the hem.
neck = rig.pose.bones['neck'].head.copy(); print('NECK', neck)
nx, ny, SHUT, FULL = 90, 28, 3, .80; at = (neck.x, neck.y - .025); z0 = neck.z + .046; vs, uv = [], []
for j in range(ny + 1):
    for i in range(nx + 1):
        a = (i / nx - .5) * (2 * math.pi - .05); front = (1 + math.cos(math.pi - a)) / 2 # a = 0 behind, the opening at both ends
        long = .66 - .29 * front ** 1.5; d = j / ny * long; vs.append((at[0] + math.sin(a) * (.104 + d * FULL), at[1] + math.cos(a) * (.120 + d * FULL), z0 - .030 * front - d * math.sqrt(1 - FULL * FULL)))
        uv.append((a * .4, min(long - d, (min(i, nx - i) / nx * 2 * math.pi * (.12 + d * FULL)) if j > SHUT else 9)))
row = nx + 1; same = lambda k: k - nx if k % row == nx and k // row <= SHUT else k # shut above the toggle
fs = [(j * row + i, (j + 1) * row + i, (j + 1) * row + i + 1, j * row + i + 1) for j in range(ny) for i in range(nx)]
me = bpy.data.meshes.new('poncho'); me.from_pydata(vs, [], [tuple(same(k) for k in f) for f in fs]); me.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([uv[k] for f in fs for k in f], np.float32).ravel()); poncho = link(bpy.data.objects.new('poncho', me))
g = poncho.vertex_groups.new(name='pin'); g.add(list(range(row)), .9, 'REPLACE'); g.add(list(range(row, 2 * row)), .5, 'REPLACE') # the neck keeps its place
throat = [SHUT * row, SHUT * row + 1, SHUT * row + nx - 1]
k = poncho.modifiers.new('cloth', 'CLOTH'); q = k.settings; q.vertex_group_mass = 'pin'; q.quality = 12; q.mass = 1.3; q.tension_stiffness = q.compression_stiffness = 50; q.shear_stiffness = 20; q.bending_stiffness = 7; q.bending_damping = 3; q.air_damping = 1.5
c = k.collision_settings; c.distance_min = .008; c.collision_quality = 5; c.use_self_collision = True; c.self_distance_min = .006; k.point_cache.frame_end = 170
for f in range(1, 171): scene.frame_set(f)
apply(poncho, 'CLOTH'); scene.frame_set(1); c = coords(poncho); print('PONCHO', c.min(0), c.max(0)); throat = Vector(c[throat].mean(0))
only(poncho); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.delete_loose(); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
so = poncho.modifiers.new('so', 'SOLIDIFY'); so.thickness = .008; so.offset = 1; subdivide(poncho, 2); apply(poncho, 'SOLIDIFY')
bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10); toggle = bpy.context.object; toggle.data.transform(Matrix.Translation(throat + Vector((0, -.017, .004))) @ Matrix.Diagonal((.024, .0065, .0065, 1))); only(tally); toggle.select_set(True); bpy.ops.object.join()

# --- the scarf: two turns of soft wool close round the neck, over the edge of the cape
from mathutils.bvhtree import BVHTree
nape = rig.pose.bones['neck']; axis = (nape.tail - nape.head).normalized(); axis = (axis + Vector((0, 0, 1.2))).normalized(); right = Vector((1, 0, 0)); right = (right - axis * right.dot(axis)).normalized(); fwd = axis.cross(right); tree = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get()); TURN, AROUND, LOOPS = 72, 14, 2.2
def girth(a, h): # from the middle of the neck out to the skin
    o = nape.head.lerp(nape.tail, .5) + axis * h; hit = tree.ray_cast(o, right * math.cos(a) + fwd * math.sin(a), .13)[3]; return min(hit or .075, .088)
vs, fs = [], []; n = int(TURN * LOOPS)
for i in range(n + 1):
    a = i / TURN * 2 * math.pi + 2.2; t = i / n; h = -.016 + .030 * t + .006 * math.sin(2 * a + 1); wide = (.024 + .004 * math.sin(3.1 * a)) * min(1, .35 + 6 * min(t, 1 - t)); thick = .011 + .003 * math.sin(2.3 * a + 1)
    d = np.mean([girth(a + e, h) for e in (-.3, -.15, 0, .15, .3)]) + .012 + .020 * (1 - t); o = nape.head.lerp(nape.tail, .5) + axis * h; out_ = right * math.cos(a) + fwd * math.sin(a)
    for k in range(AROUND * 2): f = k / AROUND * math.pi; rib = 1 + .16 * math.sin(5 * f + 1.3 * a); vs.append(tuple(o + out_ * (d + thick * rib * math.cos(f)) + axis * (wide * math.sin(f))))
m = AROUND * 2; fs = [(i * m + k, i * m + (k + 1) % m, (i + 1) * m + (k + 1) % m, (i + 1) * m + k) for i in range(n) for k in range(m)] + [tuple(range(m)), tuple(n * m + k for k in reversed(range(m)))]
me = bpy.data.meshes.new('scarf'); me.from_pydata(vs, [], fs); scarf = link(bpy.data.objects.new('scarf', me)); only(scarf); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); subdivide(scarf)

b = bmesh.new(); b.from_mesh(body.data); bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.z < neck.z - .03], context='VERTS'); b.to_mesh(body.data); b.free() # under the clothes, where it would show through
subdivide(body, 2) # fine enough to paint a beard on
# --- the hat, on the crown of the head
hat = take(hat_file, lambda n: True); only(hat[0])
for o in hat[1:]: o.select_set(True)
if len(hat) > 1: bpy.ops.object.join()
hat = hat[0]; hat.data.transform(hat.matrix_world); hat.matrix_world = Matrix(); c = coords(hat); lo, hi = c.min(0), c.max(0); print('HAT', lo, hi)
h = rig.pose.bones['head']; q = (h.tail - h.head).normalized(); tilt = Vector((0, 0, 1)).rotation_difference(q).to_matrix().to_4x4() @ Matrix.Rotation(-.07, 4, 'X')
hat.data.transform(Matrix.Translation(h.tail + Vector((0, 0, .016))) @ tilt @ Matrix.Scale(1.24, 4) @ Matrix.Translation(-Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2]))))

# --- the ends of the clothes: the falling cloth left the cuffs as thin points and the trousers poking through the boots. There they are cut straight and the last hand's breadth is made anew, ring by ring
from mathutils import noise
def cut(b, at, way, near):
    """Cuts off what lies beyond a plane; the edge it leaves, in order round."""
    faces = [f for f in b.faces if all(near(v.co) for v in f.verts)]; geom = list({x for f in faces for x in (*f.verts, *f.edges)}) + faces
    bmesh.ops.bisect_plane(b, geom=geom, dist=1e-6, plane_co=at, plane_no=way, clear_outer=True); rim = {e for e in b.edges if e.is_boundary and all(abs((v.co - at).dot(way)) < 1e-4 and near(v.co) for v in e.verts)}; best = []
    while rim:
        e = rim.pop(); line = [e.verts[0], e.verts[1]]
        while (n := next((x for x in line[-1].link_edges if x in rim), None)): rim.discard(n); line.append(n.other_vert(line[-1]))
        if line[0] == line[-1]: line.pop()
        if len(line) > len(best): best = line
    assert len(best) > 20, 'no edge to sew on'; return best
def frame(way): x = Vector((1, 0, 0)); x = (x - way * x.dot(way)).normalized(); return x, way.cross(x)
def about(points, at, way): x, y = frame(way); q = np.array([(p - at)[:] for p in points]); u, v = q @ np.array(x), q @ np.array(y); return np.arctan2(v, u), np.hypot(u, v)
def girth_at(angles, far, smooth=3): # in each of 48 directions
    k = np.round(angles / (2 * np.pi) * 48).astype(int) % 48; w = np.array([far[k == i].mean() if (k == i).any() else np.nan for i in range(48)]); ok = ~np.isnan(w); i = np.arange(48); w = np.interp(i, i[ok], w[ok], period=48)
    for _ in range(smooth): w = (np.roll(w, 1) + 2 * w + np.roll(w, -1)) / 4
    return lambda a: np.interp(np.asarray(a) / (2 * np.pi) * 48 % 48, i, w, period=48)
def turns(line, at, way): # an angle for each, evenly round, whatever the cloth did there
    a, _ = about([v.co for v in line], at, way); q = np.array([v.co[:] for v in line]); d = np.linalg.norm(q - np.roll(q, 1, 0), axis=1); d[0] = 0; s_ = np.cumsum(d) / (d.sum() + np.linalg.norm(q[0] - q[-1])) * 2 * np.pi; s_ *= np.sign(np.sum((np.diff(np.unwrap(a))))); return s_ + np.angle(np.mean(np.exp(1j * (a - s_))))
def sew(b, line, rings):
    for ring in rings:
        new = [b.verts.new(p) for p in ring]; n = len(line)
        for i in range(n): b.faces.new((line[i], line[(i + 1) % n], new[(i + 1) % n], new[i]))
        line = new
def round_(at, way, a, far): x, y = frame(way); return np.array(at)[None] + np.cos(a)[:, None] * far[:, None] * np.array(x) + np.sin(a)[:, None] * far[:, None] * np.array(y)
def ease(b, some, times): [bmesh.ops.smooth_vert(b, verts=some, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True) for _ in range(times)]
EDGE = .176 # the boots' upper edge, up the shin from the ankle
bb, bt, bc = (bmesh.new() for _ in range(3)); [b.from_mesh(o.data) for b, o in ((bb, boots), (bt, trousers), (bc, coat))]
for k, s in ((1, 'L'), (-1, 'R')):
    q = rig.pose.bones['shin' + s]; A, ax = q.tail.copy(), (q.head - q.tail).normalized(); mine = lambda v: v.x * k > .02 and v.y < 1.3
    shaft = [v for v in bb.verts if mine(v.co) and (v.co - A).dot(ax) > .075]; ease(bb, shaft, 9); skin_ = [v.normal.copy() for v in shaft]
    for v, n_ in zip(shaft, skin_): # and creases as they come: here two close together, there none
        d = v.co - A; t = d.dot(ax); d = (d - ax * t).normalized(); c_ = noise.noise(Vector((d.x * 1.1, d.y * 1.1 + 9 * k, t / .019 + .9 * d.x))); v.co -= n_ * (.0042 * max(0, 1 - 4.5 * abs(c_)) * max(0, min(1, .45 + 1.3 * noise.noise(Vector((d.x * .9, d.y * .9 + 5 * k, t / .045 + 7))))) * min(1, max(0, EDGE - .012 - t) / .02) * min(1, (t - .07) / .02)) # the leather sagged like a washboard
    top = A + ax * EDGE; line = cut(bb, top, ax, mine); mid = sum((v.co for v in line), Vector()) / len(line); ang, far = about([v.co for v in line], mid, ax); edge = girth_at(ang, far); a = turns(line, mid, ax)
    sew(bb, line, [round_(mid + ax * d, ax, a, edge(a) + o) for d, o in ((.0015, .0008), (.003, -.0005), (.003, -.0035), (-.004, -.0052))]) # an edge as thick as leather
    knee = q.head; ease(bt, [v for v in bt.verts if (v.co - knee).length < .13 and v.co.y < 1.3 and (v.co.x * k < knee.x * k - .015 or v.co.z < knee.z - .035 or v.co.y > knee.y + .05)], 14) # crumpled paper in the hollow of the knee
    line = cut(bt, mid + ax * .100, -ax, lambda v: mine(v) and v.z < REST + .46); a = turns(line, mid, ax); old = np.array([v.co[:] for v in line]); front = math.atan2(*(Vector((0, -1, 0)).dot(x) for x in reversed(frame(ax)))); bmesh.ops.triangulate(bt, faces=bmesh.ops.holes_fill(bt, edges=[e for e in bt.edges if e.is_boundary and not (e.verts[0] in line and e.verts[1] in line) and e.verts[0].co.z < .5], sides=0)['faces']) # the thighs hang as low and were cut too: flat there, on the seat
    pleat = lambda x: 2 * np.abs(np.cos(x / 2)) - 1 # round backs, sharp valleys
    crease = lambda h: .0030 * pleat(9 * a + 1.6 * np.sin(2 * a + k) + 14 * h) + .0026 * np.cos(4 * a + 1.1 + k + 30 * h) + .0040 * np.cos(a - front + 1.2 * k) * pleat(190 * h + 2.2 * np.sin(a + k) + k); sag = .0055 * np.clip(np.cos(a - front - .5 * k), 0, 1) + .002 * np.cos(3 * a + k); rings = []
    for d, o, w, full in ((.092, .002, .06, .3), (.083, .004, .16, .6), (.074, .005, .30, .9), (.065, .007, .46, 1), (.056, .009, .62, 1), (.047, .011, .78, 1), (.039, .0125, .9, 1), (.031, .013, 1, 1), (.024, .012, 1, 1), (.018, .009, 1, .9), (.013, .005, 1, .75), (.0095, .0005, 1, .5), (.007, -.004, 1, .25), (.002, -.0085, 1, 0), (-.003, -.012, 1, 0)): # down in a soft bag over the edge, up under it and into the boot
        rings.append((old + np.array(ax) * (d - .100)) * (1 - w) + w * (round_(mid, ax, a, edge(a) + o + crease(d) * full) + np.outer(d - sag * full * min(1, (.1 - d) / .06), ax)))
    sew(bt, line, rings)
    W, F, H = rig.pose.bones['hand' + s].head.copy(), rig.pose.bones['fore' + s], rig.pose.bones['hand' + s]; F, H = (F.tail - F.head).normalized(), (H.tail - H.head).normalized(); M = (F + H).normalized(); wrist = [v.co for v in hands[k < 0].data.vertices if abs((v.co - W).dot(M) - .004) < .006 and (v.co - W).length < .06]; end = sum(wrist, Vector()) / len(wrist)
    x = [f([(p - end).dot(t) for p in wrist]) for t in frame(M) for f in (min, max)]; end += frame(M)[0] * (x[0] + x[1]) / 2 + frame(M)[1] * (x[2] + x[3]) / 2; bone = girth_at(*about(wrist, end, M))
    ease(bc, [v for v in bc.verts if (v.co - W).length < .2 and (v.co - W - F * (v.co - W).dot(F)).length < .1], 5)
    for v in hands[k < 0].data.vertices: # thinner inside the sleeve, or the wrist comes through it once both have few faces
        d = (v.co - end).dot(M); axis_ = end + M * d
        if d < -.003 and (v.co - axis_).length < .06: v.co = axis_ + (v.co - axis_) * (1 - .25 * min(1, (-.003 - d) / .012))
    line = cut(bc, W - F * .065, F, lambda v: -.10 < (v - W).dot(F) and (v - W - F * (v - W).dot(F)).length < .09 and (v - W).length < .16); start = sum((v.co for v in line), Vector()) / len(line); a = turns(line, start, F); old = np.array([v.co[:] for v in line]) - np.array(start); rings = []
    fx, fy = frame(M); under = .0095 - .0045 * (np.cos(a) * fx.z + np.sin(a) * fy.z); fold = .0030 * np.cos(4 * a + k) + .0022 * np.cos(7 * a + 2 * k) # it lies on the wrist and hangs free below
    for u, o, full in ((.12, .006, .3), (.24, .004, .8), (.36, .007, 1), (.48, .003, 1), (.60, .006, .8), (.72, .002, .5), (.74, .0010, .25), (.77, -.0015, .15), (.80, .0022, .1), (.90, .0026, 0), (.985, .0024, 0), (1, .0005, 0), (1, -.0025, 0), (.90, -.0055, 0)): # pushed up a little, a seam, and the hem turned in double
        t = min(1, u / .7); t = t * t * (3 - 2 * t); way = F.lerp(M, t).normalized(); rings.append(np.array(start.lerp(end, u)) + old * (1 - t) + t * round_((0, 0, 0), way, a, bone(a) + under) + round_((0, 0, 0), way, a, o + fold * full))
    sew(bc, line, rings)
# The boat's thwart is lower than the board the cloth fell on: legs, boots and coat down to it, and the thighs' underside flat on the wood from its front edge back.
PLANK, FRONT = .1815, 1.30
bs = bmesh.new(); bs.from_mesh(soles.data); soft = lambda x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, x)))
for b in (bb, bs, bt, bc):
    for v in b.verts: v.co.z -= .022 * (1 - soft((v.co.z - .25) / .17))
bays = {}
for v in bt.verts:
    if v.co.y > 1.20 and v.co.z < .5: i = (v.co.x > 0, round(v.co.y / .02)); bays[i] = min(bays.get(i, 9), v.co.z)
def under(side, y): # the lowest there, smoothed along the leg
    q = [(bays[side, i], 1 / (1 + abs(i - y / .02))) for i in range(int(y / .02) - 2, int(y / .02) + 4) if (side, i) in bays]; return sum(a * b for a, b in q) / sum(b for _, b in q)
for v in bt.verts:
    if v.co.y > 1.20 and v.co.z < .34:
        low_ = under(v.co.x > 0, v.co.y); goal = low_ + (PLANK - low_) * soft((v.co.y - FRONT + .07) / .08); z = goal + (v.co.z - low_) * (.34 - goal) / (.34 - low_)
        if v.co.y > FRONT - .01: d = z - PLANK; z = PLANK + (max(0, d - .012) * 1.25 if d < .06 else d)
        v.co.z = z
for v in bc.verts:
    if v.co.y > FRONT - .02: v.co.z = max(v.co.z, PLANK + .004)
for b, o in ((bb, boots), (bs, soles), (bt, trousers), (bc, coat)): bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free(); o.data.update()
# --- and grey, to look at

for o, t, r in ((body, .42, .55), (trousers, .14, .9), (boots, .10, .5), (soles, .05, .8), (tally, .2, .7), (sheet, .6, .8), *((h, .42, .5) for h in hands), (coat, .24, .9), (poncho, .26, .95), (scarf, .16, .95), (hat, .24, .9), *((e, .5, .2) for e in eyes), *((b, .12, .8) for b in crate)): grey(o, t, r)
print('TRIS', {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (body, trousers, boots, coat, poncho, scarf, hat, *hands)})
bpy.ops.wm.save_as_mainfile(filepath=out + '/person.blend', compress=True)
w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.6, .66, .75, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .6
sun = link(bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))); sun.data.energy = 3.4; sun.data.angle = .02; sun.rotation_euler = (.75, .1, -.6)
cam = link(bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))); scene.camera = cam; cam.data.lens = 50; scene.render.engine = 'CYCLES'; scene.cycles.samples = 40; scene.render.resolution_x, scene.render.resolution_y = 640, 800
grey(boat['boat_LOD0'], .3)
for b in crate + knees: b.hide_render = True
mid = Vector((0, 1.3, .55))
for name, way, far, lens in (('front', (.15, -1, .3), 3, 60), ('side', (1, -.05, .2), 3, 60), ('near', (-.35, -1, .55), 1.7, 60), ('back', (-.35, 1, .3), 3, 60), ('shore', (.45, -1, .17), 9, 60)): # player: three metres off; shore: as one walks up
    cam.data.lens = lens; cam.location = mid + Vector(way).normalized() * far; cam.rotation_euler = (mid - cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{out}/grey_{name}.png'; bpy.ops.render.render(write_still=True)
print('PERSON DONE')
