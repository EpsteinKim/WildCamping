"""Blender: one mask per ground layer from Poly Haven's arm and displacement maps. Red smoothness, green occlusion, blue height.
Layers in TONE also get their colour and normal picture from here, the colour brought to a given mean (linear), for the scans are far too bright for a wood's floor.
blender --factory-startup -b -P Tools/make_ground_masks.py -- <folder with <asset>_arm.jpg, <asset>_disp.jpg and, for TONE, _diff.jpg and _nor_gl.jpg> Assets/Art/Ground [layer,layer]"""
import bpy, sys, os, shutil
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]; src, out = (os.path.abspath(p) for p in args[:2])
LAYERS = dict(grass='forrest_ground_01', forest='forrest_ground_03', rock='rock_boulder_dry', cliff='lichen_rock', pebble='ganges_river_pebbles', snow='snow_02')
TONE = dict(grass=(.066, .074, .024), forest=(.088, .056, .032))

def pixels(name):
    i = bpy.data.images.load(f'{src}/{name}.jpg')
    i.colorspace_settings.name = 'Non-Color'
    a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a)
    return a.reshape(i.size[1], i.size[0], 4)

for layer, asset in LAYERS.items():
    if len(args) > 2 and layer not in args[2].split(','): continue
    arm, height = pixels(asset + '_arm'), pixels(asset + '_disp')[:, :, 0]
    low, high = np.percentile(height, (0.5, 99.5))
    a = np.ones_like(arm)
    a[:, :, 0] = 1 - arm[:, :, 1]
    a[:, :, 1] = arm[:, :, 0]
    a[:, :, 2] = np.clip((height - low) / (high - low), 0, 1)
    i = bpy.data.images.new(layer, a.shape[1], a.shape[0]); i.colorspace_settings.name = 'Non-Color'
    i.pixels.foreach_set(a.ravel()); i.file_format = 'JPEG'; i.filepath_raw = f'{out}/{layer}_m.jpg'; i.save(quality=92)
    print(layer, 'mean smoothness, occlusion, height:', a[:, :, :3].mean((0, 1)).round(3))
    if layer in TONE:
        c = pixels(asset + '_diff'); light = c[:, :, :3] ** 2.2
        c[:, :, :3] = np.clip(light * (np.array(TONE[layer]) / light.mean((0, 1))), 0, 1) ** (1 / 2.2)
        i = bpy.data.images.new(layer + '_d', c.shape[1], c.shape[0])
        i.pixels.foreach_set(c.astype(np.float32).ravel()); i.file_format = 'JPEG'; i.filepath_raw = f'{out}/{layer}_d.jpg'; i.save(quality=92)
        shutil.copyfile(f'{src}/{asset}_nor_gl.jpg', f'{out}/{layer}_n.jpg')
