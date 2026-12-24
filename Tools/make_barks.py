"""Barks for Tools/make_wood.py: blender --factory-startup -b -P Tools/make_barks.py -- <folder with the scan Bark006 of ambientCG> Assets/Art/Trees
The alder's comes from Tools/make_alder_sources.py."""
import bpy, sys, os
import numpy as np
src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
N = 1024
def load(f, linear=False):
    i = bpy.data.images.load(f); i.scale(N, N); a = np.empty(N * N * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(N, N, 4)[..., :3].copy()
def save(name, a):
    j = bpy.data.images.new(name, N, N); j.pixels.foreach_set(np.dstack([np.clip(a, 0, 1), np.ones((N, N))]).astype(np.float32).ravel()); j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{name}.jpg'; j.save(quality=92)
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
# Where branches were: a whorl every 30 cm or so, and Tools/make_wood.py sets broken stubs on them (across, up in shares of the picture; half the width of the hole in pixels). It reads this line.
EYES = ((.09, .21, 13), (.41, .16, 10), (.77, .26, 15), (.25, .67, 11), (.62, .73, 14))
def eyes(high, rng):
    """The bark swells round each and goes down into it; it leaves a dark hole, a paler lip, and creases that hang from both sides like a moustache."""
    dark, lip = np.zeros((N, N)), np.zeros((N, N)); y, x = np.mgrid[0:N, 0:N]; turn = lambda d: (d + N / 2) % N - N / 2
    for a, b, r in EYES:
        dx, dy = turn(x - a * N), turn(y - b * N); way = np.arctan2(dy, dx); rim = 1 + sum(rng.uniform(.03, .09) * np.sin(q * way + rng.uniform(0, 6.3)) for q in range(2, 7)); far = np.hypot(dx, dy * 1.15) / r / rim
        high = high * (1 - .75 * np.exp(-(far / 1.7) ** 4)) + 3.2 * np.exp(-((far - 1.55) / .42) ** 2) - 3.5 * np.clip(1.15 - far, 0, 1); dark = np.maximum(dark, np.clip((1.25 - far) / .35, 0, 1)); lip = np.maximum(lip, np.exp(-((far - 1.6) / .35) ** 2))
        hang = np.abs(dy + .6 * r + .55 * np.abs(dx) + .012 * dx * dx / r) / (1.6 + .05 * r); high = high - 1.5 * np.exp(-hang ** 2) * np.clip(1 - np.abs(dx) / (3.4 * r), 0, 1) * (np.abs(dx) > .8 * r)
    return high, dark[..., None], lip[..., None]
p = f'{src}/Bark006/Bark006_2K-JPG_'
if os.path.exists(p + 'Color.jpg'):
    high, own = scales(3400, np.random.default_rng(5)); soft = lambda a, w: a - fine(a[..., None], w)[..., 0]; high, dark, lip = eyes(high, np.random.default_rng(8)); high = soft(high, .9)
    c = load(p + 'Color.jpg'); grain = fine(c.mean(-1, keepdims=True), 5); grain = np.clip(grain / grain.std(), -2, 2)
    under = np.max([np.roll(high, -d, 0) - .35 * d for d in range(1, 9)], 0) - high; deep = soft(high, 9) - high  # rows run upwards: the rim above throws its shade on what lies under it
    c = np.array((.277, .264, .249)) * (1 + .10 * own[..., :1] + .15 * grain) * (1 - .62 * np.clip(under / 3, 0, 1) - .30 * np.clip(deep / 1.6, 0, 1))[..., None] * (1 + own[..., 1:] * np.array((.05, -.06, -.13)))
    c = c * (1 + .16 * lip) * (1 - .72 * dark * np.array((.92, 1, 1.05)))
    c = np.clip(c, .03, 1); c *= np.array((.277, .264, .249)) / c.mean((0, 1)); save('spruce_bark_d', c)  # as light as the far cards (make_fir_cards.py), which are painted from it
    g = fine(load(p + 'NormalGL.jpg')[..., :2], 4) * 1.1; dy, dx = ((np.roll(high, -1, a) - np.roll(high, 1, a)) / 2 for a in (0, 1)); n = np.dstack([np.clip(-np.stack([dx, dy], -1), -1.6, 1.6) + g, np.ones((N, N))]); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    save('spruce_bark_n', n * .5 + .5); print('SPRUCE', c.mean((0, 1)), c.mean(-1).std(), n[..., :2].std((0, 1)))
print('BARKS DONE')
