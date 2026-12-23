# The holds taken from photographs (trace.py, held.json), settled on fish of each size and written into Assets/Scripts/Body/Grips.cs: only numpy, so any Python that has it will do.
import os,re,sys; sys.path.insert(0,os.environ['HANDS_CODE'])
from trace import *
OPEN=dict(finger=(5,6,6,6),thumb=(.12,.12,6,6,6,10))
def lying(h,w):  # a small fish across the fingers of one hand, the tips up its near side
    A={('index',1):.5,('middle',1):.6,('ring',1):.6,('little',1):.5,('middle',2):1,('ring',2):1,('little',2):1,('index',2):.6,'palm':.8,('thumb',2):.5}
    return settle('small',h,w,.42,A,sides=[(n,3,(-1,0,0),.3) for n in ('middle','ring','little')])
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
def tail(h,w):  # from above round the root of the tail: a thick one is not reached round
    Q={('thumb',2):1,('thumb',1):.4,('index',0):.4,('index',1):.6,('index',2):.6,('middle',1):.7,('middle',2):1,('ring',1):.7,('ring',2):1,('little',1):.5,('little',2):.8,'palm':1}; k=np.clip((h-.024)/.022,0,1)
    return settle('tail',h,w,.78,Q,W=(0,h-.018,.012+.03*k),natural=dict(index=[10,62-14*k,14,8],middle=[8,63-16*k,75-55*k,45-28*k],ring=[0,67-18*k,80-58*k,45-28*k],little=[-2,62-16*k,78-56*k,42-26*k]),sides=[('thumb',3,(-1,0,0),.7),('thumb',2,(-1,0,0),.7)],slides=(.3,.3,.1))
TABLE=dict(lying=(lying,((.0121,.007),(.02,.011),(.028,.014),(.034,.0165))),unders=(under,((.034,.018),(.040,.0195),(.051,.0232),(.0685,.0426),(.085,.05))),tails=(tail,((.017,.008),(.024,.012),(.032,.014),(.046,.021))))
if __name__=='__main__':
    path=sys.argv[-1]; t=open(path).read()
    for name,key in (('FlyKnob','reel'),('Line','line')):  # what the photograph gave, as it is
        q=HELD[key]; g=Trace(dict(w=0,h=0,f=1.,C0=np.eye(3),c0=np.zeros(3),thing=Bar(.004,.01),T0=np.array(q['at']),W0=np.array(q['wrist']),natural=q['fingers']))
        t,n=re.subn(rf'(\b{name} = )Made\(new\(.*?\)(?=[,;]\n)',lambda m:m[1]+row(g,np.zeros(34)),t); assert n==1,name
    for name,(make,sizes) in TABLE.items():
        rows=[]
        for h,w in sizes: g,c,x=make(h,w); rows.append('        '+row(g,x)); print(name,h,round(c,1),flush=True)
        t,n=re.subn(rf'(\b{name}High = ){{.*?}}',lambda m:m[1]+'{ '+', '.join(f'{h:g}f' for h,_ in sizes)+' }',t); assert n==1,name
        t,n=re.subn(rf'(\b{name} =\n    ){{.*?\n    }};',lambda m:m[1]+'{\n'+',\n'.join(rows)+'\n    };',t,flags=re.S); assert n==1,name
    open(path,'w').write(t)
