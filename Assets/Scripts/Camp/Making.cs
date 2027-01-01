using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Some ten seconds of work by the camp fire on a piece of gear (Gear; Pouch begins it): held up in the left hand and rubbed with what is in the right, a stroke at a time.
/// The hands are those of tying a fly. Tab puts it down and the stuff back in the pouch.
public class Making : Chore
{
    const float Stroke = 1.1f, Seen = 2; // then it is held up a moment as it is now
    static readonly Quaternion Upright = Quaternion.LookRotation(HandHold.Ahead(-1), Vector3.up), Inside = Quaternion.Inverse(Upright);

    Angler angler;
    Pouch pouch;
    Transform thing, fingers;
    Grip grip;
    HandHold onThing, onStuff;
    Gear.Step step;
    int many = 9; // strokes: fewer for what the hands have made before
    float Long => many * Stroke;
    float t = -1, wide, high; // the thing's half sizes
    bool hung, done, rubbed, boxed, hooped;
    Renderer ties; // on the hoop, once half of the work is done
    Vector3 spot;
    int strokes;
    public bool Cuts => work is Paring or Engraving or Winding; // with the knife of the bench
    Handwork work; // its own things and motions, for what is melted, twisted or cut into the cork
    bool over; // its last look is done
    float glass; // how far below the handle the middle of the lantern's glass is, m
    Mesh rag;
    readonly List<(Renderer from, Renderer to)> copies = new();
    /// For sound: a stroke, on glass or not; and it is made.
    public event System.Action<bool> Stroked;
    public event System.Action Ended;
    /// A log came to lie on the others (Stacking).
    public event System.Action Laid;
    internal void Lay() => Laid?.Invoke();

    public override bool Busy => t >= 0;
    public override string Down => "Tab으로";
    public override bool Fine => t >= 0 && work is not (Melting or Printing or Stacking); // those kneel by themselves
    /// Out of the pouch until it is done; a save writes them back into it.
    public Food[] Holds => Busy && !done ? step.needs : new Food[0];
    void Awake()
    {
        (angler, pouch) = (GetComponent<Angler>(), GetComponent<Pouch>());
        Gear.Proved -= Hint.Say; Gear.Proved += Hint.Say;
        if (!angler) return;
        angler.Threw -= Thrown; angler.Threw += Thrown;
    }
    void OnDestroy() => Gear.Proved -= Hint.Say;
    void Thrown(float power)
    {
        if (angler.Way != Tackle.Fly && !(power > 0.95f && Gear.Used(Gear.Thing.Line)) && angler.Way == Tackle.Float) Gear.Used(Gear.Thing.Float);
    }

    public override string Offer(CampSpot spot) => t < 0 ? "" : done ? "" : step.does + "   Tab  그만두기";
    public override void Use(CampSpot spot) { }

    /// The print of this fish: false where there is no cloth to be had, and it only hangs then.
    public bool Print(Catch fish, Food[] needs, bool strip = false) // strip: for the day of a water (DayCloth)
    {
        if (!pouch) Awake();
        if (!Printing.Can(this, camper)) return false;
        (printed, onDay) = (fish, strip);
        Begin(Gear.Printing(camper.Bag.Any(f => f.kind == fish.kind && Mathf.Abs(f.kg - fish.kg) < 1e-3f) ? "숯으로 두드려 탁본 뜨기" : "놓아준 물고기를 잰 대로 그려 탁본 뜨기", needs));
        many = 3;
        return true;
    }
    /// A band on the quill float for this fish.
    public void Paint(FloatBook.Band band, Food[] needs) { banded = band; Begin(Gear.Banding(needs)); }
    FloatBook.Band banded;
    Catch? printed;
    bool onDay;

