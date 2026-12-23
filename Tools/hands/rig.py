import os,sys
# The game's own arithmetic (Arm.cs, HandShape.Finger) in numpy, in game axes: x right, y back of the hand, z fingers.
import numpy as np, math
F=('thumb','index','middle','ring','little')
unit=lambda x:np.asarray(x,float)/np.linalg.norm(x)
def look(f,u): f=unit(f); r=unit(np.cross(u,f)); return np.stack([r,np.cross(f,r),f],1)
def axis(a,deg):
    a=unit(a); t=math.radians(deg); K=np.array(((0,-a[2],a[1]),(a[2],0,-a[0]),(-a[1],a[0],0))); return np.eye(3)+math.sin(t)*K+(1-math.cos(t))*K@K
def between(a,b):
    a,b=unit(a),unit(b); c=np.cross(a,b); n=np.linalg.norm(c); return np.eye(3) if n<1e-9 else axis(c,math.degrees(math.atan2(n,a@b)))
game=lambda p:np.stack([-p[...,0],p[...,2],-p[...,1]],-1)   # blender -> game, its own inverse is back()
back=lambda p:np.stack([-p[...,0],-p[...,2],p[...,1]],-1)
AIM=dict(index=(-.07,-.06,1),middle=(.0,-.05,1),ring=(.09,-.06,1),little=(.2,-.08,1))
UP=lambda n:np.array((-.35,.9,0)) if n=='thumb' else np.array((0,1.,0))
class Rig:
    def __init__(s,path):
        d=np.load(path,allow_pickle=True); s.v,s.W,s.names,s.J,s.polys=d['v'],d['W'],list(d['names']),d['J'],d['polys']; s.shapes={k[2:]:d[k] for k in d.files if k.startswith('S_')}; s.n=d['n'] if 'n' in d.files else None
        s.rest={}
        for f,n in enumerate(F):
            fr=[]
            for j in range(3):
                al=s.J[f,j+1]-s.J[f,j]; fr.append(look(al,UP(n)) if j==0 else between(fr[-1][:,2],al)@fr[-1])
            s.rest[n]=fr
    def frames(s,pose):
        """pose: name -> (aim, splay, bends[3]); gives the turn and place of every bone from rest."""
        out={'hand':(np.eye(3),np.zeros(3)),'fore':(np.eye(3),np.zeros(3))}; pts={}
        for f,n in enumerate(F):
            aim,b,*r=pose[n]; T=look(aim,UP(n))@axis((0,0,1),r[0] if r else 0); at=s.J[f,0].copy(); pts[n]=[at.copy()]
            for j in range(3):
                T=T@axis((1,0,0),b[j]); G=T@s.rest[n][j].T; out[f'{n}_{j+1}']=(G,at-G@s.J[f,j]); at=at+T[:,2]*np.linalg.norm(s.J[f,j+1]-s.J[f,j]); pts[n].append(at.copy())
        return out,pts
    def bends(s,n,pose):  # what the shapes are driven by
        return pose[n][1]
    def skin(s,pose,shapes=True,idx=slice(None),fore=None):
        fr,pts=s.frames(pose)
        if fore is not None: fr['fore']=(fore,np.zeros(3))
        v=s.v[idx].copy(); W=s.W[idx]
        if shapes:
            for k,d in s.shapes.items():
                n,j=k.rsplit('_',1)
                if n=='wrist':
                    if fore is not None: g=math.degrees(math.atan2(fore[1,2],fore[2,2])); v=v+d[idx]*np.clip(g/80 if j=='1' else -g/70,0,1.1)
                    continue
                b=pose[n][1][int(j)-1]; v=v+d[idx]*(np.clip(b/FULL[int(j)-1],0,1.1)**2)
        o=np.zeros_like(v)
        for k,n in enumerate(s.names):
            w=W[:,k]; m=w>0
            if m.any(): G,t=fr[n]; o[m]+=w[m,None]*(v[m]@G.T+t)
        return o,pts
FULL=(80,95,65)
def straight(): return {n:(np.array(AIM[n],float),[0,0,0]) for n in F[1:]}|{'thumb':(np.array((-.44,-.3,.85)),[0,0,0])}

FORE,UPPER=.27,.3
def middle(a,c,hint):
    l=c-a; d=np.clip(np.linalg.norm(l),1e-3,FORE+UPPER-1e-3); l=unit(l); k=(UPPER**2-FORE**2+d*d)/(2*d); h=hint-l*(hint@l); return a+l*k+unit(h)*math.sqrt(max(0,UPPER**2-k*k))
