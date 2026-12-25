using UnityEngine;

/// Fish rising in the brook: in its pools, where a pool runs out over the gravel, and in the plunge pool under the fall.
/// They come up where a fly or lure would be taken, see Lies, so the brook shows the angler where to cast. The look is the Risers'.
public class BrookRises : Creature
{
    float wait = 3;
    /// For the play test: rises shown so far.
    public int Shown { get; private set; }
    /// Where the last one came up.
    public Vector3 Last { get; private set; }

    /// Surface speed of the brook in m/s, NaN where it is dry. In still water 0.
    public static float Speed(Vector3 p) => float.IsNaN(Brook.Level(p)) && Wildlife.Still(p) - 0.05f < p.y - 2 ? float.NaN : Brook.Drift(p).magnitude;

    Angler angler;
    float quiet = 2;
    Vector3 lie; // where the one before the angler keeps coming up
    protected override void Begin() => angler = w.walker.GetComponent<Angler>();

    /// With the fly rod in the hand and nothing on the water, a trout before the angler takes something off the top now and then, by day too, always over the same
    /// place as a feeding one does: with the guide off nothing else told where to throw. For the eye alone: Appetite does not hear of it, so no bite comes sooner.
    void Feed(float dt)
    {
        if ((quiet -= dt) > 0) return;
        quiet = 1;
        if (!angler.enabled || angler.Way != Tackle.Fly || angler.InWater) return;
        bool Before(Vector3 p) => Flat(p, w.Feet) is > 6 and < 10 && Mathf.Abs(p.y - w.Feet.y) < 3 && w.InView(p, 0.3f); // as far as a first cast goes
        if (!Before(lie))
        {
            int many = 0;
            foreach (var k in Brook.Down)
            {
                var p = new Vector3(k.at.x, k.level, k.at.y);
                if (k.deep > 0.45f && Before(p) && Random.value * ++many < 1) lie = p;
            }
            if (many == 0) return;
        }
        double clock = Save.Clock();
        float deep = lie.y - w.GroundAt(lie);
        var who = Species.Choose(new Spot { waters = Waters.Stream, depth = deep, hour = Wildlife.Hour(), rain = Weather.Now.Rain }, () => Random.value, _ => true, out float kg, out _);
        if (who == null || Rises.Of(who, kg, clock) is not (Rise.Sip or Rise.Roll) || Appetite.At(Waters.Stream, deep, clock) <= 0) return;
        quiet = Random.Range(8f, 16f);
        (Shown, Last) = (Shown + 1, lie + new Vector3(Random.Range(-0.2f, 0.2f), 0, Random.Range(-0.2f, 0.2f)));
        w.Get<Risers>().Show(Last, who, kg, Rise.Roll); // head, back and tail: by day the nose alone was looked for in vain
    }

    public override void Tick(float dt)
    {
        Feed(dt);
        if ((wait -= dt) > 0) return;
        wait = Appetite.Beat;
        var feet = new Vector2(w.Feet.x, w.Feet.z);
        if (feet.x < 680 || feet.x > 1090 || feet.y < -910 || feet.y > -430) return;
        float? lie = null;
        Vector3 p = default; Waters waters = default; float deep = 0;
        for (int i = 0; i < 4 && lie == null; i++) lie = Pick(out p, out waters, out deep); // most of the brook is out of sight
        if (lie == null) return;
        double clock = Save.Clock();
        // A pool in sight is fewer places than the lake's breadth: a fifth of its rate, more where the water holds them.
        if (Random.value * 60 > Appetite.PerMinute(Appetite.At(waters, deep, clock)) * Appetite.Beat * 0.2f * lie.Value) return;
        var spot = new Spot { waters = waters, depth = deep, hour = Wildlife.Hour(), rain = Weather.Now.Rain };
        var who = Species.Choose(spot, () => Random.value, s => Angler.Catches.Exists(c => c.kind == s.name), out float kg, out _);
        if (who == null) return;
        (Shown, Last) = (Shown + 1, p);
        Appetite.Rose(p, Time.time);
        w.Get<Risers>().Show(p, who, kg);
    }

    /// A place on the brook's water some 6 to 25 m off, and how much better than plain water it holds fish.
    float? Pick(out Vector3 at, out Waters waters, out float deep)
    {
        (at, waters, deep) = (default, Waters.Stream, 0);
        if (Random.value < 0.3f)
        {
            // The plunge pool: round the white water, not in it.
            var o = Random.insideUnitCircle;
            var flat = Brook.Place(o.x * Brook.PoolWide * 0.7f, Brook.PoolOut + o.y * Brook.PoolLong * 0.7f);
            at = new Vector3(flat.x, Brook.Floor, flat.y);
            if (!Brook.InPool(at) || (flat - Brook.Place(0, Brook.Landing)).magnitude < 2.5f) return null;
            (waters, deep) = (Waters.Fall, Brook.Floor - w.GroundAt(at));
        }
        else
        {
            var k = Brook.Down[Random.Range(0, Brook.Down.Length)];
            if (k.deep < 0.35f) return null;
            var aside = new Vector2(-k.along.y, k.along.x) * (Random.Range(-0.8f, 0.8f) * k.half);
            at = new Vector3(k.at.x + aside.x, Brook.Top(k), k.at.y + aside.y);
            deep = k.level - w.GroundAt(at);
        }
        float d = Flat(at, w.Feet);
        if (d < 6 || d > 25 || deep < 0.3f || Mathf.Abs(at.y - w.Feet.y) > 12) return null;
        var here = at;
        var reading = new Reading
        {
            seam = Lies.Seam(q => Speed(new Vector3(q.x, here.y, q.z)), here),
            drop = Lies.Drop(w.GroundAt, here, deep, here.y),
        };
        return reading.Bites;
    }
}
