import bpy,sys,os,math,json,time,numpy as np
S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE']); from rig import *
SIZE=int(os.environ.get('SIZE','2048')); T0=time.time()
def log(*a): print('T4',round(time.time()-T0,1),*a,flush=True)
D=np.load(S+f'/out/bakes{SIZE}.npz'); pos,on,tn,scn,thick,hit=(D[k] for k in ('pos','on','tn','scn','thick','hit')); nail={k:(np.array(a),np.array(b)) for k,(a,b) in json.load(open(S+'/out/nail.json')).items()}
hit=hit&(np.abs(np.linalg.norm(on,axis=-1)-1)<.04)  # at the edge of an island the bake's margin mixes in black: dark dots round the finger ends
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def box1(a,r):
    r=max(1,int(r))
    for ax in (0,1):
        c=np.cumsum(np.pad(a,[(r+1,r) if k==ax else (0,0) for k in range(a.ndim)],'edge'),ax,dtype=np.float64); n=a.shape[ax]; a=((np.take(c,range(2*r+1,2*r+1+n),ax)-np.take(c,range(0,n),ax))/(2*r+1)).astype(np.float32)
    return a
def blur(a,r): return box1(box1(a,r*.7),r*.7)
H=hit.astype(np.float32)
def mblur(a,r,w=None):
    w=H if w is None else w; d=blur(w,r)+1e-4; return blur(a*(w[...,None] if a.ndim==3 else w),r)/(d[...,None] if a.ndim==3 else d)
gy,gx=np.gradient(pos,axis=(0,1)); ppm=1/np.median(np.linalg.norm(gx,axis=-1)[hit&(np.linalg.norm(gx,axis=-1)<.001)]); log('texel',1000/ppm,'mm'); mm=ppm/1000
R=Rig(S+'/out/rig.npz'); J={n:[back(R.J[f,k]) for k in range(4)] for f,n in enumerate(F)}
rng=np.random.default_rng(5)
def noise(period,seed):  # smooth in 3D, so no seam shows; period in metres
    r=np.random.default_rng(seed).random((32,32,32),np.float32); p=pos/period; i=np.floor(p).astype(np.int32); f=p-i; f=f*f*(3-2*f); o=np.zeros(pos.shape[:2],np.float32)
    for a in (0,1):
        for b in (0,1):
            for c in (0,1): o+=r[(i[...,0]+a)&31,(i[...,1]+b)&31,(i[...,2]+c)&31]*(f[...,0] if a else 1-f[...,0])*(f[...,1] if b else 1-f[...,1])*(f[...,2] if c else 1-f[...,2])
    return o*2-1
def cells(size,seed):  # distance to the nearest and the next grain, in 3D
    p=pos/size; i=np.floor(p).astype(np.int32); r=np.random.default_rng(seed).random((16,16,16,3),np.float32); d1=np.full(pos.shape[:2],9,np.float32); d2=d1.copy()
    for a in (-1,0,1):
        for b in (-1,0,1):
            for c in (-1,0,1):
                q=i+np.array((a,b,c)); d=np.linalg.norm(q+r[q[...,0]&15,q[...,1]&15,q[...,2]&15]-p,axis=-1); m=d<d1; d2=np.where(m,d1,np.minimum(d2,d)); d1=np.where(m,d,d1)
    return d1,d2
# ---- where on the hand
dorsal=ramp(on[...,2]+.25*on[...,0]*0,-.25,.35); 
seam=mblur(np.where(dorsal>.5,1,0).astype(np.float32),2*mm)
def spot(p,r): return np.exp(-np.sum((pos-p)**2,-1)/(r*r))
nailm=np.zeros(pos.shape[:2],np.float32); moon=nailm.copy(); free=nailm.copy(); fold=nailm.copy()
SZ=dict(thumb=(.0068,.0072),index=(.0052,.0060),middle=(.0055,.0063),ring=(.0052,.0060),little=(.0042,.0050))
for n in F:
    c,u=nail[n]; al=unit(J[n][3]-J[n][2]); al=unit(al-u*(al@u)); s=np.cross(al,u); w,l=SZ[n]; q=pos-(c-al*.0008); x,y,z=q@s/w,q@al/l,q@u
    d=(np.abs(x)**3.2+np.abs(y)**3.2)**(1/3.2); near=(np.abs(z)<.006)&(on@u>.05); k=(1-ramp(d,.93,1.02))*near; nailm=np.maximum(nailm,k); free=np.maximum(free,k*ramp(y,.70,.86)); moon=np.maximum(moon,k*(1-ramp(y+.25*x*x,-.72,-.52))); fold=np.maximum(fold,np.exp(-((d-1.06)/.07)**2)*near*(y<.6))
