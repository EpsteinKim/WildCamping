import os,sys
# Poses and draws: a list of (name, verts in blender axes, extra objects) with a plain skin.
import bpy,numpy as np,math
from mathutils import Vector
S=os.environ['HANDS_WORK']
def scene(res=900,samples=32,world=.35):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=samples; sc.cycles.use_denoising=True; sc.render.resolution_x,sc.render.resolution_y=(res if isinstance(res,tuple) else (res,res)); w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(world,world*1.05,world*1.12,1)
    s=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); s.data.energy=3; s.data.angle=.06; sc.collection.objects.link(s)
    c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.001; return sc
def mat(name,col,rough=.5,sss=0):
    m=bpy.data.materials.new(name); m.use_nodes=True; p=m.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value=(*col,1); p.inputs['Roughness'].default_value=rough
    if sss: p.inputs['Subsurface Weight'].default_value=1; p.inputs['Subsurface Radius'].default_value=(.0037,.0014,.0007); p.inputs['Subsurface Scale'].default_value=sss
    return m
def mesh(name,v,polys,m,smooth=True):
    k=bpy.data.meshes.new(name); k.from_pydata([tuple(x) for x in v],[],[tuple(int(i) for i in p) for p in polys]); k.materials.append(m); k.polygons.foreach_set('use_smooth',[smooth]*len(k.polygons)); o=bpy.data.objects.new(name,k); bpy.context.scene.collection.objects.link(o); return o
def rod(p,d,r,l0,l1,m,sides=48):
    d=np.asarray(d,float)/np.linalg.norm(d); u=np.cross(d,(0,0,1)) if abs(d[2])<.9 else np.cross(d,(1,0,0)); u/=np.linalg.norm(u); w=np.cross(d,u); v=[]; 
    for l in (l0,l1):
        for k in range(sides): a=2*math.pi*k/sides; v.append(np.asarray(p)+d*l+r*(math.cos(a)*u+math.sin(a)*w))
    return mesh('rod',v,[(k,(k+1)%sides,(k+1)%sides+sides,k+sides) for k in range(sides)]+[tuple(range(sides))[::-1],tuple(range(sides,2*sides))],m,False)
def shot(name,mid,d,size,dist=.6,persp=False,sun=(.5,.6,.5)):
    sc=bpy.context.scene; c=sc.camera; d=Vector(d).normalized(); c.data.type='PERSP' if persp else 'ORTHO'
    if persp: c.data.angle=size
    else: c.data.ortho_scale=size
    c.location=Vector(mid)+d*dist; c.rotation_euler=d.to_track_quat('Z','Y').to_euler(); bpy.data.objects['sun'].rotation_euler=(d+Vector(sun)).to_track_quat('Z','Y').to_euler(); sc.render.filepath=f'{S}/out/{name}.png'; bpy.ops.render.render(write_still=True)
