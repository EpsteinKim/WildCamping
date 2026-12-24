# The field of Flame.shader in numpy (numpy and Pillow needed), to shape a flame in half a minute instead of queueing for Unity: python flame_sim.py out.jpg. Change `make`, then carry its numbers over by hand.
import sys, os, numpy as np
from PIL import Image, ImageDraw
C=os.path.expanduser('~/Library/Caches/WildCampingWork/flame-grain.npy')
def grain_tex():
    if os.path.exists(C): return np.load(C)
    n=64; r=np.random.default_rng(8); s=np.zeros((n,)*3)
    for o,c in enumerate((8,16,32)):
        g=r.random((c,)*3); k=np.arange(n)*c/n; a=k.astype(int); u=k-a; u=u*u*(3-2*u); b=(a+1)%c
        for ax in range(3):
            sh=[1,1,1]; sh[ax]=n; w=u.reshape(sh); g=np.take(g,a,ax)*(1-w)+np.take(g,b,ax)*w
        s+=g/2**o
    o=np.argsort(s,axis=None); f=np.empty(n**3); f[o]=np.linspace(0,1,n**3); f=f.reshape((n,)*3).astype(np.float32); np.save(C,f); return f
G=grain_tex()
def Grain(x,y,z):
    n=64; r=0; q=[(np.asarray(v)*n-.5) for v in (z,y,x)]; i=[np.floor(v).astype(int) for v in q]; f=[(v-j).astype(np.float32) for v,j in zip(q,i)]
    for a in range(8):
        k=[(a>>b)&1 for b in range(3)]; w=1
        for b in range(3): w=w*(f[b] if k[b] else 1-f[b])
        r=r+w*G[(i[0]+k[0])%n,(i[1]+k[1])%n,(i[2]+k[2])%n]
    return r
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); sat=lambda x:np.clip(x,0,1)
def way(deg,slope):
    a=np.radians(deg); d=np.array([np.sin(a),slope,np.cos(a)]); return d/np.linalg.norm(d)
# middle, direction, half length, radius, caught
LOGS=[(np.array([-.086,.05,-.04]),way(25,0),.17,.036,1),(np.array([.086,.05,.04]),way(25,0),.17,.036,1),
 (np.array([-.05,.125,-.03]),way(115,.55),.18,.036,1),(np.array([.03,.15,.05]),way(77,-.8),.18,.036,1),(np.array([.02,.17,-.06]),way(20,.7),.17,.036,.8)]
N,R=32,.32
def wood_map():
    k=((np.arange(N)+.5)/N*2-1)*R; x,z=np.meshgrid(k,k); keep=np.ones_like(x); top=np.zeros_like(x); sum_=np.full_like(x,1e-4)
    for m,d,h,r,c in LOGS:
        f=d[[0,2]]; l=f@f; t=np.clip(((x-m[0])*f[0]+(z-m[2])*f[1])/l,-h,h); dist=np.hypot(x-m[0]-t*f[0],z-m[2]-t*f[1]); end=1-ss(.6,1,abs(t)/h)*.4
        s=c*end*np.exp(-(dist/.05)**2); keep*=1-s; top+=s*(m[1]+d[1]*t); sum_+=s
    return 1-keep, top/sum_-.06
MS,MH=wood_map()
def Map(x,z):
    u=(x/R*.5+.5)*N-.5; v=(z/R*.5+.5)*N-.5; i=np.floor(u).astype(int); j=np.floor(v).astype(int); a=u-i; b=v-j; c=lambda q:np.clip(q,0,N-1)
    return [sum(w*M[c(j+q),c(i+p)] for p,q,w in((0,0,(1-a)*(1-b)),(1,0,a*(1-b)),(0,1,(1-a)*b),(1,1,a*b))) for M in (MS,MH)]
SK=.1; F=1.0;  THIN=(.04,.4) # what is thinner is not seen
def roll(p,T):
    y=np.maximum(p[1],0); x,yy,z=p[0]*.6+.31,np.sqrt(y+.03)*.5-T*.8,p[2]*.6; k=.03+.3*y
    return (Grain(x+T*.07,yy,z)-.5)*k,(Grain(x-.31,yy+.13,z+.52+T*.05)-.5)*k
def old(p,T,tall,wide):
    y=np.maximum(p[1],0); h=y/tall; up=np.sqrt(y+.03); a,b=roll(p,T); x,z=p[0]+a,p[2]+b
    away=np.hypot(x,z)/(wide*(1-.45*sat(h))*(.5+.5*ss(0,.3,h)))
    m=.47-.9*away**2-1.7*h-3*np.maximum(h-.78,0)+(Grain(x*1.5+T*.11,up*.6-T*.85,z*1.5)-.5)*2.6
    return m+(Grain(x*3.1+.4,up*1.05-T*1.4,z*3.1+T*.17)-.5)*.6, None
