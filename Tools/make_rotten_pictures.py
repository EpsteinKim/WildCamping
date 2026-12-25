"""The inside of a rotten trunk and the moss on its back (Cover/rotten_heart_d.jpg, rotten_heart_n.jpg), 40 cm square. Left half: bleached fibres of the camp's split wood, and where the rot has eaten,
brown wood that has dried into cubes, cracked along and across. Right half: moss. It repeats from top to bottom only.
And the mulch below it (Cover/mulch_d.jpg, mulch_n.jpg), one metre square: Poly Haven's wood_chips (CC0) as a file, reddened as brown rot is.
uv run --no-project --with pillow --with numpy --with scipy python Tools/make_rotten_pictures.py [<wood_chips_diff_2k.jpg> <wood_chips_nor_gl_2k.jpg>]"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd

ART, N = 'Assets/Art/', 1024
rng = np.random.default_rng(3)
def linear(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def soft(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def noise(sy, sx):
    n = nd.gaussian_filter(rng.standard_normal((N, N)), (sy, sx), mode='wrap'); return (n - n.mean()) / n.std()

wood = np.asarray(Image.open(ART + 'Camp/split_d.jpg').convert('RGB').crop((610, 0, 1400, 2048)).resize((N // 4, N // 2), Image.LANCZOS), np.float32) / 255   # between its knots
wood = np.tile(np.concatenate([wood, np.roll(wood[:, ::-1], 211, 0)], 1), (2, 2, 1))   # moved along: as its own mirror image it was a face
wood = linear(wood); wood += (wood.mean(-1, keepdims=True) - wood) * .45   # it has lain for years: grey, no longer the yellow of split fir
tone = wood.mean(-1); fibre = tone / nd.gaussian_filter(tone, (40, 12), mode='wrap')

# Cubes, 2 by 3 cm: long cracks along the grain (upright), and between two of them others straight across, each strip at heights of its own. As cells round a grid they were the skin of a crocodile.
y, x = np.mgrid[:N, :N]; ax, ay = x + 5 * noise(70, 9) + 1.2 * noise(5, 3), y + 4 * noise(8, 45) + 1.2 * noise(3, 5)
crack, each = np.zeros((N, N)), np.ones((N, N)); left = -30
while left < N:
    right = left + rng.uniform(34, 78); cuts = np.cumsum(rng.uniform(45, 120, 14)); cuts = cuts[cuts < N - 40]; strip = (ax >= left) & (ax < right)
    gap = np.abs(((ay[..., None] - cuts) + N / 2) % N - N / 2); wide = rng.uniform(1.5, 5, len(cuts) + 1) * 1.3
    crack = np.maximum(crack, strip * (1 - soft(.4, 1, gap / wide[:-1])).max(-1)); crack = np.maximum(crack, 1 - soft(.4, 1, np.abs(ax - right) / wide[-1] / np.clip(1 + .5 * noise(60, 60), .3, 2)))
    each = np.where(strip, rng.uniform(.72, 1.25, len(cuts) + 1)[np.searchsorted(cuts, ay % N) % len(cuts)], each); left = right

rot = soft(-1.15, -.45, .75 * noise(60, 24) + .35 * noise(14, 5) + .12 * noise(3, 1.2))
pale = wood * (.95, 1.0, 1.02) * 1.15 * fibre[..., None] ** 1.6
red = np.array([.142, .094, .063])   # damp brown rot is cocoa; any redder, and the sun made a pumpkin of it
red = red * (each * fibre ** 1.2 * (1 + .12 * noise(2, 2) + .2 * noise(30, 30)))[..., None]
colour = pale + (red - pale) * rot[..., None]
colour *= (1 - .7 * crack * soft(.45, .9, rot))[..., None]
height = 3 * (fibre - 1) * 4 + rot * (each * 6 - 14 * crack - 5)

cushion = .55 * noise(16, 16) + .4 * noise(6, 6) + .35 * noise(2, 2) + .3 * noise(1, 1)
lit = soft(-1.5, 1.7, cushion)[..., None]
moss = np.array([.018, .024, .007]) * (1 - lit) + np.array([.135, .150, .050]) * lit
moss *= 1 + .18 * noise(40, 40)[..., None] * (1, .4, .3)
m = x >= N // 2
colour[m], height[m] = moss[m], (cushion * 4)[m]
n = np.stack([-nd.sobel(height, 1, mode='wrap') / 8, nd.sobel(height, 0, mode='wrap') / 8, np.ones_like(height)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
Image.fromarray((srgb(colour) * 255 + .5).astype(np.uint8)).save(ART + 'Cover/rotten_heart_d.jpg', quality=92)
Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8)).save(ART + 'Cover/rotten_heart_n.jpg', quality=94)
print('mean pale', (srgb(pale.mean((0, 1))) * 255).round(), 'red', (srgb(red.mean((0, 1))) * 255).round(), 'moss', (srgb(moss.mean((0, 1))) * 255).round(), 'rot share', rot.mean().round(2))
if len(sys.argv) > 2:
    chips = linear(np.asarray(Image.open(sys.argv[1]).convert('RGB').crop((500, 700, 500 + N, 700 + N)), np.float32) / 255); tone = chips.mean(-1, keepdims=True)
    chips = (tone + (chips - tone) * .6) * (1.02, .95, 1.15)   # damp cocoa, not the yellow of fresh chips
    Image.fromarray((srgb(chips) * 255 + .5).astype(np.uint8)).save(ART + 'Cover/mulch_d.jpg', quality=92); Image.open(sys.argv[2]).convert('RGB').crop((500, 700, 500 + N, 700 + N)).save(ART + 'Cover/mulch_n.jpg', quality=94)
    print('mulch', (srgb(chips.mean((0, 1))) * 255).round())
