import bpy,sys,os,math,time,numpy as np
S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); import view; from rig import *
FORE,UPPER=.27,.3; CUFF=.040; TOP=FORE+UPPER; SIDES,RINGS=88,int(os.environ.get('RINGS','208')); PUSH=float(os.environ.get('PUSH','.06')); T0=time.time()
sc=view.scene(900,24)
def radius(y): return np.interp(y,(0,.045,.06,.09,.14,.22,.27,.34,.57),(.0285,.0288,.0315,.0365,.0410,.0450,.0465,.0490,.0560))
L=TOP-CUFF+PUSH; ys=CUFF+np.linspace(0,1,RINGS)*L; a=np.arange(SIDES)/SIDES*2*math.pi; rng=np.random.default_rng(4)
def shape(s): r=radius(CUFF+s*(TOP-CUFF)/L*1.0)*1.04; return r
v=np.array([(math.cos(t)*shape(y-CUFF)*1.05,y,math.sin(t)*shape(y-CUFF)*.95) for y in ys for t in a]); k=rng.normal(size=(26,8)); k[0]=k[-1]=0; yy,xx=np.meshgrid(np.linspace(0,25,RINGS),np.arange(SIDES)*8/SIDES,indexing='ij'); xx=(xx+yy*.35)%8; i,j=np.minimum(yy.astype(int),24),xx.astype(int)%8; e=lambda t:t*t*(3-2*t); p,q=e(yy-i),e(xx%1)
n=(k[i,j]*(1-p)+k[i+1,j]*p)*(1-q)+(k[i,(j+1)%8]*(1-p)+k[i+1,(j+1)%8]*p)*q; n[:8]=n[-6:]=0; rad=v*np.array((1,0,1)); v+=rad/np.linalg.norm(rad,axis=1,keepdims=True)*n.reshape(-1,1)*float(os.environ.get('START','.0055'))  # long slanting swells for the folds to start from, none in the hem
f=[(r*SIDES+s,(r+1)*SIDES+s,(r+1)*SIDES+(s+1)%SIDES,r*SIDES+(s+1)%SIDES) for r in range(RINGS-1) for s in range(SIDES)]
m=view.mat('cloth',(.11,.14,.12),.85); o=view.mesh('sleeve',v,f,m)
# the arm inside: wrist, forearm, elbow, upper arm, a little off the middle so the folds are not rings
ar=[(-.02,.024,.019),(.04,.026,.021),(.09,.031,.026),(.15,.036,.031),(.21,.038,.034),(.27,.037,.036),(.33,.039,.039),(.45,.044,.043),(.70,.048,.048)]; k=40; av=[]
for y in np.linspace(-.02,.70,90): rx,rz=(np.interp(y,[q[0] for q in ar],[q[i] for q in ar]) for i in (1,2)); av+=[(math.cos(2*math.pi*s/k)*rx+.002*math.sin(y*20),y,math.sin(2*math.pi*s/k)*rz+.0015) for s in range(k)]
arm=view.mesh('arm',av,[(r*k+s,(r+1)*k+s,(r+1)*k+(s+1)%k,r*k+(s+1)%k) for r in range(89) for s in range(k)],view.mat('skin',(.6,.42,.33),.5)); arm.modifiers.new('c','COLLISION'); arm.collision.thickness_outer=.0015; arm.collision.cloth_friction=14
g=o.vertex_groups.new(name='pin')
for r in list(range(0,8))+list(range(RINGS-6,RINGS)): g.add([r*SIDES+s for s in range(SIDES)],1,'REPLACE')
o.shape_key_add(name='Basis'); sk=o.shape_key_add(name='push'); q=v.copy(); far=np.repeat(np.arange(RINGS)>=RINGS-6,SIDES); q[far,1]-=PUSH; tw=.10; c,s=math.cos(tw),math.sin(tw); x=q[far].copy(); q[far,0]=x[:,0]*c-x[:,2]*s; q[far,2]=x[:,0]*s+x[:,2]*c
sk.data.foreach_set('co',q.astype(np.float32).ravel()); sk.value=0; sk.keyframe_insert('value',frame=1); sk.value=1; sk.keyframe_insert('value',frame=70)
cl=o.modifiers.new('cloth','CLOTH'); s_=cl.settings; s_.quality=10; s_.mass=.25; s_.air_damping=2; s_.tension_stiffness=s_.compression_stiffness=40; s_.shear_stiffness=20; s_.bending_stiffness=float(os.environ.get('BEND','500')); s_.bending_damping=.6; s_.vertex_group_mass='pin'; s_.effector_weights.gravity=.6
cc=cl.collision_settings; cc.collision_quality=4; cc.distance_min=.0015; cc.use_self_collision=True; cc.self_distance_min=.0014
cl.point_cache.frame_start,cl.point_cache.frame_end=1,95
for fr in range(1,96): sc.frame_set(fr)
dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg).to_mesh(); w=np.empty(len(e.vertices)*3,np.float32); e.vertices.foreach_get('co',w); w=w.reshape(-1,3); print('SLEEVE',round(time.time()-T0,1),'s',w.min(0),w.max(0)); np.savez(S+'/out/sleeve.npz',v=w,sides=SIDES,rings=RINGS)
bpy.data.objects.remove(o); o=view.mesh('sleeve2',w,f,m); mid=(0,.16,0)
view.shot('sl0',mid,(0,0,1),.32,sun=(.9,.2,.3)); view.shot('sl1',mid,(1,-.5,.6),.32,sun=(-.2,.3,.9)); view.shot('sl2',(0,.08,0),(.3,-1,.6),.2,sun=(.8,.5,.4))
