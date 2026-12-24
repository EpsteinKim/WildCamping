"""What make_floor.py and make_litter.py lay on the floor of the wood: scans by the thousand, single needles, and the camera that looks at them from above."""
import bpy, math, os, sys
import numpy as np
from mathutils import Euler, Vector
args = sys.argv[sys.argv.index('--') + 1:]; src, out = os.path.abspath(args[0]), os.path.abspath(args[1]); art = os.path.dirname(out); rng = np.random.default_rng(11); scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
U = lambda a, b: float(rng.uniform(a, b)); V = lambda *a: np.array(a, float)

# ---------------------------------------------------------------- sources
def take(model, names):
    with bpy.data.libraries.load(f'{src}/{model}/{model}.blend') as (a, b): b.objects = [n for n in a.objects if n in names]
    got = {}
    for o in b.objects:
        m = o.data; m.calc_loop_triangles(); tri = np.array([t.loops[:] for t in m.loop_triangles]); at = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', at); co = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', co); uv = np.empty(len(m.loops) * 2, np.float32); m.uv_layers.active.data.foreach_get('uv', uv)
        got[o.name] = (co.reshape(-1, 3)[at[tri.ravel()]], uv.reshape(-1, 2)[tri.ravel()]); bpy.data.objects.remove(o)
    return [got[n] for n in names]
STRANDS = take('moss_01', [f'moss_01_{k}_LOD0' for k in 'abcdefghi'] + ['moss_01_tall_a_LOD0', 'moss_01_tall_b_LOD0'])
BRANCHES = take('dry_branches_medium_01', [f'dry_branches_medium_01_{k}' for k in 'abc'])
FLAKES = take('bark_debris_01', [f'bark_debris_01_{k}_LOD3' for k in 'abcd'])

