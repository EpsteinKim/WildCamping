"""Blender: the pattern of fried fish skin, taken from a photograph (Spargel_Zander_Kartoffeln.JPG, Benreis, Wikimedia Commons, CC BY 3.0: a pan-fried
zander fillet, skin up), so that cooked skin is not leather from noise. 4.5 by 8.5 cm of its crisp skin, laid along u as a fillet's length runs, 512 x 256,
not tiled (tiled, a grid showed): a fillet's skin spans it once. No colour of its own: R the fine relief (its lightness against a blur: the little
bubbles), G where it browned deeper (patches of a few millimetres and the dark bars), B where it shines with fat. Heat.hlsl reads it as _Crisp.
blender --factory-startup -b -P Tools/make_crisp_skin.py -- <the photograph, full size> Assets/Art/Camp/crisp_skin.png"""
import bpy, sys, numpy as np
src, out = sys.argv[sys.argv.index('--') + 1:][:2]
im = bpy.data.images.load(src); W, H = im.size
px = np.array(im.pixels[:], np.float32).reshape(H, W, 4)
x0, x1, y0, y1 = 2652, 3239, 2000, 3100  # in the photograph, rows from the top: the skin of the lower fillet, beside the lemon
patch = px[H - y1:H - y0, x0:x1, :3].copy()

def blur(a, k):
    h, w = a.shape[:2]
    t = bpy.data.images.new('t', w, h, float_buffer=True)
    t.pixels.foreach_set(np.dstack([a, a, a, np.ones_like(a)]).ravel()); t.scale(max(w // k, 1), max(h // k, 1)); t.scale(w, h)
    o = np.array(t.pixels[:], np.float32).reshape(h, w, 4)[..., 0]; bpy.data.images.remove(t); return o

lum = patch @ np.array([0.3, 0.59, 0.11], np.float32)
relief = np.clip(0.5 + (lum / np.maximum(blur(lum, 25), 0.02) - 1) * 2.2, 0, 1)
brown = patch[..., 0] - patch[..., 2]  # orange-brown where it browned deeper, and the bars
brown = blur(brown, 3) - 0.6 * blur(brown, 30); brown = np.clip((brown - brown.mean()) / (brown.std() * 3) + 0.5, 0, 1)
shine = np.clip((lum - np.percentile(lum, 85)) / (np.percentile(lum, 99) - np.percentile(lum, 85)), 0, 1)
pattern = np.dstack([relief, brown, shine])
# Its length along u: the photograph's rows (up the fillet) become the picture's columns.
pattern = pattern.transpose(1, 0, 2)[::-1].copy()
h, w = pattern.shape[:2]
t = bpy.data.images.new('crisp', w, h, float_buffer=True, is_data=True)
t.pixels.foreach_set(np.dstack([pattern, np.ones((h, w, 1))]).astype(np.float32).ravel()); t.scale(512, 256)
o = bpy.data.images.new('crisp_out', 512, 256, is_data=True); o.pixels.foreach_set(np.array(t.pixels[:], np.float32))
o.filepath_raw = out; o.file_format = 'PNG'; o.save()
print('CRISP', out, w, h, float(relief.mean()), float(brown.mean()), float(shine.mean()))
