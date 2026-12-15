"""Blender: one mask per ground layer from Poly Haven's arm and displacement maps. Red smoothness, green occlusion, blue height.
blender --factory-startup -b -P Tools/make_ground_masks.py -- <folder with <asset>_arm.jpg and <asset>_disp.jpg> Assets/Art/Ground"""
import bpy, sys, os
import numpy as np

src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
LAYERS = dict(grass='rocky_terrain_02', forest='forest_leaves_03', rock='rock_boulder_dry', cliff='lichen_rock', pebble='ganges_river_pebbles', snow='snow_02')

def pixels(name):
    i = bpy.data.images.load(f'{src}/{name}.jpg')
    i.colorspace_settings.name = 'Non-Color'
    a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a)
    return a.reshape(i.size[1], i.size[0], 4)

for layer, asset in LAYERS.items():
    arm, height = pixels(asset + '_arm'), pixels(asset + '_disp')[:, :, 0]
    low, high = np.percentile(height, (0.5, 99.5))
    a = np.ones_like(arm)
    a[:, :, 0] = 1 - arm[:, :, 1]
    a[:, :, 1] = arm[:, :, 0]
    a[:, :, 2] = np.clip((height - low) / (high - low), 0, 1)
    i = bpy.data.images.new(layer, a.shape[1], a.shape[0]); i.colorspace_settings.name = 'Non-Color'
    i.pixels.foreach_set(a.ravel()); i.file_format = 'JPEG'; i.filepath_raw = f'{out}/{layer}_m.jpg'; i.save(quality=92)
    print(layer, 'mean smoothness, occlusion, height:', a[:, :, :3].mean((0, 1)).round(3))
