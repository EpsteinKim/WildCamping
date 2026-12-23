# The closed hand's own shape, from the scan of a real hand round a handle: our mesh, posed as fit.py found, drawn onto the scan's skin, and what bones and joint shapes
# lack put back to rest as S_<finger>_0, one shape in four parts: Arm.cs brings each in as its finger closes.
import os,sys; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE'])
from fit import *
K=np.load(S+'/out/fit.npz'); x=K['x']; [R.shapes.pop(k,None) for k in [f'{n}_0' for n in FN]]
e=np.unique(np.sort(np.concatenate([P0[:,[a,(a+1)%4]] for a in range(4)]),1),axis=0); ea,eb=e.T; deg=np.bincount(e.ravel(),minlength=len(V0)).astype(float)
lap=lambda u:deg[:,None]*u-(lambda a:(np.add.at(a,ea,u[eb]),np.add.at(a,eb,u[ea]),a)[2])(np.zeros_like(u))
names=R.names; thumb=sum(R.W[:,names.index(f'thumb_{j}')] for j in (1,2,3)); ramp=lambda v,a,b:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
whole=(V0[:,2]>-.100).astype(float)
rim=np.unique(t[hand[t].any(1)&~hand[t].all(1)]); rims=KDTree(len(rim)); [rims.insert(c,i) for i,c in enumerate(v[rim].tolist())]; rims.balance()  # where the handle cuts the scan's skin off, its edge pulls the wrong way
def draw(p,u,steps,part):
    """The posed mesh drawn onto the scan's skin, stiff at first; where the handle hides the scan the rest is carried along."""
    for lam,far,least in steps:
        for _ in range(3):
            q=p+u; nq=norms(q)*SGN; to,pn,w=match(q,nq,np.arange(len(q)),far,least); w=w*part*np.array([m>0 and rims.find(c)[2]>.004 for m,c in zip(w,to.tolist())]); t2,n2,w2=ongrip(q,nq,far*1.3,.35); m2=(w2>0)&((w==0)|(np.linalg.norm(t2-q,axis=1)<np.linalg.norm(to-q,axis=1))); to[m2],pn[m2],w[m2]=t2[m2],n2[m2],.6*part[m2]; b=(w*((to-p)*pn).sum(1))[:,None]*pn+.04*w[:,None]*(to-p)
            A=lambda y:(w*(y*pn).sum(1))[:,None]*pn+.04*w[:,None]*y+lam*(.1*lap(y)+.4*lap(lap(y)))+1e-3*y+(1-part)[:,None]*y*lam
            r=b-A(u); d=r.copy(); rr=(r*r).sum()
            for _ in range(160):
                Ad=A(d); al=rr/(d*Ad).sum(); u=u+al*d; r=r-al*Ad; rn_=(r*r).sum()
                if rn_<1e-14: break
                d=r+rn_/rr*d; rr=rn_
    m=w>.5; print('DRAWN',lam,'met',round(float(m.sum()/max(1,(part>.5).sum())),2),'left mm',round(float(np.abs(((p+u-to)*pn).sum(1)[m]).mean()*1000),2),'moved mm',(np.linalg.norm(u,axis=1)[part>.5].mean()*1000).round(2),(np.linalg.norm(u,axis=1).max()*1000).round(1),flush=True); return u,w
STEPS=((60,.012,.35),(20,.010,.45),(8,.008,.5),(3,.007,.55),(1.2,.006,.6),(.6,.005,.6))
# the bones follow what was drawn, so that little is left for the shape; the finger ends bend with the joints before them, as hands do
PRIOR[9:30]=np.r_[np.tile([.05,.05,.25,.5],4),.05,.05,.2,.2,.2]
for turn in range(5):
    p,pts,T,k=put(x); u,w=draw(p,np.zeros_like(p),STEPS[:3 if turn<4 else 6],whole)
    if turn==4: break
    i=np.flatnonzero(w>.5)[::5]; goal=(p+u)[i]
    for _ in range(8): x=solve(lambda y:(lambda e:e/np.sqrt(1+(e/.006)**2))(put(y)[0][i]-goal).ravel()*1000,np.r_[0:6,7:30],math.sqrt(len(i)),x)
