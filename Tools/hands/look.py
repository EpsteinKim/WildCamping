import os
import os,sys
# The new hand on the cork, from the player's eye and close, with the real pictures on it.
import sys,json; exec(open('/private/tmp/claude-501/s/931610591886/scratchpad/py/grips2.py').read().split("if __name__")[0])
uv=np.load(S+'/out/uv.npy')
def skinmat():
    m=bpy.data.materials.new('skin'); m.use_nodes=True; t=m.node_tree; p=t.nodes['Principled BSDF']
    def im(n,s): x=t.nodes.new('ShaderNodeTexImage'); x.image=bpy.data.images.load(f'{S}/tex/{n}'); x.image.colorspace_settings.name=s; return x
    t.links.new(im('skin_d.jpg','sRGB').outputs[0],p.inputs['Base Color']); nm=t.nodes.new('ShaderNodeNormalMap'); t.links.new(im('skin_n.jpg','Non-Color').outputs[0],nm.inputs[1]); t.links.new(nm.outputs[0],p.inputs['Normal']); k=im('skin_m.png','Non-Color'); k.image.alpha_mode='CHANNEL_PACKED'; s=t.nodes.new('ShaderNodeMath'); s.operation='SUBTRACT'; s.inputs[0].default_value=1; t.links.new(k.outputs[1],s.inputs[1]); t.links.new(s.outputs[0],p.inputs['Roughness'])
    p.inputs['Subsurface Weight'].default_value=1; p.inputs['Subsurface Radius'].default_value=(1,.35,.18); p.inputs['Subsurface Scale'].default_value=.0028; p.inputs['Specular IOR Level'].default_value=.4; return m
E_=axis((0,1,0),-5)@axis((1,0,0),-32); AT=np.array((.18,-.27,.40))
def toRod(v): return E_.T@(np.asarray(v,float)-AT)
SHOULDER=toRod((.21,-.31,-.11)); DOWN=E_.T@np.array((.8,-1,-.1))
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def handmesh(X,T,W,mt,cloth=None,shoulder=None,posed=None):
    sh=SHOULDER if shoulder is None else shoulder; r=W-sh
    if np.linalg.norm(r)>.565: sh=W-unit(r)*.565; r=W-sh
    u=unit(r); hint=DOWN-u*(DOWN@u); hint=unit(hint); bk=-T[:,2]; el=middle(sh,W,hint+(bk-u*(bk@u))); fwd=unit(W-el); up=T[:,1]; FR=look(fwd,up); print('LOOK wrist bend',round(math.degrees(math.acos(np.clip(fwd@T[:,2],-1,1))),1),'side',round(math.degrees(math.asin(np.clip(fwd@T[:,0],-1,1))),1),'up',round(math.degrees(math.asin(np.clip(fwd@T[:,1],-1,1))),1))
    q,_=R.skin(posed or pose(X),fore=T.T@FR); o=view.mesh('h',back(q@T.T+W),R.polys,mt); l=o.data.uv_layers.new(name='UVMap'); l.data.foreach_set('uv',uv.astype(np.float32).ravel())
    if cloth is not None:
        d=np.load(S+'/out/sleeve.npz'); v=game(d['v'].astype(float)); n,m=int(d['sides']),int(d['rings']); w=ramp(-v[:,2],.215,.325)[:,None]; UR=look(unit(el-sh),up); a=v@FR.T+W; b=(v+np.array((0,0,.27)))@UR.T+el; k=view.mesh('sl',back(a*(1-w)+b*w),[(i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n) for i in range(m-1) for j in range(n)],cloth); u=k.modifiers.new('s','SUBSURF'); u.levels=u.render_levels=1; k.modifiers.new('t','SOLIDIFY').thickness=.0018
    return o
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
    G=json.load(open(S+'/out/grips.json')); g,X=(spin,G['spin']) if kind!='fly' else (fly,G['fly']); T,W=g.place(X['at']); handmesh(X,T,W,sk,cl); rods.load(kind); u,f=eyecam(res); sun=bpy.data.objects['sun']; sun.data.energy=3.2; sun.data.color=(1,.95,.88)
    sun.rotation_euler=Vector(tuple(u*1.0-f*.5+back(np.array((-.7,0,0))))).to_track_quat('Z','Y').to_euler(); sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; return sc,(X,T,W)
def render(sc,name): sc.render.filepath=f'{S}/out/{name}.png'; bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    for kind in ('float','fly'):
        sc,_=setup(kind); render(sc,'eye_'+kind); c=sc.camera; c.data.angle_y=math.radians(20); c.rotation_euler=(Vector(tuple(back(np.array((.02,.0,.14)))))-c.location).to_track_quat('-Z','Y').to_euler(); 
        q=c.rotation_euler.to_quaternion(); render(sc,'near_'+kind)
        view.shot('left_'+kind,back(np.array((0,-.01,.13))),back(np.array((-1,.35,.15))),.22,sun=(.3,.3,.9)); view.shot('right_'+kind,back(np.array((0,-.01,.13))),back(np.array((.8,.7,-.1))),.22,sun=(-.2,.3,.9))
