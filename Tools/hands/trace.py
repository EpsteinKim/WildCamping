# Lays our hand over a photograph until joints and outlines fall together, then lets the pads touch. The picture is mirrored for a left hand: the rig is a right one.
# <Blender's python> trace.py <name>   reads HANDS_WORK/trace/<name>.py (the marks), writes <name>.json and <name>.png there. Photographs stay out of the repository.
import os,sys,json,zlib,struct,subprocess; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE'])
import grip; from grip import *
def picture(path):
    b=S+'/trace/_.bmp'; subprocess.run(['sips','-s','format','bmp',path,'--out',b],capture_output=True); d=open(b,'rb').read(); at=struct.unpack('<I',d[10:14])[0]; w,h=struct.unpack('<ii',d[18:26]); n=struct.unpack('<H',d[28:30])[0]//8
    a=np.frombuffer(d,np.uint8,offset=at,count=abs(h)*((w*n+3)//4*4)).reshape(abs(h),-1)[:,:w*n].reshape(abs(h),w,n)[...,2::-1]; return (a[::-1] if h>0 else a).astype(float)/255
def write(path,a):
    a=(np.clip(a,0,1)*255).astype(np.uint8); h,w=a.shape[:2]; raw=b''.join(b'\0'+r.tobytes() for r in a); c=lambda t,b:struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b)); open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+c(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+c(b'IDAT',zlib.compress(raw,6))+c(b'IEND',b''))
def turned(v): a=np.linalg.norm(v); return np.eye(3) if a<1e-9 else axis(v,math.degrees(a))
def draw(img,z,p,polys,colour,f,mid,sun=(-.4,.8,-.5)):
    """Triangles in camera space (x right, y up, z ahead) into img with depth z."""
    h,w=z.shape; t=np.concatenate([polys[:,[0,1,2]],polys[:,[0,2,3]]]) if polys.shape[1]==4 else polys; s=np.stack([mid[0]+f*p[:,0]/p[:,2],mid[1]-f*p[:,1]/p[:,2]],1); n=np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]); n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-12; n*=-np.sign((n*p[t].mean(1)).sum(1))[:,None]
    sh=.35+.65*np.clip(n@unit(sun),0,1)
    for k in np.flatnonzero((p[t][:,:,2]>.02).all(1)):
        q=s[t[k]]; x0,y0=np.floor(q.min(0)).astype(int); x1,y1=np.ceil(q.max(0)).astype(int)+1; x0,y0=max(x0,0),max(y0,0); x1,y1=min(x1,w),min(y1,h)
        if x0>=x1 or y0>=y1: continue
        X,Y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5); a,b,c=q; D=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
        if abs(D)<1e-9: continue
        u=((X-a[0])*(c[1]-a[1])-(Y-a[1])*(c[0]-a[0]))/D; v=((b[0]-a[0])*(Y-a[1])-(b[1]-a[1])*(X-a[0]))/D; i=(u>=-1e-6)&(v>=-1e-6)&(u+v<=1+1e-6); d=1/((1-u-v)/p[t[k,0],2]+u/p[t[k,1],2]+v/p[t[k,2],2]); i&=d<z[y0:y1,x0:x1]
        z[y0:y1,x0:x1][i]=d[i]; img[y0:y1,x0:x1][i]=np.array(colour)*sh[k]
class Fish:
    """A lying fish: z to the head (0 at the held place), y its back, by half width and half height at stations of its length."""
    AT,H,W=np.array(((0,.012,.008),(.05,.045,.03),(.12,.075,.045),(.2,.095,.055),(.35,.112,.06),(.45,.112,.058),(.55,.1,.052),(.65,.08,.042),(.75,.056,.028),(.82,.044,.02),(.88,.04,.014),(.93,.055,.007),(1.,.1,.003))).T
    def __init__(s,long,held,at=None): s.L,s.held=long,held; s.at,s.h,s.w=at if at is not None else (s.AT,s.H,s.W)
    def size(s,z): t=np.clip(s.held-z/s.L,0,1); return np.interp(t,s.at,s.w)*s.L,np.interp(t,s.at,s.h)*s.L
    def d(s,p):
        w,h=s.size(p[:,2]); n=2.2; X,Y=np.abs(p[:,0])/w+1e-9,np.abs(p[:,1])/h+1e-9; g=(X**n+Y**n)**(1/n); G=np.hypot((X/g)**(n-1)/w,(Y/g)**(n-1)/h); return (g-1)/G
    def mesh(s):
        t=np.linspace(0,1,60); a=np.linspace(0,2*np.pi,33)[:-1]; z=(s.held-t)*s.L; w,h=s.size(z); v=np.stack([np.outer(w,np.cos(a)),np.outer(h,np.sin(a)),np.repeat(z[:,None],32,1)],2).reshape(-1,3); return v,np.array([(i*32+j,i*32+(j+1)%32,(i+1)*32+(j+1)%32,(i+1)*32+j) for i in range(59) for j in range(32)])