log('masks')
# folds of loose skin over the finger's joints: arcs across the finger, bowed away from the joint on either side
lines=np.zeros(pos.shape[:2],np.float32)
for n in F:
    for k,(wide,reach) in ((1,(.0085,.0062)),(2,(.0068,.0036))):
        if n=='thumb' and k==1: continue
        al=unit(J[n][k+1]-J[n][k-1]); u=nail[n][1] if n=='thumb' else np.array((0,0,1.)); u=unit(u-al*(al@u)); s=np.cross(al,u); q=pos-J[n][k]; x,y,z=q@s,q@al,q@u; near=ramp(z,.001,.005)*np.exp(-(x/wide)**4)
        for i,c in enumerate(np.linspace(-1,1,5 if k==1 else 3)): lines=np.maximum(lines,near*(1-.45*abs(c))*np.exp(-((y-c*reach*(1-.5*(x/wide)**2)-.0004*noise(.004,90+i))/.00042)**2)*np.clip(.75+.6*noise(.005,95+i),.2,1))
lines*=1-nailm
kn=sum(spot(J[n][1]+np.array((0,0,1))*.006,.0095) for n in F)+.8*sum(spot(J[n][2]+np.array((0,0,1))*.005,.0065) for n in F)+.7*sum(spot(J[n][0]+np.array((0,0,1))*.012,.014) for n in F[1:])
tips=sum(spot(J[n][3],.012) for n in F); pads=spot(np.array((.035,-.045,-.03)),.026)+.8*spot(np.array((-.03,-.04,-.03)),.026)+.7*sum(spot(J[n][0]+np.array((0,-.006,-.018)),.011) for n in F[1:])
# ---- the photograph without its light: only what differs from the skin a centimetre around it
ok=H*(scn.mean(-1)>.03); ls=np.log(np.clip(scn,.02,1)); g=ls.mean(-1); lo_=mblur(ls,6*mm,ok); rat=ls-lo_; e=np.abs(g-mblur(g,.7*mm,ok)); tear=np.clip(mblur((e>.16).astype(np.float32),2.6*mm)*9,0,1); bad=1.0*spot(np.array((.004,-.040,-.035)),.017)*(1-seam)+.9*spot(np.array((.034,-.012,-.018)),.024)+.6*spot(np.array((.045,-.035,-.03)),.016)*(1-seam)+.97*np.clip(1.5*spot(np.array((.032,-.082,-.007)),.017),0,1); wristy=ramp(pos[...,1],-.012,.004); keep=ok*(1-tear)*(1-.6*wristy)*(1-np.clip(bad,0,1)); log('photo',tear.mean())  # the last: the scan's folds between thumb and forefinger's root lie in rings, and round a bent forefinger they were a swirl
# the thumb's edge, where back and palm of the scan meet, came out in long hard folds
t0,t1=J['thumb'][0],J['thumb'][3]; t_=np.clip((pos-t0)@(t1-t0)/((t1-t0)@(t1-t0)),-.3,1.1); edge=np.exp(-(np.linalg.norm(pos-t0-t_[...,None]*(t1-t0),axis=-1)/.019)**4)*np.exp(-((dorsal-.42)/.5)**2)*(1-nailm); keep=keep*(1-.97*edge)
rat=np.clip(rat,-.36,.24)*keep[...,None]; thin=rat-mblur(rat,2.2*mm); rat=(.5*rat+.6*thin)*seam[...,None]+thin*(1.5+.5*(thin<0))*(1-seam)[...,None];  # mostly its lines, on the palm nothing else: broader marks of the scan look like bruises
rat=rat*(1-.35*np.clip(sum(spot(J[n][1]+np.array((0,0,1))*.006,.011) for n in F),0,1)*seam)[...,None]; grey=rat.mean(-1); fineg=(g-mblur(g,1.3*mm,ok))*keep; fineg=np.clip(fineg,-.3,.2)
# ---- colour, linear-ish mixing in sRGB values
def C(*c): return np.array(c,np.float32)/255
def mix(a,b,t): return a+(b-a)*t[...,None]
back_,palm_,pink,vein=C(185,143,121),C(211,159,138),C(200,111,95),C(158,142,136)
col=mix(np.broadcast_to(palm_,pos.shape),back_,seam); col=mix(col,pink,np.clip((0.60*kn*seam+.58*tips+.42*pads*(1-seam))*(1+.35*noise(.0032,61)),0,.8)); col=col*(1+.022*noise(.011,1)+.018*noise(.0045,2))[...,None]; col[...,0]*=1+.012*noise(.017,3); col[...,2]*=1+.02*noise(.02,4)
# blood in patches under the skin, paler islands between
blot=np.clip(noise(.013,62)*.8+noise(.0045,63)*.25,-1,1); col*=1+blot[...,None]*np.array((.010,-.022,-.026),np.float32)
# veins, low contrast, wandering over the back of the hand
def path(ps): 
    ps=np.array(ps); d=np.full(pos.shape[:2],9,np.float32); xy=pos[...,:2]+.0016*np.stack([noise(.012,11),noise(.012,12)],-1)
    for a,b in zip(ps[:-1],ps[1:]): t=np.clip((xy-a)@(b-a)/((b-a)@(b-a)),0,1); d=np.minimum(d,np.linalg.norm(xy-a-t[...,None]*(b-a),axis=-1))
    return d
