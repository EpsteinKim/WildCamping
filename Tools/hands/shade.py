# What the thing held and the other fingers hide from each point of the hand, and the hand from each point of the thing: the share of open sky left, 0 to 1.
# After `press`, for the same four holds; export.py takes shade.npz as vertex colours of the skin and as thin shells of shade on the thing.
import os,sys; sys.path.insert(0,os.environ['HANDS_CODE'])
from press import *
from mathutils.bvhtree import BVHTree
FAR=.03  # beyond it the shadow map of the sun and the screen's own shade do
RAYS=96
def lobe():  # cosine-weighted, so that the share of rays that get away is the share of light
    i=np.arange(RAYS)+.5; r=np.sqrt(i/RAYS); a=i*2.399963; return np.stack([r*np.cos(a),r*np.sin(a),np.sqrt(1-r*r)],1)
def open_(p,n,trees):
    L=lobe(); out=np.empty(len(p))
    for i in range(len(p)):
        z=n[i]; x=unit(np.cross(z,(1,0,0) if abs(z[0])<.8 else (0,1,0))); y=np.cross(z,x); D=L@np.stack([x,y,z]); o=tuple(p[i]+z*.0004); out[i]=sum(all(t.ray_cast(o,tuple(d),FAR)[0] is None for t in trees) for d in D)/RAYS
    return out
def tube(g,z0,z1,rings,sides=44):
    z=np.linspace(z0,z1,rings); a=np.linspace(0,2*math.pi,sides,endpoint=False); r=np.asarray(g.radius(z)); slope=np.gradient(r,z)
    v=np.stack([np.outer(r,np.cos(a)),np.outer(r,np.sin(a)),np.repeat(z[:,None],sides,1)],-1).reshape(-1,3); n=np.stack([np.repeat(np.cos(a)[None],rings,0),np.repeat(np.sin(a)[None],rings,0),-np.repeat(slope[:,None],sides,1)],-1).reshape(-1,3); n/=np.linalg.norm(n,axis=1,keepdims=True)
    return v,n,[(i*sides+j,i*sides+(j+1)%sides,(i+1)*sides+(j+1)%sides,(i+1)*sides+j) for i in range(rings-1) for j in range(sides)]
if __name__=='__main__':
    D=np.load(S+'/out/press.npz'); out={}
    for name in SHOWN:
        h=HOLDS[name][0](); keep=R.v; R.v=R.v+D[name]; q,_=R.skin(P_(h)); R.v=keep; p=q@h['T'].T+h['W']; n=normals_(p)*sgn; hand=BVHTree.FromPolygons(p.tolist(),R.polys.tolist()); trees=[hand]
        if name!='line':
            g={'rod':spin,'fly':fly,'crank':JOBS['crank'][0]}[name]; lo,hi=max(g.span[0],p[:,2].min()-.02),min(g.span[1],p[:,2].max()+.02); v,vn,f=tube(g,lo,hi,max(12,int((hi-lo)/.003))); trees.append(BVHTree.FromPolygons(v.tolist(),f))
            dark=1-open_(v,vn,[hand]); f=np.array(f); f=f[dark[f].max(1)>.04]; used,ix=np.unique(f,return_inverse=True)
            out[name+'_v']=((v+vn*.0005)[used]-h['W'])@h['T']; out[name+'_f']=ix.reshape(-1,4); out[name+'_a']=dark[used]; print('SHELL',name,len(used),'points',len(f)*2,'triangles, darkest',round(float(dark.max()),2))
        s=np.ones(len(p)); near=p[:,2]>-9; s[near]=open_(p[near],n[near],trees)
        # What the hand hides from itself lying open is in its picture already (skin_m): only what this hold adds.
        rest,_=R.skin({k:((unit(v[0])),[0,0,0],0) if k!='thumb' else v for k,v in P_(h).items()}); r=open_(rest,normals_(rest)*sgn,[BVHTree.FromPolygons(rest.tolist(),R.polys.tolist())]); s=np.clip(s/np.maximum(r,.25),0,1)
        out[name]=s; print('SHADE',name,'share of points under a half',round(float((s<.5).mean()),3),'under a tenth',round(float((s<.1).mean()),3),flush=True)
    np.savez_compressed(S+'/out/shade.npz',**out)
