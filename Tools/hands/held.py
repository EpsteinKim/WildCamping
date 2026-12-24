# The holds taken from photographs (trace.py, held.json), settled on fish of each size and written into Assets/Scripts/Body/Grips.cs: only numpy, so any Python that has it will do.
import os,re,sys; sys.path.insert(0,os.environ['HANDS_CODE'])
from trace import *
OPEN=dict(finger=(5,6,6,6),thumb=(.12,.12,6,6,6,10))
def lying(h,w):  # a small fish on the fingers of the left hand as its owner sees it: the thumb along its back, two fingers out from under the belly, the tips of the last two up its near side
    A={('index',1):.5,('middle',1):.6,('ring',1):.6,('ring',2):1,('little',2):1,('thumb',2):.8,'palm':.5}
    # Up in the fork of the thumb: by the pads alone there was a dark hollow of 14 mm over a slim one's back. A small or a deep one lies lower, or the forefinger comes over its snout.
    fork=np.interp(h,(.018,.026),(.2,1))*np.interp(w/h,(.55,.72),(1,.35)); A.update({('thumb',0):.5*fork,('thumb',1):1.5*fork})
    return settle('perch',h,w,.42,A,W=(0,-.008*fork,0),sides=[(n,3,(-1,0,0),.3) for n in ('ring','little')])
def under(h,w):  # a bigger one along the hand's way under the belly: the palm below it, the fingers up its far side, the thumb along the near one towards the head
    # As in the photograph `belly`, but the hand further under: there the last two fingers show below the fish, which from above looks like a hand held out beside it.
    # Its tip stays near: held out along the fish it came to the gills, and into the flank of one that is thick there. On a big one it lies low.
    k=np.clip((h-.04)/.03,0,1); near=np.interp(h,(.034,.040,.051,.0685,.085),(.085,.08,.078,.085,.09)); lift=np.interp(h,(.034,.051,.0685),(58,42,16))
    O={(n,j):.6 for n in F[1:] for j in (1,2)}; O.update({'palm':1,('thumb',2):.8}); best=None
    for aim in ((.95,-.7),(1.05,-.55)):  # from one start alone the thumb may end folded under the belly
        HELD['open']=dict(at=look((-.9,.12*k,-.42),(-.1,-1,0)).tolist(),wrist=[.066+.012*k,-h-.026,.02],fingers=dict(index=[-6,lift,26,14],middle=[-1,lift+4,28,15],ring=[4,lift+4,28,15],little=[9,lift+2,26,14],thumb=[*aim,0,2,2,30]))
        got=settle('open',h,w,.47,O,sides=[('thumb',3,(1,0,0),.75),('thumb',3,(0,1,0),-.5-.33*k),('thumb',2,(1,0,0),.7),('thumb',3,(0,0,-1),-near/w)]+[(n,3,(-1,0,0),.3) for n in F[1:]],turns=.2,slides=(.25,.4,.04),stiff=.8)
        if not best or got[1]<best[1]: best=got
    return best
TAIL=HELD['tail']
def tail(h,w):  # from above round the root of the tail: a thick one is not reached round
    # In the photograph another looks on and the forearm comes from above. Before one's own body the elbow hangs at the right: the hand is rolled `p` of the way round to it, or the wrist is bent by 40 degrees.
    Q={('thumb',2):1,('thumb',1):.4,('index',0):.4,('index',1):.6,('index',2):.6,('middle',1):.7,('middle',2):1,('ring',1):.7,('ring',2):1,('little',1):.5,('little',2):.8,'palm':1}; k=np.clip((h-.024)/.022,0,1); best=None
    T,W=np.array(TAIL['at']),np.array(TAIL['wrist']); elbow=np.array((-.64,-.15,-.75))/.997; a=np.cross(-T[:,2],elbow); a/=np.linalg.norm(a); full=math.acos(-T[:,2]@elbow); K=np.array(((0,-a[2],a[1]),(a[2],0,-a[0]),(-a[1],a[0],0)))
    for p in (.5,.55,.6,.65,.7):
        for lift in (.3,.5,.75,1,1.5):  # from one start alone the fingers may end within the fish
            M=np.eye(3)+math.sin(full*p)*K+(1-math.cos(full*p))*K@K; HELD['tail']=dict(TAIL,at=(M@T).tolist(),wrist=(M@W).tolist())
            got=settle('tail',h,w,.78,Q,W=(0,lift*(h-.018),.012+.03*k),natural=dict(index=[10,62-14*k,14,8],middle=[8,63-16*k,75-55*k,45-28*k],ring=[0,67-18*k,80-58*k,45-28*k],little=[-2,62-16*k,78-56*k,42-26*k]),sides=[('thumb',3,(-1,0,0),.7),('thumb',2,(-1,0,0),.7)],slides=(.3,.3,.1),turns=.15)
            bent=math.degrees(math.acos(np.clip(-got[0].split(got[2])[2][:,2]@elbow,-1,1))); score=got[1]+10*max(0,bent-22)
            if not best or score<best[0]: best=(score,got)
    return best[1]
TABLE=dict(lying=(lying,((.0121,.007),(.02,.011),(.028,.014),(.034,.0165))),stouts=(lying,tuple((h,.75*h) for h in (.0121,.02,.028,.034))),unders=(under,((.034,.018),(.040,.0195),(.051,.0232),(.0685,.0426),(.085,.05))),tails=(tail,((.017,.008),(.022,.011),(.027,.013),(.034,.015),(.046,.021))))
if __name__=='__main__':
    path=sys.argv[-1]; t=open(path).read()
    for name,key in (('FlyKnob','reel'),('Line','line')):  # what the photograph gave, as it is
        q=HELD[key]; g=Trace(dict(w=0,h=0,f=1.,C0=np.eye(3),c0=np.zeros(3),thing=Bar(.004,.01),T0=np.array(q['at']),W0=np.array(q['wrist']),natural=q['fingers']))
        t,n=re.subn(rf'(\b{name} = )Made\(new\(.*?\)(?=[,;]\n)',lambda m:m[1]+row(g,np.zeros(34)),t); assert n==1,name
    for name,(make,sizes) in ((n,TABLE[n]) for n in sys.argv[1:-1] or TABLE):  # held.py [tables] <Grips.cs>
        rows=[]
        for h,w in sizes: g,c,x=make(h,w); rows.append('        '+row(g,x)); print(name,h,round(c,1),flush=True)
        t,n=re.subn(rf'(\b{name}High = ){{.*?}}',lambda m:m[1]+'{ '+', '.join(f'{h:g}f' for h,_ in sizes)+' }',t); assert n==1,name
        t,n=re.subn(rf'(\b{name} =\n    ){{.*?\n    }};',lambda m:m[1]+'{\n'+',\n'.join(rows)+'\n    };',t,flags=re.S); assert n==1,name
    open(path,'w').write(t)
