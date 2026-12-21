"""Blender: marks painted onto a finished fish's colour picture by its own mesh, without the scans (make_fish.py made the picture from them).
The char: the white leading edge of its lower fins, a dark line behind it, then the orange of the fin, as the arctic char and its kin show.
blender --factory-startup -b -P Tools/make_fish_marks.py -- Assets/Art/Fish char"""
import bpy, sys, os
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
folder = os.path.abspath(args[0])

def lower_fin_edges(name):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=f'{folder}/{name}.fbx')
    o = max((x for x in bpy.data.objects if x.type == 'MESH'), key=lambda x: len(x.data.vertices))  # LOD0
    me = o.data
    co = np.array([v.co[:] for v in me.vertices])
    uv = me.uv_layers.active.data
    fins = [p for p in me.polygons if p.material_index == 1]
    # Fins one by one: faces joined through shared vertices.
    parent = {}
    def find(a):
        while parent.setdefault(a, a) != a: parent[a] = parent[parent[a]]; a = parent[a]
        return a
    for p in fins:
        vs = list(p.vertices)
        for v in vs[1:]: parent[find(v)] = find(vs[0])
    islands = {}
    for p in fins: islands.setdefault(find(p.vertices[0]), []).append(p)
    mid = np.median(co[:, 2])
    out = []
    for faces in islands.values():
        vs = sorted({v for p in faces for v in p.vertices})
        if co[vs, 2].mean() > mid - 0.01 or len(vs) < 12: continue  # only the fins below: pectoral, pelvic, anal
        # The leading ray runs from the front of the root (the head is towards -Y) to the tip, the point furthest from the body's axis.
        pts = co[vs]
        a = pts[np.argmin(pts[:, 1])]
        tip = pts[np.argmax(np.hypot(pts[:, 0], pts[:, 2] - mid))]
        ray = (tip - a) / max(np.linalg.norm(tip - a), 1e-6)
        def off(v):
            d = co[v] - a
            return np.linalg.norm(d - ray * d.dot(ray))
        width = max(off(v) for v in vs)
        for p in faces:
            loops = list(p.loop_indices)
            for k in range(1, len(loops) - 1):
                tri = [loops[0], loops[k], loops[k + 1]]
                out.append(([uv[l].uv[:] for l in tri], [off(me.loops[l].vertex_index) / max(width, 1e-4) for l in tri]))
    print('MARKS', name, len(islands), 'fins,', len(out), 'triangles on the lower ones')
    return out

def paint(name, tris):
    path = f'{folder}/{name}_d.jpg'
    img = bpy.data.images.load(path)
    w, h = img.size
    px = np.array(img.pixels[:], np.float32).reshape(h, w, 4)
    white, dark = np.array((0.93, 0.92, 0.87), np.float32), np.array((0.09, 0.08, 0.07), np.float32)
    orange = np.array((1.25, 0.62, 0.3), np.float32)
    for uvs, ts in tris:
        p = np.array(uvs) * (w, h)
        x0, y0 = np.floor(p.min(0)).astype(int); x1, y1 = np.ceil(p.max(0)).astype(int)
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, w - 1), min(y1, h - 1)
        if x1 < x0 or y1 < y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        (ax, ay), (bx, by), (cx, cy) = p
        d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(d) < 1e-9: continue
        l1 = ((by - cy) * (gx - cx) + (cx - bx) * (gy - cy)) / d
        l2 = ((cy - ay) * (gx - cx) + (ax - cx) * (gy - cy)) / d
        l3 = 1 - l1 - l2
        inside = (l1 >= -0.02) & (l2 >= -0.02) & (l3 >= -0.02)
        t = l1 * ts[0] + l2 * ts[1] + l3 * ts[2]
        region = px[y0:y1 + 1, x0:x1 + 1, :3]
        edge = inside & (t < 0.16)
        line = inside & (t >= 0.16) & (t < 0.23)
        rest = inside & (t >= 0.23)
        region[edge] = region[edge] * 0.05 + white * 0.95
        region[line] = region[line] * 0.3 + dark * 0.7
        # The rest of the fin warm orange, keeping the rays the picture already shows by multiplying.
        region[rest] = region[rest] * 0.45 + region[rest] * orange * 1.1
    img.pixels[:] = px.ravel()
    img.filepath_raw = path
    img.file_format = 'JPEG'
    bpy.context.scene.render.image_settings.quality = 93
    img.save()
    print('PAINTED', path)

for name in args[1:]:
    paint(name, lower_fin_edges(name))
