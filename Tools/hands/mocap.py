# What the arms of real people do, read from the CMU motion capture (mocap.cs.cmu.edu, free for any use, see CREDITS.md):
#   python3 -I mocap.py "clips/*.bvh"      needs numpy; clips from github.com/una-dinosauria/cmu-mocap, data/<subject>/<clip>.bvh
# prints the cast of 79_35 (CastArm.cs), the way the elbow goes (HandShape.Pole) and pace and bow of a reach (Hands.Fish).
# Clips used: fishing 79_34 79_35 80_12, chopping 79_01 80_71, picking up 80_08 69_70 69_71 69_72 111_17 26_09, drinking 79_38 80_40.
import sys,glob,numpy as np,math
PATH=sys.argv[1]
def load(p):
    L=open(p,errors='ignore').read().split('\n'); names,par,off,chan=[],[],[],[]; st=[]; i=0
    while not L[i].startswith('MOTION'):
        t=L[i].split()
        if t and t[0] in('ROOT','JOINT'): names.append(t[1]); par.append(st[-1] if st else -1); st.append(len(names)-1); off.append(0); chan.append([])
        elif t and t[0]=='End': st.append(-9)
        elif t and t[0]=='OFFSET' and st[-1]!=-9: off[st[-1]]=np.array([float(x) for x in t[1:4]])
        elif t and t[0]=='CHANNELS': chan[st[-1]]=t[2:]
        elif t and t[0]=='}': st.pop()
        i+=1
    n=int(L[i+1].split()[1]); D=np.array([[float(x) for x in l.split()] for l in L[i+3:i+3+n]])
    P=np.zeros((n,len(names),3)); R=np.zeros((n,len(names),3,3)); c=0
    def ax(k,a):
        a=np.radians(a); C,S=np.cos(a),np.sin(a); M=np.zeros((n,3,3)); u,v=[(1,2),(2,0),(0,1)][k]; M[:,k,k]=1; M[:,u,u]=C; M[:,v,v]=C; M[:,u,v]=-S; M[:,v,u]=S; return M
    for j in range(len(names)):
        o=np.tile(off[j],(n,1)); M=np.tile(np.eye(3),(n,1,1))
        for ch in chan[j]:
            if 'position' in ch: o[:,'XYZ'.index(ch[0])]=D[:,c]+0
            else: M=M@ax('XYZ'.index(ch[0]),D[:,c])
            c+=1
        if par[j]<0: P[:,j],R[:,j]=o,M
        else: q=par[j]; P[:,j]=P[:,q]+np.einsum('nij,nj->ni',R[:,q],o); R[:,j]=R[:,q]@M
    return names,P,R
def arms(f):
    N,P,R=load(f); ix={n:i for i,n in enumerate(N)}; g=lambda n:P[:,ix[n]]
    out=[]
    for s in ('Right','Left'):
        up=np.linalg.norm(g(s+'Arm')-g(s+'ForeArm'),axis=1).mean(); fo=np.linalg.norm(g(s+'ForeArm')-g(s+'Hand'),axis=1).mean(); k=.57/(up+fo)
        side=g('RightArm')-g('LeftArm'); spine=g('Neck')-g('Spine'); y=spine/np.linalg.norm(spine,axis=1,keepdims=True); x=side-y*(side*y).sum(1,keepdims=True); x/=np.linalg.norm(x,axis=1,keepdims=True); z=np.cross(x,y)
        # ahead: away from the back; toes tell which
        toe=(g('RightToeBase')-g('RightFoot')+g('LeftToeBase')-g('LeftFoot')).mean(0); z*=np.sign((z.mean(0)@toe)); m=1 if s=='Right' else -1
        B=np.stack([x*m,y,z],2); loc=lambda p:np.einsum('nji,nj->ni',B,p-g('Neck'))*k
        out.append(dict(S=loc(g(s+'Arm')),E=loc(g(s+'ForeArm')),W=loc(g(s+'Hand')),up=up*k,fo=fo*k))
    return out

