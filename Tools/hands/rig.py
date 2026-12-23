import os,sys,json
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
                    if fore is not None and j=='3': v=v+d[idx]*np.clip(-math.degrees(math.atan2(fore[1,2],fore[2,2]))/BACK,0,1); continue
                    if fore is not None: g=math.degrees(math.atan2(fore[1,2],fore[2,2])); v=v+d[idx]*np.clip(g/80 if j=='1' else -g/70,0,1.1)
                    continue
                if j=='0': v=v+d[idx]*(shut(n,pose[n][1]) if n!='thumb' else shut('index',pose['index'][1])*along(pose['thumb'][0])); continue
                b=pose[n][1][int(j)-1]; v=v+d[idx]*(np.clip(b/FULL[int(j)-1],0,1.1)**2)
        o=np.zeros_like(v)
        for k,n in enumerate(s.names):
            w=W[:,k]; m=w>0
            if m.any(): G,t=fr[n]; o[m]+=w[m,None]*(v[m]@G.T+t)
        return o,pts
# The mesh's knuckles stood in a level row and its thumb was long; measured on a scan of a real hand round a handle (fit.py): metres each root moves, and what each bone is multiplied by.
MOVE=np.array(((0,0,-4),(-4,0,1),(0,0,2.5),(-2.3,-2.3,-4.7),(-6,-.4,-7)))/1000; LONG=np.array(((.95,.95,.98),)+((1,1,1),)*4)
def proportioned(v,W,names,J,move=MOVE,long=LONG):
    """Moves the knuckles and stretches every finger's flesh along its bones; the palm goes with the knuckles, less and less towards the wrist."""
    K=J.copy(); K[:,0]+=move; off=np.zeros_like(v)
    for f in range(5):
        for j in range(3): K[f,j+1]=K[f,j]+(J[f,j+1]-J[f,j])*long[f,j]
        for j in range(3):
            a=J[f,j]; u=unit(J[f,j+1]-a); s=np.clip((v-a)@u,-.01 if j else 0,1); off+=W[:,names.index(f'{F[f]}_{j+1}'),None]*(K[f,j]-a+u*(s*(long[f,j]-1))[:,None])
    pw=np.zeros(len(v)); po=np.zeros_like(v)
    for f in range(5): h=np.exp(-(np.linalg.norm(v[:,[0,2]]-J[f,0][[0,2]],axis=1)/.016)**2); pw+=h; po+=h[:,None]*move[f]
    return v+off+W[:,names.index('hand'),None]*po/np.maximum(pw,.35)[:,None],K
FULL=(80,95,65); CLOSED=dict(index=142,middle=155,ring=147,little=134)  # where close.py found the scan's fingers: first two joints together
BACK=43  # and its wrist, bent to the back of the hand
ALONG=unit((-.59,-.31,.74)); along=lambda aim:float(np.clip(1.4-math.degrees(math.acos(np.clip(unit(aim)@ALONG,-1,1)))/40,0,1))  # the thumb's part belongs to a thumb that lies as the scan's
shut=lambda n,b:np.clip((b[0]+b[1])/CLOSED[n],0,1)**3
def straight(): return {n:(np.array(AIM[n],float),[0,0,0]) for n in F[1:]}|{'thumb':(np.array((-.44,-.3,.85)),[0,0,0])}

FORE,UPPER=.27,.3
def middle(a,c,hint):
    l=c-a; d=np.clip(np.linalg.norm(l),1e-3,FORE+UPPER-1e-3); l=unit(l); k=(UPPER**2-FORE**2+d*d)/(2*d); h=hint-l*(hint@l); return a+l*k+unit(h)*math.sqrt(max(0,UPPER**2-k*k))

def stiff(o):
    """The closed hand's shapes keep each nail and its bed as they are: moved as one piece, the skin beside it no longer slides over the nail. Nails from an earlier `bakes`."""
    f=os.environ['HANDS_WORK']+'/out/nail.json'
    if not os.path.exists(f): print('NO nail.json: run bakes, then close again'); return
    for n,(c,u) in json.load(open(f)).items():
        r=back(o['v'])-np.array(c); d=np.linalg.norm(r,axis=1); m=d<.0085; s=o[f'S_{n}_0']; a=o['v'][m]; b=a+s[m]; ca,cb=a.mean(0),b.mean(0)
        U,_,V=np.linalg.svd((a-ca).T@(b-cb)); Q=V.T@np.diag((1,1,np.sign(np.linalg.det(V.T@U.T))))@U.T
        t=np.clip((.0150-d)/.0065,0,1); w=t*t*(3-2*t)*np.clip((r@np.array(u)+.007)/.004,0,1); o[f'S_{n}_0']=s+w[:,None]*((o['v']-ca)@Q.T+cb-o['v']-s)
