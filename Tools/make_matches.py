"""Blender: the box of long matches, one match and its flame, for lighting the fire. All made here.
Tools/blender.sh --factory-startup -b -P Tools/make_matches.py -- Assets/Art/Camp [--look picture.jpg]
Measures from photographs of boxes for camping matches: sleeve 108 x 52 x 21 mm, stick 95 mm of 2.4 mm aspen, head 7 mm, flame 3 cm.
What makes them look real: the brown honeycomb rubbing strip with pale scratches, worn pale edges of the card, a square stick with long grain, a head thicker than the stick, black behind the flame."""
import bpy, bmesh, sys, os, math
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
out = os.path.abspath(args[0])
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
rng = np.random.default_rng(3)
N = 1024
PX = 6.4  # pixels a millimetre
LONG, WIDE, THICK, CARD = 108., 52., 21., .55
ROUND = 2 * (WIDE + THICK)

# --- pictures: the sleeve unrolled (x round it, starting with a rubbing strip, y along it), below it the drawer's end and the match, fresh and burnt
def soft(a, r):
    k = np.exp(-np.arange(-3 * r, 3 * r + 1) ** 2 / (2 * r * r)); k /= k.sum()
    for ax in (0, 1): a = np.apply_along_axis(lambda v: np.convolve(np.pad(v, 3 * r, 'wrap'), k, 'valid'), ax, a)
    return a
grain = rng.random((N, N)); fibre = soft(grain, 1) * 3 + soft(grain, 4) * 8; fibre = (fibre - fibre.mean()) / fibre.std()
blot = soft(rng.random((N, N)), 24); blot = (blot - blot.mean()) / blot.std()
yy, xx = np.mgrid[0:N, 0:N].astype(float)
mx, my = xx / PX, yy / PX
card = np.array((.56, .47, .33)); colour = np.ones((N, N, 3)) * card; smooth = np.full((N, N), .3); height = fibre * .06

def put(where, tint, s=None):
    global colour
    w = where[..., None].astype(float); colour = colour * (1 - w) + np.array(tint) * w
    if s is not None: smooth[:] = smooth * (1 - where) + s * where
def edge(d, w=.12): return np.clip(.5 - d / w, 0, 1)  # 1 inside, `d` mm from the border, inside below 0

on = my < LONG
at = [0, THICK, THICK + WIDE, 2 * THICK + WIDE, ROUND]
# the two wide faces: a dark green print with a cream picture: hills, three firs, a sun
for face in (1, 3):
    u, v = my - LONG / 2, mx - (at[face] + at[face + 1]) / 2 if face == 1 else (at[face] + at[face + 1]) / 2 - mx
    v = -v
    inside = edge(np.maximum(np.abs(u) - LONG / 2 + 2.2, np.abs(v) - WIDE / 2 + 2.2)) * on
    put(inside, (.075, .15, .095), .38)
    ring = edge(np.abs(np.maximum(np.abs(u) - LONG / 2 + 4.6, np.abs(v) - WIDE / 2 + 4.6)) - .28) * on
    put(ring, (.68, .56, .36))
    frame = edge(np.maximum(np.abs(u) - LONG / 2 + 6.2, np.abs(v) - WIDE / 2 + 6.2)) * on
    put(frame * edge(np.hypot(u - 17, v - 7) - 6.5), (.72, .3, .1))
    hill = -6 + 4.5 * np.sin(u * .075 + 1) + 1.6 * np.sin(u * .21)
    put(frame * edge(v - hill), (.68, .56, .36))
    for cx, base, tall in ((-26, -13, 27), (-14, -15, 21), (30, -14, 18)):
        t = (v - base) / tall; step = (t * 5) % 1
        half = np.where((t > 0) & (t < 1), (1 - t) * tall * .3 * (1.12 - .5 * step), -1)
        put(frame * edge(np.abs(u - cx) - half, .2) * (t > 0) * (t < 1), (.05, .1, .065))
        put(frame * edge(np.maximum(np.abs(u - cx) - .8, np.abs(v - base + 1.5) - 1.6)), (.05, .1, .065))
