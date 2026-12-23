"""Blender: wireframe, grey form and finished look of camp models side by side, for the art check (Tools/ART_BRIEF.md).
Tools/blender.sh --factory-startup -b -P Tools/camp/turn.py -- <folder> <model>..."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from kit import *
folder, *names = sys.argv[sys.argv.index('--') + 1:]; root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Art', 'Camp'); kit.out = os.path.abspath(root)
for name in names:
    clean(); [bpy.data.materials.remove(m) for m in list(bpy.data.materials)]; bpy.ops.import_scene.fbx(filepath=f'{kit.out}/{name}.fbx'); all_ = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in all_: o.hide_render = not o.name.endswith('LOD0')
    o = next(o for o in all_ if o.name.endswith('LOD0')); dress(); sky((.8, .2, .9), 4.2, ground=(.09, .08, .07)); size = max(o.dimensions); mid = sum((o.matrix_world @ Vector(c) for c in o.bound_box), Vector()) / 8; own = list(o.data.materials)
    def look(tag): shoot(f'{folder}/{name}-{tag}.jpg', mid + Vector((.55, -1.15, .8)) * size * 1.5, mid, 34)
    look('final'); grey = material('greyform'); grey.use_nodes = True; next(n for n in grey.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.4, .4, .4, 1)
    for i in range(len(own)): o.data.materials[i] = grey
    look('grey'); dark = material('lines'); dark.use_nodes = True; next(n for n in dark.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.01, .02, .05, 1); o.data.materials.append(dark); w = o.modifiers.new('w', 'WIREFRAME'); w.use_replace = False; w.thickness = size * .0016; w.material_offset = len(own); look('wire')
print('TURNED')
