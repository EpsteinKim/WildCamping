import bpy, sys, os, math, numpy as np
from mathutils import Vector, Matrix
S=os.environ['HANDS_WORK']
BLEND=os.environ['HANDS_BODY']
FORE,UPPER,HAND=.27,.3,.192
FINGERS=('thumb','index','middle','ring','little'); SETS=dict(thumb=80,index=76,middle=72,ring=68,little=64)
PROX=dict(index=1.72,middle=1.55,ring=1.62,little=1.9)  # knuckle to second joint, against second to third
sc=bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
with bpy.data.libraries.load(BLEND) as (a,b): b.objects=['GEO-body_male_realistic']
body=b.objects[0]; sc.collection.objects.link(body); body.location=(0,0,0); body.hide_viewport=False
def arr(col,at,n,t=np.float32): a=np.empty(len(col)*n,t); col.foreach_get(at,a); return a.reshape(-1,n) if n>1 else a
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def unit(x): return x/np.linalg.norm(x)
def only(*os):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os]; bpy.context.view_layer.objects.active=os[0]
def level(n):
    body.modifiers[0].levels=n; dg=bpy.context.evaluated_depsgraph_get(); dg.update()
    return bpy.data.meshes.new_from_object(body.evaluated_get(dg))
def sets(m): return arr(m.attributes['.sculpt_face_set'].data,'value',1,np.int32)
lo,hi=level(2),level(3); fs=sets(lo); v=arr(lo.vertices,'co',3).astype(float); polys=arr(lo.loops,'vertex_index',1,np.int32).reshape(-1,4); on=v[polys].mean(1)[:,0]>0
def shared(a,b): return np.intersect1d(np.unique(polys[on&np.isin(fs,a)]),np.unique(polys[on&np.isin(fs,b)]))
def centre(i): q=v[i]; return (q.min(0)+q.max(0))/2
wrist=centre(shared([9],[12])); J={}
for n in FINGERS:
    s=SETS[n]; web=centre(shared([s],[9])); a=centre(shared([s],[s+1])); c=centre(shared([s+1],[s+2,s+3])); d=unit(c-a)
    tipv=v[np.unique(polys[on&np.isin(fs,[s+2,s+3])])]; far=tipv[np.argmax(tipv@d)]
    J[n]=[a+unit(web-a)*np.linalg.norm(c-a)*PROX[n] if n!='thumb' else None,a,c,c+unit(far-c)*np.linalg.norm(far-c)*.97]
# The body's left hand mirrored is the right one: fingers -Y, back +Z, thumb +X.
mir=np.diag((-1.,1,1)); f=unit(mir@(J['middle'][0]-wrist)); x=mir@(J['index'][0]-J['little'][0]); x=unit(x-f*(x@f)); R=np.stack([x,-f,np.cross(x,-f)])
size=HAND/((J['middle'][3]-J['middle'][0])@unit(J['middle'][3]-J['middle'][0])+np.linalg.norm(J['middle'][0]-wrist)); print('SCALE',size,np.linalg.det(R@mir))
place=lambda q:(np.asarray(q)-wrist)@(size*R@mir).T
for n in FINGERS: J[n]=[None if q is None else place(q) for q in J[n]]
t=np.array((.013,-.012,-.004)); m=J['thumb'][1]; J['thumb'][0]=m+unit(t-m)*.044
KEEP=[9,12]+[s+k for s in SETS.values() for k in range(4)]
def cut(m,name,far):
    q=place(arr(m.vertices,'co',3).astype(float)); f=sets(m); p=arr(m.loops,'vertex_index',1,np.int32).reshape(-1,4); src=arr(m.vertices,'co',3); ok=np.isin(f,KEEP)&(src[p].mean(1)[:,0]>0)&(q[p].mean(1)[:,1]<far)
    uv=arr(m.uv_layers[0].data,'uv',2).reshape(-1,4,2)[ok]; p=p[ok][:,::-1]; uv=uv[:,::-1]; used,ix=np.unique(p,return_inverse=True); p=ix.reshape(-1,4)
    k=bpy.data.meshes.new(name); k.vertices.add(len(used)); k.vertices.foreach_set('co',q[used].astype(np.float32).ravel()); k.loops.add(p.size); k.loops.foreach_set('vertex_index',p.ravel().astype(np.int32)); k.polygons.add(len(p)); k.polygons.foreach_set('loop_start',np.arange(0,p.size,4,dtype=np.int32))
    k.uv_layers.new(name='UVMap').data.foreach_set('uv',uv.astype(np.float32).ravel()); k.attributes.new('set','INT','FACE').data.foreach_set('value',f[ok].astype(np.int32)); k.update(calc_edges=True); k.validate(); k.polygons.foreach_set('use_smooth',[True]*len(p))
    o=bpy.data.objects.new(name,k); sc.collection.objects.link(o); return o
