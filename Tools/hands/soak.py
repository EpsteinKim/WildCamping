import sys,numpy as np,bpy
# What water does to the sleeve (its detail map: albedo, 0.5, smoothness, 0.5). u once round, closed; v is laid along the sleeve by Arm.Soak:
# soaked up to 0.75, darkest in the last few cm where the lake has just left it, with an uneven front, dry above.
W,H=256,512; rng=np.random.default_rng(7)
def ramp(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def noise(nu,nv):
    k=rng.normal(size=(nv+2,nu)); y=np.linspace(0,nv,H)[:,None]; x=np.arange(W)[None]*nu/W; i,j=y.astype(int),x.astype(int); e=lambda t:t*t*(3-2*t); p,q=e(y-i),e(x-j); a=lambda di,dj:k[i+di,(j+dj)%nu]
    return (a(0,0)*(1-p)+a(1,0)*p)*(1-q)+(a(0,1)*(1-p)+a(1,1)*p)*q
v=(np.arange(H)+.5)[:,None]/H; f=v+.022*noise(6,14)+.009*noise(19,48)
soak=(1-ramp(f,.66,.80))[...,None]; edge=ramp(v,.38,.58)[...,None]
a=np.array((.5,.5,.5,.5))*(1-soak)+(np.array((.27,.5,.72,.5))-np.array((.08,0,0,0))*edge)*soak
i=bpy.data.images.new('sleeve_w',W,H,alpha=True); i.colorspace_settings.name='Non-Color'; i.alpha_mode='CHANNEL_PACKED'; i.pixels[:]=np.broadcast_to(a,(H,W,4)).ravel().tolist(); i.file_format='PNG'; i.save(filepath=sys.argv[sys.argv.index('--')+1]+'/sleeve_w.png')
