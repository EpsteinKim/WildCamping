"""Blender: one sheet to judge a fish by: photographs on top, below them the model from the side, the head, from the front, the skin close, in grey,
as a net of triangles, and under a noon sun, an overcast sky, at dusk and by a fire.
Tools/blender.sh --factory-startup -b -P Tools/look_fish.py -- <folder with name.fbx, name_d.jpg, name_n.jpg, name_m.png> <out.jpg> <name> [photographs...]"""
import bpy, sys, math, os, tempfile
import numpy as np
from mathutils import Vector

art, out, name, *photos = sys.argv[sys.argv.index('--') + 1:]
W, H = 900, 560
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
bpy.ops.import_scene.fbx(filepath=f'{art}/{name}.fbx')
lods = sorted((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: -len(o.data.vertices)); fish = lods[0]
for o in lods[1:]: o.hide_render = True

def skin(m, fins):
    m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, L = t.nodes.new, t.links.new
    o, b = N('ShaderNodeOutputMaterial'), N('ShaderNodeBsdfPrincipled'); L(b.outputs[0], o.inputs[0])
    def picture(s, colour):
        i = N('ShaderNodeTexImage'); i.image = bpy.data.images.load(next(p for p in (f'{art}/{name}_{s}.jpg', f'{art}/{name}_{s}.png') if os.path.exists(p)), check_existing=True)
        if not colour: i.image.colorspace_settings.name = 'Non-Color'; i.image.alpha_mode = 'CHANNEL_PACKED'
        return i
    d, n, k = picture('d', True), picture('n', False), picture('m', False)
    bump = N('ShaderNodeNormalMap'); bump.inputs[0].default_value = 1.3; L(n.outputs[0], bump.inputs[1]); L(bump.outputs[0], b.inputs['Normal'])
    s = N('ShaderNodeSeparateColor'); L(k.outputs[0], s.inputs[0]); L(s.outputs[0], b.inputs['Metallic'])
    r = N('ShaderNodeMath'); r.operation = 'SUBTRACT'; r.inputs[0].default_value = .86; L(k.outputs[1], r.inputs[1]); x = N('ShaderNodeMath'); x.operation = 'MAXIMUM'; x.inputs[1].default_value = .09; L(r.outputs[0], x.inputs[0]); L(x.outputs[0], b.inputs['Roughness'])
    b.inputs['Coat Weight'].default_value = .5; b.inputs['Coat Roughness'].default_value = .07; L(d.outputs[0], b.inputs['Base Color'])
    if fins:  # light comes through them
        l = N('ShaderNodeBsdfTranslucent'); L(d.outputs[0], l.inputs[0]); m2 = N('ShaderNodeMixShader'); m2.inputs[0].default_value = .45; L(b.outputs[0], m2.inputs[1]); L(l.outputs[0], m2.inputs[2]); L(m2.outputs[0], o.inputs[0])

own = list(fish.data.materials)
for k, m in enumerate(own): skin(m, k == 1)
def plain(n, colour, wire=False):
    m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree; b = next(x for x in t.nodes if x.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*colour, 1); b.inputs['Roughness'].default_value = .55
    if wire: w = t.nodes.new('ShaderNodeWireframe'); w.inputs[0].default_value = .0006; x = t.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; t.links.new(w.outputs[0], x.inputs[0]); x.inputs[6].default_value = (.45, .45, .45, 1); x.inputs[7].default_value = (.02, .02, .02, 1); t.links.new(x.outputs[2], b.inputs['Base Color'])
    return m
grey, net = plain('grey', (.45, .45, .45)), plain('net', (.45, .45, .45), True)

g = bpy.data.meshes.new('floor'); g.from_pydata([(-9, -9, -.7), (9, -9, -.7), (9, 9, -.7), (-9, 9, -.7)], [], [(0, 1, 2, 3)]); floor = bpy.data.objects.new('floor', g); sc.collection.objects.link(floor); g.materials.append(plain('floor', (.13, .13, .11)))
world = bpy.data.worlds.new('w'); sc.world = world; world.use_nodes = True; wt = world.node_tree; bg = next(n for n in wt.nodes if n.type == 'BACKGROUND')
sky = wt.nodes.new('ShaderNodeTexSky')
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun); sun.data.angle = math.radians(1)
fire = bpy.data.objects.new('fire', bpy.data.lights.new('fire', 'POINT')); sc.collection.objects.link(fire); fire.location = (.9, -.2, -.5); fire.data.color = (1, .42, .12); fire.data.shadow_soft_size = .15