    public void Begin(Gear.Step what)
    {
        if (!pouch) Awake();
        while (work != null && t < 0 && work.Leaves(1)) { } // still getting up from the last
        (step, t, done, strokes, over) = (what, 0, false, -1, false);
        work = printed is { } fishy ? new Printing(this, camper, fishy, onDay) : what.gives is Food.Oil or Food.Resin && Melting.Can(this, camper) ? new Melting(this, camper, what.gives == Food.Resin) : what.gives == Food.Cord ? new Twisting(this, camper) : what.gives == null && what.thing == Gear.Thing.Sign && Engraving.Can(this) ? new Engraving(this, camper) : what.gives == null && what.thing == Gear.Thing.Rings ? new Winding(this, camper) : what.gives == null && what.thing == Gear.Thing.Disgorger && angler.carvedModels ? new Paring(this, camper) : what.gives == null && what.thing == Gear.Thing.Trap && Weaving.Can ? new Weaving(this, camper) : what.gives == null && what.thing == Gear.Thing.Smoker ? new Lashing(this, camper) : what.gives == null && what.thing == Gear.Thing.Wall && Stacking.Can(this, camper) ? new Stacking(this, camper) : null;
        var lantern = GetComponent<Lantern>();
        thing = new GameObject("Gear in the hand").transform;
        thing.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        var look = new GameObject("Look").transform;
        look.SetParent(thing, false);
        many = what.gives is { } made ? Mathf.Max(4, 8 - 2 * Stuff.Times(made)) : what.thing == Gear.Thing.Rings ? 12 : Gear.Level(what.thing) > 0 ? 6 : 9; // the thread is laid a turn in some 0.9 s: at 6 the hands raced
        bool vessel = what.gives is Food.Oil or Food.Resin, burnt = what.gives == Food.Coal;
        hung = what.gives == null && what.thing == Gear.Thing.Lantern;
        bool gilt = what.gives == null && what.thing == Gear.Thing.Bowlamp && Gear.Level(what.thing) > 0; // the brass shade for the pole that stands already
        bool twig = !gilt && what.thing is Gear.Thing.Rest or Gear.Thing.Crook or Gear.Thing.Cradle or Gear.Thing.Bowlamp or Gear.Thing.Trap or Gear.Thing.Smoker or Gear.Thing.Wall;
        belled = what.gives == null && what.thing == Gear.Thing.Bell;
        slim = what.gives == null && what.thing == Gear.Thing.Disgorger;
        (held, rises) = what.thing switch { Gear.Thing.Cradle => (0.15f, Boat.CradleSize), Gear.Thing.Bowlamp => (0.2f, Boat.PoleSize), Gear.Thing.Crook => (0.3f, new Vector3(1.1f, Stool.Long, 1.1f)), _ => (Held, Vector3.one) };
        if (slim) Slim(look); else if (twig) Twig(look);
        if (hung) lantern.Aside(true);
        var size = slim ? new Bounds(new Vector3(0, -Under, 0), Vector3.one * 0.0095f) : twig ? new Bounds(new Vector3(0, -held, 0), Vector3.one * 0.022f) : gilt ? Dish(look) : belled ? BellTwig(look) : what.gives == Food.Leather ? Copy(pouch.strap, look) : burnt ? Coal(look) : what.gives == Food.Cord ? Cord(look) : Copy(vessel ? GetComponent<Flask>().cup : what.thing switch
        {
            Gear.Thing.Hoop => GetComponent<HoopAfloat>().Look(), Gear.Thing.Lantern => lantern.lantern, Gear.Thing.Float => angler.FloatLook, Gear.Thing.Oar => pouch.strap, Gear.Thing.Cloth or Gear.Thing.Seat or Gear.Thing.Loops or Gear.Thing.Hull => pouch.folded, Gear.Thing.Rack => pouch.strap, Gear.Thing.Sign => angler.CorkLook, Gear.Thing.Rings => angler.RingLook, Gear.Thing.Spoon => GetComponent<Kettle>().spoon, Gear.Thing.Woodfish => GetComponent<Workbench>().Woodfish, Gear.Thing.Window => GetComponent<Peering>().Look(Gear.Level(what.thing) + 1), Gear.Thing.Plumb => GetComponent<Sounding>().Look(), _ => angler.SpoolLook,
        }, look);
        if (what.gives != null) copies.Clear(); // it does not become another look of itself
        // The spool is turned to show its front and the line wound on it; the float is seen as it will be.
        bool spool = what.gives == null && what.thing is Gear.Thing.Line or Gear.Thing.Reel or Gear.Thing.Grip;
        bool spoon = what.gives == null && what.thing == Gear.Thing.Spoon, fish = what.gives == null && what.thing == Gear.Thing.Woodfish; // the spoon by the middle of its handle, the hollow to the eye: held by its end the bowl and the other hand were out of the view; the fish by its tail
        boxed = what.gives == null && what.thing == Gear.Thing.Window;
        hooped = what.gives == null && what.thing == Gear.Thing.Hoop;
        rubbed = gilt || belled || boxed || hooped || spoon || fish || what.gives == null && what.thing == Gear.Thing.Sign || banded != null;
        var turn = gilt ? Quaternion.Euler(-20, 160, 0) : boxed ? Quaternion.Euler(-72, 0, 0) : hooped ? Quaternion.Euler(-16, 0, 0) : fish ? Quaternion.Euler(-12, 0, 0) * Quaternion.Euler(0, 90, 0) : spoon ? Quaternion.Euler(-55, 0, 0) * Quaternion.Euler(0, 90, 0) : Quaternion.Euler(0, spool ? 125 : 0, 0);
        if (spool || spoon || fish || boxed)
        {
            Vector3 x = turn * Vector3.right, y = turn * Vector3.up, z = turn * Vector3.forward, e = size.extents;
            size = new Bounds(turn * size.center, 2 * new Vector3(Mathf.Abs(x.x) * e.x + Mathf.Abs(y.x) * e.y + Mathf.Abs(z.x) * e.z, Mathf.Abs(x.y) * e.x + Mathf.Abs(y.y) * e.y + Mathf.Abs(z.y) * e.z, Mathf.Abs(x.z) * e.x + Mathf.Abs(y.z) * e.y + Mathf.Abs(z.z) * e.z));
        }
        if (what.thing == Gear.Thing.Float) { look.localScale = Angler.Quill; size = new Bounds(Vector3.Scale(size.center, Angler.Quill), Vector3.Scale(size.size, Angler.Quill)); }
        if (hooped) size = new Bounds(turn * Vector3.back * (Hoops.Wide * 0.97f), new Vector3(0.18f, 0.06f, 0.06f)); // only its near side is worked at
        float along = spoon ? 0.12f : fish ? 0.02f : 0;
        (wide, high) = (size.extents.x - along / 2, size.extents.y);
        // Where the rag goes: over the bowl of the spoon, over the lines in the cork, over the flank of the fish; from the middle, m.
        spot = new Vector3(spoon ? wide - 0.035f : 0.012f, fish ? 0.006f : 0, -(fish ? 0.012f : size.extents.z));
        if (belled) spot = new Vector3(wide - 0.004f, 0.012f, -0.006f); // at the twig's end, where the bell is tied on
        if (boxed) spot = new Vector3(0.03f, -0.02f, -0.02f); // along the seam of the pane, inside
        if (hooped) { spot = new Vector3(0, 0.012f, -0.012f); ties = copies.Find(c => c.from.name == "Ties").to; }
        // By its near edge between the fingertips, or hanging from them by its handle.
        if (banded != null)
        {
            if (FloatBook.Full) foreach (var (from, to) in copies) if (from.name == Angler.BandsName) to.enabled = false; // a new float, still bare
            spot = new Vector3(-0.004f, Angler.BandAt(FloatBook.All.Count % FloatBook.Most) * Angler.Quill.y - size.center.y, -size.extents.z);
        }
        glass = size.max.y - glass;
        look.localRotation = Inside * turn;
        look.localPosition = Inside * (hung ? new Vector3(0, -size.max.y, 0) : -size.center + new Vector3(size.extents.x - along, 0, 0));
        grip = new Grip(thing, eye, 0.7f);
        onThing = HandHold.Pinch(thing, Vector3.zero, Vector3.forward, Inside * HandHold.ThumbSide(-1));
        if (boxed) { var rim = look.localPosition + look.localRotation * new Vector3(-(Peering.Wide / 2 - 0.008f) * Peering.Narrow, Peering.High - 0.014f, -0.03f); onThing = new HandHold(thing, rim, look.localRotation * Vector3.forward, look.localRotation * new Vector3(-1, 0.5f, 0), 0.012f); } // by its left board
        if (hooped) onThing = new HandHold(thing, Vector3.zero, Inside * Vector3.right, Inside * new Vector3(0, 0.6f, -0.8f), 0.03f);
        fingers = new GameObject("Stuff in the fingers").transform;
        var rubs = step.needs.Where(f => !Stuff.Is(f)).DefaultIfEmpty(Food.Cord).Last();
        if (belled || hooped)
        {
            Twines();
            var hangs = new Vector3[12];
            for (int i = 0; i < hangs.Length; i++) { float k = i / 11f; hangs[i] = new Vector3(0.018f * Mathf.Sin(k * 2.2f), 0.01f * Mathf.Sin(k * 5) - 0.13f * k * k, -0.01f * k); }
            Angler.Small("Loose cord", Tube.Along(hangs, _ => 0.0011f, 6), twine, fingers).transform.localRotation = Inside;
        }
        else if (hung || burnt || rubbed || what.gives == Food.Leather || Stuff.Is(rubs)) Rag(); // what comes out of the box has no shape of its own: it is on the cloth
        else if (twig) { strip.SetParent(fingers, false); strip.localRotation = Inside * Quaternion.Euler(0, 125, 0); } // its flat side to the eye, its far end to the stem
        else
        {
            var stuff = Instantiate(pouch.shapes[(int)rubs], fingers).transform;
            // Its flat side to the eye: edge-on a feather was a needle. A feather is held at its lower third, 9 mm off its middle: it sews with the point of its quill and greases with its tip.
            bool plume = rubs == Food.Feather, sews = plume && what.thing == Gear.Thing.Cloth;
            stuff.SetLocalPositionAndRotation(Inside * new Vector3(sews ? 0.009f : plume ? -0.009f : -0.018f, 0, 0), Inside * Quaternion.LookRotation(sews ? Vector3.right : Vector3.left, new Vector3(0, 0.4f, -1)));
            stuff.localScale *= 0.8f;
        }
        onStuff = HandHold.Pinch(fingers, Vector3.zero, Inside * HandHold.Ahead(1), Inside * HandHold.ThumbSide(1));
        Bounce.On(thing); Bounce.On(fingers); // in the light of the hands that hold them: by the raised sky of dusk the float glared white
        if (work != null) { thing.gameObject.SetActive(false); fingers.gameObject.SetActive(false); }
    }