class Bar:
    """A round thing along z from -half to half; its extra parts only for the picture."""
    def __init__(s,r,half): s.r,s.half=r,half
    def d(s,p): q=np.stack([np.hypot(p[:,0],p[:,1])-s.r,np.abs(p[:,2])-s.half],1); return np.linalg.norm(np.maximum(q,0),axis=1)+np.minimum(q.max(1),0)
    def mesh(s): a=np.linspace(0,2*np.pi,25)[:-1]; v=np.array([(s.r*k*math.cos(t),s.r*k*math.sin(t),z) for k,z in ((.01,-s.half),(1,-s.half),(1,s.half),(.01,s.half)) for t in a]); return v,np.array([(i*24+j,i*24+(j+1)%24,(i+1)*24+(j+1)%24,(i+1)*24+j) for i in range(3) for j in range(24)])
# joints: 0 root, 1, 2, 3 the end of the bone; 'tip' lies on the skin
NAT=dict(index=(0,45,50,27),middle=(0,50,55,30),ring=(0,52,55,30),little=(0,50,50,28),thumb=(.45,-.55,5,8,10,0))
SIG=dict(finger=(6,30,30,12),thumb=(.45,.45,12,18,18,25)); LOW=dict(finger=(-14,-12,-2,-6),thumb=(-.5,-1.35,-12,-12,-25,-60)); TOP=dict(finger=(14,88,112,72),thumb=(1.3,.35,40,55,65,60))
class Trace:
    """marks: [(finger, joint, x, y, sigma px)]; thing marks: [(point in the thing's space, x, y, sigma)]; touch: {(finger, bone): weight}; wrist, sure: how the hand is turned to the thing, where the eye tells it better than the marks do; mid: where the lens looks, when the picture is a cut-out; natural: overrides of NAT; seen, far: how sure C0 and c0 are, radians and decimetres; stiff: how strongly the hand holds to it; sides: (finger, joint, direction in the thing's space, at least so far that way)."""
    def __init__(s,o): s.__dict__.update(dict(touch={},natural={},stiff=1.,wrist=None,sure=4.,free=(),sides=(),marks=[],thingmarks=[],turns=1.2,seen=.6,far=9.,slides=(9.,9,9),sig=None,squash=.003,press=.0012),**o); s.nat=dict(NAT,**s.natural); s.mid=o.get('mid') or (s.w/2,s.h/2)
    def split(s,x):
        C=turned(x[:3])@s.C0; c=s.c0+x[3:6]*.1; T=turned(x[6:9])@s.T0; W=s.W0+x[9:12]*.1; k=12; X={}
        for n in F: m=6 if n=='thumb' else 4; X[n]=x[k:k+m]*(np.array((.3,.3,20,20,20,20)) if m==6 else np.array((8,20,20,20)))+np.array(s.nat[n],float); k+=m
        return C,c,T,W,X
    def bones(s,X,n):
        y=X[n]; return finger(n,thumbaim(y[0],y[1]),y[2:5],y[5]) if n=='thumb' else finger(n,aimed(n,y[0]),y[1:4])
    def proj(s,C,c,p): q=p@C.T+c; return np.stack([s.mid[0]+s.f*q[...,0]/q[...,2],s.mid[1]-s.f*q[...,1]/q[...,2]],-1)
    def res(s,x,full=False):
        C,c,T,W,X=s.split(x); r=[]; parts['thumb'].k=shut('index',X['index'][1:]); lay={}
        for n in F: q,J=s.bones(X,n); lay[n]=(q@T.T+W,J@T.T+W)
        for q,u,v,g in s.thingmarks: r+=list((s.proj(C,c,np.array(q,float))-(u,v))/g)
        for n,j,u,v,g in s.marks:
            if n=='wrist': p=W
            elif j=='tip': o=parts[n]; e=lay[n][1]; k=np.argmax((lay[n][0]-e[2])@unit(e[3]-e[2])); p=lay[n][0][k]
            else: p=lay[n][1][int(j)]
            r+=list((s.proj(C,c,p)-(u,v))/g)
        palm=s.thing.d(SHUT@T.T+W); r+=[30*0+np.clip(-palm-s.squash,0,1).max()/.0004,np.clip(-palm-s.squash,0,1).sum()/.02]
        if 'palm' in s.touch: r.append(s.touch['palm']*np.sort(palm)[:12].mean()/.001)
        for n,j,way,least in s.sides: r.append(np.clip(least-lay[n][1][j]@unit(way),0,1)/.002)
        for n in F:
            o=parts[n]; d=s.thing.d(lay[n][0]); r+=[np.clip(-d-s.squash,0,1).max()/.0004,np.clip(-d-s.squash,0,1).sum()/.02]
            for j in range(3):
                if (n,j) in s.touch: m=o.pad&(o.seg==j); r.append(s.touch[n,j]*(np.sort(d[m])[:8].mean()+s.press)/.001)
            y=X[n]; g='thumb' if n=='thumb' else 'finger'; k=s.stiff; r+=list(k*(y-np.array(s.nat[n],float))/np.array((s.sig or SIG)[g])); r+=list((np.clip(np.array(LOW[g])-y,0,99)+np.clip(y-np.array(TOP[g]),0,99))/((.03,.03,1.5,1.5,1.5,2) if n=='thumb' else (1.5,1.5,1.5,1.5)))
            if n!='thumb': r.append((y[3]-.55*y[2])/8)
        for a,b in zip(F[1:],F[2:]):  # neighbours lie side by side, neither through nor far from each other
            la,lb=(np.concatenate([lay[n][1][k]+(lay[n][1][k+1]-lay[n][1][k])*np.linspace(0,1,6)[:,None] for k in range(3)]) for n in (a,b)); D=np.linalg.norm(la[:,None]-lb[None],axis=2); r+=[np.clip(.0165-D[5:,5:].min(),0,1)/.0006,np.clip(D.min(1)[-6:].mean()-.021,0,1)/(.004 if (a,b) not in s.free else .03)]
        lt=np.concatenate([lay['thumb'][1][k]+(lay['thumb'][1][k+1]-lay['thumb'][1][k])*np.linspace(0,1,6)[:,None] for k in range(3)])
        for a in ('index','middle'): la=np.concatenate([lay[a][1][k]+(lay[a][1][k+1]-lay[a][1][k])*np.linspace(0,1,6)[:,None] for k in range(3)]); r.append(np.clip(.0178-np.linalg.norm(lt[6:,None]-la[None,5:],axis=2).min(),0,1)/.0006)
        if s.wrist is not None: r+=list((T-s.wrist).ravel()*s.sure)
        r+=list(x[:3]/s.seen)+list(x[3:6]/s.far)+list(x[6:9]/s.turns)+list(x[9:12]/np.array(s.slides)); return (np.array(r),lay) if full else np.array(r)
    def fit(s,x=None,steps=60):
        x=np.zeros(12+6+16) if x is None else x; r=s.res(x); c=r@r; m=1e-2
        for it in range(steps):
            J=np.empty((len(r),len(x)))
            for k in range(len(x)): e=x.copy(); e[k]+=1e-4; J[:,k]=(s.res(e)-r)/1e-4
            A=J.T@J; g=J.T@r; done=False
            for _ in range(8):
                y=x-np.linalg.solve(A+m*np.diag(np.diag(A)+1e-6),g); q=s.res(y)
                if q@q<c: gain=c-q@q; x,r,c=y,q,q@q; m=max(m*.3,1e-7); done=True; break
                m*=4
            if not done or gain<1e-4*c: break
        return c,x
    def show(s,x,path):
        C,c,T,W,X=s.split(x); P={n:(aimed(n,X[n][0]),list(X[n][1:4])) for n in F[1:]}|{'thumb':(thumbaim(*X['thumb'][:2]),list(X['thumb'][2:5]),X['thumb'][5])}; v,_=R.skin(P); im=picture(s.photo); im=im[:,::-1] if s.mirror else im; k=1; img=im.copy(); z=np.full(im.shape[:2],9.); only=np.full(im.shape,.12)
        a,q=s.thing.mesh(); draw(only,z,a@C.T+c,q,(.55,.6,.5),s.f,s.mid); hand=(v@T.T+W)@C.T+c; draw(only,z,hand,R.polys,(1,.72,.55),s.f,s.mid); m=(z<9)[...,None]; over=np.where(m,.5*im+.5*only,im)
        _,lay=s.res(x,True)
        for n in F:
            for j,p in enumerate(s.proj(C,c,lay[n][1])):
                u,w=int(p[0]),int(p[1]); 
                if 3<u<s.w-4 and 3<w<s.h-4: over[w-2:w+3,u-2:u+3]=(0,1,1)
        for n,j,u,w,g in s.marks:
            u,w=int(u),int(w)
            if 3<u<s.w-4 and 3<w<s.h-4: over[w-3:w+4,u-1:u+2]=over[w-1:w+2,u-3:u+4]=(1,1,0)
        x0,y0,x1,y1=s.crop; write(path,np.concatenate([a[y0:y1,x0:x1] for a in (im,over,only)],1))
    def tell(s,x):
        C,c,T,W,X=s.split(x); r,lay=s.res(x,True); print('COST',round(float(r@r),1),'wrist',np.round(W,4).tolist(),'ahead',np.round(T[:,2],3).tolist(),'back',np.round(T[:,1],3).tolist(),'to the eye: thing ahead',np.round(C[:,2],3).tolist(),'up',np.round(C[:,1],3).tolist(),'hand ahead',np.round(C@T[:,2],3).tolist(),'at',np.round(c,3).tolist())
        for n in F: d=s.thing.d(lay[n][0]); print('  ',n,np.round(X[n],2).tolist(),'gap mm by bone',[round(1e3*float(np.sort(d[parts[n].seg==j])[:5].mean()),1) for j in range(3)])
        for n,j,u,v,g in s.marks: p=W if n=='wrist' else lay[n][0][np.argmax((lay[n][0]-lay[n][1][2])@unit(lay[n][1][3]-lay[n][1][2]))] if j=='tip' else lay[n][1][int(j)]; print('   mark',n,j,'off px',np.round(s.proj(C,c,p)-(u,v),0).tolist())
        return dict(at=T.tolist(),wrist=W.tolist(),fingers={n:X[n].tolist() for n in F})
