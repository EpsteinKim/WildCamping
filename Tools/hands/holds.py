# What the hand holds, each in its own space: z along the bar on the index finger's side.
from grip import *
class Seat(Grip):
    """The reel seat of make_rods.py: tube, hoods, ring and cork, and below them the reel's foot with the pockets that hold it."""
    Z,R=np.array(((.02,95),(.045,125),(.075,128),(.083,128),(.086,116),(.104,116),(.107,135),(.129,135),(.132,116),(.181,116),(.184,135),(.197,135),(.2,138),(.21,138),(.212,116),(.221,116),(.224,128),(.24,118),(.26,85))).T
    def __init__(s,at,**k): Grip.__init__(s,lambda z:np.interp(z,Seat.Z,Seat.R/1e4),at,span=(-.02,.27),solids=[s.stem],**k)
    def d(s,p):
        z=p[:,2]; r=np.hypot(p[:,0],p[:,1]); low=np.clip(-p[:,1]/np.maximum(r,1e-6),0,1); inside=(z>.124)&(z<.189)
        foot=np.where(inside,.0118+.0042*np.sin(math.pi*np.clip((z-.122)/.068,0,1))**.55-.0042*.35*np.clip(np.abs(p[:,0])/.008,0,1)**4,0)*(np.abs(p[:,0])<.0082)*(p[:,1]<0)
        hood=.0135+low**2.2*np.where(z<.15,.0012+.0027*np.clip((z-.105)/.025,0,1),.0012+.0027*np.clip((.199-z)/.016,0,1)); hood=np.where((np.abs(z-.1175)<.0125)|(np.abs(z-.191)<.008),hood,0)
        return r-np.maximum(np.maximum(s.radius(np.clip(z,*s.span)),foot),hood)
    @staticmethod
    def stem(p):  # the reel's leg, thicker where it leaves the foot, and the gearbox; the flesh between two fingers gives a little more there
        c=np.interp(-p[:,1],(.013,.022,.036,.05,.062,.074),(.1552,.1543,.152,.147,.1425,.14)); g=np.clip(1-(-p[:,1]-.0145)/.006,0,1); q=np.hypot(np.maximum(np.abs(p[:,0])-.0012,0)/(.0036+.0022*g),(p[:,2]-c)/(.0082+.0025*g))
        leg=np.where((p[:,1]<-.012)&(p[:,1]>-.075),(q-1)*np.minimum(.0036+.0022*g+np.abs(p[:,2]-c)*.55,.0082),.02); return .0013+np.minimum(leg,box(p,(0,-.085,.138),(.014,.019,.025)))
class Pen(Pinch):
    """Long behind the fingers: it lies on the web of the thumb and goes into no part of the hand."""
    HAND=R.v[np.flatnonzero(R.W[:,H]>.3)[::3]]
    def body(s,x): T,W=s.place(x); d=np.sort(s.d(Pen.HAND@T.T+W)); return Pinch.body(s,x)+900*np.clip(-d[0]-.001,0,1)+4*np.clip(-d-.001,0,1).sum()+40*max(0,d[0]-.001)