V=[[(-.033,-.083),(-.028,-.062),(-.017,-.042),(-.013,-.012),(-.012,.05)],[(-.011,-.082),(-.013,-.060),(-.017,-.042)],[(.011,-.080),(.009,-.055),(.017,-.032),(.021,.0),(.02,.05)],[(-.011,-.066),(.009,-.052)],[(.034,-.052),(.022,-.026)]]
vd=np.min([path(v) for v in V],0); vm=np.exp(-(vd/.0023)**2)*np.clip(.75+.6*noise(.011,69),.25,1.1)*seam*ramp(on[...,2],.25,.7); col=mix(col,vein,.40*vm); col=mix(col,C(140,82,68),.38*lines)
col=col*np.exp(rat*np.array((.70,.80,.82)))*(1+.0*grey)[...,None]
d1,d2=cells(.00085,7); log('cells'); line=1-ramp(d2-d1,.02,.22); 
fr=(rng.random(1)*0)[0]; freck=np.clip(noise(.0022,21)*.6+noise(.006,22)*.6-.62,0,1)*seam; col*= (1-.35*freck)[...,None]*np.array((1,1,1))
# earth that no lake washes out: in the creases, round the nails, under their ends
crease=np.clip(-grey/(1+.7*(1-seam))*5-.16,0,1)*(1-nailm); dirt=np.clip((.10+.12*seam)*crease*(.6+.4*noise(.009,64))+.40*fold*np.clip(.55+.6*noise(.003,65),0,1)+.03*np.clip(noise(.014,66)-.1,0,1),0,.5); col=mix(col,C(98,72,54),dirt)
nc=mix(np.broadcast_to(C(212,146,134),pos.shape),C(226,188,176),moon*.7); nc=mix(nc,C(222,205,190),free); rim=np.exp(-((free-.35)/.22)**2)*(free>.02)*np.clip(.6+.7*noise(.002,67),0,1); nc=mix(nc,C(112,86,66),0.32*rim); nc=nc*(1+.015*noise(.004,31))[...,None]
col=mix(col,C(190,122,108),.35*fold); col=mix(col,nc,nailm)
# two creases across the palm side of the wrist
bend_=sum(np.exp(-((pos[...,1]-y0-.0016*noise(.02,81)-.12*pos[...,0]**2/.03)/.0011)**2) for y0 in (.001,-.0075))*(1-seam)*np.clip(.6+.7*noise(.012,82),0,1); col=col*(1-.07*bend_)[...,None]
# ---- relief in metres
h=(.00016*np.clip(grey,-.4,.2)+.00022*fineg)*(1-nailm)*(1-.0*seam); h+=-.000036*line*(.35+.65*seam)*(1-nailm)+.000018*noise(.0006,41)*(1-nailm); h+=.00022*vm*(1-nailm); h+=-.00011*lines; h+=-.00006*fold; h+=-.00016*bend_
h=np.where(hit,h,0); dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5*ppm; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5*ppm; lim=1.0; s=np.sqrt(dx*dx+dy*dy)+1e-9; k_=np.minimum(1,lim/s); dx*=k_; dy*=k_
b=tn/np.maximum(np.linalg.norm(tn,axis=-1,keepdims=True),1e-6); b=np.where(b[...,2:]>.2,b,np.array((0,0,1.))); flat_=np.maximum(.9*edge,.4*np.maximum(seam*ramp(pos[...,1],.004,-.012)*(1-ramp(-pos[...,1],.082,.094)),.6*(1-seam)))[...,None]; b=b*(1-flat_)+np.array((0,0,1.))*flat_;  # the scan's tendons stood out like wax
nrm=np.stack([b[...,0]/b[...,2]-dx,b[...,1]/b[...,2]-dy,np.ones_like(h)],-1); nrm/=np.linalg.norm(nrm,axis=-1,keepdims=True)
smooth=.41+.09*noise(.0045,51)+.085*noise(.0011,52)-.04*seam-.16*np.clip(-grey*4,0,1)+.05*tips+.06*kn*seam-.09*line*(.4+.6*seam)-.25*dirt; smooth=smooth*(1-nailm)+(.58+.03*noise(.0012,53)-.14*free)*nailm
ao=np.clip(1+1.2*np.clip(grey,-.4,0),.5,1)*(1-.25*fold)
# What a closed hand hides from the sky: rays from every vertex of the hand in its grip. Arm.cs takes it back as the fingers open.
from mathutils.bvhtree import BVHTree; from mathutils.kdtree import KDTree; from grip import pose as posed
grip_=json.load(open(S+'/out/grips.json'))['spin']; grip_={k:grip_[k] for k in F}
v,_=R.skin(posed({k:np.array(a) for k,a in grip_.items()})); P_=R.polys; nv=np.zeros_like(v); q=np.cross(v[P_[:,2]]-v[P_[:,0]],v[P_[:,3]]-v[P_[:,1]]); [np.add.at(nv,P_[:,k],q) for k in range(4)]; nv/=np.linalg.norm(nv,axis=1,keepdims=True)+1e-12
if ((v-v.mean(0))*nv).sum()<0: nv=-nv
tree=BVHTree.FromPolygons(v.tolist(),P_.tolist()); u_=np.random.default_rng(4).normal(size=(72,3)); u_/=np.linalg.norm(u_,axis=1,keepdims=True); FAR=.09; open_=np.ones(len(v))
for i in range(len(v)):
    o_=v[i]+nv[i]*.0012; hid=0
    for d in u_:
        w=nv[i]+d*.98; h_=tree.ray_cast(o_.tolist(),(w/np.linalg.norm(w)).tolist(),FAR); hid+=0 if h_[3] is None else 1-(h_[3]/FAR)**2
    open_[i]=1-hid/len(u_)
