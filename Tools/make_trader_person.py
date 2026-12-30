"""Blender: the trader, seated on the stern thwart of the boat (boat's own space, the bow towards -y), from a CC0 body: Blender Studio's Human Base Meshes. The clothes are cloth that fell on it.
Tools/blender.sh --factory-startup -b -P Tools/make_trader_person.py -- <human_base_meshes_bundle.blend> <fishermans_hat.blend> <out folder>   grey pictures only, so far"""
import bpy, sys, os, math, numpy as np
from mathutils import Matrix, Vector
body_file, hat_file, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:3])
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
aim('pelvis', (0, .12, 1)); aim('spine', (0, -.12, 1)); aim('chest', (.02, -.36, 1)); aim('neck', (.01, -.6, 1)); aim('head', (.02, -.3, 1))
def reach(s, k, thigh, foot, elbow, wrist, hand):
    """Two bones to a point, the knee or elbow towards the side it is told."""
    def two(a, b, to, pole):
        bpy.context.view_layer.update(); A = rig.pose.bones[a].head.copy(); la, lb = rig.pose.bones[a].length, rig.pose.bones[b].length; to = Vector(to); d = to - A; L = min(d.length, (la + lb) * .995); d.normalize()
        c = (la * la + L * L - lb * lb) / (2 * la * L); pole = Vector(pole); pole = (pole - d * pole.dot(d)).normalized(); K = A + d * la * c + pole * la * math.sqrt(max(0, 1 - c * c)); aim(a, K - A); aim(b, A + d * L - K); return K
    knee = two(f'thigh{s}', f'shin{s}', foot, thigh); aim(f'foot{s}', (k * .25, -1, -.42)); el = two(f'arm{s}', f'fore{s}', wrist, elbow); aim(f'hand{s}', hand); aim(f'fing{s}', Vector(hand).normalized() + Vector((0, .1, -.9))); print('POSE', s, [round(x, 2) for x in knee], [round(x, 2) for x in el])
reach('L', 1, (.30, -1, 1), (.16, 1.07, REST + .105), (1, .5, -.35), (.185, 1.13, .53), (-.12, -1, -.38))
reach('R', -1, (-.25, -1, 1), (-.13, 1.02, REST + .105), (-1, .5, -.35), (-.16, 1.10, .54), (.15, -1, -.38))
for o in (body, *eyes): apply(o, 'ARMATURE'); o.parent = None
print('BODY', coords(body).min(0), coords(body).max(0))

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
rest = coords(body); shin_low = lambda i: part[i].startswith('foot') or rest[i][2] < REST + .30
boots = shell('boots', ('shin',), .013, shin_low)
for side in 'LR': # no toes to be seen, and a flat sole: each foot in its own hull
    q = np.array([rest[i] for i, p in enumerate(part) if p == 'foot' + side]); mid = q.mean(0); q = np.concatenate([mid + (q - mid) * 1.13, [(x, y, REST + z) for x, y, _ in mid + (q - mid) * 1.13 for z in (.004, .022)]])
    k = bpy.data.meshes.new('hull'); k.from_pydata([tuple(map(float, v)) for v in q], [], []); h = link(bpy.data.objects.new('hull', k)); only(h); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.convex_hull(); bpy.ops.object.mode_set(mode='OBJECT')
    boots.select_set(True); bpy.context.view_layer.objects.active = boots; bpy.ops.object.join()
m = boots.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .006; f = boots.modifiers.new('s', 'SMOOTH'); f.factor = .5; f.iterations = 14; only(boots); f = boots.modifiers.new('so', 'SOLIDIFY')
boots.modifiers.move(2, 0); boots.modifiers['so'].thickness = .03; apply(boots, 'SOLIDIFY', 'REMESH', 'SMOOTH')
def garment(name, bones, by, grow, hold):
    o = shell(name, bones, by); subdivide(o); c = coords(o); g = o.vertex_groups.new(name='pin'); g.add([int(i) for i in np.nonzero(hold(c))[0]], 1, 'REPLACE'); cloth(o, 45, .35, 18, 1.2, grow, 'pin'); print(name, c.min(0), coords(o).min(0)); return o
trousers = garment('trousers', ('thigh', 'shin', 'pelvis', 'spine'), .014, .05, lambda c: c[:, 2] > SEAT + .24)
coat = garment('coat', ('chest', 'spine', 'clav', 'arm', 'fore'), .014, .05, lambda c: (c[:, 2] > 1.0) & (abs(c[:, 0]) < .1))
for o in (trousers, boots, coat): solid(o, .003)

