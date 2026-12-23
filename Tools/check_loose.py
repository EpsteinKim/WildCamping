"""Blender: parts of a tree that hang in the air. Tools/blender.sh --factory-startup -b -P Tools/check_loose.py -- Assets/Art/Trees <tree,tree|all>
From the wood that reaches into the ground (0) on, whatever comes within 4 cm of something held is held too, wood by wood and leaves by either. make_wood.py uses the same rule."""
import os, sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

class Parts:
    """`parts`: lists of faces over the points `v`; `wood[k]` tells what part k is."""
    def __init__(self, v, parts, wood, gap=.04):
        self.v, self.parts, self.wood, self.gap = v, parts, wood, gap; self.points, self.own, faces = [], [], []
        for k, part in enumerate(parts):
            q = set(map(tuple, (v[i] for f in part for i in f))) | {tuple(np.mean([v[i] for i in f], 0)) for f in part} | {tuple((v[a] + v[b]) / 2) for f in part for a, b in zip(f, f[1:] + f[:1])}
            self.points.append([Vector(p) for p in q]); faces += part; self.own += [k] * len(part)
        self.tree = BVHTree.FromPolygons([Vector(p) for p in v], faces); self.by = [set() for _ in parts]
        for k, q in enumerate(self.points):
            for p in q:
                for hit in self.tree.find_nearest_range(p, gap): o = self.own[hit[2]]; self.by[k].add(o); self.by[o].add(k)
    def held(self):
        """Every held part with the one that holds it."""
        first = [k for k, q in enumerate(self.points) if self.wood[k] and min(p.z for p in q) < 0]; holder = {k: None for k in first}; todo = first
        for a in todo:
            for b in self.by[a]:
                if b not in holder and (self.wood[a] or not self.wood[b]): holder[b] = a; todo.append(b)
        return holder

def split(v, faces, bark):
    """What hangs together: the welded points, where each point went, the parts as faces over them, and which are wood."""
    v, weld = np.unique(np.round(v, 4), axis=0, return_inverse=True); weld = weld.ravel(); up = list(range(len(v)))
    def root(i):
        while up[i] != i: up[i] = up[up[i]]; i = up[i]
        return i
    for f in faces:
        for i in f[1:]: up[root(weld[f[0]])] = root(weld[i])
    parts = {}
    for f, w in zip(faces, bark): parts.setdefault((bool(w), root(weld[f[0]])), []).append([int(weld[i]) for i in f])
    return v, weld, list(parts.values()), [w for w, _ in parts]

if __name__ == '__main__':
    import bpy
    folder, names = sys.argv[sys.argv.index('--') + 1:][:2]
    for name in ['fir_a', 'fir_b', 'fir_c', 'alder_a', 'alder_b', 'alder_c'] if names == 'all' else names.split(','):
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.abspath(f'{folder}/{name}.fbx'))
        for level in range(3):
            o = bpy.data.objects[f'{name}_LOD{level}']; m = o.data; v = np.array([(o.matrix_world @ p.co)[:] for p in m.vertices]); bark = [n for n, s in enumerate(m.materials) if 'bark' in s.name][0]
            v, _, parts, wood = split(v, [list(p.vertices) for p in m.polygons], [p.material_index == bark for p in m.polygons])
            held = Parts(v, parts, wood).held(); long = lambda k: float(np.ptp([v[i] for f in parts[k] for i in f], 0).max()); loose = [k for k in range(len(parts)) if k not in held]
            print('LOOSE', name, f'LOD{level}', 'lowest %.2f' % v[:, 2].min(), *[f'| {what} {sum(w == is_ for w in wood)} loose {len(l)} {sorted((round(long(k), 2) for k in l), reverse=True)[:5]}' for what, is_ in (('wood', True), ('leaves', False)) for l in ([k for k in loose if wood[k] == is_],)])
