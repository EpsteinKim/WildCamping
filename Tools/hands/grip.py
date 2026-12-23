# Lays the hand on a thing so that its skin touches. Thing space: z along the bar on the index finger's side, game axes. The right hand.
import sys,json,time; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); from rig import *
R=Rig(S+'/out/rig.npz'); names=R.names; H=names.index('hand'); ix={n:[names.index(f'{n}_{j}') for j in (1,2,3)] for n in F}
def normals():
    v,p=R.v,R.polys; n=np.zeros_like(v); q=np.cross(v[p[:,2]]-v[p[:,0]],v[p[:,3]]-v[p[:,1]])
    for k in range(4): np.add.at(n,p[:,k],q)
    n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-12; return n if ((v-v.mean(0))*n).sum()>0 else -n
N0=normals()
class Part: pass
parts={}
for f,n in enumerate(F):
    o=Part(); w=R.W[:,ix[n]]; i=np.flatnonzero(w.sum(1)>.3)[::3]; o.i=i; o.v=R.v[i]; o.w=np.concatenate([R.W[i][:,ix[n]],1-R.W[i][:,ix[n]].sum(1,keepdims=True)],1); o.seg=R.W[i][:,ix[n]].argmax(1); o.sh=[R.shapes.get(f'{n}_{j}') for j in (1,2,3)]; o.sh=[None if s is None else s[i] for s in o.sh]
    o.pad=np.array([N0[k]@(-R.rest[n][s][:,1]) for k,s in zip(i,o.seg)])>.45; o.J=R.J[f]; o.L=[np.linalg.norm(o.J[k+1]-o.J[k]) for k in range(3)]; o.rest=R.rest[n]; parts[n]=o
i=np.flatnonzero((R.W[:,H]>.55)&(N0[:,1]<-.3)&(R.v[:,2]<.1))[::3]; PALM=R.v[i]
def aimed(n,splay):
    a=np.array(AIM[n],float); t=math.radians(splay); return np.array((a[0]*math.cos(t)+a[2]*math.sin(t),a[1],a[2]*math.cos(t)-a[0]*math.sin(t)))
def thumbaim(a,e): return np.array((-math.sin(a)*math.cos(e),math.sin(e),math.cos(a)*math.cos(e)))
def finger(n,aim,b):
    o=parts[n]; v=o.v
    for j in range(3):
        if o.sh[j] is not None: v=v+o.sh[j]*(min(max(b[j]/FULL[j],0),1.1)**2)
    T=look(aim,UP(n)); at=o.J[0]; r=o.w[:,3:]*v; pts=[at]
    for j in range(3): T=T@axis((1,0,0),b[j]); G=T@o.rest[j].T; r=r+o.w[:,j:j+1]*((v-o.J[j])@G.T+at); at=at+T[:,2]*o.L[j]; pts.append(at)
    return r,np.array(pts)