# What the photographs gave, joint by joint (turn from the hand to the thing by columns, wrist, X): the bare hand round a perch of 21 cm, the left one under the belly and the right one
# round the tail of a bigger one, both of those seen with the head the other way about. z runs to the head, y to the fish's back; the nearer flank is -x, but +x under the belly.
HELD=json.load(open(os.environ['HANDS_CODE']+'/held.json'))
FEW=dict(finger=(5,6,6,6),thumb=(.12,.12,6,6,6,10))
def settle(name,h,w,at,touch,sides=(),W=None,natural=(),turns=.1,slides=(.4,.4,.15),stiff=1.,**k):
    """The hold of a photograph on a body half `h` high and half `w` wide: every joint within some 5 degrees, the pads pressed on."""
    q=HELD[name]; f=np.interp(at,Fish.AT,Fish.H); L=h/f; g=Fish(L,at,(Fish.AT,Fish.H,Fish.W*(w/L)/np.interp(at,Fish.AT,Fish.W))); X={n:list(q['fingers'][n]) for n in F}; X.update(natural)
    t=Trace(dict(w=0,h=0,f=1.,C0=np.eye(3),c0=np.array((0,0,1.)),thing=g,T0=np.array(q['at']),W0=np.array(q['wrist'])+np.array(W or (0,0,0)),natural=X,sig=FEW,touch=touch,sides=[(n,j,v,l*(h if v[1] else w)) for n,j,v,l in sides],turns=turns,slides=slides,stiff=stiff,**k)); c,x=t.fit(steps=60); return t,c,x
