"""Barks for Tools/make_wood.py: blender --factory-startup -b -P Tools/make_barks.py -- <folder with the scans Bark006 and Bark004 of ambientCG; a missing one is left as it is> Assets/Art/Trees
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
def fine(a, wide):
    """What is smaller than `wide` pixels; the picture goes on past its edges."""
    y, x = np.meshgrid(np.fft.fftfreq(N), np.fft.fftfreq(N), indexing='ij'); return a - np.fft.ifft2(np.fft.fft2(a, axes=(0, 1)) * np.exp(-2 * (np.pi * wide) ** 2 * (x * x + y * y))[..., None], axes=(0, 1)).real
# A spruce sheds small round scales, 1.5 to 2 cm wide where the picture is 60 cm (Forest.Skin). Its orange wounds are taken out, and the swell of the scan, which would dent the trunk.
p = f'{src}/Bark006/Bark006_2K-JPG_'
if os.path.exists(p + 'Color.jpg'):
    c = load(p + 'Color.jpg'); wound = np.clip((c[..., :1] - c[..., 2:] - .12) * 5, 0, 1); g = c.mean(-1, keepdims=True); c = c * .25 + g * .75; c *= 1 - .22 * wound
    gap = load(p + 'AmbientOcclusion.jpg')[..., :1]; tone = c - c.mean((0, 1)) - .6 * (g - fine(g, 60) - g.mean())
    c = (1 + 2.1 * np.clip(tone, -.16, .13)) * (.2 + .8 * gap); c *= np.array((.277, .264, .249)) / c.mean((0, 1)); save('spruce_bark_d', c) # as light as the far cards (make_fir_cards.py), which are painted from it
    n = load(p + 'NormalGL.jpg'); s = fine(n[..., :2], 9); n[..., :2] = .5 + s * np.clip((np.abs(s).max(-1, keepdims=True) - .06) / .14, .15, 1)  # a scale is a flat plate with an edge: what swells is pressed flat, the steps stay
    save('spruce_bark_n', n); print('SPRUCE', c.mean((0, 1)), c.mean(-1).std(), (n[..., :2] - .5).std((0, 1)))
for name, scan, colour, grey in (('alder_bark', 'Bark004', (.88, .87, .80), .6),):
    if not os.path.isdir(f'{src}/{scan}'): continue
    p = f'{src}/{scan}/{scan}_2K-JPG_'; ao = load(p + 'AmbientOcclusion.jpg'); c = toned(load(p + 'Color.jpg'), colour, grey) * (.35 + .65 * ao); save(name + '_d', c.mean((0, 1)) + (c - c.mean((0, 1))) * .5 + lenticels()); save(name + '_n', load(p + 'NormalGL.jpg'))
print('BARKS DONE')
