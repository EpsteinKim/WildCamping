"""Blender: the bowl's picture as carved birch (Assets/Art/Camp/bowl_d.jpg): pale, matt, a fine grain; the Poly Haven bowl (wooden_bowl_02) was an
orange varnished burl that read as orange glass. Keeps its grain (the lightness against its blur), drops its hue and most of its contrast.
blender --factory-startup -b -P Tools/make_birch_bowl.py -- <Poly Haven wooden_bowl_02 diffuse or the old bowl_d.jpg> Assets/Art/Camp/bowl_d.jpg"""
import bpy, sys, numpy as np
src, out = sys.argv[sys.argv.index('--') + 1:][:2]
im = bpy.data.images.load(src); w, h = im.size
px = np.array(im.pixels[:], np.float32).reshape(h, w, 4)
lum = px[..., :3] @ np.array([0.3, 0.59, 0.11], np.float32)
blur = bpy.data.images.new('b', w, h); blur.pixels.foreach_set(np.dstack([lum, lum, lum, np.ones_like(lum)]).ravel()); blur.scale(w // 32, h // 32); blur.scale(w, h)
soft = np.array(blur.pixels[:], np.float32).reshape(h, w, 4)[..., 0]
grain = np.clip(1 + (lum / np.maximum(soft, 0.02) - 1) * 0.25, 0.82, 1.15)
birch = np.array([0.80, 0.71, 0.56], np.float32)  # sRGB, a pale cream wood
px[..., :3] = np.clip(birch * grain[..., None], 0, 1)
o = bpy.data.images.new('o', w, h); o.pixels.foreach_set(px.ravel()); o.filepath_raw = out; o.file_format = 'JPEG'; o.save()
print('BIRCH', w, h)
