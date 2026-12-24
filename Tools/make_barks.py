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
# A spruce sheds round scales, 1 to 4 cm wide where the picture is 60 cm (Forest.Skin), each lying over the next, its lower rim lifted a millimetre or two. No free scan shows them: Bark006 gives grain and colour, the scales are laid on it one by one, as they lie on photographs. A pine's plates pressed flat (pine_bark) kept their long furrows.
def scales(many, rng):
    """Height in pixels, and what each scale has of its own: tone and how lately the one above it fell (redder)."""
    high, own = np.full((N, N), -9., np.float32), np.zeros((N, N, 2), np.float32)
    for _ in range(many):
        r = rng.uniform(8, 17) if rng.uniform() < .6 else rng.uniform(17, 28); at = rng.uniform(0, N, 2); k = int(r * 1.5); y, x = np.mgrid[-k:k + 1, -k:k + 1] / r; x = x * rng.uniform(.95, 1.25); way = np.arctan2(y, x)
        rim = 1 + sum(rng.uniform(.02, .13) / q ** .6 * np.sin(q * way + rng.uniform(0, 6.3)) for q in range(2, 12)); far = np.hypot(x, y) / rim
        lies = rng.uniform(0, 3.6) + r * (.10 * -y + .06 * rng.uniform(-1, 1) * x) - 5 * np.clip(far - .82, 0, 1) - np.where(far < 1, 0, 99)
        rows, cols = (int(at[1]) + np.arange(-k, k + 1)) % N, (int(at[0]) + np.arange(-k, k + 1)) % N; was = high[np.ix_(rows, cols)]; on = lies > was
        high[np.ix_(rows, cols)] = np.where(on, lies, was); mine = own[np.ix_(rows, cols)]; mine[on] = rng.normal(0, 1), max(0, rng.normal(-1.1, .9)); own[np.ix_(rows, cols)] = mine
    return np.maximum(high, -1.5), own
p = f'{src}/Bark006/Bark006_2K-JPG_'
if os.path.exists(p + 'Color.jpg'):
    high, own = scales(3400, np.random.default_rng(5)); soft = lambda a, w: a - fine(a[..., None], w)[..., 0]; high = soft(high, .9)
    c = load(p + 'Color.jpg'); grain = fine(c.mean(-1, keepdims=True), 5); grain = np.clip(grain / grain.std(), -2, 2)
    under = np.max([np.roll(high, -d, 0) - .35 * d for d in range(1, 9)], 0) - high; deep = soft(high, 9) - high  # rows run upwards: the rim above throws its shade on what lies under it
    c = np.array((.277, .264, .249)) * (1 + .10 * own[..., :1] + .15 * grain) * (1 - .62 * np.clip(under / 3, 0, 1) - .30 * np.clip(deep / 1.6, 0, 1))[..., None] * (1 + own[..., 1:] * np.array((.05, -.06, -.13)))
    c = np.clip(c, .03, 1); c *= np.array((.277, .264, .249)) / c.mean((0, 1)); save('spruce_bark_d', c)  # as light as the far cards (make_fir_cards.py), which are painted from it
    g = fine(load(p + 'NormalGL.jpg')[..., :2], 4) * 1.1; dy, dx = ((np.roll(high, -1, a) - np.roll(high, 1, a)) / 2 for a in (0, 1)); n = np.dstack([np.clip(-np.stack([dx, dy], -1), -1.6, 1.6) + g, np.ones((N, N))]); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    save('spruce_bark_n', n * .5 + .5); print('SPRUCE', c.mean((0, 1)), c.mean(-1).std(), n[..., :2].std((0, 1)))
for name, scan, colour, grey in (('alder_bark', 'Bark004', (.88, .87, .80), .6),):
    if not os.path.isdir(f'{src}/{scan}'): continue
    p = f'{src}/{scan}/{scan}_2K-JPG_'; ao = load(p + 'AmbientOcclusion.jpg'); c = toned(load(p + 'Color.jpg'), colour, grey) * (.35 + .65 * ao); save(name + '_d', c.mean((0, 1)) + (c - c.mean((0, 1))) * .5 + lenticels()); save(name + '_n', load(p + 'NormalGL.jpg'))
print('BARKS DONE')
