# Writes the holds of grips.json into Assets/Scripts/Body/Grips.cs, each at its name (the fists by their place); those not solved again stay as they are.
import os,re,sys; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE'])
from holds import *
G=json.load(open(S+'/out/grips.json')); n=lambda x,d=4:f'{round(float(x),d)+0:g}f'; vec=lambda v,d=4:'new('+', '.join(n(x,d) for x in v)+')'
def made(name,up=False):
    X={k:np.array(v) for k,v in G[name].items() if k!='cost'}; g=JOBS[name][0]; T,W=g.place(X['at']); P=pose(X)
    if up: Z=axis((0,0,1),90-math.degrees(math.atan2(T[1,1],T[0,1]))); T,W=Z@T,Z@W
    aim=P['thumb'][0]; s=[P['thumb'][2]]+[X[f][0]*30 for f in F[1:]]; b=[x for f in F for x in P[f][1]]
    return f'Made({vec(W)}, {vec(T[:,2])}, {vec(T[:,1])}, {vec((-aim[0],aim[1],aim[2]),3)}, '+', '.join(n(x,1) for x in s+b)+')'
path=sys.argv[-1]; t=open(path).read(); MADE=r'Made\(new\(.*?\)(?=[,;]?\n)'
for k,name in dict(spin='Spin',fly='Fly',butt='Butt',pinch='Pinch',take='Take',knob='Knob',crank='Crank',flyknob='FlyKnob',net='Net',stick='Stick',wood='Wood',knife='Knife',pencil='Pencil',twirl='Twirl',cork='Cork',bowl='Bowl').items():
    if k in G: t,c=re.subn(rf'(\b{name} = ){MADE}',lambda m:m[1]+made(k,k=='net'),t); assert c==1,name
for name,job,sizes,up in (('fists','fist',FISTS,True),('palms','fish',[w for w,*_ in PALMS],False)):
    head,tail=t.split(name+' =\n',1); body,rest=tail.split('};',1); had=re.findall(MADE,body+'\n'); rows=[made(f'{job}{r:g}',up) if f'{job}{r:g}' in G else had[k] for k,r in enumerate(sizes)]
    t=head+name+' =\n    {\n'+',\n'.join('        '+r for r in rows)+'\n    };'+rest
open(path,'w').write(t); print('GRIPS WRITTEN',*G)