def box(p,c,h): q=np.abs(p-np.asarray(c))-np.asarray(h); return np.linalg.norm(np.maximum(q,0),axis=1)+np.minimum(q.max(1),0)
LIM=dict(m=(5,82),p=(0,108),d=(-5,72))
class Grip:
    """radius(z); solids: more signed distances; at: where on the bar; on: fingers that hold, weight each."""
    def __init__(s,radius,at,solids=(),top=0,along=2.,span=(-9,9),slope=1.1,roll=(25,45),want=None,thumb=True): s.radius,s.at,s.solids,s.top,s.along,s.span,s.slope,s.roll,s.want,s.thumb=radius,at,solids,top,along,span,slope,roll,want or {},thumb
    def d(s,p):
        z=np.clip(p[:,2],*s.span); r=np.hypot(p[:,0],p[:,1])-s.radius(z); e=np.abs(p[:,2]-(s.span[0]+s.span[1])/2)-(s.span[1]-s.span[0])/2
        return np.where(e<0,r,np.hypot(np.maximum(r,0),np.maximum(e,0)))
    def place(s,x):  # slope, reach, lift, slide, roll
        a=unit((-1,.18,x[0])); ro=math.radians(x[4]); T=look((0,0,1),(math.cos(ro),math.sin(ro),0))@look(a,(0,1,0)).T
        return T,np.array((0,0,s.at))-T@(np.array((0,-.016-float(s.radius(np.array([s.at]))[0])-x[2],x[1]))+a*x[3])
    def body(s,x):
        T,W=s.place(x); p=PALM@T.T+W; d=s.d(p); o=np.argsort(d); c=np.clip(-d-.0015,0,1); return 600*c.max()+120*abs(d[o[:12]].mean()+.0008)+30*np.clip(d[o[:90]].mean(),0,.02)+sum(500*np.clip(-q(p)-.0005,0,1).max() for q in s.solids)+((x[0]-s.slope)/.3)**2*.12+((x[1]-.074)/.012)**2*.1+(np.clip(s.roll[0]-x[4],0,90)/15)**2*.2+(np.clip(x[4]-s.roll[1],0,90)/15)**2*.2
    def part(s,n,y,TW,full=False):
        T,W=TW; o=parts[n]
        if n=='thumb': aim=thumbaim(y[0],y[1]); b=y[2:5]
        else: aim=aimed(n,y[0]*30); b=y[1:4]
        q,pts=finger(n,aim,b); p=q@T.T+W; J=pts@T.T+W; d=s.d(p); c=700*np.clip(-d-.0014,0,1).max()+3*np.clip(-d-.0014,0,1).sum()
        for g in s.solids: e=g(p); c+=900*np.clip(-e-.0006,0,1).max()
        w=s.want.get(n,1.)
        for j in range(3):
            m=o.pad&(o.seg==j); m=m if m.any() else o.seg==j; near=np.sort(d[m]); k=near[:max(6,len(near)//4)].mean()
            c+=w*((55 if n!='thumb' else (22,26,70)[j])*(1,.8,1.2)[j] if n!='thumb' else (22,26,70)[j])*abs(k+.0004)
        if n=='thumb':
            m=o.pad&(o.seg==2); q3=p[m][np.argsort(d[m])[:12]].mean(0); al=unit(J[3]-J[1]); c+=s.along*(1-al[2])+.45*abs(math.atan2(q3[0],q3[1])-s.top)
            c+=.05*((b[0]/25)**2+(np.clip(b[1]-20,0,90)/12)**2+(np.clip(-b[1]-3,0,90)/6)**2+(np.clip(b[2]-25,0,90)/12)**2+(np.clip(-b[2]-18,0,90)/6)**2)+.12*(np.clip(y[1]-.25,0,3)/.2)**2+.12*(np.clip(-y[1]-1.0,0,3)/.2)**2+.1*(np.clip(y[0]-1.0,0,3)/.2)**2+.1*(np.clip(-y[0]-.1,0,3)/.2)**2
        else:
            c+=.10*((b[2]-.55*b[1])/14)**2+.10*(y[0]*30/9)**2
            for v,(l,h) in zip(b,LIM.values()): c+=(np.clip(l-v,0,99)**2+np.clip(v-h,0,99)**2)*.02
        return (c,p,J) if full else (c,J)
    def pair(s,a,Ja,b,Jb):
        def line(J,k0): return np.concatenate([J[k]+(J[k+1]-J[k])*np.linspace(0,.92,7)[:,None] for k in range(k0,3)])
        r=.0164 if 'thumb' not in (a,b) else .0178; D=np.linalg.norm(line(Ja,0)[5:,None]-line(Jb,0)[None,5:],axis=2); c=np.clip(r-D.min(1),0,.01).sum()*45
        if 'thumb' not in (a,b): c+=.6*np.clip(D.min(1)[-9:]-(.019 if not (s.solids and a=='middle') else .034),0,.05).mean()*30
        return c
    def total(s,X):
        TW=s.place(X['at']); c=s.body(X['at']); J={}; 
        for n in F:
            if n=='thumb' and not s.thumb: continue
            k,J[n]=s.part(n,X[n],TW); c+=k
        for a,b in zip(F[1:],F[2:]): c+=s.pair(a,J[a],b,J[b])
        if s.thumb: c+=s.pair('thumb',J['thumb'],'index',J['index'])+s.pair('thumb',J['thumb'],'middle',J['middle'])
        return c
START=dict(at=[1.1,.074,.0,.011,35],index=[0,45,60,30],middle=[0,55,65,35],ring=[0,60,65,35],little=[0,60,60,35],thumb=[.35,-.45,0,10,5])
SD=dict(at=[.12,.005,.004,.005,6],index=[.2,10,12,10],middle=[.2,10,12,10],ring=[.2,10,12,10],little=[.2,10,12,10],thumb=[.15,.15,9,9,10])
def search(g,n=3000,seed=1,start=None,sd=1.):
    rng=np.random.default_rng(seed); X={k:np.array(v,float) for k,v in (start or START).items()}; t=time.time(); c=g.total(X); st={k:sd for k in X}; keys=list(X)
    for it in range(n):
        k=keys[rng.integers(len(keys))]; s0=np.array(SD[k]); m=rng.random(len(s0))<.5; m[rng.integers(len(s0))]=True; Y=dict(X); Y[k]=X[k]+rng.normal(size=len(s0))*s0*st[k]*m
        d=g.total(Y)
        if d<c or rng.random()<math.exp(-(d-c)/(.06*max(1e-3,1-it/n/.7)) if it<n*.7 else -9e9): X,c=Y,d; st[k]=min(1.4,st[k]*1.2)
        else: st[k]=max(.03,st[k]*.96)
    print('GRIP',round(c,3),{k:np.round(v,2).tolist() for k,v in X.items()},round(time.time()-t,1),'s',flush=True); return c,X
def pose(X): return {n:(aimed(n,X[n][0]*30),list(X[n][1:4])) for n in F[1:]}|{'thumb':(thumbaim(X['thumb'][0],X['thumb'][1]),list(X['thumb'][2:5]))}
def best(g,n,seeds=3,start=None): return min((search(g,n,s,start) for s in range(1,seeds+1)),key=lambda t:t[0])

class Pinch(Grip):
    """A short thing between the pads. at: its middle in hand space and how its axis lies: ahead (z of the thing, out of the fingers), thumb side (y)."""
    def __init__(s,radius,half,ahead,thumb,free=0.,fingers=('index','middle'),spread=(-90,-90),away=.004): Grip.__init__(s,lambda z:np.full_like(z,radius),0,span=(-half,half)); s.ahead,s.thumbdir,s.free,s.fingers,s.spread,s.away=unit(ahead),unit(thumb),free,fingers,dict(zip(fingers,spread)),away
    def turn(s,x): a=x[3:6]*s.free; return axis((1,0,0),a[0])@axis((0,1,0),a[1])@axis((0,0,1),a[2])@look(s.ahead,s.thumbdir)
    def place(s,x): Q=s.turn(x); return Q.T,-Q.T@x[:3]
    def body(s,x): T,W=s.place(x); d=s.d(PALM@T.T+W); return 600*np.clip(.002-d.min(),0,1)+.05*np.sum((x[3:6]/25)**2)
    def part(s,n,y,TW,full=False):
        T,W=TW; o=parts[n]
        if n=='thumb': aim=thumbaim(y[0],y[1]); b=y[2:5]
        else: aim=aimed(n,y[0]*30); b=y[1:4]
        q,pts=finger(n,aim,b); p=q@T.T+W; J=pts@T.T+W; d=s.d(p); c=900*np.clip(-d-.0010,0,1).max()
        if n=='thumb' or n in s.fingers:
            m=o.pad&(o.seg==2); i=np.argsort(d[m])[:10]; k=d[m][i].mean(); q3=p[m][i].mean(0); r=np.hypot(q3[0],q3[1]); a=math.degrees(math.atan2(q3[1],q3[0])); want=90 if n=='thumb' else s.spread[n]; off=(a-want+180)%360-180
            tipd=np.linalg.norm(J[3]-q3); c+=110*abs(k+.0004)+(np.clip(abs(off)-6,0,180)/22)**2*.35+30*abs(q3[2])*(1 if n!='middle' else .6)+60*np.clip(tipd-.0125,0,1)+25*np.clip(.008-tipd,0,1)
        else: c+=60*np.clip(s.away-d,0,1).max()+.10*(((b[0]-(50 if n=='ring' else 56 if n=='little' else 40))/12)**2+((b[1]-58)/14)**2)
        if n=='thumb': c+=.05*((b[0]/22)**2+((b[1]-12)/16)**2+((b[2]-12)/18)**2)+.12*(np.clip(y[0]-1,0,3)/.2)**2+.12*(np.clip(-y[0]-.15,0,3)/.2)**2+.12*(np.clip(-y[1]-1.15,0,3)/.2)**2
        else:
            c+=.10*((b[2]-.5*b[1])/14)**2+.10*(y[0]*30/8)**2+.02*((b[0]-42)/20)**2
            for v,(l,h) in zip(b,LIM.values()): c+=(np.clip(l-v,0,99)**2+np.clip(v-h,0,99)**2)*.02
        return (c,p,J) if full else (c,J)
SD['at6']=[.004,.004,.004,8,8,8]
def psearch(g,at,n=9000,seeds=3,start=None):
    X=dict(at=list(at)+[0,0,0],index=[0,45,50,25],middle=[0,50,55,28],ring=[0,50,58,30],little=[0,56,58,30],thumb=[.05,-.6,5,12,12]); X.update(start or {}); keep=SD['at']; SD['at']=SD['at6']; r=best(g,n,seeds,X); SD['at']=keep; return r
