"""Barks for Tools/make_wood.py: blender --factory-startup -b -P Tools/make_barks.py -- <folder with the ambientCG scans> Assets/Art/Trees
Spruce and alder are scans made a little darker or greyer; the birch's white bark with its dark lines is drawn here."""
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
rng = np.random.default_rng(4)
def cloud(nx, ny, seed):
    g = np.random.default_rng(seed).random((ny, nx)); y, x = np.meshgrid(np.arange(N) * ny / N, np.arange(N) * nx / N, indexing='ij'); i, j = y.astype(int), x.astype(int); f, e = y - i, x - j; f, e = f * f * (3 - 2 * f), e * e * (3 - 2 * e); at = lambda a, b: g[(i + a) % ny, (j + b) % nx]
    return (at(0, 0) * (1 - e) + at(0, 1) * e) * (1 - f) + (at(1, 0) * (1 - e) + at(1, 1) * e) * f
tone = cloud(5, 9, 1) * .5 + cloud(14, 40, 2) * .3 + cloud(30, 160, 3) * .2
c = np.array([.74, .72, .67]) * (.78 + .36 * tone)[..., None]; c = c * (1 - .16 * np.clip((cloud(4, 6, 5) - .5) * 3, 0, 1))[..., None] * np.array([1, .97, .92])
h = tone * .4
yy, xx = np.mgrid[0:N, 0:N]
def mark(cx, cy, w, t, deep, colour):  # a lens-shaped line round the stem
    dx = np.abs((xx - cx + N / 2) % N - N / 2) / w; dy = np.abs((yy - cy + N / 2) % N - N / 2 + (cloud(9, 3, 11) - .5) * t) / (t * np.sqrt(np.clip(1 - dx * dx, 0, 1)) + 1e-3); m = np.clip((1.15 - dy) * 2.5, 0, 1) * (dx < 1) * deep; return m
for _ in range(150):
    m = mark(rng.uniform(0, N), rng.uniform(0, N), rng.uniform(12, 90) * (1 if rng.random() < .8 else 2), rng.uniform(1.5, 4.5), rng.uniform(.4, .9), 0); c = c * (1 - m[..., None]) + np.array([.17, .14, .12]) * m[..., None]; h -= m * .5
for _ in range(9):  # where branches fell: black triangles with rough bark in them
    cx, cy, w = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(40, 85); dx = np.abs((xx - cx + N / 2) % N - N / 2) / w; dy = ((yy - cy + N / 2) % N - N / 2) / (w * .75); m = np.clip((1 - dx - np.where(dy > 0, dy * .9, -dy * 2.6) + (cloud(60, 60, 7) - .5) * .7) * 4, 0, 1); c = c * (1 - m[..., None]) + np.array([.07, .065, .06]) * (.6 + cloud(90, 90, 8))[..., None] * m[..., None]; h -= m * (.3 + cloud(90, 90, 9))
gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 2, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 2; n = np.dstack([-gx, -gy, np.ones((N, N))]); n /= np.linalg.norm(n, axis=-1, keepdims=True)
save('birch_bark_d', c); save('birch_bark_n', n * .5 + .5); print('BARKS DONE')