# The fist closed on the reel seat, the stem between middle and ring finger; the start has it there, a blind search leaves it behind the ring finger.
spin=Seat(.155,slope=1.0,roll=(-14,-5),want=dict(middle=1.8),firm=True,along=.15,top=-.9,close=165,wrap=95)
SPIN=dict(at=[1.0,*LIES[1:3],0,-9,LIES[5]],index=[-.35,50,80,42],middle=[-.45,50,92,50],ring=[.45,77,78,34],little=[.4,78,68,34],thumb=[.6,-.3,0,0,0,0])
fly=Grip(lambda z:np.interp(z,(.05,.06,.075,.1,.128,.15,.165,.18,.195,.21,.222),(.0128,.0134,.0135,.0131,.0125,.0127,.0126,.0119,.0106,.009,.007)),.106,span=(.052,.222),slope=1.5,roll=(8,25),wrap=95,firm=True,along=1.1,top=-.25,close=150)
FLY=dict(SPIN,at=[1.5,*LIES[1:3],0,10,LIES[5]],index=[-.1,55,80,42],middle=[0,62,84,40],ring=[0,68,78,38],little=[.05,72,68,34])
bar=lambda r,**k:Grip(lambda z:np.full_like(z,r),0,span=(-.3,.3),**k)
KNOB={'index':[0.023,40.088,74.749,31.226],'middle':[0.087,48.418,71.775,34.278],'ring':[0.013,52.257,61.393,31.352],'little':[-0.014,53.669,55.537,26.977],'thumb':[0.515,-0.293,9.375,49.638,20.486]}  # as the spinning reel's: from the usual start the fingers come out straight
IDLE=((40,58),(66,82),(74,84))  # the two fingers off the knob fold into the palm; half open they stand up like a claw
FIST=((62,82),(72,86),(76,84))
JOBS=dict(spin=(spin,None,SPIN),fly=(fly,None,FLY),butt=(bar(.0128,slope=.8,roll=(-60,-35),along=.6,firm=True,close=150),None,dict(FLY,at=[*LIES[:3],0,-45,LIES[5]])),net=(bar(.0165,slope=.8,roll=(-35,-10),along=.8,firm=True,close=150),None,dict(FLY,at=[*LIES[:3],0,-22,LIES[5]])),
 # A roasting stick, held as a poker is: the thumb along it towards the fire.
 stick=(bar(.0085,slope=1.0,roll=(8,25),wrap=95,firm=True,along=1.1,top=-.25,close=150),None,dict(FLY,at=[1.0,LIES[1]-.004,LIES[2],0,10,LIES[5]],index=[-.1,60,90,50],middle=[0,68,95,50],ring=[0,74,95,48],little=[.05,78,85,44])),
 # Whittling (Whittling.cs): the wood in the left hand, its thumb along it towards the cut, and the knife's handle, the thumb along the blade's back.
 wood=(bar(.0102,slope=1.0,roll=(8,25),wrap=95,firm=True,along=1.1,top=-.25,close=150),None,dict(FLY,at=[1.0,LIES[1]-.002,LIES[2],0,10,LIES[5]],index=[-.1,58,86,46],middle=[0,66,90,46],ring=[0,72,88,44],little=[.05,76,78,40])),
 cork=(bar(.0125,slope=1.0,roll=(8,25),wrap=95,firm=True,along=1.1,top=-.25,close=150),None,dict(FLY,at=[1.0,LIES[1]-.004,LIES[2],0,10,LIES[5]],index=[-.1,58,86,46],middle=[0,66,90,46],ring=[0,72,88,44],little=[.05,76,78,40])), # the rod held for the knife (Engraving.cs)
 knife=(bar(.0116,slope=1.0,roll=(8,25),wrap=95,firm=True,along=1.1,top=-.25,close=150),None,dict(FLY,at=[1.0,LIES[1]-.001,LIES[2],0,10,LIES[5]],index=[-.1,56,83,44],middle=[0,64,87,43],ring=[0,70,83,41],little=[.05,74,73,37])),
 pinch=(Pinch(.0012,.006,(.22,-.914,-.342),(.074,.365,-.928),.6,('index',),(-90,)),(-.0278,-.075,.085)),
 # The knife as a pencil, for lines cut into cork (Engraving.cs): the front of its handle between thumb, forefinger and middle finger, the rest of it over the web of the thumb. Origin: 6 mm behind the handle's front.
 pencil=(Pen(.0105,.007,(.12,-.76,.64),(-.55,-.6,-.6),.6,('index','middle'),(-50,-140),idle=((48,64),(60,74),(66,72))),(-.04,-.058,.115),dict(KNOB,index=[0,36,42,20],middle=[0,46,54,26],thumb=[.3,-.5,0,15,15])),
 # A bare rod blank turned between thumb and two fingers (Winding.cs), its short end back past the web of the thumb. Lying across the fingers, as in the film, it can be held as well, but then the wrist bends by 45 degrees or the back of the hand hides it.
 twirl=(Pinch(.0046,.1,(-.15,-.74,.66),(-.5,-.6,-.6),.3,('index','middle'),(-65,-115),idle=((48,64),(60,74),(66,72))),(-.03,-.062,.105),dict(KNOB,index=[0,40,48,22],middle=[0,50,60,28],thumb=[.3,-.5,0,15,15])),
 # A reel's handle as people wind (with the side of the forefinger behind it, only a thumb was seen on it): the pad of the thumb against those of the first two fingers, the others curled below; the knob turns between them.
 # The hook in a fish's mouth: as `pinch`, but the fingers less folded back under the hand, ring finger and little finger in the palm.
 take=(Pinch(.0012,.006,(-.15,-.72,.68),(-.12,-.66,-.74),.6,('index',),(-90,),idle=((50,66),(64,76),(70,74))),(-.026,-.066,.104)),
 knob=(Pinch(.0101,.0115,(-.25,-.87,.42),(-.12,-.42,-.9),.6,('index','middle'),(-72,-108),idle=IDLE),(-.022,-.062,.085),dict(KNOB,index=[0,34,58,26],middle=[0,42,58,28])),
 # The reel's handle, as filmed from the eye (reference-rods.md, xbeaWxipvXg): between the pads of thumb and forefinger alone, the forefinger bent at the knuckle and only 60 to 70 degrees in the middle, or it stands over the thumb as a high hoop. The others in the palm.
 crank=(Pinch(.0101,.0115,(-.2,-.55,.81),(-.12,-.83,-.54),.6,('index',),(-90,),idle=FIST,reach=.016,like=dict(index=(52,64,24))),(-.024,-.062,.085),dict(KNOB,index=[0,50,64,26],middle=[0,64,82,44],ring=[0,72,86,45],little=[0,76,84,44])),
 flyknob=(Pinch(.0043,.008,(-.2,-.55,.81),(-.12,-.83,-.54),.6,('index',),(-90,),idle=FIST,like=dict(index=(52,64,24))),(-.024,-.066,.085),dict(KNOB,index=[0,50,64,26],middle=[0,64,82,44],ring=[0,72,86,45],little=[0,76,84,44])))