# --- the rain cape of waxed cloth: a round of it, shorter before than behind, open down the front below the clasp, let fall round the neck; heavy and stiff, so that it hangs in few long folds
neck = rig.pose.bones['neck'].head.copy(); print('NECK', neck)
rings, turn = 64, 168; vs, fs = [], []
for j in range(rings + 1):
    t = j / rings
    for i in range(turn + 1):
        a = (i / turn) * 2 * math.pi; front = math.cos(a); far = .80 - .22 * max(front, 0) ** 1.5 + .06 * max(-front, 0); r0 = .088 + .012 * front
        q = r0 + (far - r0) * t; gap = .004 if t < .16 else .004 + .05 * (t - .16)
        x = math.sin(a) * q; x += gap * (1 if i < turn / 2 else -1) * max(0, front) ** 8; vs.append((x + neck.x, -math.cos(a) * q + neck.y - .03, neck.z + .075 - .10 * min(1, t * 2.5) ** 1.3 * .6))
row = turn + 1; fs = [(j * row + i, j * row + i + 1, (j + 1) * row + i + 1, (j + 1) * row + i) for j in range(rings) for i in range(turn)]
fs += [(j * row + turn, j * row, (j + 1) * row, (j + 1) * row + turn) for j in range(int(rings * .16))] # clasped
me = bpy.data.meshes.new('cape'); me.from_pydata(vs, [], fs); me.update(); cape = link(bpy.data.objects.new('cape', me)); g = cape.vertex_groups.new(name='pin'); g.add(list(range(row)), .35, 'REPLACE') # the collar keeps its place
cloth(cape, 150, .75, 40, 14, pin='pin'); print('CAPE', coords(cape).min(0), coords(cape).max(0))
so = cape.modifiers.new('so', 'SOLIDIFY'); so.thickness = .003; subdivide(cape); apply(cape, 'SOLIDIFY')

# --- the hat, on the crown of the head
hat = take(hat_file, lambda n: True); only(hat[0])
for o in hat[1:]: o.select_set(True)
if len(hat) > 1: bpy.ops.object.join()
hat = hat[0]; hat.data.transform(hat.matrix_world); hat.matrix_world = Matrix(); c = coords(hat); lo, hi = c.min(0), c.max(0); print('HAT', lo, hi)
h = rig.pose.bones['head']; q = (h.tail - h.head).normalized(); tilt = Vector((0, 0, 1)).rotation_difference(q).to_matrix().to_4x4() @ Matrix.Rotation(-.1, 4, 'X')
hat.data.transform(Matrix.Translation(h.tail + Vector((0, -.004, .010))) @ tilt @ Matrix.Scale(1.24, 4) @ Matrix.Translation(-Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2]))))

for o, t, r in ((body, .42, .55), (trousers, .14, .9), (boots, .09, .5), (coat, .24, .9), (cape, .2, .6), (hat, .24, .9), *((e, .5, .2) for e in eyes), *((b, .12, .8) for b in crate)): grey(o, t, r)
print('TRIS', {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (body, trousers, boots, coat, cape, hat)})
print('HEAD', coords(body)[np.array([p == 'head' for p in part])].min(0), coords(body)[np.array([p == 'head' for p in part])].max(0), 'HAT', coords(hat).min(0), coords(hat).max(0))
bpy.ops.wm.save_as_mainfile(filepath=out + '/person.blend', compress=True)
w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.6, .66, .75, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .6
sun = link(bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))); sun.data.energy = 3.4; sun.data.angle = .02; sun.rotation_euler = (.75, .1, -.6)
cam = link(bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))); scene.camera = cam; cam.data.lens = 50; scene.render.engine = 'CYCLES'; scene.cycles.samples = 40; scene.render.resolution_x, scene.render.resolution_y = 640, 800
bpy.ops.import_scene.fbx(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/Art/Boat/boat.fbx'))
for o in list(scene.objects):
    if o.name.startswith('boat_'):
        if o.name == 'boat_LOD0': grey(o, .3)
        else: o.hide_render = True
for b in crate: b.hide_render = True
mid = Vector((0, 1.3, .55))
for name, way, far, lens in (('front', (.15, -1, .3), 3, 60), ('side', (1, -.05, .2), 3, 60), ('player', (-.55, -1, .42), 3, 60), ('shore', (.45, -1, .17), 9, 60)): # player: three metres off; shore: as one walks up
    cam.data.lens = lens; cam.location = mid + Vector(way).normalized() * far; cam.rotation_euler = (mid - cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{out}/grey_{name}.png'; bpy.ops.render.render(write_still=True)
print('PERSON DONE')
