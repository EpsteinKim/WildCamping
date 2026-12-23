# What the hand holds, each in its own space: z along the bar on the index finger's side.
from grip import *
spin=Grip(lambda z:np.where(z<.085,.0125,.012),.155,[lambda p:np.minimum(box(p,(0,-.045,.155),(.005,.034,.008)),box(p,(0,-.0145,.155),(.0065,.0025,.012)))-.0006],slope=1.3)
fly=Grip(lambda z:np.interp(z,(.05,.09,.15,.2,.222),(.0128,.0135,.0127,.0105,.0105)),.14,span=(.052,.222))
bar=lambda r,**k:Grip(lambda z:np.full_like(z,r),0,span=(-.3,.3),**k)
JOBS=dict(spin=(spin,None),fly=(fly,None),butt=(bar(.0128,slope=1.1,roll=(-60,-35),along=.6),None),net=(bar(.0165,slope=1.2,roll=(-35,-10),along=.8),None),
 pinch=(Pinch(.0012,.006,(.22,-.914,-.342),(.074,.365,-.928),.6,('index',),(-90,)),(-.0278,-.075,.085)),
 knob=(Pinch(.0100,.0125,(-.25,-.55,.8),(-.2,-.8,-.6),1.,('index','middle'),(-62,-112)),(-.012,-.075,.095)),
 flyknob=(Pinch(.0048,.008,(-.25,-.55,.8),(-.2,-.8,-.6),1.,('index','middle'),(-70,-110)),(-.012,-.075,.095)))