print('BONES',x[9:25].reshape(4,4).round(1).tolist(),x[25:30].round(2).tolist(),'size',round(math.exp(x[6]),3)); K=dict(K,x=x)
fz=T@rv(np.r_[x[7],x[8],0])[:,2]; print('FOREARM to the handle, degrees',round(math.degrees(math.acos(abs(fz@ax))),1),'wrist',np.degrees(x[7:9]).round(1)); np.savez(S+'/out/fit.npz',**K)
# A rod, an oar and a net are thinner than that handle: the thing comes nearer to the palm, and the ball of the thumb and the heel close on it instead of standing off.
THIN=.0128*k; q=p+u; nq=norms(q)*SGN; flesh=R.W[:,R.names.index('hand')]+R.W[:,R.names.index('thumb_1')]; a,rd,l=round_(q); on_=(flesh>.6)&(np.abs(l-np.interp(a,bins,RB))<.002)&((nq*rd).sum(1)<-.6*l); way=unit((rd[on_]/l[on_][:,None]).mean(0)); near_=np.interp(a[on_],bins,RB).mean()-THIN
ah=ax@T; ah=ah if ah[0]<0 else -ah; oh=((o+way*near_)[None]-W0-x[3:6])[0]@T/k; oh=oh-ah*(oh[0]/ah[0]); np.savez(S+'/out/lies.npz',at=np.array((-ah[2]/ah[0],oh[2],-.026-.0128-oh[1],0,0,-ah[1]/ah[0]))); print('THIN lies at',np.load(S+'/out/lies.npz')['at'].round(4).tolist())
rd=rd-way*near_; l=np.linalg.norm(rd,axis=1); out=rd/l[:,None]; gap=l-THIN; m=(flesh>.6)&(a>a[on_].min()-.004)&(a<a[on_].max()+.004)&(gap<.013)&(gap>-.006)&((nq*out).sum(1)<-.35); print('THIN moved nearer by',round(near_*1000,1),'mm, skin on it',int(m.sum()),'gap before',np.percentile(gap[m]*1000,[10,50,90]).round(1))
free=np.exp(-np.linalg.norm(q[:,None]-q[m][::9][None],axis=2).min(1)/.012); hold=(1-free)*.5; w=m*.6; b=-(w*gap)[:,None]*out; A=lambda y:(w*(y*out).sum(1))[:,None]*out+hold[:,None]*y+1.5*(.1*lap(y)+.4*lap(lap(y))); e2=np.zeros_like(u); r_=b.copy(); d=r_.copy(); rr=(r_*r_).sum()
for _ in range(300): Ad=A(d); al_=rr/(d*Ad).sum(); e2+=al_*d; r_-=al_*Ad; rn_=(r_*r_).sum(); d=r_+rn_/rr*d; rr=rn_
u=u+e2; print('THIN flesh moved mm',round(float(np.linalg.norm(e2,axis=1).max()*1000),1),'left',round(float(np.abs((gap+(e2*out).sum(1))[m]).mean()*1000),2))
for _ in range(60): a=np.zeros_like(u); np.add.at(a,ea,u[eb]); np.add.at(a,eb,u[ea]); u=u+(a/deg[:,None]-u)*(.6*sum(R.W[:,R.names.index(f'{n}_3')] for n in F))[:,None]  # the scan has no nails: the finger ends take its form, not its skin
P=pose_of(x); fr,_=R.frames(P); fr['fore']=(rv(np.r_[x[7],x[8],0]),0); M=np.zeros((len(p),3,3))
for a,nm in enumerate(names): M+=R.W[:,a,None,None]*fr[nm][0]
d=np.linalg.solve(M,(u@T/k)[...,None])[...,0]
# in the forearm it is the arm's own form; about the wrist it belongs mostly to the wrist bent back, the rest to the closed hand
z=V0[:,2]; hand_=ramp(z,.002,.040); own=ramp(-z,.004,.040); mid=1-hand_-own; base=d*(own+.45*mid)[:,None]
g=np.stack([np.exp(-((V0[:,0]-(J0[f,0,0]*np.clip(V0[:,2]/J0[f,0,2],.35,1)))/.0095)**2)+1e-6 for f in range(1,5)],1); g/=g.sum(1,keepdims=True); fw=np.stack([sum(R.W[:,names.index(f'{n}_{j}')] for j in (1,2,3)) for n in FN],1); s=fw.sum(1,keepdims=True); share=fw+np.maximum(0,1-s)*g; share/=share.sum(1,keepdims=True); share=np.concatenate([thumb[:,None],share*(1-thumb)[:,None]],1)*hand_[:,None]
# what drives a part is how far its finger's two first joints are closed against the scan's
full={n:round(float(sum(P[n][1][:2])),1) for n in FN}; print('CLOSED AT',full)
o=dict(np.load(S+'/out/rig0.npz')); o['v']=o['v']+base
for a,n in enumerate(F): q=d*share[:,a,None]; q[np.linalg.norm(q,axis=1)<2e-5]=0; o[f'S_{n}_0']=q
q=d*(.55*mid)[:,None]; q[np.linalg.norm(q,axis=1)<2e-5]=0; o['S_wrist_3']=q; print('WRIST bent back by',round(float(np.degrees(x[7])),1),'THUMB aim',P['thumb'][0].round(2).tolist(),P['thumb'][1:])
stiff(o); np.savez(S+'/out/rig.npz',**o)
import view,bpy
sc=view.scene(700,24,.5); b=view.mat('b',(.5,.47,.45),.5); mid=back(np.array((.005,-.02,.05))); I=lambda q:(q-W0-x[3:6])@T/k
for nm,q,f in (('old',I(p),P0),('new',I(p+u),P0),('scan',I(v),t)):
    ob=view.mesh('a',back(q),f,b)
    for kk,(dd,su) in enumerate((((0,1,.05),(.7,.6,-.5)),((.1,.55,1),(.8,.5,-.2)),((-1,.3,.2),(.2,.8,.3)),((1,.4,.2),(-.2,.8,.4)))): view.shot(f'close_{nm}{kk}',mid,back(np.array(dd,float)),.2,sun=su)
    bpy.data.objects.remove(ob)
