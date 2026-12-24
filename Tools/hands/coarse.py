# Which rings and sides of the simulated sleeve (208 x 88) the game's sleeve keeps: closest at the hem and round the elbow. cloth.py paints the rest of the folds.
import numpy as np
HALF=2; PICK=[0,1,2,4,7,10]+list(range(13,72,3))+list(range(72,136,3))+list(range(137,200,8))+[203,207]
def soft(w,rings,sides):
    """What the few rings near the cuff follow: the crinkles there are finer than they are and made a jagged outline. cloth.py paints them."""
    q=w.reshape(rings,sides,3).copy(); a=q.copy()
    for k in range(6): p=np.pad(a,((1,1),(0,0),(0,0)),'edge'); a=.25*p[:-2]+.5*a+.25*p[2:]; a=.5*a+.25*np.roll(a,1,1)+.25*np.roll(a,-1,1)
    t=np.clip(np.arange(rings)/6,0,1)*np.clip((72-np.arange(rings))/14,0,1); return (q+(a-q)*t[:,None,None]).reshape(-1,3)
def eased(w,rings,sides):
    """The simulated sleeve with a worn cuff: its hem was pinned in a round ring and looked like a pipe. It lies a little askew and in broad waves, and three soft slanting folds are pushed up behind it."""
    w=w.astype(float).reshape(rings,sides,3).copy(); c=w.mean(1,keepdims=True); d=w-c; r=np.hypot(d[...,0],d[...,2]); a=np.arctan2(d[...,2],d[...,0]); s=(w[...,1]-w[0,:,1].mean()); at=np.exp(-(np.maximum(s,0)/.045)**2)
    out=at*(.0018+.0024*np.cos(2*a+.6)+.0019*np.cos(3*a+2.1)+.0010*np.cos(5*a+4))
    for k,(y,tall,wide,slant,side) in enumerate(((.034,.0042,.0085,.010,.4),(.058,.0050,.0100,-.012,2.6),(.086,.0045,.0120,.014,4.4))):
        x=(s-y-slant*np.sin(a+side)-.003*np.sin(3*a+k))/wide; out+=tall*np.exp(-x*x)*(.35+.65*(.5+.5*np.cos(a-side)))
    k=1+out/np.maximum(r,1e-6); w[...,0]=c[...,0]+d[...,0]*k; w[...,2]=c[...,2]+d[...,2]*k; w[...,1]+=at*(.0026*np.sin(a+.9)+.0013*np.sin(3*a+.3)); return w.reshape(-1,3)
