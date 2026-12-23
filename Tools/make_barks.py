"""Barks for Tools/make_wood.py: blender --factory-startup -b -P Tools/make_barks.py -- <folder with the scans: pine_bark of Poly Haven, Bark004 of ambientCG; a missing one is left as it is> Assets/Art/Trees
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
def lenticels():
    """The pale corky dashes across the smooth bark of a young alder, 1 to 3 cm wide on a stem some 40 cm round."""
    rng = np.random.default_rng(3); a = np.zeros((N, N, 1), np.float32); y, x = np.mgrid[-8:9, -40:41]
    for _ in range(330):
        w, t = rng.uniform(10, 34), rng.uniform(2, 4.5); dash = np.exp(-((x / w) ** 2 + (y / t) ** 2) * 2) * rng.uniform(.06, .18); r, c = rng.integers(0, N, 2)
        a[np.ix_((r + np.arange(-8, 9)) % N, (c + np.arange(-40, 41)) % N, [0])] += dash[..., None]
    return a
# An old spruce sheds round scales: a scan of pine bark, its orange and its white drops of resin taken out.
p = f'{src}/pine_bark/pine_bark_'
if os.path.exists(p + 'Diffuse.jpg'):
    c = load(p + 'Diffuse.jpg'); deep = load(p + 'Displacement.jpg')[..., :1]; g = c.mean(-1, keepdims=True); c = np.minimum(c * .28 + g * .72, .44) * np.array((.99, .95, .92)); c *= .5 + .62 * np.clip((deep - np.percentile(deep, 3)) / np.ptp(np.percentile(deep, (3, 97))), 0, 1); save('spruce_bark_d', c); save('spruce_bark_n', load(p + 'nor_gl.jpg')); print('SPRUCE', c.mean((0, 1)))
for name, scan, colour, grey in (('alder_bark', 'Bark004', (.88, .87, .80), .6),):
    if not os.path.isdir(f'{src}/{scan}'): continue
    p = f'{src}/{scan}/{scan}_2K-JPG_'; ao = load(p + 'AmbientOcclusion.jpg'); c = toned(load(p + 'Color.jpg'), colour, grey) * (.35 + .65 * ao); save(name + '_d', c.mean((0, 1)) + (c - c.mean((0, 1))) * .5 + lenticels()); save(name + '_n', load(p + 'NormalGL.jpg'))
print('BARKS DONE')
