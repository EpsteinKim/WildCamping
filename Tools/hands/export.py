
import bpy,sys,os,math,numpy as np
from mathutils import Vector,Matrix
S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); from rig import *
OUT=sys.argv[sys.argv.index('--')+1]
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
sc=bpy.context.scene; R=Rig(S+'/out/rig.npz'); uv=np.load(S+'/out/uv.npy').astype(np.float32)
def only(*os): bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os]; bpy.context.view_layer.objects.active=os[0]
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def made(name,v,f,uvs):
    k=bpy.data.meshes.new(name); k.from_pydata([tuple(map(float,x)) for x in v],[],[tuple(map(int,p)) for p in f]); k.uv_layers.new(name='UVMap').data.foreach_set('uv',np.asarray(uvs,np.float32).ravel()); k.polygons.foreach_set('use_smooth',[True]*len(f)); k.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name)); o=bpy.data.objects.new(name,k); sc.collection.objects.link(o); return o
def weigh(o,W,names):
    for k,n in enumerate(names):
        g=o.vertex_groups.new(name=n)
        for i in np.flatnonzero(W[:,k]>0): g.add([int(i)],float(W[i,k]),'REPLACE')
def arm(side):
    m=np.array((side,1.,1.)); flip=lambda f:[tuple(p)[::-1] for p in f] if side<0 else [tuple(p) for p in f]
    a=bpy.data.objects.new('arm',bpy.data.armatures.new('arm')); sc.collection.objects.link(a); only(a); bpy.ops.object.mode_set(mode='EDIT'); e=a.data.edit_bones
    def bone(n,h,t,p): b=e.new(n); b.head,b.tail,b.parent=Vector(np.asarray(h,float)*m),Vector(np.asarray(t,float)*m),p; return b
    J=back(R.J); up=bone('upper',(0,FORE+UPPER,0),(0,FORE,0),None); fo=bone('fore',(0,FORE,0),(0,0,0),up); pa=bone('hand',(0,0,0),J[2,0],fo)
    for f,n in enumerate(F):
        l=pa
        for j in range(3): l=bone(f'{n}_{j+1}',J[f,j],J[f,j+1],l)
        bone(f'{n}_tip',J[f,3],J[f,3]*1.05-J[f,2]*.05,l).use_deform=False
    bpy.ops.object.mode_set(mode='OBJECT')
    v=back(R.v)*m; u=uv.reshape(-1,4,2); skin=made('skin',v,flip(R.polys),(u[:,::-1] if side<0 else u)); weigh(skin,R.W,R.names)
    skin.shape_key_add(name='Basis')
    for k,d in R.shapes.items(): s=skin.shape_key_add(name=k); s.data.foreach_set('co',(back(R.v+d)*m).astype(np.float32).ravel()); s.value=0
    d=np.load(S+'/out/sleeve.npz'); w=d['v'].astype(float); n,r=int(d['sides']),int(d['rings']); rows=w.reshape(r,n,3); ax=rows[:,:].mean(1,keepdims=True)
    # the simulated arm was round, this one is not: the cloth goes outside of it, lining and all
    skin_v=back(R.v)
    for i in range(r):
        if rows[i,:,1].mean()>.2: break
        c=ax[i,0]; q=skin_v[np.abs(skin_v[:,1]-rows[i,:,1].mean())<.006]-c; at=np.round(np.arctan2(q[:,2],q[:,0])/(2*math.pi)*72).astype(int)%72; far=np.zeros(72); np.maximum.at(far,at,np.hypot(q[:,0],q[:,2])); far=np.maximum(far,np.maximum(np.roll(far,1),np.roll(far,-1))); far=(np.roll(far,1)+2*far+np.roll(far,-1))/4
        d_=rows[i]-c; rr=np.hypot(d_[:,0],d_[:,2]); need=np.interp((np.arctan2(d_[:,2],d_[:,0])/(2*math.pi)*72)%72,np.arange(73),np.append(far,far[0]))+(.0035 if i<8 else .0045); rows[i,:,::2]+=d_[:,::2]*(np.maximum(1,need/rr)-1)[:,None]
    inn=[rows[0]+(ax[0]-rows[0])*np.array((1,0,1))*.03+np.array((0,-.0012,0))]+[rows[k]+(ax[k]-rows[k])*np.array((1,0,1))*.085 for k in (0,2,6,12)]; V=np.concatenate([np.stack(inn[::-1]),rows]); N=len(V)
    # hem: two pressed edges, a doubled strip between them
    f=[(i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n) for i in range(N-1) for j in range(n)]; U=[]
    along=[k/(r-1) for k in (12,6,2,0,0)]+[k/(r-1) for k in range(r)]   # the lining takes the cloth's own picture back up inside
    for i in range(N-1):
        for j in range(n): U+=[(j/n,along[i]),(j/n,along[i+1]),((j+1)/n,along[i+1]),((j+1)/n,along[i])]
    U=np.array(U).reshape(-1,4,2); coat=made('sleeve',V.reshape(-1,3)*m,flip(f),(U[:,::-1] if side<0 else U)); only(coat); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    y=np.array([x.co.y for x in coat.data.vertices]); t=ramp(y,FORE-.055,FORE+.055); weigh(coat,np.stack([t,1-t],1),['upper','fore'])
    coat.shape_key_add(name='Basis'); pad=np.zeros((len(inn)*n,3)); base=(V.reshape(-1,3)*m).astype(np.float32)
    for k,dv in np.load(S+'/out/bend.npz').items(): s=coat.shape_key_add(name='bend_'+k); s.data.foreach_set('co',(base+np.concatenate([pad,dv])*m).astype(np.float32).ravel()); s.value=0
    for o in (skin,coat): o.parent=a; o.modifiers.new('rig','ARMATURE').object=a
    name='arm_R' if side>0 else 'arm_L'; only(a,skin,coat); bpy.ops.export_scene.fbx(filepath=f'{OUT}/{name}.fbx',use_selection=True,object_types={'MESH','ARMATURE'},apply_scale_options='FBX_SCALE_UNITS',mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False,use_armature_deform_only=False,use_mesh_modifiers=False); print('HANDS',name,len(skin.data.polygons)*2,len(coat.data.polygons)*2,len(R.shapes))
    for o in (skin,coat,a): bpy.data.objects.remove(o)
arm(1); arm(-1)
