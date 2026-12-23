"""Barks for Tools/make_wood.py: blender --factory-startup -b -P Tools/make_barks.py -- <folder with the ambientCG scans> Assets/Art/Trees
Scans made a little darker or greyer."""
import bpy, sys, os
import numpy as np
src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
N = 1024
def load(f, linear=False):
    i = bpy.data.images.load(f); i.scale(N, N); a = np.empty(N * N * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(N, N, 4)[..., :3].copy()
def save(name, a):
    j = bpy.data.images.new(name, N, N); j.pixels.foreach_set(np.dstack([np.clip(a, 0, 1), np.ones((N, N))]).astype(np.float32).ravel()); j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{name}.jpg'; j.save(quality=92)
def toned(a, colour, grey):
    a = a * (1 - grey) + a.mean(-1, keepdims=True) * grey; return a * np.array(colour)
for name, scan, colour, grey in (('spruce_bark', 'Bark014', (.70, .68, .66), .62), ('alder_bark', 'Bark004', (.62, .64, .60), .35)):
    p = f'{src}/{scan}/{scan}_2K-JPG_'; ao = load(p + 'AmbientOcclusion.jpg'); c = toned(load(p + 'Color.jpg'), colour, grey) * (.35 + .65 * ao); save(name + '_d', c.mean((0, 1)) + (c - c.mean((0, 1))) * (1.7 if name == 'spruce_bark' else 1)); save(name + '_n', load(p + 'NormalGL.jpg'))
print('BARKS DONE')
