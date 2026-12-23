# Fits the rig to a scan of a real hand closed round a handle (CREDITS.md: Hand Scan 5.1): where it lies, how every joint is bent, and its proportions.
# HANDS_GRIPPED: scan.npz with v (metres, Blender's axes) and t. Writes out/fit.npz: the scan in hand space, the handle's axis there and the pose.
import os,sys; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE'])
from rig import *; from mathutils.bvhtree import BVHTree; from mathutils.kdtree import KDTree
R=Rig(S+'/out/rig0.npz'); d=np.load(os.environ.get('HANDS_GRIPPED',S+'/scan-racket/scan.npz')); v=game(d['v'].astype(float)); t=d['t'][:,::-1]
fn=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); n=np.zeros_like(v); [np.add.at(n,t[:,k],fn) for k in range(3)]; n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-15; n*=1 if ((v-v.mean(0))*n).sum()>0 else -1
# the handle: where it stands free, the axis; elsewhere what lies on its radius and looks straight out of it
def axisfit(m):
    q=v[m]; c=[]
    for y in np.arange(q[:,1].min(),q[:,1].max(),.004):
        s=q[np.abs(q[:,1]-y)<.0015]
        if len(s)<40: continue
        A=np.c_[2*s[:,0],2*s[:,2],np.ones(len(s))]; x=np.linalg.lstsq(A,(s[:,0]**2+s[:,2]**2),rcond=None)[0]; r=math.sqrt(max(0,x[2]+x[0]**2+x[1]**2)); c.append((x[0],y,x[1],r))
    return np.array(c)
free=axisfit(v[:,1]>-.045); lo=axisfit((v[:,1]<-.215)&(v[:,0]>.17)); c=np.concatenate([free,lo]); c=c[(c[:,3]>.012)&(c[:,3]<.035)]; A=np.c_[c[:,1],np.ones(len(c))]; kx,kz=[np.linalg.lstsq(A,c[:,i],rcond=None)[0] for i in (0,2)]
ax=unit((kx[0],1,kz[0])); o=np.array((kx[1],0,kz[1])); print('HANDLE axis',ax.round(3),'radii',(c[:,3]*1000).round(1).tolist())
rel=v-o; al=rel@ax; rad=rel-al[:,None]*ax; r=np.linalg.norm(rad,axis=1); rn=(n*rad).sum(1)/np.maximum(r,1e-9)
handle=(r<.0225)&(rn>.86)|(r<.018)|(al>-.047)&(r<.0215)|(al<-.205)&(r<.034)&(v[:,0]>.16); hand=~handle; print('POINTS',len(v),'hand',hand.sum())
bins=np.arange(al.min(),al.max(),.004); RB=np.array([np.percentile(r[handle&(np.abs(al-b)<.004)],40) if (handle&(np.abs(al-b)<.004)).sum()>8 else np.nan for b in bins]); RB=np.interp(bins,bins[~np.isnan(RB)],RB[~np.isnan(RB)]); round_=lambda q:(lambda a,p:(a,p,np.linalg.norm(p,axis=1)))((q-o)@ax,(q-o)-((q-o)@ax)[:,None]*ax)
def ongrip(p,N,far,least):
    """Where skin that faces the handle lies on it: the scan has no skin there."""
    a,rd,l=round_(p); out=rd/np.maximum(l,1e-6)[:,None]; d=l-np.interp(a,bins,RB); return p-out*d[:,None],-out,((np.abs(d)<far)&((N*out).sum(1)<-least)).astype(float)
edge=BVHTree.FromPolygons(v.tolist(),t[hand[t].all(1)].tolist()); kd=None
tn=fn/ (np.linalg.norm(fn,axis=1,keepdims=True)+1e-15); tn=tn*(1 if ((v[t].mean(1)-v.mean(0))*tn).sum()>0 else -1); tn=tn[hand[t].all(1)]
P0=R.polys
def norms(q):
    k=np.zeros_like(q); f=np.cross(q[P0[:,2]]-q[P0[:,0]],q[P0[:,3]]-q[P0[:,1]]); [np.add.at(k,P0[:,i],f) for i in range(4)]; return k/(np.linalg.norm(k,axis=1,keepdims=True)+1e-15)