def make(spread=.7,cone=.9,wood=.25,bare=1.6,reach=.22,high=.5,big=1.9,rise=.4,base=.25,cool=1.7,lat=1.5,fine=1.6,frise=.5,flat=2.6,edge=4):
    def f(p,T,tall,wide):
        y=np.maximum(p[1],0); h=y/tall; up=np.sqrt(y+.03); a,b=roll(p,T); x,z=p[0]+a,p[2]+b
        s,top=Map(x*(1+spread*sat(h)),z*(1+spread*sat(h))); over=y-np.maximum(top,0); low=1-ss(0,reach,over)
        away=np.hypot(x,z)/(wide*1.25*(1-.5*sat(h)))
        m=base-cone*away**2-cool*h-3*np.maximum(h-.78,0)+low*wood*s-bare*(1-s)*(1-ss(0,high,over))-edge*np.maximum(.4-s,0)+(Grain(x*lat+T*.11,up*rise-T*.85,z*lat)-.5)*big
        m=m-BODY[0]*np.maximum(BODY[1]-m,0)*ss(BODY[2],BODY[3],h)
        return m+(Grain(x*flat+.4,up*frise-T*1.4,z*flat+T*.17)-.5)*fine, ss(-.03,.03,over)*(.5+.5*ss(0,.09,over))
    return f
BODY=(2,.1,.35,.6) # high up only a broad flame stands: thin strands of the fine noise alone hung there as red loops
def Sum(d): return SK*np.tanh(np.clip(d/SK-1,-9,9))+.09*np.maximum(d,0)
def shoot(field,eye,at,fov,T,w=300,h=300,steps=30):
    eye=np.array(eye,float); f=np.array(at,float)-eye; f/=np.linalg.norm(f); r=np.cross([0,1,0],f); r/=np.linalg.norm(r); u=np.cross(f,r); k=np.tan(np.radians(fov/2))
    X,Y=np.meshgrid((np.arange(w)+.5)/w*2-1,1-(np.arange(h)+.5)/h*2); ray=f[:,None,None]+k*(X*w/h*r[:,None,None]+Y*u[:,None,None]); ray/=np.linalg.norm(ray,axis=0)
    wall=np.where(ray[1]<0,-eye[1]/np.minimum(ray[1],-1e-6),9); shade=np.where(wall<9,.05,0.)
    for m,d,hl,rad,c in LOGS: # march to the capsules
        t=np.full(wall.shape,max(np.linalg.norm(eye-m)-.4,0)); 
        for _ in range(40):
            q=eye[:,None,None]+ray*t-m[:,None,None]; a=np.clip((q*d[:,None,None]).sum(0),-hl,hl); dist=np.linalg.norm(q-a*d[:,None,None],axis=0)-rad; t=t+np.maximum(dist,.0005)
        hit=(dist<.004)&(t<wall); wall=np.where(hit,t,wall); shade=np.where(hit,.09,shade)
    base=np.array([0,.06,0]); fr=eye-base; tall=.33+.66*F; top=tall*1.15; wide=.1+.1*sat(F); W=wide+.09
    lo=np.array([-W,0,-W]); hi=np.array([W,top,W]); a=(lo-fr)[:,None,None]/ray; b=(hi-fr)[:,None,None]/ray; near=np.maximum(np.minimum(a,b).max(0),0); far=np.maximum(a,b); wall=np.minimum(wall,far[1]); far=np.minimum(np.minimum(far[0],far[2]),near+1.2); ok=np.minimum(far,wall)>near
    st=np.where(ok,(far-near)/steps,0); light=np.zeros(wall.shape); fr3=fr[:,None,None]; was,_=field(fr3+ray*near,T,tall,wide); fx=ray[[0,2]]/np.hypot(ray[0],ray[2])
    for n in range(steps):
        t=near+st*(n+1); pace=np.clip(np.minimum(st,wall-t+st),0,None); p=fr3+ray*np.minimum(t,wall); now,rt=field(p,T,tall,wide); e=now-was
        mid=np.clip((now+was)*.5/SK-1,-9,9); sk=np.where(abs(e)>.01,(Sum(now)-Sum(was))/np.where(abs(e)>.01,e,1),1/np.cosh(mid)**2+(mid>-1)*.09); sk=np.maximum(sk,0); was=now
        if rt is None: rt=(lambda g:g*(.25+.75*g))(np.clip((p[1]-.04)/(.16+.14*sat(-(p[0]*fx[0]+p[2]*fx[1])/wide)),0,1)**2*(3-2*np.clip((p[1]-.04)/(.16+.14*sat(-(p[0]*fx[0]+p[2]*fx[1])/wide)),0,1)))
        light+=np.where(ok,sk*rt*(1-ss(top*.75,top,p[1]))*pace,0)
    th=sat(1-np.exp(-light*26)); th=th*ss(*THIN,th); col=np.stack([th**.8,th**.8*(.04+.54*th**1.5),0*th],-1)*2.4; bg=shade[...,None]*np.array([1,.5,.25]); c=col+(1-.6*th[...,None])*bg
    c=np.clip(c*(2.51*c+.03)/(c*(2.43*c+.59)+.14),0,1); return Image.fromarray((255*c**(1/2.2)).astype(np.uint8))
SIDE=((-1.5,.45,.3),(0,.28,0),32); NEAR=((-1.3,1.6,-2.0),(.0,.33,0),20)
def sheet(out,fields,times=(203,204.3,205.9)):
    im=Image.new('RGB',(300*len(times)*2,316*len(fields))); d=ImageDraw.Draw(im)
    for j,(n,f) in enumerate(fields.items()):
        for i,T in enumerate(times):
            for k,v in enumerate((SIDE,NEAR)): im.paste(shoot(f,*v,T),(300*(i+k*len(times)),316*j+16))
        d.text((4,316*j+2),n,fill='white')
    im.save(out,quality=92)
if __name__=='__main__': sheet(sys.argv[1],{'a column, as before':old,'Flame.shader':make()})
