# Lays the hand on a thing so that its skin touches. Thing space: z along the bar on the index finger's side, game axes. The right hand.
import os,sys,json,time; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); from rig import *
R=Rig(S+'/out/rig.npz'); names=R.names; H=names.index('hand'); ix={n:[names.index(f'{n}_{j}') for j in (1,2,3)] for n in F}
def normals():
    v,p=R.v,R.polys; n=np.zeros_like(v); q=np.cross(v[p[:,2]]-v[p[:,0]],v[p[:,3]]-v[p[:,1]])
    for k in range(4): np.add.at(n,p[:,k],q)
    n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-12; return n if ((v-v.mean(0))*n).sum()>0 else -n
N0=normals()
class Part: pass
parts={}
for f,n in enumerate(F):
    o=Part(); w=R.W[:,ix[n]]; i=np.flatnonzero(w.sum(1)>.3)[::3]; o.i=i; o.v=R.v[i]; o.w=np.concatenate([R.W[i][:,ix[n]],1-R.W[i][:,ix[n]].sum(1,keepdims=True)],1); o.seg=R.W[i][:,ix[n]].argmax(1); o.sh=[R.shapes.get(f'{n}_{j}') for j in (1,2,3)]; o.sh=[None if s is None else s[i] for s in o.sh]; o.shut=R.shapes[f'{n}_0'][i] if f'{n}_0' in R.shapes else None
    o.k=1.
    o.pad=np.array([N0[k]@(-R.rest[n][s][:,1]) for k,s in zip(i,o.seg)])>.45; o.side=np.array([N0[k]@(-R.rest[n][s][:,0]) for k,s in zip(i,o.seg)])>.35; o.J=R.J[f]; o.L=[np.linalg.norm(o.J[k+1]-o.J[k]) for k in range(3)]; o.rest=R.rest[n]; parts[n]=o
i=np.flatnonzero((R.W[:,H]>.55)&(N0[:,1]<-.3)&(R.v[:,2]<.1))[::3]; PALM=R.v[i]; SHUT=PALM+sum(d[i] for k,d in R.shapes.items() if k.endswith('_0')); BACKMOST=int(np.argmin(np.abs(PALM-np.array((.03,PALM[:,1].min(),.022))).sum(1))); LIES=np.load(S+'/out/lies.npz')['at']; ZONE=dict(heel=(PALM[:,0]>.004)&(PALM[:,2]<.05),pads=(PALM[:,2]>.056)&(PALM[:,0]<.012)); print('ZONE',{k:int(v.sum()) for k,v in ZONE.items()},flush=True)
def aimed(n,splay):
    a=np.array(AIM[n],float); t=math.radians(splay); return np.array((a[0]*math.cos(t)+a[2]*math.sin(t),a[1],a[2]*math.cos(t)-a[0]*math.sin(t)))
def thumbaim(a,e): return np.array((-math.sin(a)*math.cos(e),math.sin(e),math.cos(a)*math.cos(e)))
def finger(n,aim,b,roll=0):
    o=parts[n]; v=o.v if o.shut is None else o.v+o.shut*(shut(n,b) if n!='thumb' else o.k*along(aim))
    for j in range(3):
        if o.sh[j] is not None: v=v+o.sh[j]*(min(max(b[j]/FULL[j],0),1.1)**2)
    T=look(aim,UP(n))@axis((0,0,1),roll); at=o.J[0]; r=o.w[:,3:]*v; pts=[at]
    for j in range(3): T=T@axis((1,0,0),b[j]); G=T@o.rest[j].T; r=r+o.w[:,j:j+1]*((v-o.J[j])@G.T+at); at=at+T[:,2]*o.L[j]; pts.append(at)
    return r,np.array(pts)
