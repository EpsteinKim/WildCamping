# Brings the pads of the holds in Grips.cs to where flesh presses on the thing (written back there; run it after `code`), and makes the shapes of that pressed flesh for export.py (press.npz), for the holds seen near.
import os,sys,re,json; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE'])
from holds import *; import view; from look import skinmat
CS=open(sys.argv[-1]).read()
def held(name):
    m=re.search(rf'\b{name} = Made\((.*?)\)(?=[,;]?\n)',CS)[1]; x=[float(v) for v in re.findall(r'-?\d+\.?\d*(?=f|\b)',m.replace('new',''))]; w,a,u,t,s,b=x[:3],x[3:6],x[6:9],x[9:12],x[12:17],x[17:]
    return dict(W=np.array(w),T=look(a,u),thumb=np.array((-t[0],t[1],t[2])),splay=np.array(s),bend=np.array(b).reshape(5,3))
def spin_():  # turned round the seat as Hands.Lay does
    h=held('Spin'); Z=axis((0,0,1),-15); h['T'],h['W']=Z@h['T'],Z@h['W']; return h
def P_(h): return {'thumb':(unit(h['thumb']),list(h['bend'][0]),h['splay'][0])}|{n:(aimed(n,h['splay'][k+1]),list(h['bend'][k+1])) for k,n in enumerate(F[1:])}
def round_(g):
    def f(h,q):
        p=q@h['T'].T+h['W']; r=np.hypot(p[:,0],p[:,1])[:,None]; return g.d(p),np.stack([p[:,0],p[:,1],np.zeros(len(p))],1)/np.maximum(r,1e-6)@h['T']
    return f
SEG={n:[R.names.index(f'{n}_{j}') for j in (1,2,3)] for n in F}; TOP=R.W.argmax(1)
PADS={}
for f,n in enumerate(F): PADS[n]=[np.flatnonzero((TOP==SEG[n][s])&(np.einsum('ij,j->i',N0,-R.rest[n][s][:,1])>.45)) for s in range(3)]
def normals_(v):
    p=R.polys; n=np.zeros_like(v); q=np.cross(v[p[:,2]]-v[p[:,0]],v[p[:,3]]-v[p[:,1]])
    for k in range(4): np.add.at(n,p[:,k],q)
    return n/(np.linalg.norm(n,axis=1,keepdims=True)+1e-12)
sgn=1 if (normals_(R.v)*N0).sum()>0 else -1
DISTAL={n:np.flatnonzero(TOP==SEG[n][2]) for n in F}
def between_(h,q):
    """Thumb and forefinger against each other: the plane half way between them where they are nearest."""
    nq=normals_(q)*sgn; ia,ib=DISTAL['thumb'],DISTAL['index']; D=np.linalg.norm(q[ia][:,None]-q[ib][None],axis=2); i,j=np.unravel_index(np.argsort(D,None)[:60],D.shape); c=(q[ia[i]].mean(0)+q[ib[j]].mean(0))/2; n=unit(nq[ib[j]].mean(0)-nq[ia[i]].mean(0))
    r=q-c; k=r@n; near=np.linalg.norm(r-k[:,None]*n,axis=1)<.009; d=np.full(len(q),.05); out=np.zeros_like(q); t=(TOP==SEG['thumb'][2])&near; x=(TOP==SEG['index'][2])&near; d[t]=k[t]; out[t]=n; d[x]=-k[x]; out[x]=-n; return d,out
