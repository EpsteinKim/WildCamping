"""Gravel of the brook, stone by stone: Assets/Art/Stream/gravel.png from the ground's pebble_m.jpg.
Red: how far out into the meadow a stone stays (the same all over one stone, a little less at its rim), green: sky that reaches it, blue: height (both as in pebble_m).
uv run --no-project --with pillow --with numpy --with scipy --with scikit-image python Tools/make_gravel.py"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from skimage.feature import peak_local_max
from skimage.measure import regionprops
from skimage.segmentation import watershed

n, pad = 1024, 128
m = np.asarray(Image.open("Assets/Art/Ground/pebble_m.jpg").convert("RGB").resize((n, n), Image.LANCZOS)).astype(float) / 255
wrap = lambda a: np.pad(a, pad, mode="wrap")
sky, high = wrap(m[..., 1]), wrap(m[..., 2])
# A stone's rim is where the sky is shut out and the height falls off.
steep = ndi.gaussian_gradient_magnitude(high, 1.2)
local = high - ndi.gaussian_filter(high, 14)
body = (steep < 0.022) & (sky > 0.45)
deep = ndi.distance_transform_edt(ndi.binary_opening(body, iterations=1))
smooth = ndi.gaussian_filter(deep, 1.5)
tops = peak_local_max(smooth, min_distance=5, threshold_abs=2.2, exclude_border=False)
seeds = np.zeros(high.shape, int)
seeds[tuple(tops.T)] = np.arange(1, len(tops) + 1)
stones = watershed(steep * 12 - smooth * 0.05 - sky * 0.3, seeds, mask=ndi.binary_dilation(body, iterations=2) & (sky > 0.35))
ids = np.arange(1, stones.max() + 1)
size = np.sqrt(ndi.sum(np.ones_like(high), stones, ids) * 4 / np.pi)  # pixels across, 4 to a centimetre
lift = ndi.mean(local, stones, ids)
# The same stone at both ends of the tile has one number: by the place of its middle within the tile.
mid = np.round((np.array(ndi.center_of_mass(np.ones_like(high), stones, ids)) - pad) % n / 3).astype(int)
luck = np.array([np.random.default_rng([7, a % 341, b % 341]).random() for a, b in mid])
# Grit that ran together is no stone: its outline is all bays.
whole = np.clip((np.array([r.solidity for r in regionprops(stones)]) - 0.86) / 0.07, 0, 1)
stay = (0.25 + 0.75 * whole) * np.clip(0.12 + 0.5 * np.clip((size - 10) / 50, 0, 1) + 0.5 * luck * np.clip((size - 6) / 14, 0, 1) + np.clip(lift, -0.1, 0.1), 0, 1)
red = np.concatenate([[0.0], stay])[stones]
edge = ndi.maximum_filter(stones, 3) != ndi.minimum_filter(stones, 3)
red = np.where(stones > 0, red - 0.1 * (1 - np.clip(ndi.distance_transform_edt(~edge) / 5, 0, 1)), 0)
cut = lambda a: a[pad:-pad, pad:-pad]
out = np.stack([cut(np.clip(red, 0, 1)), m[..., 1], m[..., 2]], -1)
Image.fromarray((out * 255 + 0.5).astype("uint8")).save(sys.argv[1] if len(sys.argv) > 1 else "Assets/Art/Stream/gravel.png")
print(len(ids), "stones, across in cm:", np.percentile(size / 4, [10, 50, 90, 100]).round(1), "covered", (cut(stones) > 0).mean().round(2))
