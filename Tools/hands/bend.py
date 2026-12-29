import bpy,sys,os,math,time,numpy as np
# The sleeve over a bent elbow: from the relaxed sleeve of sleeve.py the arm bends to 110 degrees as cloth, resting at 30, 70 and 110 so that it settles, towards the thumb's side (Arm.cs turns the forearm so). What the cloth does beyond the turning of its two bones becomes a shape, one at each stop.
# Down is where it is as one fishes: the upper arm forward, the forearm raised from it, so the slack hangs on the outside of the bend and under the forearm. The point of the elbow is a bone and stands out.
S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); import view
FORE,UPPER,STOPS=.27,.3,{62:30,124:70,186:110}; T0=time.time()
D=np.load(S+'/out/sleeve.npz'); v=D['v'].astype(float); SIDES,RINGS=int(D['sides']),int(D['rings'])
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def turn(axis,a): x,y,z=axis; K=np.array(((0,-z,y),(z,0,-x),(-y,x,0))); return np.eye(3)+math.sin(a)*K+(1-math.cos(a))*K@K
E_=np.array((0,FORE,0)); out={}
for d in ((1,0,0),):
    sc=view.scene(900,24); axis=np.cross((0,-1,0),d); f=[(r*SIDES+s,(r+1)*SIDES+s,(r+1)*SIDES+(s+1)%SIDES,r*SIDES+(s+1)%SIDES) for r in range(RINGS-1) for s in range(SIDES)]
    a=bpy.data.objects.new('a',bpy.data.armatures.new('a')); sc.collection.objects.link(a); bpy.context.view_layer.objects.active=a; bpy.ops.object.mode_set(mode='EDIT'); u=a.data.edit_bones.new('upper'); u.head,u.tail=(0,FORE+UPPER,0),(0,FORE,0); w=a.data.edit_bones.new('fore'); w.head,w.tail=(0,FORE,0),(0,0,0); w.parent=u; bpy.ops.object.mode_set(mode='POSE')
    b=a.pose.bones['fore']; b.rotation_mode='AXIS_ANGLE'; ax=np.array(a.data.bones['fore'].matrix_local.to_3x3()).T@axis
    for fr,g in ((1,0),(30,math.radians(30)),(62,math.radians(30)),(92,math.radians(70)),(124,math.radians(70)),(154,math.radians(110)),(186,math.radians(110))): b.rotation_axis_angle=(g,*ax); b.keyframe_insert('rotation_axis_angle',frame=fr)
    bpy.ops.object.mode_set(mode='OBJECT')
    def rigged(o,lo,hi):
        y=np.array([p.co.y for p in o.data.vertices]); t=ramp(y,lo,hi)
        for n,W in (('upper',t),('fore',1-t)):
            g=o.vertex_groups.new(name=n); [g.add([int(i)],float(W[i]),'REPLACE') for i in np.flatnonzero(W>0)]
        o.modifiers.new('rig','ARMATURE').object=a; return t
    o=view.mesh('sleeve',v,f,view.mat('cloth',(.11,.14,.12),.85)); t=rigged(o,FORE-.055,FORE+.055)
    ar=[(-.02,.024,.019),(.04,.026,.021),(.09,.031,.026),(.15,.034,.029),(.21,.030,.029),(.27,.025,.028),(.33,.030,.031),(.45,.042,.041),(.70,.047,.047)]; k=40; av=[]
    for y in np.linspace(-.02,.70,90): rx,rz=(np.interp(y,[q[0] for q in ar],[q[i] for q in ar]) for i in (1,2)); av+=[(math.cos(2*math.pi*s/k)*rx,y,math.sin(2*math.pi*s/k)*rz+.0015) for s in range(k)]
    av=[(x-.009*math.exp(-((y-FORE)/.022)**2)*max(0,-x/.025)**2,y,z) for x,y,z in av]
    arm=view.mesh('arm',av,[(r*k+s,(r+1)*k+s,(r+1)*k+(s+1)%k,r*k+(s+1)%k) for r in range(89) for s in range(k)],view.mat('skin',(.6,.42,.33),.5)); rigged(arm,FORE-.025,FORE+.025); arm.modifiers.new('c','COLLISION'); arm.collision.thickness_outer=.0012; arm.collision.cloth_friction=2
    g=o.vertex_groups.new(name='pin')
    for r in list(range(0,14))+list(range(RINGS-10,RINGS)): g.add([r*SIDES+s for s in range(SIDES)],1,'REPLACE')
    cl=o.modifiers.new('cloth','CLOTH'); s_=cl.settings; s_.quality=14; s_.mass=.25; s_.air_damping=2; s_.tension_stiffness=s_.compression_stiffness=30; s_.shear_stiffness=12; s_.bending_stiffness=250; s_.bending_damping=.6; s_.vertex_group_mass='pin'; s_.effector_weights.gravity=1; sc.gravity=tuple(9.81*(-np.array(d)*.9+np.array((0,-.43,0))))
    cc=cl.collision_settings; cc.collision_quality=4; cc.distance_min=.0012; cc.use_self_collision=True; cc.self_distance_min=.0012; cl.point_cache.frame_start,cl.point_cache.frame_end=1,186
    for fr in range(1,187):
        sc.frame_set(fr)
        if fr not in STOPS: continue
        name,A=f'bend_{STOPS[fr]}',math.radians(STOPS[fr])
        e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); q=np.empty(len(e.vertices)*3,np.float32); e.vertices.foreach_get('co',q); q=q.reshape(-1,3).astype(float)
        # back through the blend of the two bones, as the game bends it
        M=t[:,None,None]*np.eye(3)+(1-t)[:,None,None]*turn(axis,A); rest=np.linalg.solve(M,(q-E_)[...,None])[...,0]+E_; delta=rest-v; near=ramp(v[:,1],.07,.13)*(1-ramp(v[:,1],.46,.53)); delta*=near[:,None]; far=np.linalg.norm(delta,axis=1,keepdims=True); delta*=np.minimum(1,.06/np.maximum(far,1e-9))
        out[name]=delta; print('BEND',name,round(time.time()-T0,1),'s','most mm',round(1000*far.max(),1),'mean',round(1000*far.mean(),2),flush=True)
        view.shot(name,tuple(E_+np.array(d)*.05),tuple(np.array(axis)*.8+np.array(d)*.5+np.array((0,.1,0))),.42,sun=(.6,.5,.4))
np.savez(S+'/out/bend.npz',**out)
