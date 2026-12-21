"""Blender: the cut face of a trout steak for the stew (steak.fbx from make_camplife.py; its caps map the UV circle round the middle onto the oval).
The flesh of a fish lies in four bundles round the backbone, two over it and two under it, each a nest of cone-shaped flakes that are cut across as rings
round its own middle; thin white lines part them, a dark red strip runs at each side along the middle line, and the skin is a thin rim. steak_white_d.jpg is the same cut of a white-fleshed fish; Pot.Tint puts it on for those.
blender --factory-startup -b -P Tools/make_steak.py -- Assets/Art/Camp"""
import bpy, sys, os
import numpy as np

out = os.path.abspath(sys.argv[sys.argv.index('--') + 1:][0])
N = 512
y, x = np.mgrid[0:N, 0:N] / N * 2 - 1  # x across the fish (narrow), y from belly (-1) to back (+1)
r = np.hypot(x, y)
rng = np.random.default_rng(3)
def smooth_noise(scale, seed):
    g = np.random.default_rng(seed).random((scale + 2, scale + 2))
    u = (x + 1) / 2 * scale; v = (y + 1) / 2 * scale
    i, j = u.astype(int), v.astype(int); fu, fv = u - i, v - j
    fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)
    return (g[j, i] * (1 - fu) + g[j, i + 1] * fu) * (1 - fv) + (g[j + 1, i] * (1 - fu) + g[j + 1, i + 1] * fu) * fv
wob = smooth_noise(6, 1) - 0.5
spine = 0.08  # the backbone sits a little over the middle
side = np.sign(x + 1e-6)
# The middle of each bundle: over the backbone higher and nearer the middle line, under it lower and wider.
cx = np.where(y > spine, 0.42, 0.40) * side
cy = np.where(y > spine, 0.52, -0.38)
d = np.hypot((x - cx) / 1.0, (y - cy) / 1.25) + 0.05 * wob
rings = np.abs(np.sin(d * 52 + 5 * wob + 2.5 * np.sqrt(np.maximum(d, 0))))
flake_line = rings ** 40  # the thin white partings
def paint(name, flesh, red):
    meat = np.dstack([np.full(x.shape, c, np.float32) for c in flesh])
    meat *= (0.9 + 0.12 * (smooth_noise(40, 2) - 0.5) + 0.06 * np.cos(d * 52))[..., None]
    white = np.array([0.95, 0.86, 0.80])
    meat = meat * (1 - 0.45 * flake_line[..., None]) + white * 0.45 * flake_line[..., None]
    # The partings between the bundles: one up and down through the backbone, one across at its height.
    for part in (np.exp(-(x / 0.025) ** 2), np.exp(-((y - spine) / 0.03) ** 2) * (np.abs(x) > 0.12)):
        meat = meat * (1 - 0.7 * part[..., None]) + white * 0.7 * part[..., None]
    # Dark red muscle along the middle line at each side, under the skin.
    dark = np.exp(-((y - spine) / 0.12) ** 2) * np.clip((np.abs(x) - 0.45) / 0.25, 0, 1)
    meat = meat * (1 - 0.75 * dark[..., None]) + np.array(red) * 0.75 * dark[..., None]
    # The backbone: a pale disc with a ring, the cord over it.
    bone = np.hypot(x / 0.75, y - spine)
    meat = np.where((bone < 0.11)[..., None], np.array([0.9, 0.86, 0.76]) * (0.85 + 0.15 * np.cos(bone * 60))[..., None], meat)
    cord = np.hypot(x, y - spine - 0.15) < 0.035
    meat[cord] = (0.55, 0.4, 0.35)
    # The skin, dark over the back and silver under the belly.
    skin = np.clip((r - 0.93) / 0.03, 0, 1)[..., None]
    meat = meat * (1 - skin) + np.where(y[..., None] > 0.1, np.array([0.30, 0.30, 0.22]), np.array([0.70, 0.68, 0.62])) * skin
    img = np.dstack([np.clip(meat, 0, 1), np.ones(x.shape)]).astype(np.float32)
    j = bpy.data.images.new(name, N, N, alpha=True); j.pixels.foreach_set(img.ravel())
    j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92)
    print('STEAK', f'{out}/{name}')

paint('steak_d.jpg', (0.88, 0.64, 0.52), (0.45, 0.2, 0.16))
paint('steak_white_d.jpg', (0.92, 0.89, 0.83), (0.62, 0.46, 0.40))