# the narrow sides: the rubbing strips
for face in (0, 2):
    v = mx - (at[face] + at[face + 1]) / 2
    strip = edge(np.maximum(np.abs(my - LONG / 2) - LONG / 2 + 1.5, np.abs(v) - THICK / 2 + 2)) * on
    a, b = 1.25, 1.25 * math.sqrt(3) / 2
    row = np.round(my / b); cell = np.minimum(np.hypot(mx - (np.round(mx / a - row % 2 / 2) + row % 2 / 2) * a, my - row * b), 9)
    grit = np.clip(.5 - (cell - .47) / .1, 0, 1)
    put(strip, (.15, .062, .045), .12); put(strip * (1 - grit), (.3, .17, .12), .2)
    worn = np.zeros((N, N))
    for _ in range(26):  # each match has left a streak along it
        c, s, l, w = rng.normal(0, 4), rng.uniform(18, 60), rng.uniform(16, 42), rng.uniform(.2, .6)
        worn += edge(np.maximum(np.abs(v - c - (my - s) * rng.uniform(-.04, .04)) - w, np.abs(my - s - l / 2) - l / 2), .5) * rng.uniform(.15, .5)
    put(strip * np.clip(worn, 0, .75) * np.clip(.7 + .4 * fibre, 0, 1), (.42, .3, .22), .25)
    height += strip * (.35 * grit * (1 - np.clip(worn, 0, 1)) + .15)
# pale worn edges where the card is folded and at both ends
for e in at: put(edge(np.abs(mx - e) - .35 - .25 * fibre, .8) * on * .75, (.66, .58, .45), .2)
put(edge(np.minimum(my, LONG - my) - .4 - .3 * fibre, .8) * on * .8, (.66, .58, .45), .2)
# the match: four faces side by side along x, 100 mm; the head's end at the right. Below it the same one burnt.
Y0, STEP = 114., 18.
s = mx; stripe = soft(rng.random((N, N)), 1); stripe = np.repeat(stripe.mean(1, keepdims=True), N, 1); stripe = (stripe - stripe.mean()) / stripe.std()
for burnt in (0, 1):
    y = my - Y0 - burnt * STEP; zone = (y > 0) & (y < 14) & (mx < 104)
    put(zone, (.74, .57, .36), .3); put(zone * np.clip(.25 + .25 * stripe + .12 * fibre, 0, 1), (.55, .37, .2))
    if burnt:
        char = np.clip((s - 74 - 1.5 * fibre) / 7, 0, 1); put(zone * char * .8, (.16, .075, .03)); put(zone * np.clip((s - 79 - fibre) / 3, 0, 1), (.012, .011, .011), .15)
        height += zone * np.clip((s - 79) / 3, 0, 1) * fibre * .35
    else: put(zone * edge(87.5 - s + .5 * blot, .8), (.27, .055, .03), .3)
colour *= (1 + .035 * fibre + .03 * blot)[..., None]

def save(name, rgb, jpg):
    a = np.ones((N, N, 4), np.float32) if rgb.shape[-1] == 3 else np.empty(rgb.shape, np.float32); a[..., :rgb.shape[-1]] = np.clip(rgb, 0, 1)
    j = bpy.data.images.new('out', a.shape[1], a.shape[0], alpha=True, float_buffer=False); j.pixels.foreach_set(a[::-1].ravel()); j.file_format = 'JPEG' if jpg else 'PNG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92) if jpg else j.save()
srgb = lambda c: np.where(c < .0031308, 12.92 * c, 1.055 * np.clip(c, 1e-6, 1) ** (1 / 2.4) - .055)
gy, gx = np.gradient(height * 2.2)
normal = np.dstack([-gx, gy, np.ones((N, N))]); normal /= np.linalg.norm(normal, axis=2, keepdims=True)
save('matches_d.jpg', srgb(colour), True); save('matches_n.jpg', normal * .5 + .5, True)
save('matches_m.png', np.dstack([np.zeros((N, N)), np.ones((N, N)), np.zeros((N, N)), smooth]), False)
# the flame: blue and thin at the foot, dark round the stick, white-yellow in the belly, an orange tip
h, w = 256, 128
fy, fx = np.mgrid[0:h, 0:w]; t = 1 - (fy + .5) / h; u = ((fx + .5) / w - .5) * 2
half = np.clip(.62 * np.sqrt(np.clip(t / .3, 0, 1)) * np.clip((1 - t) / .72, 0, 1) ** .75, 1e-3, 1)
q = np.clip(1 - (np.abs(u) / half) ** 2.4, 0, 1) * (t < .97)
hot = q * np.clip((t - .1) / .22, 0, 1) * np.clip((1 - t) / .45, 0, 1) ** .6
flame = np.dstack([hot * 1 + q * .02, hot ** 1.25 * .62, hot ** 2.2 * .24]) + np.dstack([.0 * q, .03 * q, .16 * q]) * np.clip(1 - t / .3, 0, 1)[..., None]
b = np.dstack([srgb(np.clip(flame, 0, 1)), np.ones((h, w))]); save('matchflame_d.png', b, False)