def row(t,x):  # as Grips.cs has it
    _,_,T,W,X=t.split(x); n=lambda v,d=4:f'{round(float(v),d)+0:g}f'; vec=lambda v,d=4:'new('+', '.join(n(q,d) for q in v)+')'; a=thumbaim(*X['thumb'][:2]); return f"Made({vec(W)}, {vec(T[:,2])}, {vec(T[:,1])}, {vec((-a[0],a[1],a[2]),3)}, "+', '.join(n(v,1) for v in [X['thumb'][5]]+[X[f][0] for f in F[1:]]+[v for f in F for v in (X[f][2:5] if f=='thumb' else X[f][1:4])])+')'
if __name__=='__main__':
    for name in sys.argv[1:]:
        env=dict(np=np,math=math,Fish=Fish,Bar=Bar,look=look,S=S); exec(open(f'{S}/trace/{name}.py').read(),env); o=env['o']; p=picture(o['photo']); o['h'],o['w']=p.shape[:2]
        if o.get('mirror'): o['marks']=[(n,j,o['w']-u,v,g) for n,j,u,v,g in o['marks']]; o['thingmarks']=[(q,o['w']-u,v,g) for q,u,v,g in o['thingmarks']]; a,b,c,d=o['crop']; o['crop']=(o['w']-c,b,o['w']-a,d); o['mid']=(o['w']-o['mid'][0],o['mid'][1]) if o.get('mid') else None
        else: o['mirror']=False
        t=Trace(o); best=None
        for T0 in o['starts']:
            t.T0=T0; c,x=t.fit(steps=o.get('steps',40)); print('START',round(float(c),1),flush=True); best=min((best,(c,x,T0)),key=lambda q:q[0]) if best else (c,x,T0)
        t.T0=best[2]; json.dump(t.tell(best[1]),open(f'{S}/trace/{name}.json','w')); t.show(best[1],f'{S}/trace/{name}.png')