SGN=1 if (norms(R.v)*(R.v-R.v.mean(0))).sum()>0 else -1
FN=F[1:]; J0,V0=R.J.copy(),R.v.copy()
# parameters: place 6, size 1, forearm 2, fingers 4x4, thumb 5, proportions: roots 4x3, thumb root 3, lengths 5x3
x0=np.zeros(60); x0[9:25]=[-.05*30,50,72,42, 0,62,72,42, .05*30,68,64,38, .1*30,70,55,34]; x0[25:30]=[.5,-.3,10,3,3]  # which way, up, its turn about itself, the two outer joints

SCALE=np.r_[[.1]*3,[.01]*3,.01,[.1]*2,np.tile([5,8,8,8],4),[.12,.12,8,8,10],[.002]*12,[.002]*3,[.03]*15]
PRIOR=np.r_[[0]*6,.02,[0]*2,np.tile([.10,.03,.10,.18],4),[.05,.05,.15,.15,.15],[.15]*15,[.12]*15]
def model(x):
    """The rig with its proportions changed: joints moved and every finger's flesh stretched along its bones."""
    move=x[[42,43,44]+list(range(30,42))].reshape(5,3); return proportioned(V0,R.W,R.names,J0,move,np.exp(x[45:60].reshape(5,3)))
def pose_of(x):
    P={k:(aimed(k,x[9+4*i]),list(x[10+4*i:13+4*i])) for i,k in enumerate(FN)}; a,e=x[25],x[26]; P['thumb']=(np.array((-math.sin(a)*math.cos(e),math.sin(e),math.cos(a)*math.cos(e))),[0,x[28],x[29]],x[27]); return P
def aimed(k,splay): a=np.array(AIM[k],float); s=math.radians(splay); return np.array((a[0]*math.cos(s)+a[2]*math.sin(s),a[1],a[2]*math.cos(s)-a[0]*math.sin(s)))
# Landmarks read off the scan's pictures (Blender axes, metres): where a knuckle stands out, seen along an axis; the joint lies its depth of flesh below.
whole=BVHTree.FromPolygons(back(v).tolist(),np.load(os.environ.get('HANDS_GRIPPED',S+'/scan-racket/scan.npz'))['t'].tolist()); bn=back(n); near=KDTree(len(v)); [near.insert(c,i) for i,c in enumerate(back(v).tolist())]; near.balance()
def below(at,along,depth):
    c=whole.ray_cast(at,along)[0]; m=unit(np.mean([bn[i] for _,i,_ in near.find_range(c,.005)],0)); return np.array(c)-m*depth
bx=lambda px:-.185-(px-500)*.00016; bz=lambda py:-.125-(py-506)*.00016; fy=lambda px:.063-(px-500)*.00016
L={}
for k,m,pi,di,ti in (('index',(460,330),(409,285),(610,350),(280,335)),('middle',(545,440),(484,410),(680,480),(318,440)),('ring',(595,545),(509,545),(660,603),(252,528)),('little',(655,655),(484,660),(610,688),(232,588))):
    L[k,0]=below((bx(m[0]),.3,bz(m[1])),(0,-1,0),.010); L[k,1]=below((-.5,fy(pi[0]),bz(pi[1])),(1,0,0),.008); L[k,2]=below((-.5,fy(di[0]),bz(di[1])),(1,0,0),.0065); L[k,3]=below((-.185+(ti[0]-400)*.0002,-.2,-.125-(ti[1]-406)*.0002),(0,1,0),.007)