# The winding hand sits 7 mm out along the knob of make_rods.py (Hands.cs), so the finger ends lie over its inner end: its true outline there, not a long bar.
k=JOBS['crank'][0]; k.span=(-.006,.0208); k.radius=lambda z:np.interp(z-.007,(-.013,-.0112,-.0065,-.002,.002,.007,.011,.0138),(.004,.0078,.0099,.0105,.0103,.0092,.0077,.0054))
JOBS['pencil'][0].span=(-.1,.007); JOBS['twirl'][0].press=700  # with 110 the thumb stood 3 mm off
CLOSED=dict(at=[.45,.055,0,0,90,0],index=[0,88,111,68],middle=[0,88,111,68],ring=[0,88,111,66],little=[0,88,110,62],thumb=[.5,-1.1,20,50,30,0])
FISTS=(4,10,18,30,45,60)  # mm: a whole hand round a bar of each radius, the back of the hand at +y; the game goes between them
# 18: an oar, the hatchet, a stick: the thumb closes round it under the fingers and none of them stands off its neighbour (along below -1).
for r in FISTS: JOBS[f'fist{r}']=(bar(r/1000,slope=.1 if r==18 else .45,roll=(90,90),back=90,along=-6 if r==18 else -1,top=-2.6,wrap=215 if r==18 else 150,over=r<=10),None,CLOSED if r<=10 else dict(CLOSED,at=[.1,.06,0,0,90,.2],index=[0,65,90,45],middle=[0,65,90,45],ring=[0,65,88,45],little=[0,65,85,42],thumb=[.7,-.7,10,30,35,45]) if r==18 else dict(START,at=[.45,.065,0,0,90,.2],thumb=[.35,-.6,0,20,15,0]))
# A fish on the open hand, by half its width in mm: its belly on the palm, the index finger's side towards +z, the fingers up the far flank and the thumb along the near one.
# Half as high as the kinds of that size are: minnow, small trout, crucian, carp, big carp. The game goes between them (Grips.Palm).
PALMS=((7.5,14,-.35),(13,28,-.3),(17,37,-.25),(22,48,-.2),(42,75,-.2),(62,108,-.2))
up=lambda w,h:min(48 if w<50 else 28,(1.55 if w>10 else 1.75)*h)
for w,h,sl in PALMS: JOBS[f'fish{w:g}']=(Body(w/1000,h/1000,slope=sl,roll=(62,88),back=90,along=.1,top=-math.pi+math.atan(w/up(w,h)),thumb_up=up(w,h)/1000,wrap=195 if w<10 else 150,tips=w<10),None,dict(START,at=[sl,.07,0,0,75,.05],index=[0,45,45,25],middle=[0,45,45,25],ring=[0,45,45,25],little=[0,45,45,25],thumb=[.5,-.9,0,15,10]))
class Bowl(Body):
    """The eating bowl of make_birch_bowl.py standing on the open hand: the middle of its foot is the origin, its rim lies towards -y. The thumb comes over the rim, the fingers go up the far wall."""
    HIGH,RIM=.0606,.0695
    WALL=np.array([(0,0),(.033,0),(.035,.002)]+[(.0645*math.sqrt((h-.004)/.056)+.0045+.005*(1-h/.06)**2+.0055*math.sin(math.pi*min(h/.06,1))**1.5+max(0,.006*(1-h/.01)),h) for h in np.linspace(.0075,.0595,12)]+[(.0697,HIGH),(0,HIGH)])
    def __init__(s,**k): Body.__init__(s,.074,.03,thumb_up=Bowl.HIGH,**k)
    def field(s,p):
        r=np.hypot(p[:,0],p[:,2]); q=np.stack([r,-p[:,1]],1); a,b=Bowl.WALL[:-1],Bowl.WALL[1:]; u=b-a; t=np.clip(((q[:,None]-a)*u).sum(2)/(u*u).sum(1),0,1); e=q[:,None]-a-t[...,None]*u; l=np.linalg.norm(e,axis=2); k=l.argmin(1); i=np.arange(len(q))
        x=np.interp(q[:,1],Bowl.WALL[2:-1,1],Bowl.WALL[2:-1,0]); inside=(q[:,1]>0)&(q[:,1]<Bowl.HIGH)&(r<x); n=e[i,k]/np.maximum(l[i,k],1e-9)[:,None]*np.where(inside,-1,1)[:,None]
        return l[i,k]*np.where(inside,-1,1),np.stack([n[:,0]*p[:,0]/np.maximum(r,1e-9),-n[:,1]],1)
    def body(s,x):  # it stands where the fingers begin; the heel of the hand is free
        T,W=s.place(x); p=SHUT@T.T+W; d=s.d(p); c=700*np.clip(-d-SOFT,0,1).max()+4*np.clip(-d-SOFT,0,1).sum(); q=np.sort(d[ZONE['pads']]); c+=60*abs(q[:20].mean()+PRESS)+20*np.clip(q[:len(q)//2].mean(),0,.03)
        return c+((x[1]-.078)/.01)**2*.1+(x[0]/.5)**2*.1+(x[5]/.2)**2*.3+(np.clip(abs(x[4]-90)-20,0,90)/12)**2*.3+(x[3]/.02)**2*.1
    def part(s,n,y,TW,full=False):
        c,p,J=Body.part(s,n,y,TW,True)
        if n=='thumb': o=parts[n]; m=p[o.pad&(o.seg==2)]; m=m.mean(0); c+=70*abs(math.hypot(m[0],m[2])-Bowl.RIM)
        return (c,p,J) if full else (c,J)
JOBS['bowl']=(Bowl(slope=0,roll=(70,110),back=90,along=.1,top=-math.radians(125),wrap=100),None,dict(START,at=[0,.078,0,0,90,0],index=[0,40,35,20],middle=[0,40,35,20],ring=[0,40,35,20],little=[0,40,35,20],thumb=[.8,-.7,0,15,10]))