    /// A corner of the pouch's own cloth dark with ash, pinched in the middle: its folds hang from the fingertips towards the glass.
    void Rag()
    {
        const int n = 26;
        const float half = 0.05f;
        if (!rag)
        {
            var (at, uv, sides) = (new Vector3[2 * n * n], new Vector2[2 * n * n], new List<int>());
            for (int i = 0; i < n * n; i++)
            {
                Vector2 p = new Vector2(i % n, i / n) * 2 / (n - 1) - Vector2.one;
                float r = p.magnitude * half, a = Mathf.Atan2(p.y, p.x), far = Mathf.SmoothStep(0, 1, r / half);
                // As far along the cloth as it was flat: what goes out in a fold does not hang down.
                float wide = Mathf.Clamp(0.42f + far * (0.2f * Mathf.Sin(5 * a + 0.7f) + 0.1f * Mathf.Sin(9 * a + 2 + 30 * r)), 0.05f, 0.95f), turn = a + 0.25f * far * Mathf.Sin(3 * a + 1);
                at[i] = at[i + n * n] = new Vector3(Mathf.Cos(turn) * wide * r, -Mathf.Sqrt(1 - wide * wide) * r, Mathf.Sin(turn) * wide * r);
                uv[i] = uv[i + n * n] = p * 0.12f;
                if (i % n == n - 1 || i / n == n - 1) continue;
                foreach (int k in new[] { 0, n, 1, 1, n, n + 1 }) sides.Add(i + k);
                foreach (int k in new[] { 0, 1, n, 1, n + 1, n }) sides.Add(i + k + n * n);
            }
            rag = new Mesh { name = "Ashen cloth", vertices = at, uv = uv };
            rag.SetTriangles(sides, 0);
            rag.RecalculateNormals();
            rag.RecalculateTangents();
        }
        var look = new GameObject("Rag").transform;
        look.SetParent(fingers, false);
        look.localRotation = Inside * Quaternion.FromToRotation(Vector3.down, new Vector3(-0.75f, -0.6f, 0.3f));
        look.gameObject.AddComponent<MeshFilter>().sharedMesh = rag;
        if (!ashen) { ashen = new Material(pouch.cloth.GetComponentInChildren<Renderer>(true).sharedMaterial); ashen.SetColor("_BaseColor", new Color(0.33f, 0.31f, 0.3f)); }
        look.gameObject.AddComponent<MeshRenderer>().sharedMaterial = ashen;
    }
    Material ashen, twine, twineDark;

