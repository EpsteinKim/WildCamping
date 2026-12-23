"""Blender: three more ferns, put together from the single fronds in the picture of the scanned one (fern_02): a small one of 3 fronds with a young one still rolled up, one of 6, and a large one of 11 with last year's brown fronds hanging round its foot.
Tools/blender.sh --factory-startup -b -P Tools/make_ferns.py -- <folder with the Poly Haven models> Assets/Art/Cover [picture.jpg]
Writes fern_2..4.fbx, and paints the brown frond into the empty right side of fern_02_d.png and fern_02_n.jpg: the same frond each time, so it may be run again."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from floor_parts import *
FRONDS = [(120, 332, 155, 1330), (436, 640, 33, 1068), (760, 924, 38, 690), (998, 1174, 152, 1253), (714, 882, 714, 1350)]  # left, right, top, bottom in the picture, in 1400ths
BROWN = (1200, 1376, 152, 1253)
def picture(name): i = bpy.data.images.load(f'{out}/{name}'); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); return i, a.reshape(i.size[1], i.size[0], 4)[::-1].copy()
def keep(i, a, fmt): j = bpy.data.images.new('p', i.size[0], i.size[1], alpha=fmt == 'PNG'); j.colorspace_settings.name = 'Non-Color'; j.alpha_mode = 'CHANNEL_PACKED'; j.pixels.foreach_set(np.clip(a[::-1], 0, 1).ravel()); j.file_format = fmt; j.filepath_raw = i.filepath_raw; j.save(quality=95) if fmt == 'JPEG' else j.save()
(skin, d), (skin_n, n) = picture('fern_02_d.png'), picture('fern_02_n.jpg'); q = d.shape[0] / 1400; box = lambda r: np.s_[int(r[2] * q):int(r[2] * q) + int((r[3] - r[2]) * q), int(r[0] * q):int(r[0] * q) + int((r[1] - r[0]) * q)]
def rib(r):
    """Where the stalk runs, as a curve through the middle of what is there, row by row."""
    a = d[box(r)][..., 3] > .5; rows = np.nonzero(a.sum(1) > 2)[0]; mid = [np.median(np.nonzero(a[y])[0]) for y in rows]; return np.polyfit(rows / len(a), np.array(mid) / a.shape[1], 3)
live = d[box(FRONDS[3])].copy(); h, w = live.shape[:2]; bow = np.polyval(rib(FRONDS[3]), np.arange(h) / h) * w
# Dead leaflets shrink towards the stalk, each a little differently.
ys, xs = np.mgrid[:h, :w]; thin = .62 + .14 * np.sin(ys * .11) + .08 * np.sin(ys * .31 + 1); from_x = np.clip(bow[:, None] + (xs - bow[:, None]) / thin, 0, w - 1).astype(int); inside = np.abs((xs - bow[:, None]) / thin) < w; dead = live[ys, from_x]; dead[..., 3] *= inside
tone = dead[..., :3] @ V(.3, .6, .1); dead[..., :3] = (.05 + tone[..., None]) * V(1.0, .76, .50); d[box(BROWN)] = dead; n[box(BROWN)] = n[box(FRONDS[3])][ys, from_x]; keep(skin, d, 'PNG'); keep(skin_n, n, 'JPEG')
RIBS = [rib(r) for r in FRONDS + [BROWN]]

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
UP = V(0, 0, 1)
def frond(p, k, turn, long, rise, bend, steps, across, wider=1., root=.03, curl=0., side=0.):
    """One frond as a strip with a fold along its stalk. `rise` and `bend` in degrees: how steep it leaves the crown, and how much of that it loses to the tip; `curl` rolls its end up."""
    left, right, top, low = (FRONDS + [BROWN])[k]; m = 60; t = np.arange(m + 1) / m; lean = np.radians(rise - bend * t ** 1.4) - curl * np.clip((t - .45) / .55, 0, 1) ** 1.6; step = long / m * (1 - .75 * np.clip((t - .45) / .55, 0, 1) * (curl > 0))
    r = root + np.concatenate([[0], np.cumsum(np.cos(lean) * step)[:-1]]); z = np.concatenate([[0], np.cumsum(np.sin(lean) * step)[:-1]]) - .015; o, c = V(math.cos(turn), math.sin(turn), 0), V(-math.sin(turn), math.cos(turn), 0); half = long * (right - left) / (low - top) / 2 * wider * (.45 if curl else 1)
    def at(s, u): a = 2 * s - 1; rr, zz, ll = np.interp(u, t, r), np.interp(u, t, z), np.interp(u, t, lean); q = o * rr + c * (half * a + side * u * u * long) + UP * max(zz, .008 if rise < 25 else -.02) + (UP * math.cos(ll) - o * math.sin(ll)) * abs(a) * half * .30; return q
    uv = lambda s, u: ((left + (right - left) * (np.polyval(RIBS[k], 1 - u) + (s - .5) * .96)) / 1400, 1 - (low + (top - low) * u) / 1400)
    p.sheet(at, line(across), line(steps), uv, up=lambda s, u: tuple(o * .35 * u + c * (2 * s - 1) * .25 + UP))
def fern(seed, count, long, dead=0, young=0):
    k = np.random.default_rng(seed); got = [Piece() for _ in range(3)]; ring = [(i * 2.39996 + k.uniform(-.25, .25), long * k.uniform(.7, 1.1), i / max(1, count - 1), int(k.choice([0, 1, 3, 2, 4], p=[.27, .27, .26, .1, .1])), k.uniform(-.12, .12)) for i in range(count)]
    for p, steps, across, wider, few in zip(got, (8, 4, 2), (2, 2, 1), (1, 1.05, 1.25), (1, 1, .75)):
        for i, (turn, l, t, pic, side) in enumerate(ring[:max(3, round(count * few))]): frond(p, pic, turn, l * (.62 if pic in (2, 4) else 1), 78 - 34 * t, 62 + 28 * t, steps, across, wider, side=side)  # the first stand up in the middle, the last lean out
        for i in range(dead if steps > 2 else dead // 2): frond(p, 5, i * math.tau / max(1, dead) + .5, long * (.72 + .2 * math.sin(i * 5)), 14, 40, max(2, steps // 2), across, wider, side=.2 * math.sin(i * 3))
        for i in range(young if steps > 2 else 0): frond(p, 4, 1.1 + i * 2.2, long * (.75 + .2 * i), 86, 0, steps * 2, 1, root=.015, curl=8.5)
    return got
show = [export(name, lods, 'fern_02') for name, lods in (('fern_2', fern(3, 3, .40, 0, 1)), ('fern_3', fern(5, 6, .52, 2)), ('fern_4', fern(8, 11, .78, 5, 1)))]
if len(args) > 2:
    m = bpy.data.materials['fern_02']; m.use_nodes = True; t = m.node_tree; b = next(x for x in t.nodes if x.type == 'BSDF_PRINCIPLED'); i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(skin.filepath_raw, check_existing=False); t.links.new(i.outputs[0], b.inputs['Base Color']); t.links.new(i.outputs[1], b.inputs['Alpha'])
    for a, obs in enumerate(show):
        for l, o in enumerate(obs): o.location = (a * 1.5 - 1.5, -l * 1.4, 0)
    bpy.ops.mesh.primitive_plane_add(size=9); bpy.ops.object.light_add(type='SUN', rotation=(.7, .3, 0)); bpy.context.object.data.energy = 3
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(c); c.location = (0, -6.2, 2.6); c.rotation_euler = (1.17, 0, 0); c.data.lens = 42; scene.camera = c; scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; scene.world.node_tree.nodes['Background'].inputs[0].default_value = (.5, .6, .8, 1)
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 48; scene.cycles.transparent_max_bounces = 32; scene.render.resolution_x, scene.render.resolution_y = 1500, 900; scene.render.image_settings.file_format = 'JPEG'; scene.render.filepath = os.path.abspath(args[2]); bpy.ops.render.render(write_still=True)
print('FERNS DONE')
