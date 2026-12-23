import os
import sys; exec(open(os.environ['HANDS_CODE']+'/look.py').read().split("if __name__=='__main__':")[0]); from mathutils import Vector
spin=Grip(lambda z:np.where(z<.085,.0125,.012),.155,[lambda p:np.minimum(box(p,(0,-.045,.155),(.005,.034,.008)),box(p,(0,-.0145,.155),(.0065,.0025,.012)))-.0006])
bar=lambda r,**k:Grip(lambda z:np.full_like(z,r),0,span=(-.3,.3),**k)
JOBS=dict(spin=(spin,None),fly=(fly,None),butt=(bar(.0128,slope=.75,roll=(-60,-35),along=.6),None),net=(bar(.0165,slope=.75,roll=(-35,-10),along=.8),None),
 pinch=(Pinch(.0012,.006,(.22,-.914,-.342),(.074,.365,-.928),.6,('index',),(-90,)),(-.0278,-.075,.085)),
 knob=(Pinch(.0100,.0125,(-.25,-.55,.8),(-.2,-.8,-.6),1.,('index','middle'),(-62,-112)),(-.012,-.075,.095)),
 flyknob=(Pinch(.0048,.008,(-.25,-.55,.8),(-.2,-.8,-.6),1.,('index','middle'),(-70,-110)),(-.012,-.075,.095)))
if __name__=='__main__':
    n=int(sys.argv[-1]); which=sys.argv[sys.argv.index('--')+1].split(','); path=S+'/out/grips3.json'; out=json.load(open(path)) if os.path.exists(path) else {}
    for nm in (JOBS if which==['all'] else which):
        g,at=JOBS[nm]; c,X=best(g,n,3) if at is None else psearch(g,at,n); X={k:np.asarray(v).tolist() for k,v in X.items()}; X['cost']=c; out[nm]=X; T,W=g.place(np.array(X['at']))
        for f in F: k=g.part(f,np.array(X[f]),(T,W)); print('PART',nm,f,round(k[0],2))
        sc=view.scene(700,32,.55); sk=skinmat(); co=view.mat('c',(.42,.27,.14),.8); dk=view.mat('d',(.05,.05,.06),.4); q,_=R.skin(pose({k:np.array(v) for k,v in X.items() if k in F})); o=view.mesh('h',back(q@T.T+W),R.polys,sk); o.data.uv_layers.new(name='UVMap').data.foreach_set('uv',uv.astype(np.float32).ravel())
        l0,l1=(max(g.span[0],-.12),min(g.span[1],.28)); z=np.linspace(l0,l1,40); 
        for a,b in zip(z[:-1],z[1:]): view.rod(back(np.zeros(3)),back(np.array((0,0,1.))),float(g.radius(np.array([a]))[0]),a,b,co)
        if nm=='spin':
            B=np.array([(sx*.005,y,.155+sz*.008) for y in (-.011,-.075) for sx,sz in ((-1,-1),(1,-1),(1,1),(-1,1))]); view.mesh('foot',back(B),[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],dk,False)
        mid=back(np.array((0,0,float(g.at)))) if at is None else back((np.array((0,-.02,.08)))@T.T+W); 
        for k,d in enumerate(((0,1,-.3),(-1,.15,.1),(0,-1,.1),(1,.4,0)) if at is None else (np.array(((-1,-.1,.3),(0,-1,.2),(0,.3,1),(-.7,-.5,.9)))@T.T)): view.shot(f'p_{nm}{k}',mid,back(np.array(d,float)),.2,sun=(.4,.3,.8))
        json.dump(out,open(path,'w'))