def box(p,c,h): q=np.abs(p-np.asarray(c))-np.asarray(h); return np.linalg.norm(np.maximum(q,0),axis=1)+np.minimum(q.max(1),0)
SOFT,PRESS=.0036,.0018  # how far flesh may give under the thing, and how far it does where it holds
LIM=dict(m=(5,90),p=(0,114),d=(-5,78))
class Grip:
    """radius(z); solids: more signed distances; along: how much the thumb wants to lie along the bar, below 0 it closes round it against the fingers; at: where on the bar; wrap: how far round it the finger ends reach, degrees; firm: the whole thumb pressed on; close: the finger ends must come round to this angle or beyond (360 the palm, 270 under, 180 opposite, 90 the thumb's)."""
    def __init__(s,radius,at,solids=(),top=0,along=2.,span=(-9,9),slope=1.75,roll=(0,45),want=None,thumb=True,back=0,over=False,wrap=150,firm=False,close=0): s.order=60; s.wrap,s.firm,s.close=wrap,firm,close; s.over,s.pads=over,{}; s.back=back; s.radius,s.at,s.solids,s.top,s.along,s.span,s.slope,s.roll,s.want,s.thumb=radius,at,solids,top,along,span,slope,roll,want or {},thumb
    def d(s,p):
        z=np.clip(p[:,2],*s.span); r=np.hypot(p[:,0],p[:,1])-s.radius(z); e=np.abs(p[:,2]-(s.span[0]+s.span[1])/2)-(s.span[1]-s.span[0])/2
        return np.where(e<0,r,np.hypot(np.maximum(r,0),np.maximum(e,0)))
    def place(s,x):  # slope, reach, lift, slide, roll, tilt
        a=unit((-1,x[5],x[0])); ro=math.radians(x[4]); T=look((0,0,1),(math.cos(ro),math.sin(ro),0))@look(a,(0,1,0)).T
        return T,np.array((0,0,s.at))-T@(np.array((0,-.026-float(s.radius(np.array([s.at]))[0])-x[2],x[1]))+a*x[3])
    def body(s,x):
        T,W=s.place(x); p=SHUT@T.T+W; d=s.d(p); c=700*np.clip(-d-SOFT,0,1).max()+4*np.clip(-d-SOFT,0,1).sum()
        for k,w in dict(heel=110,pads=20 if s.close else 60).items(): q=np.sort(d[ZONE[k]]); c+=w*abs(q[:8].mean()+PRESS)+.35*w*np.clip(q[:len(q)//3].mean(),0,.03)
        c+=sum(500*np.clip(-q(p)-.0005,0,1).max() for q in s.solids)
        if s.firm:  # as the handle lies in the scan's palm, moved nearer by what the rod is thinner (close.py)
            q=x-LIES; q[0]=x[0]-s.slope; q[2]+=float(s.radius(np.array([s.at]))[0])-.0128; return c+(q[0]/.06)**2+(q[1]/.003)**2+(q[2]/.0015)**2+(q[5]/.06)**2+(np.clip(abs(x[3])-.028,0,1)/.003)**2+(np.clip(s.roll[0]-x[4],0,90)/12)**2*1.8+(np.clip(x[4]-s.roll[1],0,90)/12)**2*1.8
        k=6 if s.close else 1; return c+((x[0]-s.slope)/.2)**2*.3*k+((x[1]-(.05 if getattr(s,'up',0) else .063 if s.close else .06))/(.004 if s.close else .015))**2*.05*(6 if s.close else 1)+((x[5]-.3)/.3)**2*.05+(np.clip(abs(x[3])-.012,0,1)/.003)**2*(s.close>0)+(np.clip(s.roll[0]-x[4],0,90)/12)**2*.3*k+(np.clip(x[4]-s.roll[1],0,90)/12)**2*.3*k
    def lies(s,X,TW):
        """From the thumb's root to the heel the thing lies in the palm: how far each stretch of it stands off the nearest skin."""
        T,W=TW; y=X['thumb']; q,_=finger('thumb',thumbaim(y[0],y[1]),y[2:5],y[5] if len(y)>5 else 0); p=np.concatenate([SHUT,q])@T.T+W; d=s.d(p); z=np.round((p[:,2]-p[BACKMOST,2])/.006).astype(int); m=(z>=1)&(z<=11); g=np.full(12,.02); np.minimum.at(g,z[m],d[m]); return 45*np.clip(g[1:]-.0002,0,.02).sum()
    def part(s,n,y,TW,full=False):
        T,W=TW; o=parts[n]
        if n=='thumb': aim=thumbaim(y[0],y[1]); b=y[2:5]
        else: aim=aimed(n,y[0]*30); b=y[1:4]
        q,pts=finger(n,aim,b,y[5] if n=='thumb' and len(y)>5 else 0); p=q@T.T+W; J=pts@T.T+W; d=s.d(p); c=700*np.clip(-d-SOFT,0,1).max()+3*np.clip(-d-SOFT,0,1).sum()
        for g in s.solids: e=g(p); c+=900*np.clip(-e-.0006,0,1).max()
        w=s.want.get(n,1.)*(0 if n=='thumb' and s.over else 1)
        s.pads[n]=q[o.pad&(o.seg==2)]
        for j in range(3):
            m=o.pad&(o.seg==j); m=m if m.any() else o.seg==j; near=np.sort(d[m]); k=near[:max(6,len(near)//4)].mean()
            c+=w*(.25 if j<2 and n!='thumb' and getattr(s,'tips',False) else 1)*((55 if n!='thumb' else (50,26,70)[j])*(1,.8,1.2)[j] if n!='thumb' else ((240,160,110) if s.close else (90,60,95) if s.firm else (45,26,95) if s.along>1 else (50,26,70))[j])*abs(k+PRESS*.7)
        if n=='thumb':
            m=o.pad&(o.seg==2); q3=p[m][np.argsort(d[m])[:12]].mean(0); al=unit(J[3]-J[1]); c+=(-4*s.along*max(0,abs(al[2]-.1)-.2) if s.along<0 else s.along*(1-al[2])*(12 if s.firm else 1)+6*max(0,.3-al[2]))+(4 if s.close else .45)*abs(math.atan2(q3[0],q3[1])-s.top)
            c+=.05*((b[0]/25)**2+(np.clip(b[1]-20,0,90)/12)**2+(np.clip(-b[1]-3,0,90)/6)**2+(np.clip(b[2]-25,0,90)/12)**2+(np.clip(-b[2]-18,0,90)/6)**2)+.12*(np.clip(y[1]-.25,0,3)/.2)**2+(12 if s.over else .12)*(np.clip(-y[1]-(1.3 if s.over else 1.),0,3)/.2)**2+.1*(np.clip(y[0]-1.0,0,3)/.2)**2+.1*(np.clip(-y[0]-.1,0,3)/.2)**2+(.05*(np.clip(abs(y[5])-45,0,90)/8)**2 if len(y)>5 else 0)
            if s.along<-1: c+=250*max(0,q3[2]-.035)+(np.clip(25-y[5],0,90)/15)**2  # under the index finger, not out along the bar
            if getattr(s,'up',0): c+=90*abs(q3[1]+s.up)+(150*max(0,q3[2]-.038) if s.tips else 3*max(0,.55+al[1]))
            if s.firm: c+=.6*((b[2]+3)/6)**2+.6*((b[1]-3)/7)**2+.3*(b[0]/8)**2  # it lies along the thing nearly straight, as the scan's does
            elif s.along>1: c+=.5*((b[2]-16)/8)**2+.2*((b[1]-8)/10)**2
        else:
            if s.over: k=1 if s.radius(np.zeros(1))[0]<.007 else .3; c+=k*(.6*((b[0]-88)/5)**2+.4*((b[1]-(111 if k==1 else 102))/6)**2+.25*((b[2]-(68 if k==1 else 50))/9)**2+.6*(y[0]*30/5)**2)  # a fist people make: right angles at the knuckles, the nails out of sight
            c+=.10*((b[2]-.55*b[1])/14)**2+.10*(y[0]*30/(3 if s.along<-1 else 9))**2
            for v,(l,h) in zip(b,LIM.values()): c+=(np.clip(l-v,0,99)**2+np.clip(v-h,0,99)**2)*.02
            m=o.pad&(o.seg==2); q3=p[m][np.argsort(d[m])[:10]].mean(0); a=(math.degrees(math.atan2(q3[1],q3[0]))-s.back)%360; c+=(np.clip(s.wrap-a,0,180)/25)**2*.12*s.want.get(n,1)+(np.clip(a-s.close,0,180)/15)**2*.3*(s.close>0)
        return (c,p,J) if full else (c,J)
    def pair(s,a,Ja,b,Jb):
        def line(J,k0): return np.concatenate([J[k]+(J[k+1]-J[k])*np.linspace(0,.92,7)[:,None] for k in range(k0,3)])
        r=.0164 if 'thumb' not in (a,b) else .0192 if s.over else .0178; D=np.linalg.norm(line(Ja,0)[5:,None]-line(Jb,0)[None,5:],axis=2); c=np.clip(r-D.min(1),0,.01).sum()*(200 if s.over else 45)
        if 'thumb' not in (a,b): c+=.6*np.clip(D.min(1)[-9:]-(.019 if not (s.solids and a=='middle') else .034)+.0025*s.over,0,.05).mean()*(90 if s.over else 55)
        return c
    def total(s,X):
        TW=s.place(X['at']); parts['thumb'].k=shut('index',X['index'][1:]); c=s.body(X['at'])+(s.lies(X,TW) if s.firm else 0); J={}; 
        for n in F:
            if n=='thumb' and not s.thumb: continue
            k,J[n]=s.part(n,X[n],TW); c+=k
        for a,b in zip(F[1:],F[2:]): c+=s.pair(a,J[a],b,J[b])+s.order*np.clip(.013-(J[a][1:,2]-J[b][1:,2]),0,1).sum()  # and none crosses its neighbour
        c+=sum(np.clip(X[b][1]-X[a][1]-16,0,90)**2*.012+(max(0,X[a][1]-X[b][1]-8)**2*.012+max(0,X[b][1]-X[a][1]-7)**2*.06 if s.along<-1 else 0) for a,b in zip(F[1:],F[2:]))*(1 if s.close else not s.solids)  # knuckles stand in a row, none stays behind by much, but where a reel's stem parts them
        if s.over:  # the thumb lies across the fingers' middle bones
            T,W=TW; q=s.pads['thumb']@T.T+W
            for a,w,r in (('index',250,.0088),('middle',400,.0088)):
                u=J[a][2]-J[a][1]; t=np.clip((q-J[a][1])@u/(u@u),0,1); c+=w*abs(np.sort(np.linalg.norm(q-J[a][1]-t[:,None]*u,axis=1)-r)[:6].mean()+.0005)
            row=unit(J['little'][1]-J['index'][1]); c+=9*max(0,.85-unit(J['thumb'][3]-J['thumb'][2])@row)+4*max(0,.5-unit(J['thumb'][2]-J['thumb'][1])@row)  # along the row of fingers, not up beside it
            for a in F[1:]:  # and the finger ends press into the palm
                D=np.linalg.norm(s.pads[a][::2,None]-PALM[None,::2],axis=2).min(1); c+=70*abs(np.sort(D)[:5].mean()-.003)
        if s.solids:  # the reel's stem goes between these two, where they pass below the bar
            for a,w,at in (('middle',1,.1660),('ring',-1,.1430)):
                q=np.concatenate([J[a][k]+(J[a][k+1]-J[a][k])*np.linspace(0,1,8)[:,None] for k in (0,1,2)]); q=q[(q[:,1]<-.011)&(np.abs(q[:,0])<.014)]; c+=1500*np.clip(w*(at-q[:,2]),0,1).max() if len(q) else 0
        if s.thumb: c+=s.pair('thumb',J['thumb'],'index',J['index'])+s.pair('thumb',J['thumb'],'middle',J['middle'])
        return c
class Body(Grip):
    """A fish lying along z: half as wide as `w`, half as high as `h`, a little fuller than an ellipse; turned by `lean` about z. Its lowest point is the origin (middle: its middle), its back towards -y. tips: a loose hand round a small one, the finger ends hold it and the thumb stays on its body. thumb_up: so high up the near flank its pad lies."""
    def __init__(s,w,h,lean=0,middle=False,tips=False,thumb_up=0,**k): s.tips,s.up=tips,thumb_up; Grip.__init__(s,lambda z:np.zeros_like(z),0,span=(-.3,.3),**k); s.w,s.h,s.c=w,h,np.array((0.,0. if middle else -h)); s.A=np.array(((math.cos(math.radians(lean)),math.sin(math.radians(lean))),(-math.sin(math.radians(lean)),math.cos(math.radians(lean)))))
    def field(s,p):
        q=(p[:,:2]-s.c)@s.A.T; n=2.4; X,Y=np.abs(q[:,0])/s.w+1e-9,np.abs(q[:,1])/s.h+1e-9; g=(X**n+Y**n)**(1/n); G=np.stack([np.sign(q[:,0])*(X/g)**(n-1)/s.w,np.sign(q[:,1])*(Y/g)**(n-1)/s.h],1); l=np.linalg.norm(G,axis=1)
        return (g-1)/l,(G/l[:,None])@s.A
    def d(s,p): return s.field(p)[0]
START=dict(at=[1.75,.06,.0,.0,25,.3],index=[0,45,60,30],middle=[0,55,65,35],ring=[0,60,65,35],little=[0,60,60,35],thumb=[.35,-.45,0,10,5])
SD=dict(at=[.15,.006,.004,.006,6,.08],index=[.2,10,12,10],middle=[.2,10,12,10],ring=[.2,10,12,10],little=[.2,10,12,10],thumb=[.15,.15,9,9,10,12])
def search(g,n=3000,seed=1,start=None,sd=1.):
    rng=np.random.default_rng(seed); X={k:np.array(v,float) for k,v in (start or START).items()}; t=time.time(); c=g.total(X); st={k:sd for k in X}; keys=os.environ['ONLY'].split(',') if os.environ.get('ONLY') else list(X)
    for it in range(n):
        k=keys[rng.integers(len(keys))]; s0=np.array(SD[k])[:len(X[k])]; m=rng.random(len(s0))<.5; m[rng.integers(len(s0))]=True; Y=dict(X); Y[k]=X[k]+rng.normal(size=len(s0))*s0*st[k]*m
        d=g.total(Y)
        if d<c or rng.random()<math.exp(-(d-c)/(.06*max(1e-3,1-it/n/.7)) if it<n*.7 else -9e9): X,c=Y,d; st[k]=min(1.4,st[k]*1.2)
        else: st[k]=max(.03,st[k]*.96)
    print('GRIP',round(c,3),{k:np.round(v,2).tolist() for k,v in X.items()},round(time.time()-t,1),'s',flush=True); return c,X
def pose(X): return {n:(aimed(n,X[n][0]*30),list(X[n][1:4])) for n in F[1:]}|{'thumb':(thumbaim(X['thumb'][0],X['thumb'][1]),list(X['thumb'][2:5]),X['thumb'][5] if len(X['thumb'])>5 else 0)}
def best(g,n,seeds=3,start=None,sd=1.):
    if start is None: start=dict(START,at=[g.slope,.065,0,-.014 if g.solids else 0,min(max(22,g.roll[0]),g.roll[1]),.2])
    return min((search(g,n,s,start,sd) for s in range(1,seeds+1)),key=lambda t:t[0])

class Pinch(Grip):
    """A short thing between the pads. at: its middle in hand space and how its axis lies: ahead (z of the thing, out of the fingers), thumb side (y)."""
    def __init__(s,radius,half,ahead,thumb,free=0.,fingers=('index','middle'),spread=(-90,-90),away=.004,idle=((40,58),(50,58),(56,58))): s.idle=dict(zip(F[2:],idle)); Grip.__init__(s,lambda z:np.full_like(z,radius),0,span=(-half,half)); s.order=0; s.ahead,s.thumbdir,s.free,s.fingers,s.spread,s.away=unit(ahead),unit(thumb),free,fingers,dict(zip(fingers,spread)),away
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
        else: c+=60*np.clip(s.away-d,0,1).max()+.10*(((b[0]-s.idle[n][0])/12)**2+((b[1]-s.idle[n][1])/14)**2)
        if n=='thumb': c+=.05*((b[0]/22)**2+((b[1]-12)/16)**2+((b[2]-12)/18)**2)+.12*(np.clip(y[0]-1,0,3)/.2)**2+.12*(np.clip(-y[0]-.15,0,3)/.2)**2+.12*(np.clip(-y[1]-1.15,0,3)/.2)**2
        else:
            c+=.10*((b[2]-.5*b[1])/14)**2+.10*(y[0]*30/8)**2+.02*((b[0]-42)/20)**2
            for v,(l,h) in zip(b,LIM.values()): c+=(np.clip(l-v,0,99)**2+np.clip(v-h,0,99)**2)*.02
        return (c,p,J) if full else (c,J)
class Crank(Pinch):
    """The knob of a reel's handle as anglers wind (reference-rods.md): it lies along the thumb, between its pad and the side of the hooked index finger; the others are closed in a row behind."""
    HOOK=dict(index=(52,86),middle=(60,86),ring=(68,84),little=(74,80))
    def part(s,n,y,TW,full=False):
        if n=='thumb': return Pinch.part(s,n,y,TW,full)
        T,W=TW; o=parts[n]; b=y[1:4]; q,pts=finger(n,aimed(n,y[0]*30),b); p=q@T.T+W; J=pts@T.T+W; d=s.d(p); c=900*np.clip(-d-.0012,0,1).max(); h=s.HOOK[n]
        c+=.10*(((b[0]-h[0])/9)**2+((b[1]-h[1])/9)**2)+.10*((b[2]-.5*b[1])/12)**2+.10*(y[0]*30/6)**2
        if n=='index':
            m=(o.side|o.pad)&(o.seg==1); i=np.argsort(d[m])[:14]; q3=p[m][i].mean(0); a=math.degrees(math.atan2(q3[1],q3[0])); c+=110*abs(d[m][i].mean()+.0004)+(np.clip(abs((a+90+180)%360-180)-20,0,180)/22)**2*.35+30*abs(q3[2])
        return (c,p,J) if full else (c,J)
SD['at6']=[.004,.004,.004,8,8,8]
def psearch(g,at,n=9000,seeds=3,start=None):
    X=dict(at=list(at)+[0,0,0],index=[0,45,50,25],middle=[0,50,55,28],ring=[0,50,58,30],little=[0,56,58,30],thumb=[.05,-.6,5,12,12]); X.update(start or {}); keep=SD['at']; SD['at']=SD['at6']; r=best(g,n,seeds,X); SD['at']=keep; return r

def pressed(g,TW,q,P):
    """Moves of the skin, at rest, that bring what sinks into the thing back to its surface and carry the flesh around along."""
    T,W=TW; p=q@T.T+W; d=g.d(p); off=np.zeros_like(p); m=(d<.0002)&(d>-.006); r=np.hypot(p[:,0],p[:,1])[:,None]; out=np.concatenate([g.field(p)[1],np.zeros((len(p),1))],1) if isinstance(g,Body) else np.stack([p[:,0],p[:,1],np.zeros(len(p))],1)/np.maximum(r,1e-6); off[m]=(out*(.0002-d)[:,None])[m]
    e=np.concatenate([R.polys[:,[k,(k+1)%4]] for k in range(4)]); s=off.copy()
    for _ in range(10):
        a,c=np.zeros_like(s),np.zeros(len(s)); np.add.at(a,e[:,0],s[e[:,1]]); np.add.at(a,e[:,1],s[e[:,0]]); np.add.at(c,e[:,0],1); np.add.at(c,e[:,1],1); s=a/np.maximum(c,1)[:,None]*.96; s[m]=off[m]
    fr,_=R.frames(P); M=np.zeros((len(p),3,3))
    for k,n in enumerate(R.names): M+=R.W[:,k,None,None]*fr[n][0]
    o=np.linalg.solve(M,(s@T)[...,None])[...,0]; o[np.linalg.norm(o,axis=1)<3e-5]=0; return o
