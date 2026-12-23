"""Writes Assets/Art/Stream/fall.png, the picture of torn falling water that Fall.shader reads, from a photograph of real water before black rock. It repeats, is 1.5 m wide and 3 m high, up is up.

Tools/blender.sh --factory-startup -b -P Tools/make_fall_texture.py -- <photograph> [out.png]   (Blender only for numpy and to read the photograph)
The photograph (CC0, not in the repo, CREDITS.md): https://commons.wikimedia.org/wiki/File:Diosaz_16072015_10.jpg

Red, green: slope. Blue: the share of the picture that holds less water, so a threshold leaves exactly that much of it. Alpha: drops."""
import bpy, os, struct, sys, zlib
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
image = bpy.data.images.load(os.path.abspath(args[0])); image.colorspace_settings.name = 'Non-Color'
w, h = image.size
assert (w, h) == (4928, 3264), 'another photograph: choose LEFT, TOP and SIZE anew'
pixels = np.empty(w * h * 4, np.float32); image.pixels.foreach_get(pixels)
grey = pixels.reshape(h, w, 4)[::-1, :, :3] @ np.float32([.3, .5, .2]) # row 0 on top
LEFT, TOP, SIZE, OVER, LEAN, N = 1750, 10, 2060, 420, .35, 1024 # nothing but water and the dark behind it; OVER: what is laid over itself to make it repeat; LEAN: there it falls to the left
a = np.stack([grey[TOP + y, LEFT - int(y * LEAN):][:SIZE] for y in range(SIZE)]).astype(float)

def blur(a, s, wrap=False):
    r = int(s * 3) + 1; k = np.exp(-.5 * (np.arange(-r, r + 1) / s) ** 2); k /= k.sum()
    for axis in (0, 1):
        pad = [(0, 0), (0, 0)]; pad[axis] = (r, r); b = np.pad(a, pad, mode='wrap' if wrap else 'reflect')
        a = np.apply_along_axis(lambda row: np.convolve(row, k, 'valid'), axis, b)
    return a

# The light on it differs from one side to the other, its thick and thin places are its own: only half of the widest differences go.
wide = blur(a, 150); a = a / (wide * .75 + wide.mean() * .25)

def repeat(a):
    """The last OVER columns are laid over the first along the line where the two differ least."""
    n = a.shape[1] - OVER; first, last = a[:, :OVER], a[:, n:]
    cost = blur((first - last) ** 2, 2); sum_ = cost.copy()
    for y in range(1, len(sum_)):
        up = sum_[y - 1]; sum_[y] += np.minimum(up, np.minimum(np.r_[np.inf, up[:-1]], np.r_[up[1:], np.inf]))
    cut = np.empty(len(sum_), int); cut[-1] = sum_[-1, 40:-40].argmin() + 40
    for y in range(len(sum_) - 2, -1, -1):
        lo = max(40, cut[y + 1] - 1); cut[y] = lo + sum_[y, lo:min(OVER - 40, cut[y + 1] + 2)].argmin()
    t = np.clip((np.arange(OVER)[None] - cut[:, None]) / 10 + .5, 0, 1) # 0: still the end of the picture before
    return np.c_[last * (1 - t) + first * t, a[:, OVER:n]]
a = repeat(repeat(a).T).T

# To N pixels a side.
n = len(a); a = blur(a, .5 * n / N, True); at = (np.arange(N) + .5) * n / N - .5; i = np.floor(at).astype(int); f = at - i
a = a[i % n] * (1 - f)[:, None] + a[(i + 1) % n] * f[:, None]; a = a[:, i % n] * (1 - f) + a[:, (i + 1) % n] * f

def rank(a): o = np.empty(a.size); o[a.argsort(axis=None)] = np.linspace(0, 1, a.size); return o.reshape(a.shape)
# Where threads and drops glitter there is water; between them it is clear, not absent.
water = rank(.62 * np.sqrt(np.clip(a, 0, None)) + .38 * np.sqrt(np.clip(blur(a, 5, True), 0, None)))
soft = blur(np.clip(a, 0, 2.2), 1.3, True)
sx, sy = np.roll(soft, -2, 1) - np.roll(soft, 2, 1), np.roll(soft, 2, 0) - np.roll(soft, -2, 0) # green: up
size = .24 / np.hypot(sx, sy).std() / 1.4 # as steep all over as the shader was tuned for
speck = np.clip(blur(a, .7, True) - blur(a, 5, True), 0, None); drops = np.clip(speck / np.percentile(speck, 99.2), 0, 1) ** .7
out = np.stack([np.clip(.5 + sx * size, 0, 1), np.clip(.5 + sy * size, 0, 1), water, drops], -1)
print('FALL slope', out[..., 0].std(), out[..., 1].std(), 'drops', drops.mean(), 'seam', abs(water[:, 0] - water[:, -1]).mean(), 'beside', abs(water[:, 1] - water[:, 0]).mean())

def chunk(kind, data): return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
path = args[1] if len(args) > 1 else os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets/Art/Stream/fall.png')
open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', N, N, 8, 6, 0, 0, 0))
    + chunk(b'IDAT', zlib.compress(b''.join(b'\0' + r.tobytes() for r in (out * 255 + .5).astype(np.uint8)), 9)) + chunk(b'IEND', b''))
print('WROTE', path)
