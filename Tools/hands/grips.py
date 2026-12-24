# Solves the holds of holds.py by name (AGAIN=1: from the last solution; ONLY=thumb,index: the rest stays), keeps them in grips.json and draws each from four sides.
import os,sys; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE'])
from holds import *; from look import *
if __name__=='__main__':
    n=int(sys.argv[-1]); which=sys.argv[sys.argv.index('--')+1].split(','); path=S+'/out/grips.json'; out=json.load(open(path)) if os.path.exists(path) else {}
    for nm in (JOBS if which==['all'] else which):
        g,at,*start=JOBS[nm]; start=[{k:v for k,v in out[nm].items() if k!='cost'}] if os.environ.get('AGAIN') and nm in out else start; c,X=best(g,n,3,*start,sd=.15 if nm=='spin' else 1.) if at is None else psearch(g,at,n,3,*start); X={k:np.asarray(v).tolist() for k,v in X.items()}; X['cost']=c; out[nm]=X; T,W=g.place(np.array(X['at']))
        for f in F: k=g.part(f,np.array(X[f]),(T,W)); print('PART',nm,f,round(k[0],2))
        sc=view.scene(700,32,.55); sk=skinmat(); co=view.mat('c',(.42,.27,.14),.8); dk=view.mat('d',(.05,.05,.06),.4); Pz=pose({k:np.array(v) for k,v in X.items() if k in F}); q,_=R.skin(Pz); keep=R.v; R.v=R.v+pressed(g,(T,W),q,Pz); q,_=R.skin(Pz); R.v=keep; o=view.mesh('h',back(q@T.T+W),R.polys,sk); o.data.uv_layers.new(name='UVMap').data.foreach_set('uv',uv.astype(np.float32).ravel())
        l0,l1=(max(g.span[0],-.12),min(g.span[1],.28)); z=np.linspace(l0,l1,40); 
        if isinstance(g,Bowl):
            c=np.linspace(0,2*np.pi,49)[:-1]; w=np.concatenate([Bowl.WALL[:-1],Bowl.WALL[-2:1:-1]*(1,1)-(.0045,-.004)]); w[-1:]=((.0,.007),); view.mesh('bowl',back(np.array([(r*np.cos(a),-h,r*np.sin(a)) for r,h in w for a in c])),[(i*48+k,i*48+(k+1)%48,(i+1)*48+(k+1)%48,(i+1)*48+k) for i in range(len(w)-1) for k in range(48)],co,False)
        elif isinstance(g,Body):
            t=np.linspace(0,2*np.pi,49)[:-1]; e=np.stack([np.sign(np.cos(t))*np.abs(np.cos(t))**(2/2.4)*g.w,np.sign(np.sin(t))*np.abs(np.sin(t))**(2/2.4)*g.h],1)@g.A+g.c; l0,l1=(-.12,.12); view.mesh('fish',back(np.array([(x,y,l) for l in (l0,l1) for x,y in e])),[(i,(i+1)%48,48+(i+1)%48,48+i) for i in range(48)]+[tuple(range(48)),tuple(range(48,96))],co,False)
        else:
          for a,b in zip(z[:-1],z[1:]): view.rod(back(np.zeros(3)),back(np.array((0,0,1.))),float(g.radius(np.array([a]))[0]),a,b,co)
        if nm=='spin':
            B=np.array([(sx*.005,y,.155+sz*.008) for y in (-.011,-.075) for sx,sz in ((-1,-1),(1,-1),(1,1),(-1,1))]); view.mesh('foot',back(B),[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],dk,False)
        mid=back(np.array((0,0,float(g.at)))) if at is None else back((np.array((0,-.02,.08)))@T.T+W); 
        for k,d in enumerate(((0,1,-.3),(-1,.15,.1),(0,-1,.1),(1,.4,0)) if at is None else (np.array(((-1,-.1,.3),(0,-1,.2),(0,.3,1),(-.7,-.5,.9)))@T.T)): view.shot(f'p_{nm}{k}',mid,back(np.array(d,float)),.2,sun=(.4,.3,.8))
        json.dump(out,open(path,'w'))
