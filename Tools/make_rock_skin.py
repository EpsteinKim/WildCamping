"""Blender: the colour of the scanned stones (rock_moss_set_01, _02, Poly Haven, CC0) as dry granite of one valley.
Tools/blender.sh --factory-startup -b -P Tools/make_rock_skin.py -- <folder with rock_moss_set_0N_diff_2k.jpg> Assets/Art/Cover
As scanned they reflect 5 % (a wet forest floor), brown to orange in one set and grey in the other: against the sun black lumps, beside each other brick and slate. Dry granite reflects 25 to 35 %.
Every rock lies in its own ninth of the sheet: each gets the same middle brightness and a third of its own hue. Moss, lichen, damp and dirt are the shader's (Boulder.hlsl), by where the stone lies.
Also boulder_grain.jpg from rock_08 (Poly Haven, CC0, 1.5 m of weathered boulder): red and green the slope as in its normal map, blue how bright, a half being the middle."""
import bpy, sys, os
import numpy as np
src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
MIDDLE, STONE = .25, np.array([1.05, 1, .92])
def linear(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def shown(c): return np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 0, 1) ** (1 / 2.4) - .055)
for name in ('rock_moss_set_01', 'rock_moss_set_02'):
    i = bpy.data.images.load(f'{src}/{name}_diff_2k.jpg'); w, h = i.size
    a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); a = a.reshape(h, w, 4)
    c = linear(a[..., :3]); grey = c @ np.array([.3, .59, .11])
    for y in range(3):
        for x in range(3):
            part = np.s_[h * y // 3:h * (y + 1) // 3, w * x // 3:w * (x + 1) // 3]
            g, k = grey[part], c[part]
            lit = g > .004
            if lit.mean() < .2: k[:] = MIDDLE * STONE; continue # an empty ninth would darken the small pictures of its neighbours
            mid = np.median(g[lit]); hue = k / np.maximum(g, .004)[..., None]
            hue = 1 + (hue / np.median(hue[lit], 0) - 1) * .5 # what is left of moss and rust
            k[:] = MIDDLE * np.clip(np.maximum(g, .004) / mid, .22, 2.6)[..., None] ** .8 * hue * STONE
            print('SKIN', name, x, y, 'was', round(float(mid), 3), 'is', round(float(np.median(k @ np.array([.3, .59, .11]))), 3))
    a[..., :3] = shown(c); a[..., 3] = 1
    j = bpy.data.images.new('out', w, h); j.pixels.foreach_set(a.astype(np.float32).ravel()); j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{name}_d.jpg'; j.save(quality=92)
def picture(name):
    i = bpy.data.images.load(f'{src}/{name}'); a = np.empty(i.size[0] * i.size[1] * 4, np.float32); i.pixels.foreach_get(a); a = a.reshape(i.size[1], i.size[0], 4)[..., :3]
    return a.reshape(1024, 2, 1024, 2, 3).mean((1, 3))
g = linear(picture('rock_08_diff_2k.jpg')) @ np.array([.3, .59, .11])
far = np.fft.fftfreq(1024) * 1024; far = far[:, None] ** 2 + far[None] ** 2
broad = np.fft.ifft2(np.fft.fft2(g) * np.exp(-far / (2 * 5 ** 2))).real # what is wider than some 15 cm would show as the same blot on every stone
g = g / broad ** .7; g = np.clip(.5 * g / np.median(g), 0, 1)
n = picture('rock_08_nor_gl_2k.jpg'); a = np.ones((1024, 1024, 4), np.float32); a[..., :2] = n[..., :2]; a[..., 2] = g
j = bpy.data.images.new('grain', 1024, 1024); j.colorspace_settings.name = 'Non-Color'; j.pixels.foreach_set(a.ravel()); j.file_format = 'JPEG'; j.filepath_raw = f'{out}/boulder_grain.jpg'; j.save(quality=95)
print('SKIN GRAIN', round(float(g.std()), 3), 'slope', round(float(n[..., :2].std()), 3))
print('SKIN DONE')
