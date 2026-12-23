import bpy,sys,os,math,time,numpy as np
from mathutils import Vector,Matrix
S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); from rig import *
SIZE=int(os.environ.get('SIZE','4096')); OUT=S+'/tex'; T0=time.time()
bpy.ops.wm.open_mainfile(filepath=S+'/out/s2.blend'); sc=bpy.context.scene; hand,fine=bpy.data.objects['skin'],bpy.data.objects['fine']
def arr(col,at,n,t=np.float32): a=np.empty(len(col)*n,t); col.foreach_get(at,a); return a.reshape(-1,n) if n>1 else a
co=lambda o:arr(o.data.vertices,'co',3).astype(float)
def put(o,v): o.data.vertices.foreach_set('co',np.asarray(v,np.float32).ravel()); o.data.update()
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def only(*os): bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os]; bpy.context.view_layer.objects.active=os[0]
def log(*a): print('T3',round(time.time()-T0,1),*a,flush=True)
hand.modifiers.clear(); hand.parent=None; fine.modifiers.clear()
# ---- UV: the back, the palm and the wrist, packed again to fill the square
only(hand); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True,margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
uv=arr(hand.data.uv_layers[0].data,'uv',2); log('UV',uv.min(0),uv.max(0)); np.save(S+'/out/uv.npy',uv)
# ---- the scan, laid over the new hand bone by bone; only its creases are used
SC,FO=.19/661,.27; WR=(672,1055)
JP={'thumb':((880,945),(1003,795),(1086,663),(1200,556)),'index':((812,622),(882,365),(906,238),(918,104)),'middle':((667,640),(680,350),(684,203),(687,66)),'ring':((556,660),(512,420),(484,279),(487,147)),'little':((452,700),(362,525),(330,448),(318,340))}
before=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.environ['HANDS_SCAN']); new=[o for o in bpy.data.objects if o not in before]; scan=next(o for o in new if o.type=='MESH'); only(scan); bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(); photo=next(i for i in bpy.data.images if i.size[0]>500); log('PHOTO',photo.name,tuple(photo.size))
p=co(scan); mid=(p.min(0)+p.max(0))/2
def under(px,b=.5):
    x,z=mid[0]+(px[0]-750)/1.5,mid[2]-(px[1]-750)/1.5; a=scan.ray_cast(Vector((x,mid[1]-900,z)),Vector((0,1,0))); c=scan.ray_cast(Vector((x,mid[1]+900,z)),Vector((0,-1,0))); return np.array((x,a[1].y+(c[1].y-a[1].y)*b,z)),(c[1].y-a[1].y)/2
at={}
for n,q in JP.items():
    for k,pt in enumerate(q): inner=pt if k<3 else tuple(np.array(pt)*.88+np.array(q[2])*.12); c,r=under(inner,.55 if k<3 else .5); at[n,k]=(c+((c-at[n,2][0])*.13 if k==3 else 0),r)
w0=under(WR)[0]; tn=np.array(((1,0,0),(0,0,-1),(0,1,0)),float)*SC; pl=lambda q:tn@(q-w0); sv=(p-w0)@tn.T
sj={n:[pl(at[n,k][0]) for k in range(4)] for n in F}; sr={n:[at[n,k][1]*SC for k in range(4)] for n in F}
R=Rig(S+'/out/rig.npz'); nj={n:[back(R.J[f,k]) for k in range(4)] for f,n in enumerate(F)}
fs=arr(fine.data.attributes['set'].data,'value',1,np.int32); fp=arr(fine.data.loops,'vertex_index',1,np.int32).reshape(-1,4); fv=co(fine); fc=fv[fp].mean(1); fnm=np.cross(fv[fp[:,2]]-fv[fp[:,0]],fv[fp[:,3]]-fv[fp[:,1]]); fnm/=np.linalg.norm(fnm,axis=1,keepdims=True)
NAIL=dict(thumb=83,index=79,middle=75,ring=71,little=67); nail={}; 
for n in F: m=fs==NAIL[n]; nail[n]=(fc[m].mean(0),unit(fnm[m].mean(0)))
if (nail['middle'][1][2])<0: nail={n:(a,-b) for n,(a,b) in nail.items()}
log('NAILS',{n:(np.round(a,3).tolist(),np.round(b,2).tolist()) for n,(a,b) in nail.items()})
def nr(n,k):  # the new finger's radius at a joint
    f=F.index(n); a,b=nj[n][max(0,k-1)],nj[n][min(3,k+1)]; return 0
hv=co(hand); lowW=R.W; radius={}
for f,n in enumerate(F):
    for j in range(3):
        m=lowW[:,R.names.index(f'{n}_{j+1}')]>.55; a,b=nj[n][j],nj[n][j+1]; radius[n,j]=np.median(np.linalg.norm(np.cross(hv[m]-a,unit(b-a)),axis=1))
sup=lambda n:np.array((.75,0,.65)) if n=='thumb' else np.array((0,0,1.))
segs=[]
def fr(a,b,u): y=unit(b-a); z=unit(u-y*(u@y)); return np.stack([np.cross(y,z),y,z],1)
for n in F:
    for j in range(3):
        if n=='thumb' and j==0: rr=1.0
        else: rr=radius[n,j]/max(.5*(sr[n][j]+sr[n][j+1])*.93,1e-4)
        segs.append((sj[n][j],sj[n][j+1],nj[n][j],nj[n][j+1],sup(n),nail[n][1] if j or n=='thumb' else unit(nail[n][1]+np.array((0,0,1.5))),np.clip(rr,.7,1.4),.5*(sr[n][j]+sr[n][j+1])))
    if n!='thumb': segs.append((np.zeros(3)+(sj[n][0]*np.array((.35,0,.3))),sj[n][0],nj[n][0]*np.array((.35,0,.3)),nj[n][0],np.array((0,0,1.)),np.array((0,0,1.)),1.,.014))