HOLD=(1,1,.3,.6)
THUMB={1:(.1683,-.1153,-.0429),2:(.1749,-.0748,-.0399),3:(.1768,-.0490,-.0399)}  # the thumb's joints, in game axes
wrist=game(np.array((-.135,.060,-.178))); L={k:game(q) for k,q in L.items()}|{('thumb',j):np.array(q) for j,q in THUMB.items()}; end=v[back(v)[:,0]>-.06].mean(0); fdir=unit(wrist-end)
for k in FN: print('MARKS',k,[round(float(np.linalg.norm(L[k,j+1]-L[k,j])*1000),1) for j in range(3)],'to wrist',round(float(np.linalg.norm(L[k,0]-wrist)*1000),1),'mm; ours',[round(float(np.linalg.norm(J0[F.index(k),j+1]-J0[F.index(k),j])*1000),1) for j in range(3)],round(float(np.linalg.norm(J0[F.index(k),0])*1000),1))
def canon(M,w): z=unit(M[1]-w); x=M[3]-M[0]; x=unit(x-z*(x@z)); y=np.cross(z,x); return ((M-w)@np.stack([x,y,z],1)*1000).round(1).tolist()
print('KNUCKLES scan',canon(np.array([L[k,0] for k in FN]),wrist),'\nKNUCKLES ours',canon(J0[1:,0],np.zeros(3)))
A_=np.array([J0[F.index(k),0] for k in FN]+[np.zeros(3)]); B_=np.array([L[k,0] for k in FN]+[wrist]); ca,cb=A_.mean(0),B_.mean(0); U,_,Vt=np.linalg.svd((A_-ca).T@(B_-cb)); D_=np.diag([1,1,np.sign(np.linalg.det(Vt.T@U.T))]); F0=Vt.T@D_@U.T; W0=cb-F0@ca
def marks(x,pts,T): 
    r=[(pts[k][j]-L[k,j])*(HOLD[j] if k!='thumb' else .5) for k,j in L]+[(W0+x[3:6]-wrist)*.4,(T@rv(np.r_[x[7],x[8],0])[:,2]-fdir)*.08]; return np.concatenate(r)*1000
rv=lambda r:axis(r,math.degrees(np.linalg.norm(r))) if np.linalg.norm(r)>1e-9 else np.eye(3)
def put(x,shapes=True):
    q,J=model(x); keep=(R.v,R.J); R.v,R.J=q,J
    try: p,pts=R.skin(pose_of(x),shapes,fore=rv(np.r_[x[7],x[8],0]))
    finally: R.v,R.J=keep
    T=rv(x[:3])@F0; k=math.exp(x[6]); return p*k@T.T+W0+x[3:6],{a:np.array(b)*k@T.T+W0+x[3:6] for a,b in pts.items()},T,k
def residuals(x,ix,iters):
    p,_,_,_=put(x); N=norms(p)*SGN; return p,N
def match(p,N,ix,far,least):
    to=np.zeros((len(ix),3)); pn=np.zeros((len(ix),3)); w=np.zeros(len(ix))
    for a,i in enumerate(ix):
        c,nn,f,dist=edge.find_nearest(p[i].tolist(),far)
        if c is None or tn[f]@N[i]<least: continue
        to[a]=c; pn[a]=tn[f]; w[a]=1
    return to,pn,w
def solve(res,D,st,x):
    r0=res(x); Jm=np.stack([(res(x+np.eye(60)[i]*SCALE[i]*.05)-r0)/.05 for i in D],1); pr=PRIOR[D]*st; xs=(x-x0)[D]/SCALE[D]; H=Jm.T@Jm+np.diag(pr**2+1e-3*np.diag(Jm.T@Jm)+1e-6); g=np.linalg.solve(H,-(Jm.T@r0+pr**2*xs)); y=x.copy(); y[D]+=np.clip(g,-2,2)*SCALE[D]*.8; return y