def light(kind):
    for l in list(wt.links): wt.links.remove(l)
    wt.links.new(bg.outputs[0], next(n for n in wt.nodes if n.type == 'OUTPUT_WORLD').inputs[0])
    colour, power, up, strength, tint = {'noon': ((.42, .55, .78), .55, 52, 3.2, (1, .95, .88)), 'overcast': ((.62, .66, .70), .9, 60, 0, (1, 1, 1)), 'dusk': ((.20, .24, .36), .35, 7, 2.2, (1, .52, .26)), 'fire': ((.02, .03, .05), .3, 10, 0, (1, 1, 1))}[kind]
    ramp = wt.nodes.get('dome') or wt.nodes.new('ShaderNodeValToRGB'); ramp.name = 'dome'; e = ramp.color_ramp.elements; 
    if len(e) < 4: e.new(.5); e.new(.56)
    pale = [.35 + .65 * x for x in colour] if kind in ('noon', 'overcast') else [x * 1.6 for x in colour]
    for x, at, col in zip(e, (.46, .5, .56, .8), ((.10, .10, .07), (.10, .11, .08), pale, colour)): x.position = at; x.color = (*col, 1)  # dark land, a wood on the horizon, pale sky low down, deep above
    m = wt.nodes.get('up') or wt.nodes.new('ShaderNodeMapRange'); m.name = 'up'; m.inputs[1].default_value = -1; c = wt.nodes.get('at') or wt.nodes.new('ShaderNodeTexCoord'); c.name = 'at'; s = wt.nodes.get('z') or wt.nodes.new('ShaderNodeSeparateXYZ'); s.name = 'z'
    wt.links.new(c.outputs['Generated'], s.inputs[0]); wt.links.new(s.outputs[2], m.inputs[0]); wt.links.new(m.outputs[0], ramp.inputs[0]); wt.links.new(ramp.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = power
    sun.data.energy = strength; sun.data.color = tint; sun.rotation_euler = (0, math.radians(90 - up), math.radians(-35)); fire.data.energy = 26 if kind == 'fire' else 0
    sc.view_settings.exposure = {'noon': .1, 'overcast': .35, 'dusk': .55, 'fire': .3}[kind]

c = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', c); sc.collection.objects.link(cam); sc.camera = cam; c.clip_start = .01
VIEW = {'side': ((0, .5, 0), (2.7, .35, .45), 95), 'head': ((0, .13, 0), (1.15, -.3, .22), 105), 'front': ((0, .2, 0), (.42, -1.25, .3), 85), 'close': ((.03, .42, .02), (.95, .34, .3), 105)}
sc.render.engine = 'CYCLES'; sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = W, H; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.render.image_settings.file_format = 'PNG'
try:
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(d, 'use', True) for d in p.devices]; sc.cycles.device = 'GPU'
except Exception as e: print('CPU', e)
tmp = tempfile.mkdtemp()
def shot(view, kind='noon', look=None):
    at, start, lens = VIEW[view]; at, start = Vector(at), Vector(start); cam.location = start; cam.rotation_euler = (at - start).to_track_quat('-Z', 'Y').to_euler(); c.lens = lens; light(kind)
    for k in range(len(own)): fish.data.materials[k] = look or own[k]
    sc.render.filepath = f'{tmp}/{view}-{kind}-{look.name if look else "own"}.png'; bpy.ops.render.render(write_still=True); return sc.render.filepath
cells = photos[:6] + [None] * (-len(photos[:6]) % 3)
cells += [shot('side'), shot('head'), shot('close'), shot('front'), shot('side', look=grey), shot('head', look=grey), shot('side', look=net), shot('head', look=net), shot('side', 'overcast'), shot('head', 'overcast'), shot('head', 'dusk'), shot('head', 'fire')]
S = np.zeros((-(-len(cells) // 3) * H, 3 * W, 4), np.float32); S[..., 3] = 1
for k, f in enumerate(cells):
    if not f: continue
    i = bpy.data.images.load(f); w, h = i.size; z = min(W / w, H / h); w, h = int(w * z), int(h * z); i.scale(w, h); a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); bpy.data.images.remove(i)
    y, x = S.shape[0] - (k // 3 + 1) * H + (H - h) // 2, k % 3 * W + (W - w) // 2; S[y:y + h, x:x + w] = a.reshape(h, w, 4)
j = bpy.data.images.new('sheet', S.shape[1], S.shape[0]); j.pixels.foreach_set(S.ravel()); j.file_format = 'JPEG'; j.filepath_raw = os.path.abspath(out); j.save(quality=88)
print('SHEET', out, name, [sum(len(f.vertices) - 2 for f in o.data.polygons) for o in lods])