knob=lambda name,fingers=('thumb',):(lambda:held(CALLED[name]),round_(JOBS[name][0]),fingers)
CALLED=dict(rod='Spin',fly='Fly',crank='Crank',line='Line',flyknob='FlyKnob',pinch='Pinch',take='Take',knob='Knob'); SHOWN=('rod','fly','crank','line')
HOLDS=dict(rod=(spin_,round_(spin),F),fly=(lambda:held('Fly'),round_(fly),F),crank=knob('crank',('thumb','index')),line=(lambda:held('Line'),between_,('thumb','index')),flyknob=knob('flyknob'),pinch=knob('pinch'),take=knob('take'),knob=knob('knob'))
DEEP=dict(rod=.0022,fly=.0022,crank=.0020,line=.0016,flyknob=.0014,pinch=.0010,take=.0010,knob=.0014)
def written(cs,name,h):
    """Thumb, splays and bends of a hold in Grips.cs; where it lies stays."""
    n=lambda x,d:f'{round(float(x),d)+0:g}f'; t=unit(h['thumb']); tail='new('+', '.join(n(x,3) for x in (-t[0],t[1],t[2]))+'), '+', '.join(n(x,1) for x in [*h['splay'],*h['bend'].ravel()])
    out,c=re.subn(rf'(\b{name} = Made\((?:new\([^)]*\), ){{3}})new\(.*?\)(?=[,;]?\n)',lambda m:m[1]+tail+')',cs); assert c==1,name; return out
NAIL={n:(game(np.array(c)),game(np.array(u))) for n,(c,u) in json.load(open(S+'/out/nail.json')).items()}
E=np.concatenate([R.polys[:,[k,(k+1)%4]] for k in range(4)]); L0=np.linalg.norm(R.v[E[:,0]]-R.v[E[:,1]],axis=1)
def spreadout(s,times,keep=.96,hold=None):
    m=None if hold is None else hold; o=s.copy()
    for _ in range(times):
        a=np.zeros_like(s); c=np.zeros(len(s)); np.add.at(a,E[:,0],s[E[:,1]]); np.add.at(a,E[:,1],s[E[:,0]]); np.add.at(c,E[:,0],1); np.add.at(c,E[:,1],1); s=(a.T/np.maximum(c,1)).T*keep
        if m is not None: s[m]=o[m]
    return s
def deepest(name,h,n):
    q,_=R.skin(P_(h)); d,_=HOLDS[name][1](h,q); return [float(-np.sort(d[TOP==SEG[n][s]])[:8].mean()) for s in (0,1,2)]
BEND=22  # degrees of a thumb's end joint that presses
def squeeze(name,h):
    """The pads sink in by DEEP, no joint deeper than flesh gives, and the thumb presses with its end joint bent."""
    for n in HOLDS[name][2]:
        f=F.index(n); rng=np.random.default_rng(f); th=n=='thumb'; b0=h['bend'][f].copy(); s0=h['splay'][f]; a0=unit(h['thumb']); before=deepest(name,h,n)
        def put(x):
            h['bend'][f]=b0+x[:3]
            if th: h['thumb']=axis((0,1,0),x[3])@axis((1,0,0),x[4])@a0
            else: h['splay'][f]=s0+x[3]
        def cost(x):
            put(x); d=np.array(deepest(name,h,n))*1000; c=4*(d[2]-DEEP[name]*1000)**2+4*np.clip(d[:2]-2.6,0,99)@np.clip(d[:2]-2.6,0,99)+(.3*max(0,-d[1]-1.5)**2 if name in('rod','fly') and not th else 0)
            c+=.04*(np.clip(h['bend'][f]-(100,112,72),0,99)**2).sum()+.04*(np.clip((0,0,8 if not th else 0)-h['bend'][f],0,99)**2).sum()+.5*((x[0]/14)**2+(x[1]/16)**2+(x[2]/16)**2*(not th)+(x[3]/(8 if th else 4))**2+((x[4]/8)**2 if th else 0)); return c+(((h['bend'][f][2]-BEND)/3)**2 if th else .3*((h['bend'][f][2]-.55*h['bend'][f][1])/14)**2)
        x=np.zeros(5); c=cost(x); sd=4.
        for _ in range(350):
            y=x+rng.normal(size=5)*sd*(rng.random(5)<.6); k=cost(y)
            if k<c: x,c=y,k; sd=min(6,sd*1.25)
            else: sd=max(.25,sd*.97)
        put(x); print('SQUEEZE',name,n,round(c,2),'depth mm',np.round(np.array(before)*1000,1),'->',np.round(np.array(deepest(name,h,n))*1000,1),'bends',np.round(b0,1),'->',np.round(h['bend'][f],1),'side',np.round(x[3:],1),flush=True)
