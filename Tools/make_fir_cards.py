"""Blender: the pictures on the far trees' cards, from the near model: its bare colour, darkened where the crown shades itself.
blender --factory-startup -b -P Tools/make_fir_cards.py -- Assets/Art/Trees <tree,tree|all>
A flat card has one normal, so without this a far crown is one even green. Only the sky's light is baked, no sun: it must fit every hour. """
import bpy, sys, os, math
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
art = out = os.path.abspath(args[0]); names = ['fir_a', 'fir_b', 'fir_c', 'alder_a', 'alder_b', 'alder_c'] if args[1] == 'all' else args[1].split(',')
STRENGTH, TONE = 1.7, .85  # how deep the shade is (1: as the sky lights it), and how much of the bare colour is left: in the game a near crown also lies in its own sunlight's shadow. Matched to the near model with TreeCheck.Goal
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
scene.render.engine = 'CYCLES'; scene.cycles.samples = 128; scene.cycles.transparent_max_bounces = 64; scene.cycles.max_bounces = 3; scene.cycles.use_denoising = False
scene.render.film_transparent = True; scene.view_settings.view_transform = 'Standard'
scene.render.image_settings.file_format = 'PNG'; scene.render.image_settings.color_mode = 'RGBA'; scene.render.image_settings.color_depth = '16'
scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = 512, 1024, 100
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam
cam.data.type = 'ORTHO'; cam.data.clip_end = 200

# A sky that is bright above and dim below the horizon.
scene.world = bpy.data.worlds.new('sky'); scene.world.use_nodes = True; t = scene.world.node_tree; t.nodes.clear()
at, axes, ramp = t.nodes.new('ShaderNodeTexCoord'), t.nodes.new('ShaderNodeSeparateXYZ'), t.nodes.new('ShaderNodeMapRange')
back, end = t.nodes.new('ShaderNodeBackground'), t.nodes.new('ShaderNodeOutputWorld')
ramp.inputs['From Min'].default_value, ramp.inputs['From Max'].default_value, ramp.inputs['To Min'].default_value, ramp.inputs['To Max'].default_value = -.2, .8, .12, 1
t.links.new(at.outputs['Generated'], axes.inputs[0]); t.links.new(axes.outputs[2], ramp.inputs[0]); t.links.new(ramp.outputs[0], back.inputs[1]); t.links.new(back.outputs[0], end.inputs[0])

TINT = dict(leafy=(.73, .67, .79), spruce=(.71, .67, .89), alder_bark=(.54, .52, .54), spruce_bark=(.78, .69, .58))  # as in Forest.Skin, linear; the spruce's is what Wind.hlsl makes of it on the mean

def dress(m, bare):
    skin = m.name.split('.')[0]; twig = skin.endswith('_leaf')
    m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    pic = t.nodes.new('ShaderNodeTexImage'); pic.image = bpy.data.images.load(f'{art}/{skin[:-5]}_d.png' if twig else f'{art}/{skin}_d.jpg', check_existing=True)
    tint = t.nodes.new('ShaderNodeVectorMath'); tint.operation = 'MULTIPLY'; tint.inputs[1].default_value = TINT.get(skin[:-5] if twig else skin, (1, 1, 1)); t.links.new(pic.outputs[0], tint.inputs[0])
    if bare: skin = t.nodes.new('ShaderNodeEmission'); t.links.new(tint.outputs[0], skin.inputs[0])
    else: skin = t.nodes.new('ShaderNodeBsdfDiffuse'); skin.inputs[0].default_value = (.35, .35, .35, 1)
    if twig:
        clear, mix = t.nodes.new('ShaderNodeBsdfTransparent'), t.nodes.new('ShaderNodeMixShader')
        t.links.new(pic.outputs[1], mix.inputs[0]); t.links.new(clear.outputs[0], mix.inputs[1]); t.links.new(skin.outputs[0], mix.inputs[2]); skin = mix
    t.links.new(skin.outputs[0], t.nodes.new('ShaderNodeOutputMaterial').inputs[0])

def shot(name):
    scene.render.filepath = f'{bpy.app.tempdir}{name}.png'; bpy.ops.render.render(write_still=True)
    i = bpy.data.images.load(scene.render.filepath); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'
    a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); return a.reshape(1024, 512, 4)

linear = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
coded = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)
for name in names:
    had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{art}/{name}.fbx'); new = [o for o in bpy.data.objects if o not in had]
    tree = next(o for o in new if o.name.startswith(f'{name}_LOD0'))
    for o in new: o.hide_render = o != tree
    far = next(o for o in new if o.name.startswith(f'{name}_LOD3')); h = max((far.matrix_world @ v.co).z for v in far.data.vertices)
    cam.data.ortho_scale = h; cam.location = (0, -60, h / 2); cam.rotation_euler = (math.pi / 2, 0, 0)
    for m in tree.data.materials: dress(m, True)
    card = shot(name)
    for m in tree.data.materials: dress(m, False)
    lit = linear(shot(name + '_lit')[..., :3]).mean(-1); seen = card[..., 3] > .4
    lit = np.maximum(.12, 1 + (lit / lit[seen].mean() - 1) * STRENGTH)
    colour = linear(card[..., :3]) * lit[..., None]; colour *= TONE * linear(card[..., :3])[seen].mean() / colour[seen].mean()
    card[..., :3] = np.clip(coded(colour), 0, 1)
    j = bpy.data.images.new(name, 512, 1024, alpha=True); j.pixels.foreach_set(card.ravel()); j.file_format = 'PNG'; j.filepath_raw = f'{out}/{name}_card.png'; j.save()
    print('CARD', name, round(h, 2), [m.name for m in tree.data.materials], 'shade 10/50/90 %', np.percentile(lit[seen], [10, 50, 90]).round(2))
    for o in new: bpy.data.objects.remove(o)
