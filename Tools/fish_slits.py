"""Blender: cuts a fish's skin open along a line and lines the gap, so that a mouth or a gill cover opens on something. For make_fish.py and make_gills.py."""
import bmesh
import numpy as np

# Where the drawn gill cover ends (make_fish.py, throat); make_gills.py opens it there.
THROAT = {'masu': (.110, .130, .165, .190, .205, .215), 'lenok': (.095, .110, .140, .160, .175, .190), 'trout': (.105, .125, .153, .170, .184, .193), 'taimen': (.105, .125, .153, .170, .184, .193), 'smelt': (.105, .120, .145, .165, .180, .190), 'minnow': (.115, .128, .150, .166, .178, .187),
          'carp': (.122, .130, .150, .175, .195, .210), 'crucian': (.135, .145, .170, .190, .205, .215)}  # how far back the gill cover ends at the belly and 15, 30, 45, 60, 90 degrees up
# The edge as it is drawn on the finished head where a bow does not follow it: height and distance from the snout, from below to above.
FLAP = {'mandarin': ((-.074, -.0586, -.047, -.038, -.0225, -.0068, .0045, .018, .035, .055, .070), (.196, .230, .239, .2594, .265, .2775, .293, .308, .312, .303, .290)),
        'char': ((-.027, -.019, -.0045, .0135, .029, .047, .0676), (.160, .183, .1964, .2013, .1975, .185, .1626))}
# Heads longer than the scanned relative's: from where to where each length moves, after everything is painted (make_fish.py, stretch).
LONG = {'taimen': ((0, .045, .0706, .088, .108, .14, .205, .40, 1), (0, .057, .089, .114, .140, .183, .276, .445, 1)),
        'carp': ((0, .07, .222, .42, 1), (0, .079, .251, .438, 1)),
        'lenok': ((0, .040, .0745, .20, .34, 1), (0, .047, .0865, .231, .352, 1))}