hand,fine=cut(lo,'skin',.088),cut(hi,'fine',.086)
print('MESH',len(hand.data.polygons),len(fine.data.polygons)); bpy.data.objects.remove(body)
for n in FINGERS: print('JOINT',n,[q.round(4).tolist() for q in J[n]],[round(float(np.linalg.norm(J[n][k+1]-J[n][k])),4) for k in range(3)])
# ---- bones, weights
a=bpy.data.objects.new('arm',bpy.data.armatures.new('arm')); sc.collection.objects.link(a); only(a); bpy.ops.object.mode_set(mode='EDIT'); e=a.data.edit_bones
V=coords=lambda o:arr(o.data.vertices,'co',3).astype(float)
q=place(v[np.unique(polys[on&np.isin(fs,[12])])]); ring=q[(q[:,1]>.10)&(q[:,1]<.125)]; along=np.array(((ring[:,0].min()+ring[:,0].max())/2,(ring[:,1].min()+ring[:,1].max())/2,(ring[:,2].min()+ring[:,2].max())/2)); print('FOREARM',along); elbow=unit(along)*FORE
def bone(n,f,t,parent): b=e.new(n); b.head,b.tail,b.parent=f,t,parent; return b
fore=bone('fore',elbow,(0,0,0),None); palm=bone('hand',(0,0,0),J['middle'][0],fore)
for n in FINGERS:
    last=palm
    for k in range(3): last=bone(f'{n}_{k+1}',J[n][k],J[n][k+1],last)
bpy.ops.object.mode_set(mode='OBJECT')
only(hand,a); bpy.context.view_layer.objects.active=a; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
print('HEAT',len(hand.vertex_groups),sum(1 for x in hand.data.vertices if not x.groups))
bpy.ops.wm.save_as_mainfile(filepath=S+'/out/s1.blend')
# look
col=hand.data.color_attributes.new('c','FLOAT_COLOR','CORNER'); st=arr(hand.data.attributes['set'].data,'value',1,np.int32); rng=np.random.default_rng(2); pal=rng.random((200,4)); pal[:,3]=1; col.data.foreach_set('color',np.repeat(pal[st],4,0).astype(np.float32).ravel())
mat=bpy.data.materials.new('g'); mat.use_nodes=True; t=mat.node_tree; p=t.nodes['Principled BSDF']; at=t.nodes.new('ShaderNodeVertexColor'); at.layer_name='c'; mx=t.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.inputs[0].default_value=.35; mx.inputs[6].default_value=(.6,.5,.45,1); t.links.new(at.outputs[0],mx.inputs[7]); t.links.new(mx.outputs[2],p.inputs['Base Color']); p.inputs['Alpha'].default_value=1
hand.data.materials.append(mat)
red=bpy.data.materials.new('r'); red.use_nodes=True; rp=red.node_tree.nodes['Principled BSDF']; rp.inputs['Emission Color'].default_value=(1,0,0,1); rp.inputs['Emission Strength'].default_value=1
for n in FINGERS:
    for q in J[n]: bpy.ops.mesh.primitive_uv_sphere_add(radius=.002,location=q); bpy.context.object.data.materials.append(red)
fine.hide_render=True
sc.render.engine='CYCLES'; sc.cycles.samples=16; sc.render.resolution_x=sc.render.resolution_y=1000; w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.4,.42,.45,1)
s=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); s.data.energy=2.5; sc.collection.objects.link(s); s.rotation_euler=(.6,.4,0)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.type='ORTHO'
def shot(n,mid,d,size,up=None,near=None):
    d=Vector(d).normalized(); c.data.ortho_scale=size; c.data.clip_start=.001; c.location=Vector(mid)+d*.5; c.rotation_euler=d.to_track_quat('Z','Y').to_euler(); s.rotation_euler=(d+Vector((.5,.6,.5))).to_track_quat('Z','Y').to_euler(); sc.render.filepath=f'{S}/out/{n}.png'; bpy.ops.render.render(write_still=True)
shot('s1_a',(0,-.05,0),(0,0,1),.3); shot('s1_b',(0,-.05,0),(0,0,-1),.3); shot('s1_c',(0,-.05,0),(1,0,0.05),.3); shot('s1_d',J['index'][3],(0,0.1,1),.05)
