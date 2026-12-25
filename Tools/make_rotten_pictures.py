"""The inside of a rotten trunk and the moss on its back (Cover/rotten_heart_d.jpg, rotten_heart_n.jpg), 40 cm square. Left half: bleached fibres of the camp's split wood, and where the rot has eaten,
red-brown wood that has dried into cubes. Right half: moss. It repeats from top to bottom only.
uv run --no-project --with pillow --with numpy --with scipy python Tools/make_rotten_pictures.py"""
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree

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

# Cubes: cells on a loose grid, longer along the grain (upright), parted by cracks.
rows, cols = 24, 30
at = np.stack(np.meshgrid(np.arange(rows), np.arange(cols), indexing='ij'), -1).reshape(-1, 2) + .5 + rng.uniform(-.33, .33, (rows * cols, 2))
at += np.stack([.35 * np.sin(at[:, 1] * 2.1), 0 * at[:, 0]], -1)
tag = np.arange(len(at)); every = np.concatenate([at + (dy, dx) for dy in (-rows, 0, rows) for dx in (-cols, 0, cols)]); own = np.tile(tag, 9)
y, x = np.mgrid[:N, :N]; p = np.stack([(y + 5 * noise(9, 9)) / N * rows, (x + 5 * noise(9, 9)) / N * cols], -1)
d, k = cKDTree(every).query(p.reshape(-1, 2), k=2, p=6)
crack = 1 - soft(.02, .13, (d[:, 1] - d[:, 0]).reshape(N, N)); each = rng.uniform(.72, 1.25, len(at))[own[k[:, 0]]].reshape(N, N)

rot = soft(-.35, .55, .75 * noise(60, 24) + .35 * noise(14, 5) + .12 * noise(3, 1.2))
pale = wood * (.95, 1.0, 1.02) * 1.15 * fibre[..., None] ** 1.6
red = np.array([.118, .072, .046])   # damp brown rot is cocoa; any redder, and the sun made a pumpkin of it
red = red * (each * fibre ** 1.2 * (1 + .12 * noise(2, 2) + .2 * noise(30, 30)))[..., None]
colour = pale + (red - pale) * rot[..., None]
colour *= (1 - .82 * crack * soft(.45, .9, rot))[..., None]
height = 3 * (fibre - 1) * 4 + rot * (each * 5 - 9 * crack - 5)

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