# --- shapes, millimetres, then to metres; Blender's Y is the length and becomes the way ahead
def mesh(name, v, f, uv):
    m = bpy.data.meshes.new(name); m.from_pydata([[c / 1000 for c in p] for p in v], [], f); lay = m.uv_layers.new()
    for p in m.polygons:
        for i in p.loop_indices: lay.data[i].uv = uv(m.vertices[m.loops[i].vertex_index].co * 1000, p, i)
    for p in m.polygons: p.use_smooth = True
    o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); m.materials.append(bpy.data.materials.get('matches') or bpy.data.materials.new('matches')); return o
def loop(half_x, half_z, r, k=5):  # a rounded rectangle, from the middle of the +x side round by +z
    p = []
    for cx, cz, a in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        for i in range(k + 1): b = math.radians(a + 90 * i / k); p.append((cx * (half_x - r) + r * math.cos(b), cz * (half_z - r) + r * math.sin(b)))
    return p
def tube(rings):  # rings: (y, loop); returns vertices and faces
    n = len(rings[0][1]); v = [(x, y, z) for y, l in rings for x, z in l]
    return v, [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(rings) - 1) for j in range(n)]
def wrap(co):  # how far round the sleeve: +z side is the rubbing strip, +x and -x the wide faces. Thick along x, wide along z.
    x, z = co.x, co.z; hx, hz = THICK / 2, WIDE / 2
    if abs(x) * hz >= abs(z) * hx: return THICK + hz - z if x > 0 else 2 * THICK + WIDE + hz + z
    return hx + x if z > 0 else THICK + WIDE + hx - x
hx, hz = THICK / 2, WIDE / 2
outer = [(y, loop(hx - d, hz - d, 1.1)) for y, d in ((0, .18), (.25, 0), (LONG / 3, 0), (LONG * 2 / 3, 0), (LONG - .25, 0), (LONG, .18))]
inner = [(y, loop(hx - CARD, hz - CARD, .7)) for y in (LONG, 0)]
v, f = tube(outer + inner); n = len(outer[0][1]); f += [((len(outer) + 1) * n + j, (len(outer) + 1) * n + (j + 1) % n, (j + 1) % n, j) for j in range(n)]
def bare(co): return (.3 + co.x / 400 + co.y / 900, 1 - 152 * PX / N + co.z / 2400 + co.y / 9000)  # card without print
def sleeve_uv(co, p, i):
    c = p.center * 1000; near = [a for a in (wrap(co) - ROUND, wrap(co), wrap(co) + ROUND)]; mid = wrap(c); a = min(near, key=lambda q: abs(q - mid))
    if p.index >= (len(outer) - 1) * n: return bare(co)
    return (np.clip(a, .05, ROUND - .05) * PX / N, 1 - co.y * PX / N)
