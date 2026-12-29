
import bpy,sys,os,math,numpy as np
from mathutils import Vector,Matrix
S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); from rig import *
from coarse import PICK,HALF,eased,soft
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
CUFF=.040; TW=(.19,.11,.03); CMC=dict(ring=(.012,-.004,.018),little=(.020,-.006,.016))   # the forearm turns by thirds; HandShape.Heel in the game
def turned(y,most):
    """How the turn of the hand is shared out along the forearm: weights for fore, twist_1..3."""
    s=np.interp(y,(.02,.11,.19,.25),(1,2/3,1/3,0))*most*3; return np.maximum(0,1-np.abs(s[:,None]-np.arange(4)))
def arm(side):
    m=np.array((side,1.,1.)); flip=lambda f:[tuple(p)[::-1] for p in f] if side<0 else [tuple(p) for p in f]
    a=bpy.data.objects.new('arm',bpy.data.armatures.new('arm')); sc.collection.objects.link(a); only(a); bpy.ops.object.mode_set(mode='EDIT'); e=a.data.edit_bones
    def bone(n,h,t,p): b=e.new(n); b.head,b.tail,b.parent=Vector(np.asarray(h,float)*m),Vector(np.asarray(t,float)*m),p; return b
    J=back(R.J); up=bone('upper',(0,FORE+UPPER,0),(0,FORE,0),None); last=bone('fore',(0,FORE,0),(0,TW[0],0),up)
    for k in range(3): last=bone(f'twist_{k+1}',(0,TW[k],0),(0,(TW+(0.,))[k+1],0),last)
    pa=bone('hand',(0,0,0),J[2,0],last); palms={n:bone('palm_'+n,back(np.array(CMC[n])),J[F.index(n),0],pa) for n in CMC}
    for f,n in enumerate(F):
        l=palms.get(n,pa)
        for j in range(3): l=bone(f'{n}_{j+1}',J[f,j],J[f,j+1],l)
        bone(f'{n}_tip',J[f,3],J[f,3]*1.05-J[f,2]*.05,l).use_deform=False
    bpy.ops.object.mode_set(mode='OBJECT')
    # ---- the hand: what lies more than 2 cm inside the cuff is left out
    keep=back(R.v)[R.polys].mean(1)[:,1]<.061; P=R.polys[keep]; used,ix=np.unique(P,return_inverse=True); P=ix.reshape(-1,4); g=R.v[used]; v=back(g)*m; u=uv.reshape(-1,4,2)[keep]
    names=[n for n in R.names if n!='fore']+['palm_ring','palm_little','fore','twist_1','twist_2','twist_3']; W=np.zeros((len(g),len(names))); W0=R.W[used]
    for k,n in enumerate(R.names):
        if n!='fore': W[:,names.index(n)]=W0[:,k]
    W[:,-4:]=W0[:,R.names.index('fore')][:,None]*turned(v[:,1],1)
    # the outer edge of the palm goes with its two bones, so that it can hollow
    h=W[:,names.index('hand')].copy(); deep=ramp(g[:,2],.012,.055); li=ramp(g[:,0],.024,.042)*deep; ri=ramp(g[:,0],.004,.022)*deep*(1-li); W[:,names.index('palm_little')]=h*li; W[:,names.index('palm_ring')]=h*ri; W[:,names.index('hand')]=h*(1-li-ri)
    k4=np.sort(W,1)[:,-4][:,None]; W[W<np.maximum(k4,.004)]=0; W/=W.sum(1,keepdims=True)
    skin=made('skin',v,flip(P),(u[:,::-1] if side<0 else u)); weigh(skin,W,names)
    skin.shape_key_add(name='Basis')
    for k,d in R.shapes.items(): s=skin.shape_key_add(name=k); s.data.foreach_set('co',(back(g+d[used])*m).astype(np.float32).ravel()); s.value=0
    # flesh pressed flat by what this hand holds (press.py)
    D=np.load(S+'/out/press.npz')
    for k in (('rod','fly') if side>0 else ('crank','line')): s=skin.shape_key_add(name='press_'+k); s.data.foreach_set('co',(back(g+D[k][used])*m).astype(np.float32).ravel()); s.value=0
    # what the hold hides from the light (shade.py): one channel for each, and the thing's own shade as shells, which Arm hangs on the hand
    H=np.load(S+'/out/shade.npz'); held=('rod','fly') if side>0 else ('crank','line'); c=np.ones((len(used),4),np.float32); c[:,0],c[:,1]=H[held[0]][used],H[held[1]][used]; skin.data.color_attributes.new('held','BYTE_COLOR','POINT').data.foreach_set('color',c.ravel())
    shells=[]
    for k in held:
        if k+'_v' in H: x=H[k+'_f']; o=made('shade_'+k,back(H[k+'_v'])*m,flip(x),np.zeros((len(x)*4,2))); c=np.ones((len(H[k+'_a']),4),np.float32); c[:,0]=H[k+'_a']; o.data.color_attributes.new('held','BYTE_COLOR','POINT').data.foreach_set('color',c.ravel()); shells.append(o)
    # ---- the sleeve, from the grid of the simulated one: cloth.py puts what is lost into its picture
    d=np.load(S+'/out/sleeve.npz'); n,r=int(d['sides']),int(d['rings']); w=soft(eased(d['v'],r,n),r,n); rows=w.reshape(r,n,3); ax=rows.mean(1,keepdims=True)
    # the simulated arm was round, this one is not: the cloth goes outside of it, lining and all
    skin_v=back(R.v)
    for i in range(r):
        if rows[i,:,1].mean()>.2: break
        c=ax[i,0]; q=skin_v[np.abs(skin_v[:,1]-rows[i,:,1].mean())<.006]-c; at=np.round(np.arctan2(q[:,2],q[:,0])/(2*math.pi)*72).astype(int)%72; far=np.zeros(72); np.maximum.at(far,at,np.hypot(q[:,0],q[:,2])); far=np.maximum(far,np.maximum(np.roll(far,1),np.roll(far,-1))); far=(np.roll(far,1)+2*far+np.roll(far,-1))/4
        d_=rows[i]-c; rr=np.hypot(d_[:,0],d_[:,2]); need=np.interp((np.arctan2(d_[:,2],d_[:,0])/(2*math.pi)*72)%72,np.arange(73),np.append(far,far[0]))+(.0035 if i<8 else .0045); rows[i,:,::2]+=d_[:,::2]*(np.maximum(1,need/rr)-1)[:,None]
        # The hem lies on the wrist's own oval, six tenths of the way in from the round ring it was pinned in, and is no even line: worn cloth waves as its folds run out.
        rr=np.maximum(need,rr); an=np.arctan2(d_[:,2],d_[:,0]); on=math.exp(-((rows[i,:,1].mean()-CUFF)/.03)**2); wave=.0011*np.cos(4*an+1.3)+.0009*np.cos(7*an+.4)+.0020
        rows[i,:,::2]+=d_[:,::2]*(on*(np.maximum(.4*(rr-need)+wave,0)-(rr-need))/np.hypot(d_[:,0],d_[:,2]))[:,None]; rows[i,:,1]+=on*(.0030*np.sin(2*an+2.2)+.0016*np.sin(5*an+1))
    # The elbow bends: the sleeve is drawn up the forearm, up to 8 mm, and what lies between gathers, its folds up to 1.7 times as deep (at 110 degrees).
    yy=rows[...,1]; rad=np.hypot(*(rows-ax)[...,::2].transpose(2,0,1)); even=rad.copy()
    for k in range(60): q=np.pad(even,((1,1),(0,0)),'edge'); even=.25*q[:-2]+.5*even+.25*q[2:]
    fold=rad-even
    for k in range(3): q=np.pad(fold,((1,1),(0,0)),'edge'); fold=.25*q[:-2]+.5*fold+.25*q[2:]; fold=.5*fold+.25*np.roll(fold,1,1)+.25*np.roll(fold,-1,1)   # broad ones only: the fine ones came out as corners in the outline
    fold=fold*ramp(yy,.05,.09)*(1-ramp(yy,.24,.31)); outward=(rows-ax)*np.array((1,0,1))/rad[...,None]; draw=1-ramp(yy,.06,.27)
    print('FOLD mm deepest',round(1000*float(np.abs(fold).max()),1),'mean',round(1000*float(np.abs(fold).mean()),2))
    gather={f'bend_{a}':outward*(fold*g)[...,None]+(draw*u)[...,None]*np.array((0,1,0)) for a,g,u in ((30,.1,.001),(70,.4,.0045),(110,.7,.008))}
    hang=np.exp(-(np.maximum(yy-CUFF,0)/.045)**2)*.0028   # by how far the cuff drops: slack below, touching above. Arm.cs turns it to where down is
    pick=np.array(PICK); rows=rows[pick][:,::HALF]; ax=ax[pick]; N0=n//HALF; hang=hang[pick][:,::HALF]; bends={k:(x.reshape(r,n,3)+gather[k])[pick][:,::HALF] for k,x in np.load(S+'/out/bend.npz').items()}; n=N0
    lining=[(0,-.0012,.03),(0,0,.085),(2,0,.085),(4,0,.085)]; inn=[rows[k]+(ax[k]-rows[k])*np.array((1,0,1))*t+np.array((0,y,0)) for k,y,t in lining]; V=np.concatenate([np.stack(inn[::-1]),rows]); N=len(V)
    # hem: two pressed edges, a doubled strip between them
    f=[(i*n+j,(i+1)*n+j,(i+1)*n+(j+1)%n,i*n+(j+1)%n) for i in range(N-1) for j in range(n)]; U=[]
    along=[pick[4]/(r-1),pick[2]/(r-1),.9/(r-1),.4/(r-1)]+[k/(r-1) for k in pick]   # the lining takes the cloth's own picture back up inside
    for i in range(N-1):
        for j in range(n): U+=[(j/n,along[i]),(j/n,along[i+1]),((j+1)/n,along[i+1]),((j+1)/n,along[i])]
    U=np.array(U).reshape(-1,4,2); coat=made('sleeve',V.reshape(-1,3)*m,flip(f),(U[:,::-1] if side<0 else U)); only(coat); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    y=np.array([x.co.y for x in coat.data.vertices]); t=ramp(y,FORE-.055,FORE+.055); W=np.concatenate([t[:,None],(1-t)[:,None]*turned(y,.85)],1); weigh(coat,W,['upper','fore','twist_1','twist_2','twist_3'])
    coat.shape_key_add(name='Basis'); base=(V.reshape(-1,3)*m).astype(np.float32)
    for k,x in bends.items(): s=coat.shape_key_add(name=k); s.data.foreach_set('co',(base+np.concatenate([x[[k for k,_,_ in lining[::-1]]],x]).reshape(-1,3)*m).astype(np.float32).ravel()); s.value=0
    drop=np.concatenate([hang[[k for k,_,_ in lining[::-1]]],hang]).reshape(-1,1)
    for k,way in (('hang_x',(1,0,0)),('hang_z',(0,0,1))): s=coat.shape_key_add(name=k); s.data.foreach_set('co',(base+drop*np.array(way)).astype(np.float32).ravel()); s.value=0
    # In centimetres: Unity works out the normals of a shape from the numbers in the file. In metres, with triangles of half a millimetre, a third of a nail's came out flipped and stood on it as dark spots.
    for o in (a,skin,coat,*shells): only(o); o.scale=(100,)*3; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    sc.unit_settings.scale_length=.01
    for o in shells: o.parent=a
    for o in (skin,coat): o.parent=a; o.modifiers.new('rig','ARMATURE').object=a
    name='arm_R' if side>0 else 'arm_L'; only(a,skin,coat,*shells)
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/{name}.fbx',use_selection=True,object_types={'MESH','ARMATURE'},apply_scale_options='FBX_SCALE_UNITS',mesh_smooth_type='OFF',add_leaf_bones=False,colors_type='LINEAR',bake_anim=False,use_armature_deform_only=False,use_mesh_modifiers=False); print('HANDS',name,len(skin.data.polygons)*2,len(coat.data.polygons)*2,len(R.shapes))
    if side>0: bpy.ops.wm.save_as_mainfile(filepath=S+'/out/arm.blend',copy=True)
    for o in (skin,coat,a,*shells): bpy.data.objects.remove(o)
arm(1); arm(-1)