    /// A hank of hair cord: two strands laid round each other, one a shade darker, as thick as they were twisted (Twisting); seven loose turns, none quite like the next, an end hanging, hairs standing off. Pinched where the turns run between thumb and finger.
    Bounds Cord(Transform look)
    {
        const int turns = 7, steps = 1250;
        const float round = 0.021f, thin = Twisting.Thin, lay = Twisting.Laid; // m: of the hank, of a strand, and in which the strands go once round each other
        Vector3 On(float k)
        {
            // Turns of unlike size that all meet between thumb and finger and lie apart on the far side, each going over into the next near the fingers.
            float n = k * turns, i = Mathf.Floor(n), a = Mathf.PI + (n - i) * 2 * Mathf.PI, over = Mathf.SmoothStep(0, 1, (n - i - 0.8f) / 0.2f);
            Vector4 Turn(float t) => new(round + 0.0036f * Mathf.Sin(t * 2.4f + 0.6f), 0.0026f * Mathf.Sin(t * 1.9f), Mathf.Cos(t * 2.51f) * 0.0019f, Mathf.Sin(t * 2.51f) * 0.0024f); // radius, how far it hangs to one side, and its place among the others
            var turn = Vector4.Lerp(Turn(i), Turn(i + 1), over);
            float away = 0.5f + 0.5f * Mathf.Cos(a);
            var p = new Vector3(-round + turn.x + Mathf.Cos(a) * turn.x + turn.z, Mathf.Sin(a) * turn.x * 1.08f + turn.y * away, turn.w * (1 + away));
            return k > 0.96f ? p + new Vector3(0, -0.4f, 0) * (k - 0.96f) : p;
        }
        Twines();
        var at = new Vector3[steps + 1];
        for (int ply = 0; ply < 2; ply++)
        {
            for (int i = 0; i <= steps; i++)
            {
                float k = i / (float)steps, a = k * turns * 2 * Mathf.PI * round / lay * 2 * Mathf.PI + ply * Mathf.PI;
                var way = (On(k + 0.0005f) - On(k - 0.0005f)).normalized;
                var side = Vector3.Cross(way, Vector3.forward).normalized;
                at[i] = On(k) + (side * Mathf.Cos(a) + Vector3.Cross(way, side) * Mathf.Sin(a)) * thin * 0.9f;
            }
            Angler.Small("Cord", Tube.Along(at, _ => thin, 5), ply == 0 ? twine : twineDark, look);
        }
        for (int i = 0; i < 24; i++) // loose hairs
        {
            float k = (i * 0.618f + 0.1f) % 0.95f, a = i * 2.4f;
            Vector3 from = On(k), way = (On(k + 0.002f) - from).normalized, off = Quaternion.AngleAxis(a * Mathf.Rad2Deg, way) * Vector3.Cross(way, Vector3.forward).normalized;
            Angler.Small("Hair", Tube.Along(new[] { from, from + way * 0.003f + off * 0.0015f, from + way * 0.0055f + off * 0.0042f }, _ => 0.00012f, 3), i % 3 == 0 ? twineDark : twine, look);
        }
        return new Bounds(Vector3.zero, new Vector3(round * 2, 0.056f, 0.008f));
    }

