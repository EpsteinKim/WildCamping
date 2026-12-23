# Writes the solved holds of grips.json as Assets/Scripts/Body/Grips.cs.
import os,sys; S=os.environ['HANDS_WORK']; sys.path.insert(0,os.environ['HANDS_CODE'])
from holds import *
G=json.load(open(S+'/out/grips.json')); n=lambda x,d=4:f'{round(float(x),d)+0:g}f'; vec=lambda v,d=4:'new('+', '.join(n(x,d) for x in v)+')'
def made(name,up=False):
    X={k:np.array(v) for k,v in G[name].items() if k!='cost'}; g=JOBS[name][0]; T,W=g.place(X['at']); P=pose(X)
    if up: Z=axis((0,0,1),90-math.degrees(math.atan2(T[1,1],T[0,1]))); T,W=Z@T,Z@W
    aim=P['thumb'][0]; s=[P['thumb'][2]]+[X[f][0]*30 for f in F[1:]]; b=[x for f in F for x in P[f][1]]
    return f'Made({vec(W)}, {vec(T[:,2])}, {vec(T[:,1])}, {vec((-aim[0],aim[1],aim[2]),3)}, '+', '.join(n(x,1) for x in s+b)+')'
t='''using UnityEngine;

/// How the right hand lies on each thing, in that thing's own space, +z along it on the index finger's side. The numbers are solved against the skin of the
/// hand by Tools/make_hands.sh grips and written here by its stage code. HandPose.Set mirrors them for the left hand.
public static class Grips
{
    /// In the space of a rod: the reel's stem between middle and ring finger, or the cork of a fly rod, the thumb on top. Butt: the other hand, about z = 0.
    public static readonly HandPose
        Spin = %s,
        Fly = %s,
        Butt = %s;

    /// Between the pads: +z sticks out, the thumb lies on the +y side. A hook or line; the knob of a spinning reel; that of a fly reel.
    public static readonly HandPose
        Pinch = %s,
        Knob = %s,
        FlyKnob = %s;

    /// Round a bar along z, the back of the hand at +y. The pole of the net with the thumb along it; whole fists for bars of the radii below.
    public static readonly HandPose Net = %s;
    static readonly float[] radii = { %s };
    static readonly HandPose[] fists =
    {
        %s
    };

    public static void Fist(HandPose to, int side, float radius)
    {
        int k = 0;
        while (k < radii.Length - 2 && radius > radii[k + 1]) k++;
        HandPose a = fists[k], b = fists[k + 1];
        float t = Mathf.InverseLerp(radii[k], radii[k + 1], radius);
        to.Set(a, side);
        to.Fingers(a, b, t);
        var wrist = Vector3.Lerp(a.Wrist, b.Wrist, t) + Vector3.up * Mathf.Max(0, radius - radii[^1]);
        to.Wrist = new Vector3(wrist.x * side, wrist.y, wrist.z);
        to.Rotation = Quaternion.Slerp(to.Rotation, HandPose.Own(b.Rotation, side), t);
    }

    static HandPose Made(Vector3 wrist, Vector3 ahead, Vector3 up, Vector3 thumb, params float[] fingers) // five splays, then the bends
    {
        var made = new HandPose { Wrist = wrist, Rotation = Quaternion.LookRotation(ahead, up), Thumb = thumb };
        for (int f = 0; f < 5; f++) { made.Splay[f] = fingers[f]; for (int j = 0; j < 3; j++) made.Bend[f, j] = fingers[5 + f * 3 + j]; }
        return made;
    }
}
'''%(*[made(k) for k in('spin','fly','butt','pinch','knob','flyknob')],made('net',True),', '.join(n(r/1000) for r in FISTS),',\n        '.join(made(f'fist{r}',True) for r in FISTS))
open(sys.argv[-1],'w').write(t); print('GRIPS WRITTEN')