np.set_printoptions(precision=2,suppress=True,linewidth=170)
for f in glob.glob(PATH):
    if '79_35' in f:
        a=arms(f)[0]; w=a['W']-a['S']; print('CAST wrist from where it was at 5.45 s'); [print(t/120,w[t]-w[654]) for t in range(654,900,6)]

# the elbow
np.set_printoptions(precision=2,suppress=True,linewidth=160)
def perp(v,l): v=v-l*(v*l).sum(1,keepdims=True); return v/np.linalg.norm(v,axis=1,keepdims=True)
W,H,G=[],[],[]
for gi,f in enumerate(sorted(glob.glob(PATH))):
    for a in arms(f):
        w=(a['W']-a['S'])[120::6]; e=(a['E']-a['S'])[120::6]; l=w/np.linalg.norm(w,axis=1,keepdims=True); h=e-l*(e*l).sum(1,keepdims=True); m=np.linalg.norm(h,axis=1)>.05
        W.append(w[m]); H.append((h/np.maximum(np.linalg.norm(h,axis=1,keepdims=True),1e-6))[m]); G.append(np.full(m.sum(),gi))
W,H,G=map(np.concatenate,(W,H,G)); print(len(W),W.min(0),W.max(0))
X1=lambda w:np.concatenate([np.ones((len(w),1)),w/.57],1)
def fit(X,W,H,lam=3): A=X(W); return np.linalg.solve(A.T@A+lam*np.eye(A.shape[1]),A.T@H)
L=W/np.linalg.norm(W,axis=1,keepdims=True); err=lambda h,H:np.degrees(np.arccos(np.clip((h*H).sum(1),-1,1)))
old=perp(np.tile([1.3,-1,-.1],(len(W),1)),L); e=err(old,H); print('old pole mean',e.mean(),'p90',np.percentile(e,90))
for nm,x in (('linear',X1),):
    C=fit(x,W,H); e=err(perp(x(W)@C,L),H); cv=np.concatenate([err(perp(x(W[G==g])@fit(x,W[G!=g],H[G!=g]),L[G==g]),H[G==g]) for g in np.unique(G)]); print(nm,'mean',e.mean(),'p90',np.percentile(e,90),'left out',cv.mean(),np.percentile(cv,90)); print(repr(C.round(3)))

# a reach
rows=[]
for f in sorted(glob.glob(PATH)):
    for a,s in zip(arms(f),'RL'):
        w=(a['W'])[120:]; k=np.ones(9)/9; w=np.stack([np.convolve(w[:,i],k,'valid') for i in range(3)],1); v=np.linalg.norm(np.gradient(w,axis=0),axis=1)*120
        i=0
        while i<len(v):
            if v[i]>.12:
                j=i
                while j<len(v) and v[j]>.12: j+=1
                d=np.linalg.norm(w[min(j,len(w)-1)]-w[i]); T=(j-i)/120; path=v[i:j].sum()/120
                if d>.12 and T<1.8 and d/path>.75 and i>0 and j<len(v): 
                    q=np.cumsum(v[i:j])/v[i:j].sum(); peak=np.argmax(v[i:j])/(j-i); l=w[i:j]-w[i]; u=(w[j-1]-w[i]); u=u/np.linalg.norm(u); off=l-np.outer(l@u,u); m=np.argmax(np.linalg.norm(off,axis=1))
                    rows.append((T,d,v[i:j].max()/(path/T),peak,np.linalg.norm(off[m])/d,off[m][1]/d,*np.interp(np.linspace(0,1,11),np.linspace(0,1,j-i),q)))
                i=j
            i+=1
r=np.array(rows); np.set_printoptions(precision=2,suppress=True,linewidth=170); print(len(r)); print('time',np.median(r[:,0]),'dist',np.median(r[:,1]),'peak/mean',np.median(r[:,2]),'when',np.median(r[:,3]),'arc',np.median(r[:,4]),'up',np.median(r[:,5])); A=np.stack([np.ones(len(r)),r[:,1]],1); print('T = a + b d',np.linalg.lstsq(A,r[:,0],rcond=None)[0]); print('progress',np.median(r[:,6:],0)); t=np.linspace(0,1,11); print('smooth  ',t*t*(3-2*t)); print('minjerk ',t**3*(10-15*t+6*t*t))