    /// A piece of burnt branch, cracked across.
    Bounds Coal(Transform look)
    {
        var at = new Vector3[25];
        for (int i = 0; i < at.Length; i++) { float k = i / 24f; at[i] = new Vector3(Mathf.Lerp(-0.036f, 0.036f, k), 0.0025f * Mathf.Sin(k * 5), 0.002f * Mathf.Sin(k * 9)); }
        Angler.Small("Charcoal", Tube.Along(at, k => (0.0125f - 0.003f * k) * (Mathf.RoundToInt(k * 24) % 6 == 3 ? 0.93f : 1) * (k is < 0.02f or > 0.98f ? 0.85f : 1), 5), angler.Coal, look);
        return new Bounds(Vector3.zero, new Vector3(0.072f, 0.026f, 0.026f));
    }

    // --- the rod rest: a forked twig peeled from its tips down
    const float Tips = 0.09f, Low = -0.15f, Held = 0.26f, Tall = 0.056f; // m from its crotch: where the peeling begins and ends, and how far below it the left hand has it; m from the fingers to where the strip still hangs on
    float held = Held;
    Vector3 rises = Vector3.one; // how much taller and thicker than that twig it is
    GameObject lash; // the cord it will be tied to the boat with
    bool slim; // the disgorger: held nearer
    const float Under = 0.118f; // and how far below its fork
    Transform strip;
    GameObject bark;
    Mesh peeled;
    Vector3[] barkAt;
    int[] barkSides;
    readonly List<int> left = new();
    float cut;

    /// The bark still on is what lies below here, its edge torn.
    void Peel(float from)
    {
        if (Mathf.Abs(from - cut) < 0.002f) return;
        cut = from;
        left.Clear();
        for (int i = 0; i < barkSides.Length; i += 3)
        {
            var v = barkAt[barkSides[i]];
            float round = Mathf.Atan2(v.z, v.x);
            if (v.y < cut + 0.011f * Mathf.Sin(round * 2 + 90 * cut) + 0.005f * Mathf.Sin(round * 5)) for (int k = 0; k < 3; k++) left.Add(barkSides[i + k]);
        }
        peeled.SetTriangles(left, 0);
    }

