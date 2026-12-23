# The holds taken from photographs (trace.py, held.json), settled on fish of each size and written into Assets/Scripts/Body/Grips.cs: only numpy, so any Python that has it will do.
import os,re,sys; sys.path.insert(0,os.environ['HANDS_CODE'])
from trace import *
OPEN=dict(finger=(5,6,6,6),thumb=(.12,.12,6,6,6,10))
def lying(h,w):  # a small fish across the fingers of one hand, the tips up its near side
    A={('index',1):.5,('middle',1):.6,('ring',1):.6,('little',1):.5,('middle',2):1,('ring',2):1,('little',2):1,('index',2):.6,'palm':.8,('thumb',2):.5}
    return settle('small',h,w,.42,A,sides=[(n,3,(-1,0,0),.3) for n in ('middle','ring','little')])
def under(h,w):  # a bigger one in the fork of the hand, or flat on it when it is heavy
    if h<.06:
        B={('index',0):.4,('index',1):.6,('index',2):.6,('middle',1):.5,('middle',2):.5,'palm':.6,('thumb',2):1,('thumb',1):.4}
        return settle('belly',h,w,.38,B,sides=[('thumb',3,(1,0,0),.5),('thumb',3,(0,1,0),-.42),('index',3,(-1,0,0),.3),('index',3,(0,1,0),-.75)],turns=.2,W=(0,.016,0))
    # No photograph shows the hand under a heavy one, the fish hides it: open, its back down, the fingers wide and the thumb up the near side of the belly.
    HELD['open']=dict(at=look((-.86,.1,-.5),(-.1,-1,0)).tolist(),wrist=[.075,-h-.012,.05],fingers=dict(index=[-9,14,16,10],middle=[-2,16,16,9],ring=[6,16,16,9],little=[14,16,18,10],thumb=[.5,-.95,15,12,5,30]))
    O={(n,j):.6 for n in F[1:] for j in range(3)}; O.update({'palm':1,('thumb',2):.8,('thumb',1):.4}); return settle('open',h,w,.36,O,sides=[('thumb',3,(1,0,0),.7),('thumb',3,(0,1,0),-.75)],turns=.25,slides=(.3,.4,.15),stiff=.6)
def tail(h,w):  # from above round the root of the tail: a thick one is not reached round
    Q={('thumb',2):1,('thumb',1):.4,('index',0):.4,('index',1):.6,('index',2):.6,('middle',1):.7,('middle',2):1,('ring',1):.7,('ring',2):1,('little',1):.5,('little',2):.8,'palm':1}; k=np.clip((h-.024)/.022,0,1)
    return settle('tail',h,w,.78,Q,W=(0,h-.018,.012+.03*k),natural=dict(index=[10,62-14*k,14,8],middle=[8,63-16*k,75-55*k,45-28*k],ring=[0,67-18*k,80-58*k,45-28*k],little=[-2,62-16*k,78-56*k,42-26*k]),sides=[('thumb',3,(-1,0,0),.7),('thumb',2,(-1,0,0),.7)],slides=(.3,.3,.1))
TABLE=dict(lying=(lying,((.0121,.007),(.02,.011),(.028,.014),(.034,.0165))),unders=(under,((.034,.018),(.040,.0195),(.051,.0232),(.0685,.0426),(.085,.05))),tails=(tail,((.017,.008),(.024,.012),(.032,.014),(.046,.021))))
if __name__=='__main__':
    path=sys.argv[-1]; t=open(path).read()
    for name,(make,sizes) in TABLE.items():
        rows=[]
        for h,w in sizes: g,c,x=make(h,w); rows.append('        '+row(g,x)); print(name,h,round(c,1),flush=True)
        t,n=re.subn(rf'(\b{name}High = ){{.*?}}',lambda m:m[1]+'{ '+', '.join(f'{h:g}f' for h,_ in sizes)+' }',t); assert n==1,name
        t,n=re.subn(rf'(\b{name} =\n    ){{.*?\n    }};',lambda m:m[1]+'{\n'+',\n'.join(rows)+'\n    };',t,flags=re.S); assert n==1,name
    open(path,'w').write(t)
