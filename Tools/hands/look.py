# The new hand with the real pictures on it, on shore's rods, from the player's eye and close.
import os,sys; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE'])
import json,math,numpy as np,bpy,view; from rig import *; import grip; from grip import R,pose; from holds import JOBS
uv=np.load(S+'/out/uv.npy')
def skinmat():
    m=bpy.data.materials.new('skin'); m.use_nodes=True; t=m.node_tree; p=t.nodes['Principled BSDF']
    def im(n,s): x=t.nodes.new('ShaderNodeTexImage'); x.image=bpy.data.images.load(f'{S}/tex/{n}'); x.image.colorspace_settings.name=s; return x
    t.links.new(im('skin_d.jpg','sRGB').outputs[0],p.inputs['Base Color']); nm=t.nodes.new('ShaderNodeNormalMap'); t.links.new(im('skin_n.jpg','Non-Color').outputs[0],nm.inputs[1]); t.links.new(nm.outputs[0],p.inputs['Normal']); k=im('skin_m.png','Non-Color'); k.image.alpha_mode='CHANNEL_PACKED'; s=t.nodes.new('ShaderNodeMath'); s.operation='SUBTRACT'; s.inputs[0].default_value=1; t.links.new(k.outputs[1],s.inputs[1]); t.links.new(s.outputs[0],p.inputs['Roughness'])
    p.inputs['Subsurface Weight'].default_value=1; p.inputs['Subsurface Radius'].default_value=(1,.35,.18); p.inputs['Subsurface Scale'].default_value=.0028; p.inputs['Specular IOR Level'].default_value=.4; return m
E_=axis((0,1,0),-5)@axis((1,0,0),-32); AT=np.array((.18,-.27,.40))
def toRod(v): return E_.T@(np.asarray(v,float)-AT)
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
ALONG=np.array((.06,.34,-1.))  # where the elbow lies from the wrist, in the rod's space: beside the butt and a little above it
def handmesh(X,g,mt,cloth=None,along=ALONG,shapes=()):
    """The posed hand with its sleeve, in the rod's space. The forearm runs along the butt; the shoulder follows from it."""
    X={k:np.array(v) for k,v in X.items() if k!='cost'}; T,W=g.place(X['at']); P=pose(X); el=W+unit(along)*.27; sh=el+unit(toRod((.21,-.36,-.10))-el)*.3; fwd=unit(W-el); up=T[:,1]; FR=look(fwd,up); h=fwd@T
    print('LOOK wrist bend',round(math.degrees(math.acos(np.clip(h[2],-1,1))),1),'side',round(math.degrees(math.asin(np.clip(h[0],-1,1))),1),'up',round(math.degrees(math.asin(np.clip(h[1],-1,1))),1))
    q,_=R.skin(P); of=grip.pressed(g,(T,W),q,P); keep=R.v; R.v=R.v+of; q,_=R.skin(P,fore=T.T@FR); R.v=keep; o=view.mesh('h',back(q@T.T+W),R.polys,mt); l=o.data.uv_layers.new(name='UVMap'); l.data.foreach_set('uv',uv.astype(np.float32).ravel())
    if cloth is not None:
        d=np.load(S+'/out/sleeve.npz'); v=game(d['v'].astype(float)); n,m=int(d['sides']),int(d['rings']); w=ramp(-v[:,2],.215,.325)[:,None]; UR=look(unit(el-sh),up); a=v@FR.T+W; b=(v+np.array((0,0,.27)))@UR.T+el; k=view.mesh('sl',back(a*(1-w)+b*w),[(i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n) for i in range(m-1) for j in range(n)],cloth); u=k.modifiers.new('s','SUBSURF'); u.levels=u.render_levels=1; k.modifiers.new('t','SOLIDIFY').thickness=.0018
    return o,T,W
def eyecam(res=(1280,720),fov=65):
    # Angler.PoseRod: the rod's root 0.18 right, 0.27 below, 0.4 before the eye, turned 32 up and 5 left
    E=axis((0,1,0),-5)@axis((1,0,0),-32); eye=-E.T@np.array((.18,-.27,.40)); fwd=E.T@np.array((0,0,1.)); up=E.T@np.array((0,1.,0)); c=bpy.context.scene.camera
    from mathutils import Matrix,Vector
    f,u=back(fwd),back(up); r=np.cross(f,u); M=Matrix([[*r],[*u],[*(-f)]]).transposed().to_4x4(); M.translation=Vector(back(eye)); c.matrix_world=M; c.data.type='PERSP'; c.data.sensor_fit='VERTICAL'; c.data.angle_y=math.radians(fov); return u,f
import rods
from mathutils import Vector
def world(sc,strength=1.):
    w=sc.world.node_tree; sky=w.nodes.new('ShaderNodeTexSky'); b=w.nodes['Background']
    w.links.new(sky.outputs[0],b.inputs[0]); b.inputs[1].default_value=strength
def setup(kind,res=(1280,720),samples=64):
    sc=view.scene(res,samples,.55); sk=skinmat(); cl=bpy.data.materials.new('cl'); cl.use_nodes=True; p=cl.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value=(.06,.075,.06,1); p.inputs['Roughness'].default_value=.92
    G=json.load(open(S+'/out/grips.json')); nm='fly' if kind=='fly' else 'spin'; o,T,W=handmesh(G[nm],JOBS[nm][0],sk,cl); rods.load(kind); u,f=eyecam(res); sun=bpy.data.objects['sun']; sun.data.energy=3.2; sun.data.color=(1,.95,.88)
    sun.rotation_euler=Vector(tuple(u*1.0-f*.5+back(np.array((-.7,0,0))))).to_track_quat('Z','Y').to_euler(); sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; return sc
def render(sc,name): sc.render.filepath=f'{S}/out/{name}.png'; bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    for kind in ('float','fly'):
        sc=setup(kind); render(sc,'eye_'+kind); c=sc.camera; c.data.angle_y=math.radians(20); c.rotation_euler=(Vector(tuple(back(np.array((.02,.0,.14)))))-c.location).to_track_quat('-Z','Y').to_euler(); 
        q=c.rotation_euler.to_quaternion(); render(sc,'near_'+kind)
        view.shot('left_'+kind,back(np.array((0,-.01,.13))),back(np.array((-1,.35,.15))),.22,sun=(.3,.3,.9)); view.shot('right_'+kind,back(np.array((0,-.01,.13))),back(np.array((.8,.7,-.1))),.22,sun=(-.2,.3,.9))
