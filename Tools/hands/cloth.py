import sys,os,math,numpy as np,bpy
# The sleeve's own pictures: a twill of 1.2 mm, hem and seam with their stitches, creases, worn edges, and shade in the folds. u once round (30 cm), v from the hem up (as in export.py).
S=os.environ['HANDS_WORK']; OUT=sys.argv[sys.argv.index('--')+1]; W,H=2048,4096; ROUND,LONG=.30,.585; rng=np.random.default_rng(7)
def read(p): i=bpy.data.images.load(p); i.colorspace_settings.name='Non-Color'; i.scale(W,W); w,h=i.size; a=np.empty(w*h*4,np.float32); i.pixels.foreach_get(a); return a.reshape(h,w,4)[...,:3]
def save(name,a,q=93):   # worked out at twice the size it is kept in, 34 px/cm
    a=np.clip(a,0,1).reshape(H//2,2,W//2,2,-1).mean((1,3)); i=bpy.data.images.new(name,W//2,H//2,alpha=a.shape[2]==4); i.colorspace_settings.name='Non-Color'; p=np.ones((H//2,W//2,4),np.float32); p[...,:a.shape[2]]=a; i.pixels.foreach_set(p.ravel()); jpg=a.shape[2]==3
    i.file_format='JPEG' if jpg else 'PNG'; i.save(filepath=f"{OUT}/{name}.{'jpg' if jpg else 'png'}",quality=q)
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def noise(nu,nv):   # smooth, closed round the sleeve
    k=rng.normal(size=(nv+2,nu)); y=np.linspace(0,nv,H)[:,None]; x=np.arange(W)[None]*nu/W; i,j=y.astype(int),x.astype(int); e=lambda t:t*t*(3-2*t); p,q=e(y-i),e(x-j); a=lambda di,dj:k[i+di,(j+dj)%nu]
    return (a(0,0)*(1-p)+a(1,0)*p)*(1-q)+(a(0,1)*(1-p)+a(1,1)*p)*q
u=(np.arange(W)+.5)[None]/W*ROUND; v=(np.arange(H)+.5)[:,None]/H*LONG   # metres
h=np.zeros((H,W),np.float32); wear=np.zeros((H,W),np.float32)
def stitches(across,along,at,every=.0042):
    global h,wear; d=np.abs(across-at); t=(along%every)/every; thread=np.exp(-(d/.00032)**2)*ramp(t,.08,.2)*(1-ramp(t,.72,.84)); h+=-.00045*np.exp(-(d/.0011)**2)+.00055*thread; wear+=.55*thread
HEM=.021; h+=.0007*(1-ramp(v,HEM,HEM+.0009)); stitches(v,u,HEM-.0022); stitches(v,u,.0030)
SEAM=.62*ROUND; h+=.0006*(ramp(u,SEAM-.0055,SEAM-.0048)-ramp(u,SEAM+.0048,SEAM+.0055)); stitches(u,v,SEAM-.0033); stitches(u,v,SEAM+.0033)
# creases pressed in by wear: sharp ridges where a slow noise crosses zero, thickest by the wrist and in the bend of the elbow
near=np.exp(-((v-.06)/.07)**2)+.8*np.exp(-((v-.25)/.06)**2)+.07; flat=ramp(v,HEM,HEM+.012)
for nu,nv,amp in ((9,26,.00055),(17,52,.00032),(34,110,.00014)):
    n=noise(nu,nv)+.4*noise(nu*2,nv*2); r=np.exp(-np.abs(n)*4.5); h+=amp*r*near*flat*np.clip(noise(5,11)+.6,0,1.4); wear+=.30*(r>.75)*(r-.75)*4*near*flat*.5
# the folds that the game's coarse sleeve leaves out, from the simulated one
sys.path.insert(0,os.environ['HANDS_CODE']); from coarse import PICK,HALF,eased,soft as few_
d=np.load(S+'/out/sleeve.npz'); sides,rings=int(d['sides']),int(d['rings']); w=eased(d['v'],rings,sides).reshape(rings,sides,3); rad=np.hypot(w[...,0]-w[...,0].mean(1,keepdims=True),w[...,2]-w[...,2].mean(1,keepdims=True))
yi=np.clip(v[:,0]/LONG*(rings-1),0,rings-1.001); xi=u[0]/ROUND*sides; i,j=yi.astype(int),xi.astype(int)%sides; p,q=(yi-i)[:,None],(xi%1)[None]; J=(j+1)%sides
over=lambda a:(a[i][:,j]*(1-p)+a[i+1][:,j]*p)*(1-q)+(a[i][:,J]*(1-p)+a[i+1][:,J]*p)*q
w=few_(w,rings,sides).reshape(rings,sides,3); few=np.hypot(w[...,0]-w[...,0].mean(1,keepdims=True),w[...,2]-w[...,2].mean(1,keepdims=True))[PICK][:,::HALF]; few=np.stack([np.interp(np.arange(sides),np.arange(0,sides+1,HALF),np.append(x,x[0])) for x in few]); few=np.stack([np.interp(np.arange(rings),PICK,few[:,k]) for k in range(sides)],1)
def soft(a,s,t):   # blurred by s round the sleeve and t along it
    def g(s): n=int(3*s)+1; k=np.exp(-.5*(np.arange(-n,n+1)/s)**2); return n,k/k.sum()
    (n,k),(m,l)=g(s),g(t); a=sum(k[i+n]*np.roll(a,i,1) for i in range(-n,n+1)); b=np.pad(a,((m,m),(0,0)),'edge'); return sum(l[i]*b[i:i+a.shape[0]] for i in range(2*m+1))
# blurred, or the slope steps from one cell of the simulated cloth to the next: black flecks where the light grazes
lost=soft(over(rad-few).astype(np.float32),.8*W/sides,.8*H/rings); print('LOST mm',round(1000*float(np.abs(lost).max()),2)); h=h+lost.astype(np.float32)
# soft folds dragged slantwise from the bend of the elbow towards the wrist: rounded ridges, narrow valleys; without them a forearm seen from its end was a balloon
kept,rng=rng,np.random.default_rng(31); drag=np.zeros((H,W),np.float32); row=np.arange(H)[:,None]
for nu,nv,slant,amp in ((6,15,.9,.0065),(9,24,-.7,.0040)):
    f=np.take_along_axis(noise(nu,nv),(np.arange(W)[None]+(slant*row*LONG/H/ROUND*W).astype(int))%W,1); drag+=amp*(np.sqrt(f*f+.012)-.45).clip(-.4,.7)
rng=kept; drag*=(np.exp(-((v-.27)/.085)**2)+.5*np.exp(-((v-.14)/.07)**2))*flat; h=h+soft(drag.astype(np.float32),6,6)
gy,gx=np.gradient(h,LONG/H,ROUND/W); gx=(np.roll(h,-1,1)-np.roll(h,1,1))/(2*ROUND/W)
tn=read(OUT+'/cloth_n.jpg'); td=read(OUT+'/cloth_d.jpg')
tile=lambda a:np.concatenate([a,a]); nn=tile(tn)*2-1; k=2.2; n=np.stack([nn[...,0]*k-gx,nn[...,1]*k-gy,np.ones((H,W),np.float32)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True); save('sleeve_n',n*.5+.5,95)
# the folds of the model itself: how deep each place lies against its surroundings
deep=over(soft(rad,5,5)-soft(rad,.8,.8))
shade=(1-.75*ramp(deep,.0003,.0045))*(1-.35*ramp(-drag,.0002,.0022)); wear+=.35*ramp(-deep,.0008,.004)+.35*(1-ramp(v,.0,.0022))
weave=td.mean(-1); weave=tile(weave/weave.mean()); weave=1+(weave-1)*1.8; dirt=1-.10*ramp(noise(6,12),.2,1.4)-.18*(1-ramp(v,.0,.03))*np.clip(noise(12,24)*.5+.5,0,1)
# lint and pilled wool: short pale hairs and small knots, thickest where the cloth rubs
lint=np.zeros((H,W),np.float32); q=np.random.default_rng(21); m=(W/ROUND,H/LONG)
for k in range(5200):
    x,y,a,l=q.random()*W,q.random()*H,q.random()*6.28,q.uniform(.0012,.0045); c=q.uniform(-500,500); t=np.linspace(0,l,40); g=a+c*t; X=(x+np.cumsum(np.cos(g))*l/40*m[0]).astype(int)%W; Y=np.clip((y+np.cumsum(np.sin(g))*l/40*m[1]).astype(int),0,H-1); lint[Y,X]=np.maximum(lint[Y,X],q.uniform(.25,.8))
rub=np.clip(np.exp(-((v-.03)/.05)**2)+.5,0,1)
for k in range(900):
    x,y,r=int(q.random()*W),int(q.random()*H),q.uniform(.0003,.0007); n_=int(r*m[0])+1; yy,xx=np.mgrid[-n_:n_+1,-n_:n_+1]; b=np.clip(1-(xx**2+yy**2)/n_**2,0,1); Y,X=np.clip(y+yy,0,H-1),(x+xx)%W; lint[Y,X]=np.maximum(lint[Y,X],.35*b*rub[Y,0]); 
wear+=.55*lint
# how far water climbs from the hem, with an uneven front: the detail mask, turned up by Hands.cs
soak=1-ramp(v+.012*noise(7,20)+.005*noise(23,70),.045,.075)
col=np.array((.105,.118,.078),np.float32)*(weave*dirt*(1+.45*np.clip(wear,0,1.3)+.5*lint))[...,None]; col=np.where(col<=.0031308,col*12.92,1.055*np.clip(col,1e-6,1)**(1/2.4)-.055); save('sleeve_d',col)
save('sleeve_m',np.stack([np.zeros((H,W)),shade*(1-.25*ramp(-h,.0001,.0004)),soak,.20+.10*np.clip(wear,0,1)],-1)); print('CLOTH',h.min(),h.max(),deep.min(),deep.max(),float(col.mean()))

i=bpy.data.images.new('sleeve_w',8,8,alpha=True); i.colorspace_settings.name='Non-Color'; i.pixels[:]=[.14,.5,.66,.5]*64; i.file_format='PNG'; i.save(filepath=OUT+'/sleeve_w.png')
