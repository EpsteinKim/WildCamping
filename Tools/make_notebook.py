"""Blender: pencil and wash drawings of the game's fish, and of the flies tied for them (Assets/Art/Tackle/tackle.fbx), for the notebook, and an empty outline of each.
blender --factory-startup -b -P Tools/make_notebook.py -- Assets/Art/Fish [name ...]"""
import bpy, sys, os, math
import numpy as np
from mathutils import Matrix, Vector

art = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
W, H = 1280, 640
PAPER = np.array([.86, .82, .73])
# file, model, strength of the wash, tint, scars
DRAWINGS = [('minnow', 'minnow', .75, (1, 1, 1), 0), ('trout', 'trout', .8, (1, 1, 1), 0), ('char', 'char', .8, (1, 1, 1), 0), ('old_char', 'char', 1, (.82, .8, .84), 5), ('catfish', 'catfish', .9, (1, 1, 1), 0),
            ('masu', 'masu', .8, (1, 1, 1), 0), ('lenok', 'lenok', .85, (1, 1, 1), 0), ('mandarin', 'mandarin', .9, (1, 1, 1), 0), ('carp', 'carp', .85, (1, 1, 1), 0), ('crucian', 'crucian', .85, (1, 1, 1), 0), ('smelt', 'smelt', .7, (1, 1, 1), 0), ('taimen', 'taimen', .9, (1, 1, 1), 0),
            ('eel', 'eel', .9, (1, 1, 1), 0),
            ('fly_small', 'fly:.06,.06,.07', .8, (1, 1, 1), 0), ('fly_large', 'fly:.86,.82,.62', .7, (1, 1, 1), 0), ('larva', 'fly:.42,.40,.26', .8, (1, 1, 1), 0), ('fly_caddis', 'fly:.3,.17,.08', .8, (1, 1, 1), 0), ('fly_moth', 'fly:.84,.79,.64', .55, (1, 1, 1), 0)]
only = sys.argv[sys.argv.index('--') + 2:]
scene = bpy.context.scene