if __name__=='__main__' and os.environ.get('MARKS'): sys.exit()
if __name__=='__main__':
    rng=np.random.default_rng(1); x=x0.copy(); free_=np.zeros(60,bool); fore=V0[:,2]<-.12; ok=np.flatnonzero(~fore)
    pv=v[hand&(np.abs(rel[:,1])<9)]; pn_=n[hand]; pv=v[hand]; pick=rng.choice(len(pv),900,False)
    def onlymarks(y): q,J=model(y); T=rv(y[:3])@F0; k=math.exp(y[6]); keep=R.J; R.J=J; pts=R.frames(pose_of(y))[1]; R.J=keep; return marks(y,{a:np.array(b)*k@T.T+W0+y[3:6] for a,b in pts.items()},T)
    for it in range(70): x=solve(onlymarks,np.arange(30),3,x)
    print('MARKS left, mm',{f'{k[0][:2]}{k[1]}':round(float(np.linalg.norm(e))/(HOLD[k[1]] if k[0]!='thumb' else .5),1) for k,e in zip(L,onlymarks(x)[:-6].reshape(-1,3))},'size',round(math.exp(x[6]),3),flush=True)
    for it in range(60):
        stage=(0 if it<4 else 1 if it<25 else 2); free_[:]=True; free_[30:]=False
        ix=rng.choice(ok,1100,False); far=(.02,.012,.008)[stage]; least=(.3,.4,.5)[stage]
        p,N=residuals(x,None,0); to,pn,w=match(p,N,ix,far,least)
        tree=KDTree(len(p)); [tree.insert(c,i) for i,c in enumerate(p.tolist())]; tree.balance(); jx=np.array([tree.find(c)[1] for c in pv[pick].tolist()]); jd=np.linalg.norm(p[jx]-pv[pick],axis=1); jw=((N[jx]*pn_[pick]).sum(1)>least)&(jd<far)
        def res(y):
            q,pts,T,_=put(y); a=w*((q[ix]-to)*pn).sum(1); b=jw*((q[jx]-pv[pick])*pn_[pick]).sum(1); s=w[:,None]*(q[ix]-to)*.15; h=lambda e:e/np.sqrt(1+(e/.004)**2); return np.r_[h(a)*1000,h(b)*1000,s.ravel()*1000,marks(y,pts,T)*(6,5,4)[stage]]
        x=solve(res,np.flatnonzero(free_),math.sqrt(len(ix))*(1 if stage<2 else .5),x)
        if it%6==5 or it==59: print('FIT',it,stage,'mm',round(float(np.abs(((p[ix]-to)*pn).sum(1)[w>0]).mean()*1000),2),'met',round(float(w.mean()),2),'back',round(float(jd[jw].mean()*1000),2),round(float(jw.mean()),2),flush=True)
    p,pts,T,k=put(x); print('MARKS left, mm',{f'{k[0][:2]}{k[1]}':round(float(np.linalg.norm(e))/(HOLD[k[1]] if k[0]!='thumb' else .5),1) for k,e in zip(L,onlymarks(x)[:-6].reshape(-1,3))}); print('SIZE',round(k,3),'fore',np.degrees(x[7:9]).round(1),'\nFINGERS',x[9:25].reshape(4,4).round(1).tolist(),'\nTHUMB',x[25:30].round(2).tolist(),'\nROOTS mm',(x[30:45].reshape(5,3)*1000).round(1).tolist(),'\nLENGTHS',np.exp(x[45:]).reshape(5,3).round(2).tolist())
    fz=T@rv(np.r_[x[7],x[8],0])[:,2]; print('FOREARM to the handle, degrees',round(math.degrees(math.acos(abs(fz@ax))),1),'hand to it',round(math.degrees(math.acos(abs(T[:,2]@ax))),1))
    I=lambda q:(q-W0-x[3:6])@T/k; np.savez(S+'/out/fit.npz',x=x,scan=I(v),t=t,hand=hand,axis=ax@T,on=I(o[None])[0],r=r,al=al)
    import view,bpy
    sc=view.scene(600,24,.55); g=view.mat('g',(.55,.52,.5),.6); b=view.mat('b',(.30,.42,.60),.6); mid=back(I(p).mean(0)*0+np.array((.005,-.02,.05)))
    for nm,mk in (('ours',lambda:view.mesh('a',back(I(p)),P0,b)),('scan',lambda:view.mesh('s',back(I(v)),t,g))):
        ob=mk()
        for kk,(dd,s) in enumerate((((0,1,.05),(.7,.6,-.5)),((.1,.55,1),(.8,.5,-.2)),((-1,.3,.2),(.2,.8,.3)),((0,-1,.2),(.6,.5,.4)),((1,.4,.2),(-.2,.8,.4)))): view.shot(f'fit_{nm}{kk}',mid,back(np.array(dd,float)),.24,sun=s)
        bpy.data.objects.remove(ob)
