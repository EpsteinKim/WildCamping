"""Writes Assets/Art/Stream/fall.png, the picture of torn falling water that Fall.shader reads. It repeats, is 1.5 m wide and 3 m high, up is up.

/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python Tools/make_fall_texture.py   (Blender only for numpy)

Red, green: slope. Blue: the share of the picture that holds less water, so a threshold leaves exactly that much of it. Alpha: drops."""
import os, struct, zlib
import numpy as np

rng = np.random.default_rng(7); N=1024
fx=np.fft.fftfreq(N)[None,:]; fy=np.fft.fftfreq(N)[:,None]
# Noise smoothed over sx, sy pixels.
def G(sx,sy,src=None):
    s=rng.standard_normal((N,N)) if src is None else src
    k=np.exp(-2*np.pi**2*((fx*sx)**2+(fy*sy)**2))
    return np.real(np.fft.ifft2(np.fft.fft2(s)*k))
def n(sx,sy):
    a=G(sx,sy); return (a-a.mean())/a.std()
Y,X=np.mgrid[0:N,0:N].astype(float)
def at(a,x,y):
    x0=np.floor(x).astype(int);y0=np.floor(y).astype(int);u=x-x0;v=y-y0
    g=lambda i,j:a[(y0+j)%N,(x0+i)%N]
    return (g(0,0)*(1-u)+g(1,0)*u)*(1-v)+(g(0,1)*(1-u)+g(1,1)*u)*v
def rank(a):
    o=np.empty(a.size);o[np.argsort(a,axis=None)]=np.linspace(0,1,a.size);return o.reshape(a.shape)
# row 0 = bottom (later flipped by saving through bpy whose row 0 is the bottom)
wx=n(30,50)*9+n(9,14)*3.5; wy=n(30,50)*14+n(9,14)*6
web=1-np.abs(n(26,75))*1.25
web2=1-np.abs(n(11,26))*1.1
fine=1-np.abs(n(4,9))
mass=n(34,66)
src=0.5*web+0.3*web2+0.12*fine+0.32*mass
src=at(src,X+wx,Y+wy)
# what is dense below trails veils above it
src=(src-src.min())/(src.max()-src.min())
acc=src.copy()
for turn in range(2):
    row=acc[-1]
    for y in range(N):
        row=np.maximum(acc[y],row*0.9965-0.0012); acc[y]=row
tail=acc
H=0.62*src+0.38*tail+0.05*(at(n(2.2,4.5),X,Y)*0.35)
H=rank(H)
# drops
D=np.zeros((N,N)); near=rank(G(10,30,H))
for _ in range(13000):
    x,y=rng.random(2)*N
    if rng.random()>0.12+0.88*near[int(y),int(x)]**2: continue
    r=1.1+3.6*rng.random()**3.2; a=r*(1.5+1.6*rng.random())
    R=int(a*1.5)+2
    yy,xx=np.mgrid[-R:R+1,-R:R+1]
    iy=(int(y)+yy)%N; ix=(int(x)+xx)%N
    q=np.hypot((xx-(x%1))/r,(yy-(y%1))/a*(1+0.25*np.sign(yy)*-1))
    v=np.clip((1.15-q)/0.4,0,1)*(0.45+0.55*rng.random())
    D[iy,ix]=np.maximum(D[iy,ix],v)
S=G(1.6,3,H)
sx=(np.roll(S,-2,1)-np.roll(S,2,1))*3.2; sy=(np.roll(S,-2,0)-np.roll(S,2,0))*3.2
out=np.stack([np.clip(.5+sx,0,1),np.clip(.5+sy,0,1),H,D],-1)

rows=(out[::-1]*255+0.5).astype(np.uint8)
def chunk(kind,data): return struct.pack('>I',len(data))+kind+data+struct.pack('>I',zlib.crc32(kind+data))
path=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'Assets/Art/Stream/fall.png')
os.makedirs(os.path.dirname(path),exist_ok=True)
open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',N,N,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+r.tobytes() for r in rows),9))+chunk(b'IEND',b''))
print('WROTE',path)