    /// The disgorger as it will be used: seen once it is cut (Paring).
    void Slim(Transform look)
    {
        copies.Clear();
        angler.StickLook(look).localRotation = Quaternion.Euler(-90, 0, 0); // the fork up
    }

    void Twig(Transform look)
    {
        var rests = GetComponent<Rests>();
        Copy(rests.fork.transform, look);
        bark = Instantiate(rests.bark, look);
        var skin = bark.GetComponentInChildren<MeshFilter>();
        var upright = look.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        (barkAt, barkSides, cut) = (System.Array.ConvertAll(skin.sharedMesh.vertices, v => upright.MultiplyPoint3x4(v)), skin.sharedMesh.triangles, 1);
        skin.sharedMesh = peeled = Instantiate(skin.sharedMesh);
        peeled.subMeshCount = 1;
        strip = new GameObject("Strip of bark").transform;
        Instantiate(rests.strip, strip);
        peeled.SetTriangles(barkSides, 0);
        look.localScale = rises;
        if (rises == Vector3.one || step.thing == Gear.Thing.Crook) return;
        // A hank round its stem, above the hand: for the rail of the boat.
        Twines();
        var turns = new Vector3[120];
        for (int i = 0; i < turns.Length; i++) { float a = i / 119f * 14 * Mathf.PI; turns[i] = new Vector3(Mathf.Cos(a) * 0.0175f, i / 119f * 0.035f + 0.0015f * Mathf.Sin(a * 0.37f), Mathf.Sin(a) * 0.0175f); }
        lash = Angler.Small("Cord", Tube.Along(turns, _ => 0.0026f, 6), twine, look);
        lash.transform.localPosition = Vector3.up * (0.055f - held) / rises.y;
        lash.transform.localScale = new Vector3(1 / rises.x, 1 / rises.y, 1 / rises.z); // the cord is as thick as ever
        lash.SetActive(false);
    }

    bool belled;
    Transform bell;
    /// The bell for the rests, on the twig by which it is bound to them (Rests.Hang).
    Bounds BellTwig(Transform look)
    {
        copies.Clear();
        Twines();
        bell = GetComponent<Rests>().Bell(look);
        bell.parent.localPosition = Vector3.zero;
        bell.parent.Find("Cord").gameObject.SetActive(false); // goes round the stick of the rest
        return new Bounds(new Vector3(0.0485f, 0.005f, 0), new Vector3(0.073f, 0.034f, 0.0084f));
    }

    void Twines() { if (!twine) (twine, twineDark) = (angler.Stained(new Color(0.56f, 0.45f, 0.32f), 0.05f), angler.Stained(new Color(0.36f, 0.27f, 0.18f), 0.05f)); }

    /// The camp's own lantern on the stick made for it, if it stands near by and is not burning: what the stick is for. For as long as it is looked at.
    void HangLantern()
    {
        var lantern = GetComponent<Lantern>();
        if (!lantern || lantern.Busy || lantern.flame.enabled || (lantern.lantern.position - transform.position).sqrMagnitude > 8 * 8) return;
        var hangs = new GameObject("Lantern on the stick").transform;
        hangs.SetParent(thing, false);
        var size = Copy(lantern.lantern, hangs);
        hangs.localRotation = Inside;
        hangs.localPosition = Inside * new Vector3(wide, held * rises.y + 0.008f - size.max.y, 0);
        lantern.Aside(hooked = true);
        Bounce.On(hangs);
    }
    bool hooked;

    /// The shade for the lantern on the bow, its hollow to the eye.
    Bounds Dish(Transform look)
    {
        copies.Clear();
        Angler.Small("Brass shade", Boat.Dish(0.065f, 0.026f), Boat.Brass(angler), look);
        return new Bounds(new Vector3(0, 0, 0.013f), new Vector3(0.13f, 0.13f, 0.026f));
    }

