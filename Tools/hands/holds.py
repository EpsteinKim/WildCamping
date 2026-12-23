# What the hand holds, each in its own space: z along the bar on the index finger's side.
from grip import *
spin=Grip(lambda z:np.where(z<.085,.0125,.012),.155,[lambda p:np.minimum(box(p,(0,-.045,.155),(.005,.034,.008)),box(p,(0,-.0145,.155),(.0065,.0025,.012)))-.0006],slope=1.2,roll=(0,12))
# from a hold that has the stem in its place: a blind search leaves it behind the ring finger, or lets the fingertips stand off the rod
SPIN=dict(at=[1.103,.0845,-.005,.0087,13.2,0],index=[-.1,3.9,81.9,52.3],middle=[-.2,5.8,90.6,45.2],ring=[.25,83.1,77.5,39.3],little=[-.02,82.9,69.7,34.2],thumb=[.27,-.2,0,5,14])
fly=Grip(lambda z:np.interp(z,(.05,.09,.15,.2,.222),(.0128,.0135,.0127,.0105,.0105)),.14,span=(.052,.222),roll=(0,25),wrap=195,firm=True,along=1.1)
bar=lambda r,**k:Grip(lambda z:np.full_like(z,r),0,span=(-.3,.3),**k)
KNOB={'index':[0.023,40.088,74.749,31.226],'middle':[0.087,48.418,71.775,34.278],'ring':[0.013,52.257,61.393,31.352],'little':[-0.014,53.669,55.537,26.977],'thumb':[0.515,-0.293,9.375,49.638,20.486]}  # as the spinning reel's: from the usual start the fingers come out straight
JOBS=dict(spin=(spin,None,SPIN),fly=(fly,None),butt=(bar(.0128,slope=1.1,roll=(-60,-35),along=.6),None),net=(bar(.0165,slope=1.2,roll=(-35,-10),along=.8),None),
 pinch=(Pinch(.0012,.006,(.22,-.914,-.342),(.074,.365,-.928),.6,('index',),(-90,)),(-.0278,-.075,.085)),
 # a reel's handle turns across the forearm: it sticks out of the palm's side, the thumb behind it and the fingers in front, and the wrist stays straight
 knob=(Pinch(.0100,.0125,(-.25,-.87,.42),(-.12,-.42,-.9),1.,('index','middle'),(-62,-112)),(-.02,-.06,.075)),
 flyknob=(Pinch(.0043,.008,(-.25,-.87,.42),(-.12,-.42,-.9),.6,('index','middle'),(-70,-110)),(-.022,-.068,.08),KNOB))
CLOSED=dict(at=[.45,.055,0,0,90,0],index=[0,88,111,68],middle=[0,88,111,68],ring=[0,88,111,66],little=[0,88,110,62],thumb=[.5,-1.1,20,50,30,0])
FISTS=(4,10,18,30,45,60)  # mm: a whole hand round a bar of each radius, the back of the hand at +y; the game goes between them
# 18: an oar, the hatchet, a stick: the thumb closes round it under the fingers and none of them stands off its neighbour (along below -1).
for r in FISTS: JOBS[f'fist{r}']=(bar(r/1000,slope=.1 if r==18 else .45,roll=(90,90),back=90,along=-6 if r==18 else -1,top=-2.6,wrap=215 if r==18 else 150,over=r<=10),None,CLOSED if r<=10 else dict(CLOSED,at=[.1,.06,0,0,90,.2],index=[0,65,90,45],middle=[0,65,90,45],ring=[0,65,88,45],little=[0,65,85,42],thumb=[.7,-.7,10,30,35,45]) if r==18 else dict(START,at=[.45,.065,0,0,90,.2],thumb=[.35,-.6,0,20,15,0]))
# A fish on the open hand, by half its width in mm: its belly on the palm, the index finger's side towards +z, the fingers up the far flank and the thumb along the near one.
# Half as high as the kinds of that size are: minnow, small trout, crucian, carp, big carp. The game goes between them (Grips.Palm).
PALMS=((7.5,14,-.35),(13,28,-.3),(17,37,-.25),(22,48,-.2),(42,75,-.2),(62,108,-.2))
up=lambda w,h:min(48 if w<50 else 28,(1.55 if w>10 else 1.75)*h)
for w,h,sl in PALMS: JOBS[f'fish{w:g}']=(Body(w/1000,h/1000,slope=sl,roll=(62,88),back=90,along=.1,top=-math.pi+math.atan(w/up(w,h)),thumb_up=up(w,h)/1000,wrap=195 if w<10 else 150,tips=w<10),None,dict(START,at=[sl,.07,0,0,75,.05],index=[0,45,45,25],middle=[0,45,45,25],ring=[0,45,45,25],little=[0,45,45,25],thumb=[.5,-.9,0,15,10]))
# The fist round the root of the tail, by half its height in mm; the hand comes over the back from the near side.
TAILS=((20,6),(33,14),(46,21))
for h,w in TAILS: JOBS[f'tail{h}']=(Body(w/1000,h/1000,lean=-35,middle=True,slope=.45,roll=(90,90),back=90,along=-1,top=-2.6),None,dict(START,at=[.45,.065,0,0,90,.2],thumb=[.35,-.6,0,20,15,0]))