class Heap:
    """Triangles of one source picture, each corner with its place in it and a tone."""
    def __init__(self): self.v, self.uv, self.tone = [], [], []
    def add(self, piece, at, turn, size, tone=1.):
        v, uv = piece; m = np.array(Euler(turn).to_matrix()); self.v.append(v @ m.T * size + at); self.uv.append(uv); self.tone.append(np.full(len(v), tone))
    def make(self, name, mat):
        v, uv, tone = np.concatenate(self.v), np.concatenate(self.uv), np.concatenate(self.tone); n = len(v); m = bpy.data.meshes.new(name); m.vertices.add(n); m.loops.add(n); m.polygons.add(n // 3)
        m.vertices.foreach_set('co', v.astype(np.float32).ravel()); m.loops.foreach_set('vertex_index', np.arange(n)); m.polygons.foreach_set('loop_start', np.arange(0, n, 3)); m.update(calc_edges=True)
        m.uv_layers.new(name='UVMap').data.foreach_set('uv', uv.astype(np.float32).ravel()); m.color_attributes.new('tone', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.repeat(tone.astype(np.float32)[:, None], 4, 1).ravel()); m.materials.append(mat); scene.collection.objects.link(bpy.data.objects.new(name, m)); print('HEAP', name, n // 3)
moss, wood, flake, soil, needle, spray = (Heap() for _ in range(6))

QUAD = V((0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 0, 0), (1, 1, 0), (0, 1, 0))
def rough(x, y, seed):  # of about 1, repeats every 2 m along x
    k = np.random.default_rng(seed); s = np.zeros(np.broadcast(x, y).shape)
    for f in (1, 2, 3, 5, 8, 13, 21): s = s + np.sin(x * math.pi * f + k.uniform(0, 6.3) + 1.7 * np.sin(y * math.pi * f * .9 + k.uniform(0, 6.3))) * f ** -.7
    return s * .45
def mat_of(inside, x, y, w, h, z, tone, cell=.012):
    """Ground from the picture of the wood's floor wherever `inside(px, py)` is above 0; its top is uneven."""
    for i in range(int(w / cell)):
        xs = x + (i + .5) * cell; ys = y + (np.arange(int(h / cell)) + .5) * cell
        for yy in ys[inside(np.full(len(ys), xs), ys) > 0]:
            q = QUAD * V(cell * 1.02, cell * 1.02, 1) + V(xs - cell / 2, yy - cell / 2, z); soil.v.append(q); soil.uv.append(q[:, :2] / 2); soil.tone.append(np.full(6, tone))
def strew(n, spot, tone=1., long=(.011, .025), z=(.004, .02)):
    """Single needles, brown and pale."""
    for _ in range(n):
        p = spot()
        if p is None: continue
        w, l, t = U(0, 6.3), U(*long), U(-.12, .12); d = V(math.cos(w) * l, math.sin(w) * l, t * l); s = V(-math.sin(w), math.cos(w), 0) * U(.0005, .0008); a = V(*p, U(*z)); b = a + d
        needle.v.append(np.array([a - s, a + s, b + s, a - s, b + s, b - s])); needle.uv.append(np.zeros((6, 2))); needle.tone.append(np.full(6, tone * U(.45, 1.5) * (2.2 if rng.random() < .06 else 1)))
def carpet(n, spot, lift, size=(1.1, 1.9), lean=.8, heap=None):
    for _ in range(n):
        p = spot()
        if p is None: continue
        k = int(rng.integers(len(STRANDS))); (heap or moss).add(STRANDS[k], V(*p, lift(*p) - .004), (U(-lean, lean), U(-lean, lean), U(0, 6.3)), U(*size), U(.6, 1.3) * (1 + .35 * float(rough(np.array(p[0]) * 5, np.array(p[1]) * 5, 77))))
def sprays(n, spot, tone=(.7, 1.3)):
    """Shed twigs of the trees above, brown by now."""
    for _ in range(n):
        p = spot()
        if p is None: continue
        l, b = [(0, 0), (.25, 0)][int(rng.integers(2))]; long = U(.16, .30); m = np.array(Euler((U(-.2, .2), U(-.1, .1), U(0, 6.3))).to_matrix())
        spray.v.append((QUAD - V(.5, .5, 0)) * long @ m.T + V(*p, U(.012, .03))); spray.uv.append(QUAD[:, :2] * .25 + V(l, b)); spray.tone.append(np.full(6, U(*tone)))
def bits(n, spot, size=(.12, .32)):
    for _ in range(n):
        p = spot()
        if p is None: continue
        wood.add(BRANCHES[int(rng.integers(3))], V(*p, .015), (0, U(0, 6.3), U(0, 6.3)), U(*size), U(.7, 1.3))
def cone(heap, at, turn, long, own=1.):
    """A spruce cone lying on its side along x before it is turned: scales in a spiral, each a small shield that points to the tip."""
    m = np.array(Euler(turn).to_matrix()); size = long / .11; fade = rng.uniform(.7, 1.3, 190)
    for i in range(190):
        t = i / 190; a = i * 2.39996; r = .125 * long * math.sin(math.pi * (.10 + .86 * t)) ** .6; o, s, f = V(0, math.cos(a), math.sin(a)), V(0, -math.sin(a), math.cos(a)), V(1, 0, 0); c = f * (t - .5) * long + o * r; w, l = .0085 * size, .015 * size
        q = [c - s * w * .6, c + s * w * .6, c + s * w + f * l * .6 + o * .003 * size, c + f * l + o * .0045 * size, c - s * w + f * l * .6 + o * .003 * size]; heap.v.append(np.array([q[k] for k in (0, 1, 2, 0, 2, 3, 0, 3, 4)]) @ m.T + at); heap.uv.append(np.zeros((9, 2))); heap.tone.append(own * fade[i] * V(.25, .25, .8, .25, .8, 1.5, .25, 1.5, .8))
def bark(n, spot):
    for _ in range(n):
        p = spot()
        if p is not None: flake.add(FLAKES[int(rng.integers(4))], V(*p, .01), (U(-.2, .2), U(-.2, .2), U(0, 6.3)), U(.10, .24), U(.5, .8))

def material(name, picture, cut=None, colour=None, grade=(1, 1, 1), grey=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, L = t.nodes.new, t.links.new
    end, mix, clear, tone = N('ShaderNodeOutputMaterial'), N('ShaderNodeMixShader'), N('ShaderNodeBsdfTransparent'), N('ShaderNodeVertexColor'); tone.layer_name = 'tone'; mix.inputs[0].default_value = 1
    shade, tint = N('ShaderNodeVectorMath'), N('ShaderNodeVectorMath'); shade.operation = tint.operation = 'MULTIPLY'; tint.inputs[1].default_value = grade; L(tone.outputs[0], shade.inputs[1]); L(tint.outputs[0], shade.inputs[0])
    if colour: tint.inputs[0].default_value = colour
    else:
        pic = N('ShaderNodeTexImage'); pic.image = bpy.data.images.load(picture); one = N('ShaderNodeRGBToBW'); L(pic.outputs[0], one.inputs[0]); L((one if grey else pic).outputs[0], tint.inputs[0])
        if cut == 'own': L(pic.outputs[1], mix.inputs[0])
        elif cut: c = N('ShaderNodeTexImage'); c.image = bpy.data.images.load(cut); c.image.colorspace_settings.name = 'Non-Color'; L(c.outputs[0], mix.inputs[0])
    bare, lit, facing = N('ShaderNodeEmission'), N('ShaderNodeBsdfDiffuse'), N('ShaderNodeEmission'); L(shade.outputs[0], bare.inputs[0]); lit.inputs[0].default_value = (.5, .5, .5, 1)
    sep, flip, com, half = N('ShaderNodeSeparateXYZ'), N('ShaderNodeMath'), N('ShaderNodeCombineXYZ'), N('ShaderNodeVectorMath'); flip.operation = 'ABSOLUTE'; half.operation = 'MULTIPLY_ADD'; half.inputs[1].default_value = half.inputs[2].default_value = (.5, .5, .5)
    L(N('ShaderNodeNewGeometry').outputs['Normal'], sep.inputs[0]); L(sep.outputs[2], flip.inputs[0]); L(sep.outputs[0], com.inputs[0]); L(sep.outputs[1], com.inputs[1]); L(flip.outputs[0], com.inputs[2]); L(com.outputs[0], half.inputs[0]); L(half.outputs[0], facing.inputs[0])
    L(clear.outputs[0], mix.inputs[1]); L(mix.outputs[0], end.inputs[0]); return m, mix, {'bare': bare, 'lit': lit, 'facing': facing}
P = lambda model, end: f'{src}/{model}/textures/{model}_{end}'
def camera(size, metres):
    scene.render.engine = 'CYCLES'; c = scene.cycles; c.samples = 64; c.transparent_max_bounces = 48; c.max_bounces = 2; c.use_denoising = False; c.pixel_filter_type = 'GAUSSIAN'; c.filter_width = 1.2
    try: p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(d, 'use', True) for d in p.devices]; c.device = 'GPU'
    except Exception as e: print('no GPU', e)
    scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; scene.render.film_transparent = True; scene.view_settings.view_transform = 'Raw'
    s_ = scene.render.image_settings; s_.file_format = 'OPEN_EXR'; s_.color_mode = 'RGBA'; s_.color_depth = '32'; scene.render.resolution_x = scene.render.resolution_y = size
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = metres; cam.location = (metres / 2, metres / 2, 3)
def shot(what, mats):
    size = scene.render.resolution_x
    for m, mix, ends in mats: m.node_tree.links.new(ends[what].outputs[0], mix.inputs[2])
    scene.render.filepath = f'{bpy.app.tempdir}{what}.exr'; bpy.ops.render.render(write_still=True); i = bpy.data.images.load(scene.render.filepath); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); a = a.reshape(size, size, 4); a[..., :3] /= np.maximum(a[..., 3:], 1e-4); return a

class Piece:
    def __init__(self): self.v, self.f, self.uv, self.n = [], [], [], []
    def sheet(self, at, us, vs, uv, up=None):
        """A grid: `at(s, t)` in space, `uv(s, t)` in the picture; `up` is the normal, or None for the surface's own."""
        b = len(self.v)
        for t in vs:
            for s in us:
                p = at(s, t); self.v.append(p); self.uv.append(uv(s, t)); e = .01; g = np.cross(at(s + e, t) - at(s - e, t), at(s, t + e) - at(s, t - e)); g = g / (np.linalg.norm(g) + 1e-9); g = g if g[2] >= 0 or up else -g; q = V(*up(s, t)) if up else g; self.n.append(q / np.linalg.norm(q))
        w = len(us); self.f += [(b + j * w + i, b + j * w + i + 1, b + (j + 1) * w + i + 1, b + (j + 1) * w + i) for j in range(len(vs) - 1) for i in range(w - 1)]
    def make(self, name, skin):
        f = [q if np.dot(np.cross(self.v[q[1]] - self.v[q[0]], self.v[q[2]] - self.v[q[0]]), sum(self.n[i] for i in q)) >= 0 else q[::-1] for q in self.f]
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(p) for p in self.v], [], f); at = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', at); m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(self.uv, np.float32)[at].ravel()); m.materials.append(bpy.data.materials.get(skin) or bpy.data.materials.new(skin)); m.polygons.foreach_set('use_smooth', [True] * len(f)); m.update()
        m.normals_split_custom_set_from_vertices([tuple(x) for x in self.n]); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o
line = lambda n: [i / n for i in range(n + 1)]
def export(name, lods, skin):
    obs = [p.make(f'{name}_LOD{i}', skin if isinstance(skin, str) else skin[i]) for i, p in enumerate(lods)]; print('PIECE', name, [sum(len(f) - 2 for f in p.f) for p in lods], [round(d, 2) for d in obs[0].dimensions]); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); return obs