sleeve = mesh('sleeve', v, f, sleeve_uv)
d = CARD + .35; drawer = [(y, loop(hx - d - g, hz - d - g, .5)) for y, g in ((1.0, 6), (.95, .5), (1.1, .1), (1.6, 0), (LONG - 1.6, 0), (LONG - 1.1, .1), (LONG - .95, .5), (LONG - 1.0, 6))]
v, f = tube(drawer); f += [tuple(range(n)), tuple(reversed(range((len(drawer) - 1) * n, len(drawer) * n)))]
inside = mesh('drawer', v, f, lambda co, p, i: bare(co))
bpy.ops.object.select_all(action='DESELECT'); sleeve.select_set(True); inside.select_set(True); bpy.context.view_layer.objects.active = sleeve; bpy.ops.object.join()
sleeve.name = sleeve.data.name = 'matchbox'
# the match: held end at 0, head at 95 mm
r = 1.2; rings = [(0, .75), (.15, 1), (24, 1), (48, 1), (72, 1), (80, 1), (87, 1), (87.6, 1.18), (89, 1.45), (91, 1.55), (93, 1.4), (94.3, 1.0), (94.9, .5), (95, .08)]
v, f = tube([(y, loop(r * g, r * g, r * (.3 if y < 87.3 else .82) * g, 4)) for y, g in rings]); n = 20; f += [tuple(range(n)), tuple(reversed(range((len(rings) - 1) * n, len(rings) * n)))]
wobble = [(0.10 * math.sin(y / 21), .12 * math.sin(y / 33 + 1)) for y, _ in rings for _ in range(n)]
v = [(x + a, y, z + b) for (x, y, z), (a, b) in zip(v, wobble)]
def match_uv(co, p, i):
    c = p.center * 1000
    if len(p.vertices) > 4: return ((co.y * .97 + 1.4 + co.x) * PX / N, 1 - (Y0 + 7 + co.z) * PX / N)  # the cut ends
    a = (math.atan2(co.z, co.x) / math.tau) % 1; b = (math.atan2(c.z, c.x) / math.tau) % 1; a += round(b - a)
    return (co.y * PX / N, 1 - (Y0 + 2 + a * 10) * PX / N)
match = mesh('match', v, f, match_uv)
for o in (sleeve, match):
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free()
    e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = math.radians(50); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='e')
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    print('MATCHES', o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), 'triangles', [round(c * 1000, 1) for c in o.dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{o.name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True)

if '--look' in args:
    scene = bpy.context.scene; m = bpy.data.materials['matches']; m.use_nodes = True; t = m.node_tree; p = next(k for k in t.nodes if k.type == 'BSDF_PRINCIPLED')
    def pic(name, raw): k = t.nodes.new('ShaderNodeTexImage'); k.image = bpy.data.images.load(f'{out}/{name}'); k.image.colorspace_settings.name = 'Non-Color' if raw else 'sRGB'; return k
    t.links.new(pic('matches_d.jpg', False).outputs[0], p.inputs['Base Color']); nm = t.nodes.new('ShaderNodeNormalMap'); t.links.new(pic('matches_n.jpg', True).outputs[0], nm.inputs['Color']); t.links.new(nm.outputs[0], p.inputs['Normal'])
    k = pic('matches_m.png', True); v = t.nodes.new('ShaderNodeMath'); v.operation = 'SUBTRACT'; v.inputs[0].default_value = 1; t.links.new(k.outputs[1], v.inputs[1]); t.links.new(v.outputs[0], p.inputs['Roughness'])
    match.location = (-.035, 0, 0); two = sleeve.copy(); scene.collection.objects.link(two); two.location = (.075, .02, 0); two.rotation_euler = (0, math.radians(-90), .3); sleeve.rotation_euler = (0, math.radians(-25), 0)
    ground = bpy.data.meshes.new('g'); ground.from_pydata([(-1, -1, -.03), (1, -1, -.03), (1, 1, -.03), (-1, 1, -.03)], [], [(0, 1, 2, 3)]); g = bpy.data.objects.new('g', ground); scene.collection.objects.link(g)
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 3; sun.rotation_euler = (.7, .3, 0); scene.collection.objects.link(sun)
    scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; scene.world.node_tree.nodes['Background'].inputs[1].default_value = .5
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(cam); cam.data.lens = 60; cam.location = (.02, -.14, .26); from mathutils import Vector
    cam.rotation_euler = (Vector((.025, .05, 0)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); scene.camera = cam
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 32; scene.render.resolution_x, scene.render.resolution_y = 1500, 900; scene.render.image_settings.file_format = 'JPEG'; scene.render.filepath = os.path.abspath(args[args.index('--look') + 1]); bpy.ops.render.render(write_still=True)