segs.append((np.array((0,.09,0)),np.zeros(3),np.array((0,.09,0)),np.zeros(3),np.array((0,0,1.)),np.array((0,0,1.)),1.,.02))
sw=np.zeros((len(sv),len(segs))); moved=np.zeros((len(sv),len(segs),3))
for k,(a,b,c,d,u,U,rr,rad) in enumerate(segs):
    t=np.clip((sv-a)@(b-a)/((b-a)@(b-a)),0,1); dist=np.linalg.norm(sv-a-t[:,None]*(b-a),axis=1); sw[:,k]=np.exp(-(dist/(rad*.55))**2)+1e-9
    A,B=fr(a,b,u),fr(c,d,U); D=np.diag((rr,np.linalg.norm(d-c)/np.linalg.norm(b-a),rr)); moved[:,k]=(sv-a)@(B@D@A.T).T+c
sw/=sw.sum(1,keepdims=True); put(scan,(sw[...,None]*moved).sum(1))
md=scan.modifiers.new('s','SHRINKWRAP'); md.target=hand; md.wrap_method='NEAREST_SURFACEPOINT'; md.offset=.0002; md.wrap_mode='ABOVE_SURFACE'
log('scan laid')
# ---- bakes
sc.render.engine='CYCLES'; sc.cycles.samples=1; sc.cycles.use_denoising=False
def emit(o,make):
    m=bpy.data.materials.new('b'); m.use_nodes=True; t=m.node_tree; e=t.nodes.new('ShaderNodeEmission'); t.links.new(make(t),e.inputs[0]); t.links.new(e.outputs[0],next(x for x in t.nodes if x.type=='OUTPUT_MATERIAL').inputs[0]); o.data.materials.clear(); o.data.materials.append(m); return m
def target(m,name,fl=True):
    i=bpy.data.images.new(name,SIZE,SIZE,float_buffer=fl); i.colorspace_settings.name='Non-Color'; t=m.node_tree; n=t.nodes.new('ShaderNodeTexImage'); n.image=i; t.nodes.active=n; n.select=True; return i
def read(i): a=np.empty(SIZE*SIZE*4,np.float32); i.pixels.foreach_get(a); return a.reshape(SIZE,SIZE,4)
def position(t): return t.nodes.new('ShaderNodeNewGeometry').outputs['Position']
m=emit(hand,position); i=target(m,'pos'); only(hand); bpy.ops.object.bake(type='EMIT',margin=6); a=read(i); pos=a[...,:3].copy(); log('pos')
i=target(m,'nrmO'); bpy.ops.object.bake(type='NORMAL',normal_space='OBJECT',margin=6); on=read(i)[...,:3]*2-1; log('object normal')
hit=np.linalg.norm(pos,axis=-1)>1e-6
i=target(m,'nrm'); only(fine,hand); bpy.context.view_layer.objects.active=hand; bpy.ops.object.bake(type='NORMAL',use_selected_to_active=True,cage_extrusion=.0015,max_ray_distance=.004,margin=6); tn_=read(i)[...,:3]*2-1; log('fine normal')
def tex(t): n=t.nodes.new('ShaderNodeTexImage'); n.image=photo; return n.outputs[0]
photo.colorspace_settings.name='Non-Color'; emit(scan,tex); i=target(m,'scan'); only(scan,hand); bpy.context.view_layer.objects.active=hand; bpy.ops.object.bake(type='EMIT',use_selected_to_active=True,cage_extrusion=.004,max_ray_distance=.02,margin=6); scn=read(i)[...,:3].copy(); log('scan colour')
# thickness: how far a ray goes into the flesh
from mathutils.bvhtree import BVHTree
tri=BVHTree.FromPolygons([tuple(x) for x in hv],[tuple(int(k) for k in q) for q in R.polys]); vn=arr(hand.data.vertices,'normal',3).astype(float); th=np.array([(lambda h:h[3] if h[3] else .03)(tri.ray_cast(Vector(q-n*.0008),Vector(-n))) for q,n in zip(hv,vn)])
c=hand.data.color_attributes.new('thick','FLOAT_COLOR','POINT'); q=np.ones((len(hv),4),np.float32); q[:,:3]=np.clip(th/.03,0,1)[:,None]; c.data.foreach_set('color',q.ravel())
def vc(t): n=t.nodes.new('ShaderNodeVertexColor'); n.layer_name='thick'; return n.outputs[0]
m=emit(hand,vc); i=target(m,'thick'); only(hand); bpy.ops.object.bake(type='EMIT',margin=6); thick=read(i)[...,0].copy(); log('thickness')
np.savez(S+f'/out/bakes{SIZE}.npz',pos=pos.astype(np.float32),on=on.astype(np.float32),tn=tn_.astype(np.float32),scn=scn,thick=thick,hit=hit); import json
json.dump({n:(a.tolist(),b.tolist()) for n,(a,b) in nail.items()},open(S+'/out/nail.json','w'))
hand.data.color_attributes.remove(hand.data.color_attributes['thick'])
bpy.ops.wm.save_as_mainfile(filepath=S+'/out/s3.blend')
j=bpy.data.images.new('o',SIZE,SIZE); j.colorspace_settings.name='Non-Color'; q=np.ones((SIZE,SIZE,4),np.float32); q[...,:3]=scn; j.pixels.foreach_set(q.ravel()); j.file_format='JPEG'; j.filepath_raw=S+'/out/scan_on.jpg'; j.save(); q[...,:3]=np.clip(tn_*.5+.5,0,1); j.pixels.foreach_set(q.ravel()); j.filepath_raw=S+'/out/tn.jpg'; j.save(); log('done')
