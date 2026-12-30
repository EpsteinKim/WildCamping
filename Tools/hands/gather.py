"""The hand that gathers small slim things off the ground (Grips.Gathering, HandHold.Gather): palm down, the fingers laid along them, the thumb brought under. Finds the thumb and prints the joints in the hand's
own axes (x to the little finger, y out of its back, z to the fingers), by the measures and turns of HandShape.Finger. python3 Tools/hands/gather.py"""
import math, random
roots=[(-.0225,-.0125,.0225),(-.0199,-.0066,.0891),(0,0,.0897),(.0195,-.002,.0845),(.0371,-.007,.0771)]
aims=[None,(-.07,-.06,1),(0,-.05,1),(.09,-.06,1),(.2,-.08,1)]
long=[(.0418,.0327,.0226),(.0466,.0271,.0202),(.0509,.0328,.0231),(.0455,.0281,.022),(.0357,.0188,.0188)]
name=['thumb','index','middle','ring','little']; FLESH=.0115                       # half of what a minnow on its side is thick, and a little
CLOSED=[None,(27,15,8),(31,17,9),(33,18,10),(32,19,12)]; OPEN=[None,(12,16,9),(14,19,10),(17,21,12),(20,23,14)]
dot=lambda a,b:sum(p*q for p,q in zip(a,b)); mul=lambda a,k:tuple(p*k for p in a); add=lambda *v:tuple(map(sum,zip(*v)))
cross=lambda a,b:(a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(v): return mul(v,1/math.hypot(*v))
def chain(f,bends,thumb=None,roll=0,splay=0):
    if f==0: aim=(-thumb[0],thumb[1],thumb[2]); up=(-.35,.9,0)
    else: a=math.radians(splay); x,y,z=aims[f]; aim=(x*math.cos(a)+z*math.sin(a),y,z*math.cos(a)-x*math.sin(a)); up=(0,1,0)
    z=unit(aim); x=unit(cross(up,z)); y=cross(z,x)
    if roll: r=math.radians(roll); x,y=add(mul(x,math.cos(r)),mul(y,math.sin(r))),add(mul(y,math.cos(r)),mul(x,-math.sin(r)))
    p=roots[f]; out=[p]
    for b,l in zip(bends,long[f]):
        b=math.radians(b); z,y=add(mul(z,math.cos(b)),mul(y,-math.sin(b))),add(mul(y,math.cos(b)),mul(z,math.sin(b))); p=add(p,mul(z,l)); out.append(p)
    return out
def fish(bends):
    """Middle and way of what lies under index and middle finger."""
    a,b=(chain(f,bends[f]) for f in (1,2)); root=mul(add(a[0],b[0]),.5); tip=mul(add(a[3],b[3]),.5); way=unit(add(tip,mul(root,-1)))
    pad=unit(cross((-1,0,0),way)); pad=pad if pad[1]<0 else mul(pad,-1); bow=mul(add(a[1],b[1]),.5)
    return add(bow,mul(pad,.0086+FLESH)),way,pad
def solve(bends,off,seed=1):
    at,way,pad=fish(bends); want=add(at,mul(pad,FLESH+.0105+off)); random.seed(seed); best=(9,)
    natural=((.44,-.55,.75),(6,14,10),25)
    for n in range(60000):
        if best[0]<9 and n>3000: s=.12*(1-n/60000)+.01; t,b,r=best[1:]
        else: s=.35; t,b,r=natural
        t=unit(tuple(q+random.gauss(0,s) for q in t)); b=tuple(min(45,max(0,q+random.gauss(0,s*40))) for q in b); r=min(60,max(-10,r+random.gauss(0,s*40)))
        c=chain(0,b,t,r); d=math.dist(c[3],want); cost=d*100+.10*sum(abs(p-q)/20 for p,q in zip(b,natural[1]))+.25*math.dist(t,unit(natural[0]))+.05*abs(r-25)/20
        if cost<best[0]: best=(cost,t,b,r)
    c=chain(0,*[best[2],best[1],best[3]]); return best[1:],math.dist(c[3],want),at,way
if __name__=='__main__':
    for title,bends,off in (('closed',CLOSED,0),('open',OPEN,.032)):
        (t,b,r),d,at,way=solve(bends,off)
        print(title,'thumb (%.2f, %.2f, %.2f)'%t,'bends %.0f %.0f %.0f roll %.0f'%(*b,r),'pad %.1f mm off its place'%(d*1000))
        print('  fish at (%.4f, %.4f, %.4f), %.0f degrees down from the hand'%(*at,math.degrees(math.asin(-way[1]))))
        for f in range(5):
            c=chain(0,b,t,r) if f==0 else chain(f,bends[f]); print(f'  {name[f]:7}',' '.join('(%5.1f %5.1f %5.1f)'%mul(p,100) for p in c[1:]),'cm')
