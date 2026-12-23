# What the hand holds, each in its own space: z along the bar on the index finger's side.
from grip import *
spin=Grip(lambda z:np.where(z<.085,.0125,.012),.155,[lambda p:np.minimum(box(p,(0,-.045,.155),(.005,.034,.008)),box(p,(0,-.0145,.155),(.0065,.0025,.012)))-.0006],slope=1.2,roll=(0,12))
# from a hold that has the stem in its place: a blind search leaves it behind the ring finger
SPIN=dict(at=[1.16,.072,-.005,.02,20,.03],index=[-.4,3.6,82.7,53.4],middle=[-.48,5.2,91.8,43.7],ring=[-.19,73.2,95,55],little=[.26,82,79,36.5],thumb=[.11,-.63,-15,-5.9,-9.2])
fly=Grip(lambda z:np.interp(z,(.05,.09,.15,.2,.222),(.0128,.0135,.0127,.0105,.0105)),.14,span=(.052,.222),roll=(0,10))
bar=lambda r,**k:Grip(lambda z:np.full_like(z,r),0,span=(-.3,.3),**k)
KNOB={'index':[0.023,40.088,74.749,31.226],'middle':[0.087,48.418,71.775,34.278],'ring':[0.013,52.257,61.393,31.352],'little':[-0.014,53.669,55.537,26.977],'thumb':[0.515,-0.293,9.375,49.638,20.486]}  # as the spinning reel's: from the usual start the fingers come out straight
JOBS=dict(spin=(spin,None,SPIN),fly=(fly,None),butt=(bar(.0128,slope=1.1,roll=(-60,-35),along=.6),None),net=(bar(.0165,slope=1.2,roll=(-35,-10),along=.8),None),
 pinch=(Pinch(.0012,.006,(.22,-.914,-.342),(.074,.365,-.928),.6,('index',),(-90,)),(-.0278,-.075,.085)),
 # a reel's handle turns across the forearm: it sticks out of the palm's side, the thumb behind it and the fingers in front, and the wrist stays straight
 knob=(Pinch(.0100,.0125,(-.25,-.87,.42),(-.12,-.42,-.9),1.,('index','middle'),(-62,-112)),(-.02,-.06,.075)),
 flyknob=(Pinch(.0043,.008,(-.25,-.87,.42),(-.12,-.42,-.9),.6,('index','middle'),(-70,-110)),(-.022,-.068,.08),KNOB))
CLOSED=dict(at=[.45,.055,0,0,90,0],index=[0,75,100,60],middle=[0,80,100,60],ring=[0,82,98,55],little=[0,82,95,50],thumb=[.5,-1.1,20,50,30,0])
FISTS=(4,10,18,30,45,60)  # mm: a whole hand round a bar of each radius, the back of the hand at +y; the game goes between them
for r in FISTS: JOBS[f'fist{r}']=(bar(r/1000,slope=.45,roll=(90,90),back=90,along=-1,top=-2.6,over=r<=10),None,CLOSED if r<=10 else dict(START,at=[.45,.065,0,0,90,.2],thumb=[.35,-.6,0,20,15,0]))