def blur(a, r):
    k = np.exp(-np.arange(-int(3 * r) - 1, int(3 * r) + 2) ** 2 / (2 * r * r)); k /= k.sum()
    for axis in (0, 1): a = np.apply_along_axis(lambda v: np.convolve(np.pad(v, len(k) // 2, 'edge'), k, 'valid'), axis, a)
    return a

def soft(rng, r):
    n = blur(rng.normal(0, 1, (H, W)), r); return n / n.std()

def moved(a, dx, dy):
    y, x = np.mgrid[0:H, 0:W]; return a[np.clip(y + dy, 0, H - 1).astype(int), np.clip(x + dx, 0, W - 1).astype(int)]

FLY = {'steel': (.2, .17, .12), 'rib': (.1, .08, .05), 'wing': (.97, .97, .95), 'hair': (.8, .66, .44), 'varnish': (.015, .013, .012), 'plate': (.075, .034, .012), 'amber': (.36, .19, .06)}

def render(model, name):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    fly = model.startswith('fly:')
    bpy.ops.import_scene.fbx(filepath=f'{art}/../Tackle/tackle.fbx' if fly else f'{art}/{model}.fbx')
    parts = [o for o in bpy.data.objects if o.type == 'MESH']
    fish = next(o for o in parts if o.name == name or not fly and o.name.endswith('LOD0'))
    for o in parts: o.hide_render = o != fish
    if model == 'eel':  # straight it is only a line: drawn winding, as it goes
        ys = [v.co.y for v in fish.data.vertices]; low_y, long = min(ys), max(ys) - min(ys)
        for v in fish.data.vertices: u = (v.co.y - low_y) / long; v.co.z = v.co.z * math.sqrt(max(0, 1 - max(0, (u - .88) / .12) ** 2)) + long * .055 * math.sin(u * 2 * math.pi * 1.25) * min(1, u * 3)
    if fly:
        for slot in fish.material_slots:
            kind = slot.material.name.split('.')[0]; m = bpy.data.materials.new(kind); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .9
            b.inputs['Base Color'].default_value = (*(FLY[kind] if kind in FLY else map(float, model[4:].split(','))), 1); slot.material = m
            if kind in ('feather', 'wing', 'hair'):  # tinted from the one picture of all flies, and cut out by it (make_flyskin.py)
                t = m.node_tree; i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{art}/../Tackle/fly_d.png', check_existing=True); x = t.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1
                x.inputs[7].default_value = b.inputs['Base Color'].default_value; t.links.new(i.outputs[0], x.inputs[6]); t.links.new(x.outputs[2], b.inputs['Base Color']); g = t.nodes.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; g.inputs[1].default_value = .4; t.links.new(i.outputs[1], g.inputs[0]); t.links.new(g.outputs[0], b.inputs['Alpha'])
    else:
        m = bpy.data.materials.new('look'); m.use_nodes = True; t = m.node_tree
        i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{art}/{model}_d.jpg')
        b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); t.links.new(i.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .9
        fish.data.materials.clear(); fish.data.materials.append(m)
        for p in fish.data.polygons: p.material_index = 0
    box = [fish.matrix_world @ v.co for v in fish.data.vertices]
    low, high = [[f(p[k] for p in box) for k in range(3)] for f in (min, max)]
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = max((high[1] - low[1]) * 1.1, (high[2] - low[2]) * 2.2)
    cam.location = (high[0] + 2, (low[1] + high[1]) / 2, (low[2] + high[2]) / 2); cam.rotation_euler = (math.pi / 2, 0, math.pi / 2)
    if fly:  # turned a little towards the eye, or the hackle is a line seen from its edge
        way = Matrix.Rotation(math.radians(-28), 4, 'Z') @ Vector((1, 0, .18)).normalized(); cam.location = Vector([(low[k] + high[k]) / 2 for k in range(3)]) + way * 2; cam.rotation_euler = way.to_track_quat('Z', 'Y').to_euler()
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); scene.collection.objects.link(sun); sun.data.energy = 2.2; sun.rotation_euler = (.5, .9, 0)
    scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; scene.world.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); scene.world.node_tree.nodes['Background'].inputs[1].default_value = .7
    r = scene.render; r.engine = 'CYCLES'; scene.cycles.samples = 48; r.film_transparent = True; (r.resolution_x, r.resolution_y) = (W, H); r.resolution_percentage = 100
    scene.view_settings.view_transform = 'Standard'; r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGBA'; r.filepath = bpy.app.tempdir + model + '.png'
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(r.filepath); a = np.array(image.pixels[:], np.float32).reshape(H, W, 4)[::-1]
    return a[..., :3], a[..., 3]

def save(name, through):
    """`through` is how much of the paper each colour lets pass; written as paint with alpha."""
    alpha = np.clip(1 - through.min(-1), 0, 1); paint = (PAPER * through - PAPER * (1 - alpha[..., None])) / np.maximum(alpha, 1e-3)[..., None]
    out = np.concatenate([np.clip(paint, 0, 1), alpha[..., None]], -1)[::-1].astype(np.float32)
    image = bpy.data.images.new(name, W, H, alpha=True); image.alpha_mode = 'STRAIGHT'; image.pixels = out.ravel(); image.filepath_raw = f'{art}/drawing_{name}.png'; image.file_format = 'PNG'; image.save()

def line(mask, rng, gaps):
    """The edge of a shape as a pencil goes round it: not quite true, heavier here and there."""
    wobble = soft(rng, 22) * 1.5, soft(rng, 22) * 1.5
    m = blur(moved(mask, *wobble), 1.6); edge = np.hypot(*np.gradient(m)); edge = np.clip(edge / .16, 0, 1) ** 1.3
    return edge * np.clip(.78 + gaps * soft(rng, 26), .12, 1)

for k, (name, model, wash, tint, scars) in enumerate(DRAWINGS):
    if only and name not in only: continue
    rng = np.random.default_rng(40 + k)
    colour, mask = render(model, name); colour = colour / np.maximum(mask, 1e-3)[..., None] * (mask > .02)[..., None]
    grain = np.clip(.75 + .28 * rng.normal(0, 1, (H, W)), 0, 1)
    inside = blur(mask, 2) * np.clip(1.05 + .1 * soft(rng, 12), 0, 1)
    grey = colour.mean(-1); level = grey[mask > .9]; low, high = np.percentile(level, (3, 93)); tone = np.clip((grey - low) / (high - low), 0, 1)
    # Thin paint: the colours of the fish, blotted and paler than life.
    paint = np.stack([blur(colour[..., c], 3) for c in range(3)], -1); paint = np.clip(paint / np.percentile(paint[mask > .9], 95), 0, 1); paint = paint.mean(-1, keepdims=True) * -.35 + paint * 1.35
    paint = 1 - (1 - np.clip(paint * np.array(tint), 0, 1)) * wash * .7 * np.clip(1 + .13 * soft(rng, 18), .5, 1.3)[..., None]
    through = 1 - inside[..., None] * (1 - paint)
    # Pencil: short slanting strokes where it is dark, and everything small drawn out.
    y, x = np.mgrid[0:H, 0:W]; stroke = .5 + .5 * np.sin((x * .5 + y) * .95 + soft(rng, 9) * .8); dark = np.clip(1 - tone * 1.5, 0, 1)
    detail = np.clip((blur(grey, 5) - blur(grey, 1)) / (high - low) * 4.2, 0, 1)
    pencil = np.maximum(np.clip(dark * 1.2 - stroke * .75, 0, 1) * .6, detail * .85) * (blur(mask, 3) > .75)
    for _ in range(scars):  # old fights
        cx, cy, a = rng.uniform(W * .3, W * .62), rng.uniform(H * .4, H * .55), rng.uniform(-.5, .1); u = (x - cx) * math.cos(a) + (y - cy) * math.sin(a); v = -(x - cx) * math.sin(a) + (y - cy) * math.cos(a) + u * u * .002
        s = np.exp(-(v / 2.2) ** 2 - (u / rng.uniform(18, 40)) ** 4) * (mask > .9); through = through + (1 - through) * (s * .75)[..., None]; pencil = np.maximum(pencil * (1 - s), np.exp(-((v - 4) / 1.5) ** 2 - (u / 30) ** 4) * .6)
    pencil = np.maximum(pencil, line(mask, rng, .16)) * grain
    save(name, through * (1 - .84 * pencil[..., None]))
    save(name + '_outline', 1 - .62 * (line(mask, rng, .3) * grain)[..., None] * np.ones(3))
    print('DRAWN', name)