    /// Only what is seen of it, in its own size and upright; returns how large it is.
    Bounds Copy(Transform of, Transform into)
    {
        copies.Clear();
        var all = new Bounds();
        bool any = false;
        var back = Matrix4x4.TRS(of.position, of.rotation, Vector3.one).inverse;
        // The light copies for far off lie in the same place and would flicker through.
        var group = of.GetComponentInParent<LODGroup>(true);
        if (!group) group = of.GetComponentInChildren<LODGroup>(true);
        var far = new HashSet<Renderer>();
        if (group) { var lods = group.GetLODs(); for (int i = 1; i < lods.Length; i++) far.UnionWith(lods[i].renderers); }
        foreach (var r in of.GetComponentsInChildren<MeshRenderer>(!of.gameObject.activeInHierarchy))
        {
            if (!r.enabled || far.Contains(r) || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || !r.TryGetComponent<MeshFilter>(out var from) || !from.sharedMesh || r.transform != of && r.TryGetComponent<LODGroup>(out _)) continue;
            var go = new GameObject(r.name);
            go.transform.SetParent(into, false);
            var at = back * r.transform.localToWorldMatrix;
            go.transform.localPosition = at.GetColumn(3);
            go.transform.localRotation = at.rotation;
            go.transform.localScale = at.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = from.sharedMesh;
            var drawn = go.AddComponent<MeshRenderer>();
            drawn.sharedMaterials = r.sharedMaterials;
            copies.Add((r, drawn));
            for (int i = 0; i < from.sharedMesh.subMeshCount && i < r.sharedMaterials.Length; i++)
                if (r.sharedMaterials[i] && r.sharedMaterials[i].name == "lantern glass") glass = at.MultiplyPoint3x4(from.sharedMesh.GetSubMesh(i).bounds.center).y;
            foreach (var corner in new[] { from.sharedMesh.bounds.min, from.sharedMesh.bounds.max })
            {
                var p = at.MultiplyPoint3x4(corner);
                if (!any) (all, any) = (new Bounds(p, Vector3.zero), true); else all.Encapsulate(p);
            }
        }
        return all;
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) { if (work != null && !work.Leaves(dt)) work = null; return; }
        if (press.pouch) { End(); return; }
        if (work != null && t == 0 && !work.Comes(dt)) return;
        t += dt;
        if (work != null && !over)
        {
            if (t >= Long && !done) Finish();
            if (!done)
            {
                int now = (int)(t / Stroke);
                if (now != strokes) { strokes = now; Stroked?.Invoke(false); }
                work.Show(dt, t, Long);
                return;
            }
            if (work.After(dt, t - Long)) return;
            over = true;
            work.Clear();
            if (work is Melting or Engraving or Winding or Printing or Lashing or Stacking) { End(); return; } // seen already
            thing.gameObject.SetActive(true);
            thing.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f); // the hank comes up in the left hand
            grip.Again();
        }
        if (done && step.gives == null && step.thing == Gear.Thing.Trap && printed == null && banded == null && TryGetComponent<Trap>(out var trap))
        {
            // What was in the hands was one of its rods.
            if (thing.gameObject.activeSelf) { thing.gameObject.SetActive(false); fingers.gameObject.SetActive(false); }
            if (!trap.Present(dt, t - Long)) End();
            return;
        }
        // Turned a little after each stroke, so that it is rubbed all round.
        // What is made comes up a little, clear of the words.
        var up = Vector3.up * ((hooked ? -0.06f : 0.045f) * Ease(Long, Long + 0.5f, t)); // the lantern on its stick down into the view
        grip.Hold(dt, up + (hung ? new Vector3(-0.06f, 0.15f, 0.48f) : slim ? new Vector3(-0.045f, -0.105f, 0.37f) : strip ? new Vector3(-0.05f, -0.19f, rises.y > 1 ? 0.62f : 0.48f) : boxed ? new Vector3(-0.19f, -0.2f, 0.7f) : hooped ? new Vector3(-0.11f, -0.105f, 0.44f) : banded != null ? new Vector3(-0.05f, 0.035f, 0.36f) : new Vector3(-0.05f, -0.035f, 0.36f)), hung ? grip.Plumb() * Upright : Upright);
        if (t >= Long && !done) Finish();
        int n = (int)(Mathf.Min(t, Long - 0.01f) / Stroke);
        if (!done && n != strokes) { strokes = n; Stroked?.Invoke(hung); }
        float f = Mathf.Min(t, Long - 0.01f) / Stroke - n, down = Ease(0.1f, 0.6f, f), off = Mathf.Sin(Mathf.PI * Ease(0.6f, 1, f)); // down along it, then back up clear of it
        var view = thing.rotation * Inside; // square to the eye however far down one looks, but what hangs is plumb
        var middle = thing.position + (hung ? view * Vector3.down * glass : eye.right * wide);
        float side = 0.35f * Mathf.Sin(n * 2.4f), reach = Mathf.Max(0.004f, wide);
        float along = Mathf.Lerp(1, -1, f < 0.6f ? down : 1 - Ease(0.6f, 1, f)) * Mathf.Max(0.008f, hung ? 0.02f : Mathf.Min(high * 0.6f, 0.035f));
        // Over the front of the glass, clear of the side tubes; or along the near side of the spool, clear of the waves of a cloth.
        fingers.SetPositionAndRotation(middle + view * (hung ? new Vector3(0.04f + 0.02f * side, along + 0.025f, -0.06f - 0.02f * off) : new Vector3(reach + 0.008f + 0.02f * off, along, (step.thing is Gear.Thing.Cloth or Gear.Thing.Seat or Gear.Thing.Loops or Gear.Thing.Hull ? -0.75f : -0.3f) * reach + side * 0.01f)), thing.rotation);
        if (rubbed) // along it and back, the cloth hanging from the fingertips down onto the place; lifted between two strokes, so that one sees what comes of it
            fingers.SetPositionAndRotation(middle + view * (spot + new Vector3(0.024f + 0.018f * (f < 0.6f ? 2 * down - 1 : 1 - 2 * Ease(0.6f, 1, f)), 0.02f + 0.012f * off + 0.004f * side, -0.01f - 0.02f * off)), thing.rotation);
        if (strip)
        {
            // Drawn down and a little away, a strip at a time, each beginning where the last one tore off.
            float at = Mathf.Lerp(Tips, Low, (n + down) / many), much = f < 0.6f ? Mathf.Lerp(0.35f, 1, down) : 1;
            if (!done) Peel(at);
            strip.localScale = new Vector3(1, much, 1);
            fingers.SetPositionAndRotation(middle + view * new Vector3(0.016f + 0.03f * off, at * rises.y + held - Tall * much - 0.02f * off, -0.012f - 0.02f * off), thing.rotation);
        }
        if (hooped && ties) ties.enabled = done || n >= many / 2;
        if (bell)
        {
            // The cord first; then the bell hangs from it, and swings out when the hand lets go.
            float since = Mathf.Max(0, t - Long);
            bell.gameObject.SetActive(n >= many / 2);
            bell.rotation = Quaternion.LookRotation(view * Vector3.forward, Vector3.up) * Quaternion.Euler(0, 0, done ? 28 * Mathf.Exp(-1.3f * since) * Mathf.Sin(since * 17) : 6 * off);
        }
        camper.Held[0] = onThing;
        fingers.gameObject.SetActive(!done);
        if (!done) camper.Held[1] = onStuff;
        if (t > Long + Seen) End();
    }

    void Finish()
    {
        done = true;
        if (printed is { } caught && onDay) GetComponent<PrintLine>().Strip(caught);
        else if (printed is { } fish)
        {
            if (FishPrint.Hung.Count == 0 && Save.Open) Diary.Saw("print " + fish.kind, Save.Clock());
            GetComponent<PrintLine>().Make(Recipes.Prints);
        }
        else if (banded != null)
        {
            FloatBook.Paint(banded, Save.Clock());
            angler.ShowBands();
            foreach (var (from, to) in copies) if (from.name == Angler.BandsName) (to.enabled, to.GetComponent<MeshFilter>().sharedMesh, to.sharedMaterials) = (true, from.GetComponent<MeshFilter>().sharedMesh, from.sharedMaterials);
            Hint.Under("띠를 둘렀다. " + FloatBook.Line(banded).TrimEnd('.'));
        }
        else if (step.gives is { } gives) { Stuff.Made(gives, step.many); Hint.Under(step.done); }
        else
        {
            string gain = Gear.Gain(step.thing);
            if (step.thing == Gear.Thing.Rings) Deeds.Wind(Angler.Catches);
            Gear.Made(step.thing);
            if (Save.Open) Diary.Saw("made " + step.thing, Save.Clock());
            foreach (var (from, to) in copies) (to.GetComponent<MeshFilter>().sharedMesh, to.sharedMaterials) = (from.GetComponent<MeshFilter>().sharedMesh, from.sharedMaterials);
            Hint.Under(step.thing == Gear.Thing.Crook && TryGetComponent<Stool>(out var stool) && !stool.There ? "등불 걸이를 만들었다. 도끼 곁의 통나무를 F로 들어 물가에 놓으면 그 곁에 섭니다" : $"{step.done}. {gain}");
            if (step.thing == Gear.Thing.Crook) HangLantern();
        }
        Ended?.Invoke();
        if (bark) bark.SetActive(false);
        if (lash) lash.SetActive(true);
    }

    void End()
    {
        t = -1;
        printed = null;
        banded = null;
        work?.Clear();
        if (hung || hooked) GetComponent<Lantern>().Aside(hooked = false);
        bell = null;
        Pot.Discard(thing.gameObject);
        Pot.Discard(fingers.gameObject);
        if (peeled) Pot.Discard(peeled);
        if (!done) foreach (var f in step.needs) pouch.Put(f);
    }
}
