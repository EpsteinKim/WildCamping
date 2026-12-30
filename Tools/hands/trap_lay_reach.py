# The setting in, frame by frame: how short each hand falls of its hold when the shoulder must stay out of the view. x right, y up, z ahead.
import math
A=.57*.965; FOV=65
def ss(a,b,t): k=min(1,max(0,(t-a)/(b-a))); return k*k*(3-2*k)
def lerp(a,b,k): return tuple(p+(q-p)*k for p,q in zip(a,b))
def add(*v): return tuple(map(sum,zip(*v)))
def mul(v,k): return tuple(q*k for q in v)
def head(a): return (math.sin(math.radians(a)),0,math.cos(math.radians(a)))   # tail's way
def short(eye,pitch,side,wrist,fov):
    r=math.radians(pitch);c,s=math.cos(r),math.sin(r);ty=math.tan(math.radians(fov/2))
    toeye=lambda y,z:(y*c+z*s,-y*s+z*c); tolev=lambda y,z:(y*c-z*s,y*s+z*c)
    off=(-.31,-.07); rot=tolev(*off); b=(side*.21,*[off[i]+.35*(rot[i]-off[i]) for i in (0,1)])
    w=tuple(p-q for p,q in zip(wrist,eye)); d=tuple(p-q for p,q in zip(w,b)); L=math.dist(w,b); g=min(.3,max(0,L-A))
    sh=add(b,mul(d,g/L)); y,z=toeye(sh[1],sh[2]); z=min(z,(-y-.075*math.sqrt(1+ty*ty))/ty); sh=(sh[0],*tolev(y,z))
    return max(0,math.dist(sh,w)-A)*100
def run(name,start,end,fov=FOV,depth=.7,pitch0=22):
    at=(0,-1.0,2.5); mid=add(at,mul(head(end),.3)); up=(0,1.65,0)
    over=add(mid,(0,0,-.42)); crouch=(over[0],at[1]+max(depth+.45,.95),over[2])
    p=pitch0; worst=(0,0,0); turnedmost=0; row=[]
    for n in range(0,85):
        t=n/60; k=ss(0,.9,t); eye=lerp(up,crouch,k)
        aim=add(mid,(0,0,.55)); aim=(aim[0],max(aim[1],crouch[1]-1.1),aim[2]); d=tuple(q-w for q,w in zip(aim,eye)); want=min(58,math.degrees(math.atan2(-d[1],math.hypot(d[0],d[2])))); p+=(want-p)*(1-math.exp(-6/60))
        a=start+(end-start)*k; h=head(a)
        carried=add(up,(0,-.52,.42)); held=add(eye,(0,-.55,.42))
        near=.14*abs(h[2])*4*k*(1-k)
        air=add(lerp(carried,held,k),mul(h,-.3),(0,0,-near)); deep=(at[0],max(at[1],crouch[1]-.62),at[2])
        pos=lerp(air,deep,ss(.8,1.4,t))
        ends=sorted((add(pos,mul(h,z),(0,.008,0)) for z in (.14,.46)),key=lambda q:q[0])
        for side,q in zip((-1,1),ends):
            f=add(q,(0,-.026,0),(0,0,-.07)); s_=short(eye,p,side,f,fov)
            if s_>worst[0]: worst=(s_,t,side)
    print(f'{name:34} fov{fov}: worst {worst[0]:.1f} cm at {worst[1]:.2f}s side {worst[2]}, end pitch {p:.0f}')
for fov in (60,65,75,85):
    for d in (.35,.7,1.0):
        for e in (-90,-70,-110): run(f'depth {d}, -90 -> {e}',-90,e,fov,d,45)
