"""How the hands hold twig and stick over the cup (Melting) and roll a strand (Twisting): for every side the thumb may take, how far the wrist bends from the forearm and where it lies. python3 Tools/hands/twig_hold.py"""
import math,re,os
here=os.path.dirname(os.path.abspath(__file__)); src=open(here+'/../../Assets/Scripts/Body/Grips.cs').read()
m=re.search(r'\bPinch = Made\(new\(([^)]*)\), new\(([^)]*)\), new\(([^)]*)\)',src); W,F,U=[tuple(float(v.strip().rstrip('f')) for v in g.split(',')) for g in m.groups()]
dot=lambda a,b:sum(x*y for x,y in zip(a,b)); cross=lambda a,b:(a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def n(a): l=math.sqrt(dot(a,a)); return tuple(x/l for x in a)
def look(f,u): f=n(f); r=n(cross(u,f)); return (r,cross(f,r),f)
ap=lambda M,v:tuple(sum(M[k][i]*v[k] for k in range(3)) for i in range(3))
def hold(side,ahead,thumb,elbow):
    on=look(ahead,thumb); mir=lambda v:(v[0]*side,v[1],v[2]); w=ap(on,mir(W)); fwd=ap(on,mir(F)); up=ap(on,mir(U)); back=tuple(-x for x in fwd)
    return math.degrees(math.acos(max(-1,min(1,dot(back,n(elbow)))))),w,up
if __name__=='__main__':
    # axes: x to the right, y up, z towards the fire
    for name,side,up,elbow in (('twig',1,(.42,.86,-.3),(.5,.12,-.75)),('stick',-1,(-.62,.62,-.35),(-.5,.12,-.75)),('piece',1,(.3,.9,-.35),(.5,.12,-.75))):
        ahead=tuple(-x for x in n(up)); fr=look(ahead,(0,0,1)); best=[]
        for d in range(0,360,15):
            t=(math.cos(math.radians(d)),math.sin(math.radians(d)),0); b,w,u=hold(side,ahead,ap(fr,t),elbow); best.append((b,d,w,u))
        print(name); [print(f'  thumb at {d:3} deg ({math.cos(math.radians(d)):.2f}, {math.sin(math.radians(d)):.2f}): wrist bent {b:3.0f}, lies {w[0]*100:5.1f} {w[1]*100:5.1f} {w[2]*100:5.1f} cm, back of the hand {u[0]:.1f} {u[1]:.1f} {u[2]:.1f}') for b,d,w,u in sorted(best)[:6]]
    print('strand, the right hand turned about it; elbow down and out')
    for d in range(-60,61,20):
        c,s=math.cos(math.radians(d)),math.sin(math.radians(d)); rot=lambda v:(v[0],v[1]*c-v[2]*s,v[1]*s+v[2]*c)
        b,w,u=hold(1,rot((-.93,-.25,.12)),rot((.1,-1,-.7)),(.45,-.75,-.45)); print(f'  {d:4}: bent {b:3.0f}, wrist {w[0]*100:5.1f} {w[1]*100:5.1f} {w[2]*100:5.1f}')
