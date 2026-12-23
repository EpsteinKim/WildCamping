"""Blender: how far the scanned faces of the north wall stand out, as a picture the fall's rock is shaped by (StreamBuilder.Relief). The editor reads it when the world is built; the game never loads it.
Tools/blender.sh --factory-startup -b -P Tools/make_fall_relief.py -- Assets/Art/Climb/Wall Assets/Art/Climb/fall_relief.png p05 p02 p10
Three faces side by side, STEP metres a pixel, faded into each other, the whole tiling sideways; grey 0.5 is the middle, black to white DEEP metres."""
import bpy, sys, os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
src, out, *names = sys.argv[sys.argv.index('--') + 1:]
STEP, WIDE, HIGH, FADE, DEEP = .1, 136, 150, 28, 4.0
faces = []
for name in names:
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.abspath(f'{src}/{name}.fbx'))
    o = next(o for o in bpy.context.scene.objects if o.type == 'MESH' and o.name.endswith('LOD1'))
    o.data.transform(o.matrix_world); v = np.array([x.co for x in o.data.vertices]); n = sum((p.normal * p.area for p in o.data.polygons), Vector())
    tree = BVHTree.FromPolygons([x.co for x in o.data.vertices], [p.vertices for p in o.data.polygons])
    side = -1 if n.y < 0 else 1; mid = (v.max(0) + v.min(0)) / 2
    d = np.full((HIGH, WIDE), np.nan)
    for j in range(HIGH):
        for i in range(WIDE):
            hit = tree.ray_cast(Vector((mid[0] + (i - WIDE / 2) * STEP, side * 60, mid[2] + (j - HIGH / 2) * STEP)), Vector((0, -side, 0)))[0]
            if hit: d[j, i] = hit.y * side
    print('RELIEF', name, 'size', (v.max(0) - v.min(0)).round(1), 'facing', tuple(round(x, 2) for x in n.normalized()), 'missed', round(float(np.isnan(d).mean()), 3))
    while np.isnan(d).any(): # the scan's own edge: take the nearest that was hit
        p = np.pad(d, 1, mode='edge'); near = np.stack([p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]]); d = np.where(np.isnan(d), np.nanmean(np.where(np.isnan(near).all(0), 0, near), 0) if np.isnan(d).all() else np.where(np.isnan(near).all(0), np.nan, np.nansum(near, 0) / np.maximum(1, (~np.isnan(near)).sum(0))), d)
    # Its lean and its broad hollows belong to the place it was scanned at.
    y, x = np.mgrid[0:HIGH, 0:WIDE]; a = np.stack([np.ones(d.size), x.ravel(), y.ravel(), x.ravel() ** 2, y.ravel() ** 2, (x * y).ravel()], 1).astype(float)
    d -= (a @ np.linalg.lstsq(a, d.ravel(), rcond=None)[0]).reshape(d.shape); faces.append(d)
pitch = WIDE - FADE; all_ = np.zeros((HIGH, pitch * len(faces))); weight = np.zeros_like(all_)
w = np.minimum(1, np.minimum(np.arange(WIDE) + 1, WIDE - np.arange(WIDE)) / FADE)
for k, d in enumerate(faces):
    at = (np.arange(WIDE) + k * pitch) % all_.shape[1]; all_[:, at] += d * w; weight[:, at] += w
all_ /= weight
print('RELIEF spread', all_.std().round(2), 'from', all_.min().round(2), 'to', all_.max().round(2))
h, w = all_.shape; p = np.ones((h, w, 4), np.float32); p[..., :3] = np.clip(all_ / DEEP + .5, 0, 1)[..., None]
i = bpy.data.images.new('relief', w, h); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(p.ravel()); i.file_format = 'PNG'; i.filepath_raw = os.path.abspath(out); i.save()
print('RELIEF', w, 'x', h)