open_=open_/(1-.45*(1-open_))  # skin lights skin
for _ in range(2): a_=np.zeros_like(open_); n_=np.zeros_like(open_); [(np.add.at(a_,P_[:,k],open_[P_[:,(k+1)%4]]),np.add.at(n_,P_[:,k],1),np.add.at(a_,P_[:,(k+1)%4],open_[P_[:,k]]),np.add.at(n_,P_[:,(k+1)%4],1)) for k in range(4)]; open_=.5*open_+.5*a_/np.maximum(n_,1)
rest_=back(R.v); kd=KDTree(len(rest_)); [kd.insert(c.tolist(),i) for i,c in enumerate(rest_)]; kd.balance(); st=SIZE//512; at=np.argwhere(hit[::st,::st]); low=np.zeros((512,512),np.float32); got=low.copy()
for y,x in at: f_=kd.find_n(pos[y*st,x*st].tolist(),3); w=np.array([1/(d+2e-4) for _,_,d in f_]); low[y,x]=(w*open_[[i for _,i,_ in f_]]).sum()/w.sum(); got[y,x]=1
big=lambda a:blur(np.kron(a,np.ones((st,st),np.float32)),st*1.2); ao=ao*big(low)/np.maximum(big(got),1e-3)*hit; ao=np.maximum(ao,.8*nailm); log('closed hand',open_.min(),open_.mean())
# margins: spread what is known over the empty ground, so that no mip bleeds black
def fill(a,base):
    f=a*H[...,None] if a.ndim==3 else a*H; w=H.copy(); o=a.copy()
    for r in (4,24,160): d=blur(w,r); q=blur(f,r)/(np.maximum(d,1e-4)[...,None] if a.ndim==3 else np.maximum(d,1e-4)); m=(~hit)&(d>1e-3)&(o_[...] if False else True); o=np.where((m&(~done(r)))[...,None] if a.ndim==3 else m&(~done(r)),q,o)
    return o
