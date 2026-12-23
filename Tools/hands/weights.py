import os,sys
import bpy,os,sys,numpy as np,math
S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); import rig; from rig import *
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
bpy.ops.wm.open_mainfile(filepath=S+'/out/s1.blend'); hand,fine,a=(bpy.data.objects[k] for k in ('skin','fine','arm'))
def co(o): x=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',x); return x.reshape(-1,3).astype(float)
v=co(hand); names=[g.name for g in hand.vertex_groups]; W=np.zeros((len(v),len(names)))
for x in hand.data.vertices:
    for g in x.groups: W[x.index,g.group]=g.weight
E=np.array([e.vertices[:] for e in hand.data.edges]); ea,eb=E.T
def smooth(X,k,w=.5,mask=None):
    for _ in range(k):
        s,c=np.zeros_like(X),np.zeros(len(X)); np.add.at(s,ea,X[eb]); np.add.at(s,eb,X[ea]); np.add.at(c,ea,1); np.add.at(c,eb,1); Y=X+w*(s/c[:,None]-X); X=Y if mask is None else X+(Y-X)*mask[:,None]
    return X
J=np.array([[a.data.bones[f'{n}_{k+1}'].head_local[:] for k in range(3)]+[a.data.bones[f'{n}_3'].tail_local[:]] for n in F]); el=np.array(a.data.bones['fore'].head_local)
# straighten the wrist: the forearm turned about it, in step with a soft ramp, on both meshes
turn=between(el,(0,1,0)); ax=np.array((turn[2,1]-turn[1,2],turn[0,2]-turn[2,0],turn[1,0]-turn[0,1])); ang=math.degrees(math.acos((np.trace(turn)-1)/2)); print('WRIST bent',ang)
def bent(q):
    t=ramp(q[:,1],-.014,.034); k=unit(ax); th=np.radians(ang)*t; c,s_=np.cos(th)[:,None],np.sin(th)[:,None]; return q*c+np.cross(k,q)*s_+k*(q@k)[:,None]*(1-c)
f_,h_=names.index('fore'),names.index('hand')
v2=bent(v); t=ramp(v2[:,1],-.016,.026); W[:,f_]=0; r=W.sum(1); W[r<1e-6,h_]=1; W/=W.sum(1,keepdims=True); W*=(1-t)[:,None]; W[:,f_]=t
W=smooth(W,4); k4=np.sort(W,1)[:,-4][:,None]; W[W<np.maximum(k4,.01)]=0; W/=W.sum(1,keepdims=True)
slim=lambda q: q*np.stack([1-.15*ramp(q[:,1],.060,.110),np.ones(len(q)),1-.15*ramp(q[:,1],.060,.110)],1)  # what the cuff hides stays inside it
v2=slim(v2)
G,JG=proportioned(game(v2),W,names,game(J)); f2=slim(bent(co(fine))); from mathutils.kdtree import KDTree; kd=KDTree(len(v2)); [kd.insert(c,i) for i,c in enumerate(v2.tolist())]; kd.balance(); go=back(G)-v2
def carried(p): q=kd.find_n(p,4); w=np.array([1/(d+1e-5) for *_,d in q]); return (go[[i for _,i,_ in q]]*w[:,None]).sum(0)/w.sum()
f2=f2+np.array([carried(p) for p in f2.tolist()]); v2=back(G)
for o,q in ((hand,v2),(fine,f2)): o.data.vertices.foreach_set('co',q.astype(np.float32).ravel()); o.data.update()
polys=np.array([p.vertices[:] for p in hand.data.polygons])
np.savez(S+'/out/rig.npz',v=G,W=W,names=names,J=JG,polys=polys)
R=Rig(S+'/out/rig.npz')
# ---- shapes for each bent joint: linear skinning loses flesh there; the goal turns every point about the joint by its own share
shapes={}
base=straight()
def normals(q):
    n=np.zeros_like(q); fn=np.cross(q[polys[:,2]]-q[polys[:,0]],q[polys[:,3]]-q[polys[:,1]])
    for k in range(4): np.add.at(n,polys[:,k],-fn)
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12)
s0,_=R.skin(base,False); sign=1 if (normals(s0)*(s0-s0.mean(0))).sum()>0 else -1
for f,n in enumerate(F):
    for j in range(3):
        if n=='thumb' and j==0: continue
        A=FULL[j]; P={k:(x[0],list(x[1])) for k,x in base.items()}; P[n][1][j]=A
        lin,pts=R.skin(P,False); flat,_=R.skin(base,False); fr,_=R.frames(P); f0,p0=R.frames(base)
        below=[names.index(f'{n}_{q+1}') for q in range(j,3)]; share=W[:,below].sum(1)
        T=look(P[n][0],UP(n)); at=p0[n][j]; x=T[:,0]; T0=T
        d=flat-at; th=np.radians(A)*share; c,s_=np.cos(th)[:,None],np.sin(th)[:,None]; goal=d*c+np.cross(x,d)*s_+x*(d@x)[:,None]*(1-c)+at
        near=np.exp(-(np.linalg.norm(d,axis=1)/(.016 if j else .022))**2)*(share>.003)
        N=normals(goal)*sign; b=R.frames(base)[1][n]; along=T[:,2]; upw=T[:,1]
        outer=np.clip((d@upw)/.008,0,1)
        # the head of the bone stands out over a bent joint, most at the knuckle
        mid=ramp(share,.05,.45)*(1-ramp(share,.6,.98)); goal=goal+N*(mid*outer*(.0030 if j==0 else .0009))[:,None]*np.exp(-((d@x)/.007)**2)[:,None]
        goal=smooth(goal,12,.5,near*(1-.75*outer))
        if j<2 and n!='thumb': goal=goal+x*(np.sign(d@x)*np.abs(N@x)*smooth(W[:,[names.index(f'{n}_{j+1}')]],6)[:,0]*(.0024 if j==0 else .0014))[:,None]  # in a fist the fingers press each other flat: no light between them
        delta=goal-lin; M=np.zeros((len(v),3,3))
        for k,nm in enumerate(names): M+=W[:,k,None,None]*fr[nm][0]
        delta=np.linalg.solve(M,delta[...,None])[...,0]; delta[np.linalg.norm(delta,axis=1)<2e-5]=0; shapes[f'S_{n}_{j+1}']=delta; print('SHAPE',n,j+1,round(float(np.linalg.norm(delta,axis=1).max())*1000,2),'mm',(np.abs(delta).sum(1)>0).sum())