def shape(name,h):
    P=P_(h); q,_=R.skin(P); d,out=HOLDS[name][1](h,q); of=np.isin(TOP,[SEG[n][s] for n in HOLDS[name][2] for s in (0,1,2)]); m=of&(d<.0002)&(d>-.006)
    s=np.zeros_like(q); s[m]=out[m]*(.0002-d[m])[:,None]; s=spreadout(s,10,.93,m)
    # What is pressed away comes out beside it, along the skin's own normal: as much as sank in, a millimetre at most.
    n=normals_(q)*sgn; sunk=np.where(m,-np.minimum(d,0),0); ring=spreadout(np.where(m,1.,0.),14,1.); ring=np.where(m,0,ring)*np.clip(d/.0012,0,1); ring/=max(ring.max(),1e-9); area=np.zeros(len(q)); np.add.at(area,E[:,0],L0**2/4); np.add.at(area,E[:,1],L0**2/4)
    for a in HOLDS[name][2]:
        w=np.isin(TOP,SEG[a]); k=(sunk*area)[w].sum()/max((ring*area)[w].sum(),1e-12); s[w]+=n[w]*(ring[w]*min(k,.0013))[:,None]
    # The nail and its bed stay stiff.
    for a,(c,u) in NAIL.items():
        r=R.v-c; l=np.linalg.norm(r,axis=1); t=np.clip((.0125-l)/.005,0,1); s*=1-(t*t*(3-2*t)*np.clip((r@u+.0045)/.003,0,1)*np.isin(TOP,SEG[a]))[:,None]
    fr,_=R.frames(P); M=np.zeros((len(q),3,3))
    for k,nm in enumerate(R.names): M+=R.W[:,k,None,None]*fr[nm][0]
    o=np.linalg.solve(M,s[...,None])[...,0]; o[np.linalg.norm(o,axis=1)<5e-5]=0
    print('PRESS',name,'touch',int(m.sum()),'moved',int((o!=0).any(1).sum()),'of',len(o),'most mm',round(float(np.linalg.norm(o,axis=1).max())*1000,2)); return o
def draw(name,h,o,tag):
    sc=view.scene(700,32,.55); sk=skinmat(); keep=R.v; R.v=R.v+o; q,_=R.skin(P_(h)); R.v=keep; p=q@h['T'].T+h['W']; ob=view.mesh('h',back(p),R.polys,sk); uv=np.load(S+'/out/uv.npy'); ob.data.uv_layers.new(name='UVMap').data.foreach_set('uv',uv.astype(np.float32).ravel())
    co=view.mat('c',(.3,.22,.14),.7)
    if name!='line':
        g=dict(rod=spin,fly=fly,crank=JOBS['crank'][0])[name]; l0,l1=max(g.span[0],-.12),min(g.span[1],.28); z=np.linspace(l0,l1,40)
        for a,b in zip(z[:-1],z[1:]): view.rod(back(np.zeros(3)),back(np.array((0,0,1.))),float(g.radius(np.array([a]))[0]),a,b,co)
    tips=np.concatenate([p[PADS[n][2]] for n in HOLDS[name][2]]).mean(0); eye=dict(rod=(-.75,.75,-.5),fly=(-.6,.9,-.5),crank=(-.1,1,-.2),line=(0,0,0))[name]
    eye=np.array(eye,float) if name!='line' else h['T']@np.array((-1,.3,-.1)); view.shot(f'press_{name}_{tag}',back(tips),back(eye),.10,sun=(.4,.3,.8))
if __name__=='__main__':
    only=os.environ.get('ONLY','').split(',') if os.environ.get('ONLY') else HOLDS; made=dict(np.load(S+'/out/press.npz')) if only is not HOLDS else {}  # ONLY=crank: the others stay as they are
    for name in only:
        h=HOLDS[name][0](); squeeze(name,h); CS=written(CS,CALLED[name],h)
        if name not in SHOWN: continue
        made[name]=shape(name,h)
        if os.environ.get('DRAW'): draw(name,h,made[name]*0,'before'); draw(name,h,made[name],'after')
    np.savez_compressed(S+'/out/press.npz',**made); open(sys.argv[-1],'w').write(CS); print('PRESSED',*made)