_d={}
def done(r):
    if r not in _d: _d[r]={4:np.zeros_like(hit),24:blur(H,4)>1e-3,160:blur(H,24)>1e-3}[r]
    return _d[r]
col=fill(np.clip(col,0,1),None); smooth=fill(np.clip(smooth,0,1),None); ao=np.where(blur(H,160)>1e-3,fill(np.clip(ao,0,1),None),1); nrm=np.where(hit[...,None],nrm,np.array((0,0,1.)))
def save(name,a,kind='JPEG',srgb=False):
    N=SIZE; a=np.clip(a,0,1)  # 54 px/cm at 2048
    j=bpy.data.images.new(name,N,N,alpha=kind=='PNG'); j.colorspace_settings.name='sRGB' if srgb else 'Non-Color'; o=np.ones((N,N,4),np.float32); o[...,:a.shape[2]]=a; j.pixels.foreach_set(o.ravel()); j.file_format=kind; j.filepath_raw=f'{S}/tex/{name}.'+('png' if kind=='PNG' else 'jpg'); j.save(quality=94) if kind=='JPEG' else j.save()
# A tanned hand: a little less red than the scan says, and dark enough not to burn out white over dark water. The violet of dusk is taken out in Bounce.cs.
L_=np.where(col<.04045,col/12.92,((col+.055)/1.055)**2.4); g_=np.maximum(L_[...,1],1e-4); L_=np.stack([g_*(L_[...,0]/g_)**.88,g_,g_*(L_[...,2]/g_)**1.12],-1)*.86; col=np.where(L_<.0031308,L_*12.92,1.055*np.maximum(L_,1e-6)**(1/2.4)-.055)
save('skin_d',col,srgb=True); save('skin_n',nrm*.5+.5); save('skin_m',np.stack([np.zeros_like(h),ao,1-.35*np.clip(noise(.02,68),0,1)*(1-nailm),smooth],-1),'PNG'); log('done',col[hit].mean(0))

# ---- water on it: a film and small drops, 4 cm a tile, for HDRP's detail map (red: darker, green and alpha: slope, blue: smoother). Hands.cs turns it up and lets it dry.
n=1024; px=.04/n; w=np.zeros((n,n),np.float32); q=np.random.default_rng(9)
for k in range(70):
    r_=(.0003+.0009*q.random()**3)/px; c=q.random(2)*n; m=int(r_*1.5)+2; ii=np.arange(-m,m+1); yy,xx=np.meshgrid(ii,ii,indexing='ij'); a=q.random()*3; e=1+.35*np.sin(np.arctan2(yy,xx)*2+a); d=np.clip(1-((yy-c[0]%1)**2+(xx-c[1]%1)**2)/(r_*e)**2,0,1); Y,X=(yy+int(c[0]))%n,(xx+int(c[1]))%n; w[Y,X]=np.maximum(w[Y,X],np.sqrt(d)*r_*px*.28)
sx=(np.roll(w,-1,1)-np.roll(w,1,1))/(2*px); sy=(np.roll(w,-1,0)-np.roll(w,1,0))/(2*px); l=1/np.sqrt(sx*sx+sy*sy+1); drop=(w>1e-5).astype(np.float32)
SIZE=n; save('skin_w',np.stack([.42+.04*drop,.5-.5*sy*l,.72+.2*drop,.5-.5*sx*l],-1),'PNG')