# the wrist bent to the palm (1) and to the back (2): the same, about the middle of the wrist; here the forearm turns under the hand
share=W[:,names.index('fore')]
for j,A in ((1,-80),(2,70)):
    x=np.array((1.,0,0)); Rf=axis(x,A); lin=G*(1-share)[:,None]+share[:,None]*(G@Rf.T); th=np.radians(A)*share; c,s_=np.cos(th)[:,None],np.sin(th)[:,None]; goal=G*c+np.cross(x,G)*s_+x*(G@x)[:,None]*(1-c)
    near=np.exp(-(np.linalg.norm(G,axis=1)/.045)**2); goal=smooth(goal,50,.5,near); delta=goal-lin
    M=(1-share)[:,None,None]*np.eye(3)+share[:,None,None]*Rf; delta=np.linalg.solve(M,delta[...,None])[...,0]; delta[np.linalg.norm(delta,axis=1)<2e-5]=0; shapes[f'S_wrist_{j}']=delta; print('SHAPE wrist',j,round(float(np.linalg.norm(delta,axis=1).max())*1000,2),'mm')
np.savez(S+'/out/rig.npz',v=G,W=W,names=names,J=JG,polys=polys,**shapes); np.savez(S+'/out/rig0.npz',v=G,W=W,names=names,J=JG,polys=polys,**shapes)  # close.py adds the scan's shapes to this one
bpy.ops.wm.save_as_mainfile(filepath=S+'/out/s2.blend')
rad=lambda f,j:round(float(np.median([np.linalg.norm(np.cross(q-JG[f,j],unit(JG[f,j+1]-JG[f,j]))) for q,w in zip(G,W[:,names.index(f'{F[f]}_{j+1}')]) if w>.6])),4)
print('RADIUS',[[rad(f,j) for j in range(3)] for f in range(5)])
mid=(np.abs(G[:,0])<.02)
print('PALM',[(z,round(float(G[mid&(np.abs(G[:,2]-z)<.004),1].min()),4),round(float(G[mid&(np.abs(G[:,2]-z)<.004),1].max()),4)) for z in (.02,.04,.06,.08)],'WIDE',G[np.abs(G[:,2]-.08)<.004,0].min(),G[np.abs(G[:,2]-.08)<.004,0].max())
