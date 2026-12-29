# The trunk's part in what arms do, from the CMU motion capture (clips and source as in mocap.py, walks 07_01 08_01 35_01):
#   <python with numpy> -I trunk.py <folder of clips>
# prints how the shoulder joint moves on the chest with the hand (all but zero: these clips hold the collar bone rigid), the chest's turn in the cast of 79_35 beside the hand, and in walking.
import sys,glob,re,numpy as np
src=open(__file__.replace('trunk.py','mocap.py')).read(); exec(src[src.index('def load'):src.index('def arms')])
np.set_printoptions(precision=3,suppress=True,linewidth=170)
unit=lambda v:v/np.linalg.norm(v,axis=-1,keepdims=True)
def body(f):
    N,P,R=load(f); ix={n:i for i,n in enumerate(N)}; g=lambda n:P[:,ix[n]]
    k=.57/np.mean([np.linalg.norm(g(s+'Arm')-g(s+'ForeArm'),axis=1).mean()+np.linalg.norm(g(s+'ForeArm')-g(s+'Hand'),axis=1).mean() for s in('Right','Left')])
    toe=(g('RightToeBase')-g('RightFoot')+g('LeftToeBase')-g('LeftFoot'))
    def frame(x,y): y=unit(y); x=unit(x-y*(x*y).sum(1,keepdims=True)); z=np.cross(y,x)*-1; z=np.cross(x,y); return np.stack([x,y,z],2)
    # chest: by its own bone, set upright and square where the clip is on average
    C=R[:,ix['Spine1']]; sh=g('RightArm')-g('LeftArm'); up=g('Neck')-g('Spine'); F=frame(sh,up)
    fwd=np.sign((F[:,:,2]*toe).sum(1).mean()); 
    if fwd<0: F[:,:,2]*=-1
    rel=np.einsum('nji,njk->nik',C,F).mean(0); u,_,v=np.linalg.svd(rel); chest=np.einsum('nij,jk->nik',C,u@v)
    return N,P*k,ix,chest,g,k
yaw=lambda v:np.degrees(np.unwrap(np.arctan2(v[:,0],v[:,2])))
W,S=[],[]; who=[]
for f in sorted(glob.glob(sys.argv[1]+'/*.bvh')):
    N,P,ix,chest,g,k=body(f); n=f.split('/')[-1][:-4]
    for s,m in(('Right',1),('Left',-1)):
        loc=lambda p:np.einsum('nji,nj->ni',chest,p-P[:,ix['Spine1']])*np.array([m,1,1])
        a,w=loc(P[:,ix[s+'Arm']]),loc(P[:,ix[s+'Hand']]); 
        if n not in('07_01','08_01','35_01'): W.append((w-a.mean(0))[120::6]/.57); S.append((a-a.mean(0))[120::6]); who.append(n+s[0])
A=np.concatenate(W); B=np.concatenate(S); X=np.c_[np.ones(len(A)),A,np.maximum(0,np.linalg.norm(A,axis=1)-.8)]; M=np.linalg.lstsq(X.T@X+3*np.eye(X.shape[1]),X.T@B,rcond=None)[0]
print('collar: shoulder moves on the chest, m, by wrist (x out, y up, z ahead, over .8) / .57\n',M,'\nrms before',B.std(0),'left',(B-X@M).std(0),'range',np.percentile(B,[2,98],axis=0))
N,P,ix,chest,g,k=body(sys.argv[1]+'/79_35.bvh'); hips=yaw(np.cross(P[:,ix['RightUpLeg']]-P[:,ix['LeftUpLeg']],np.array([0,1,0]))); y=yaw(chest[:,:,2]); hd=yaw(np.einsum('nij,j->ni',load(sys.argv[1]+'/79_35.bvh')[2][:,ix['Head']],np.array([0,0,1.])))
w=P[:,ix['RightHand']]-P[:,ix['RightArm']]; neck=P[:,ix['Neck']]; pit=np.degrees(np.arcsin(chest[:,1,2])); rol=np.degrees(np.arcsin(chest[:,1,0]))
print('CAST t, chest yaw, hips yaw, head yaw, chest pitch(+back), roll, neck, wrist on shoulder')
for t in range(600,960,8): print(round(t/120,2),(y-y[654])[t].round(1),(hips-hips[654])[t].round(1),(hd-hd[654])[t].round(1),(pit-pit[654])[t].round(1),(rol-rol[654])[t].round(1),(neck-neck[654])[t]@chest[654],w[t]@chest[654])
for n in('07_01','08_01','35_01'):
    N,P,ix,chest,g,k=body(f'{sys.argv[1]}/{n}.bvh'); y=yaw(chest[:,:,2]); hp=yaw(np.cross(P[:,ix['RightUpLeg']]-P[:,ix['LeftUpLeg']],np.array([0,1,0]))); neck=P[:,ix['Neck']]; T=np.arange(len(y)); fit=lambda v:v-np.polyval(np.polyfit(T,v,3),T)
    rf=P[:,ix['RightFoot'],1]; lf=P[:,ix['LeftFoot'],1]; roll=np.degrees(np.arcsin(chest[:,1,0])); step=(P[:,ix['RightFoot']]-P[:,ix['LeftFoot']]); d=unit((P[-1,0]-P[0,0])[None]*np.array([1,0,1]))[0]; a=step@d
    print(n,'chest yaw amp',fit(y).std()*1.41,'hips',fit(hp).std()*1.41,'roll',fit(roll).std()*1.41,'up m',fit(neck[:,1]).std()*1.41,'corr chest yaw with right foot ahead',np.corrcoef(fit(y),a)[0,1],'speed',np.linalg.norm(P[-1,0]-P[0,0])/len(y)*120)