def slit(o, height, inside, axis, throat, bulge, rect, rings, near=.0006, crease=False):
    """height(points) is 0 on the line, above 0 on one side; its slope along axis is 1. inside(points): where the cut may run. Each lip goes in by rings (0 lip, 1 throat)
    towards throat(points), pushed apart by bulge(side, points, ring). rect: its place in the picture (u, v, width, height; v 0 at the lip).
    crease: the lining begins with points of its own on the lip, so that the skin's shading does not turn inwards there. Returns for every point: height, side (1, -1 on lips and lining, else 0), ring. None if the line does not cross the skin in one piece."""
    bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv.active; H, S, R = (bm.verts.layers.float.new(n) for n in ('slit_h', 'slit_s', 'slit_r'))
    left, main = set(bm.verts), []
    while left:  # the skin is the largest piece; eyes, fins and barbels are left alone
        todo = [left.pop()]; own = []
        while todo:
            v = todo.pop(); own.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w in left: left.discard(w); todo.append(w)
        main = max(main, own, key=len)
    P = np.array([v.co for v in bm.verts]); bm.verts.index_update(); h = height(P); ok = inside(P); axis = np.array(axis, float); on = set(); skin = set(main)
    for v in bm.verts: v[H] = float(h[v.index])
    for v in main:
        if abs(h[v.index]) >= near or not ok[v.index]: continue
        full = any(sum(w in on for w in f.verts) > 1 for f in v.link_faces); to = np.copysign(near, h[v.index]) if full else 0  # a face with all its corners on the line would tear it
        v.co = P[v.index] - axis * (h[v.index] - to); v[H] = to
        if not full: on.add(v)
    for e in list(bm.edges):
        a, b = e.verts
        if a not in skin or a in on or b in on or a[H] * b[H] >= 0: continue
        t = a[H] / (a[H] - b[H]); q = np.array(a.co) * (1 - t) + np.array(b.co) * t
        if inside(q[None])[0]: _, v = bmesh.utils.edge_split(e, a, t); v[H] = 0; on.add(v)
    for f in {f for v in on for f in v.link_faces}:
        q = [v for v in f.verts if v in on]
        if len(q) == 2 and not bm.edges.get(q): bmesh.utils.face_split(f, *q)
    bmesh.ops.triangulate(bm, faces=[f for f in {f for v in on for f in v.link_faces} if len(f.verts) > 3])
    face_side = lambda f: sum(v[H] for v in f.verts)
    cut = [e for e in {e for v in on for e in v.link_edges} if e.verts[0] in on and e.verts[1] in on and len(e.link_faces) == 2 and face_side(e.link_faces[0]) * face_side(e.link_faces[1]) < 0]
    beside = {}
    for e in cut:
        for v in e.verts: beside.setdefault(v, []).append(e)
    best = []
    for start in [v for v, q in beside.items() if len(q) == 1]:
        path, v, last = [start], start, None
        while True:
            e = next((e for e in beside[v] if e != last), None)
            if e is None or len(path) > len(cut) + 1: break
            last, v = e, e.other_vert(v); path.append(v)
        best = max(best, path, key=len)
    if len(best) < 4: bm.free(); print('NO SLIT', o.name, len(cut)); return None
    spot = [np.array(v.co) for v in best]; n = len(best); edges = [bm.edges.get(q) for q in zip(best, best[1:])]
    where = {tuple(np.round(p, 6)): i for i, p in enumerate(spot)}; bmesh.ops.split_edges(bm, edges=edges)
    chain = {1: [None] * n, -1: [None] * n}
    for e in bm.edges:
        if not e.is_boundary: continue
        i, j = (where.get(tuple(np.round(np.array(v.co), 6))) for v in e.verts)
        if i is None or j is None or abs(i - j) != 1: continue
        s = 1 if face_side(e.link_faces[0]) > 0 else -1; chain[s][i], chain[s][j] = e.verts
    if None in chain[1] + chain[-1]: bm.free(); print('TORN SLIT', o.name, n); return None
    ends = {chain[1][0], chain[1][-1]}
    for v in bm.verts:  # it only touches the line, and goes with the side it lies on
        if v[H] == 0 and v in skin and v not in ends and v not in chain[1] and v not in chain[-1]: v[S] = np.sign(sum(face_side(f) for f in v.link_faces))
    P = np.array(spot); T = throat(P); shared = [bm.verts.new(q) for q in T]; along = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; along /= along[-1]
    for v in shared: v[R] = 1
    for s, lip in chain.items():
        for v in lip[1:-1]: v[S] = s
        rows = [[bm.verts.new(v.co) for v in lip] if crease else lip]
        if crease: [v.__setitem__(S, s) for v in rows[0][1:-1]]
        for r in rings: q = P * (1 - r) + T * r; q = q + bulge(s, q, r); row = [bm.verts.new(k) for k in q]; rows.append(row); [(v.__setitem__(S, s), v.__setitem__(R, r)) for v in row]
        rows.append(shared); level = (0, *rings, 1); e = bm.edges.get((lip[0], lip[1])); back = next(k for k in e.link_loops).vert == lip[0]  # the lining goes on from the skin, folded inwards
        for k in range(len(rows) - 1):
            for i in range(n - 1):
                q = [(rows[k][i], i, k), (rows[k + 1][i], i, k + 1), (rows[k + 1][i + 1], i + 1, k + 1), (rows[k][i + 1], i + 1, k)]; q = q if back else q[::-1]
                f = bm.faces.new([v for v, _, _ in q]); f.smooth = True; f.material_index = e.link_faces[0].material_index
                for l, (_, i_, k_) in zip(f.loops, q): l[uv].uv = (rect[0] + along[i_] * rect[2], rect[1] + level[k_] * rect[3])
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); bmesh.ops.dissolve_degenerate(bm, dist=.0001, edges=[e for e in bm.edges if any(v[R] > 0 or v[S] for v in e.verts)]); bm.verts.index_update()
    got = np.array([(v[H], v[S], v[R]) for v in bm.verts]).T
    for n_ in ('slit_h', 'slit_s', 'slit_r'): bm.verts.layers.float.remove(bm.verts.layers.float[n_])
    bm.to_mesh(o.data); bm.free(); print('SLIT', o.name, n, 'points along it'); return got
