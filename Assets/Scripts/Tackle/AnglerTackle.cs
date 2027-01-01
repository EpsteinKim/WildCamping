using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public enum Tackle { Float, Fly, Lure }
public enum TackleSound { FlyDown, Rise, Bump, Strip, Snag, Change, Branch, Take, Unhook, Mend, NetIn, NetOut, Netted, NetLaid, Bail }

/// The two other rods. The fly line and the lure lead to a fish on the line; from there on the fight, the landing and the letting go are those of the float.
public partial class Angler
{
    public Tackle Way { get; private set; }
    /// Which lure is tied on: the wooden minnow, or else the spoon.
    public bool Wooden => Carved >= 0 ? Carving.Rule(Carving.All[Carved]).wooden : Plain;
    /// The same of the bought one, which waits in the pocket while a carved one is on.
    public bool Plain { get; private set; }
    /// Which of the lures whittled by the fire is on the line (Carving.All), -1 for none.
    public int Carved { get; private set; } = -1;
    bool Stout => Carved >= 0 && Carving.All[Carved].Has(Carving.Cut.Stout);
    /// It has the minnow's form and swims as it does, whether it floats or not.
    bool Minnowy => Wooden || Carved >= 0;
    /// How fast it beats as it is drawn, against the spoon: a slim body trembles, a stout one swings.
    public float Flutter => Carved >= 0 ? Stout ? 0.95f : 1.9f : Wooden ? 1.35f : 1;
    /// The float rod rigged with a lead on the bottom instead of the float.
    public bool Ledger { get; private set; }
    Transform sinker, rest, bead;

    /// The ledger rod wears a glowing bead on its tip, kept large enough in the eye to be watched from where the angler stands.
    /// Laid down, it lies with its butt on the bank and its blank in a short forked stick pushed into the ground.
    void Rest()
    {
        if (!rest) return;
        bool on = Way == Tackle.Float && Sim.Ledger && rod.gameObject.activeSelf;
        rest.gameObject.SetActive(on && layBlend > 0 && !own && !cradled);
        on |= layBlend > 0;
        // After dark the float rod's tip wears the bead too, as night anglers dab theirs with luminous paint: laid on dark stones its pale tip
        // was lost at 22:30 when the float was out of view.
        on |= Way == Tackle.Float && rod.gameObject.activeSelf && Mathf.InverseLerp(4.3f, 6.5f, Day.Hour) * Mathf.InverseLerp(20.8f, 18.8f, Day.Hour) < 0.3f;
        if (layBlend > 0)
        {
            rest.SetPositionAndRotation(layFork + Vector3.down * 0.008f, Quaternion.LookRotation(Flat(layTurn * Vector3.forward).normalized, Vector3.up));
            rest.localScale = new Vector3(1, layFork.y - GroundAt(layFork) + 0.1f, 1); // pushed in a hand's breadth
        }
        // By night only, as a chemical light clipped to the tip: lying along the bent tip's last piece, not the straight rod's, as large in
        // the eye at three metres as near by: on dark water the point at twice its size was hardly found. By day the tip is shown by its pale paint alone (PaleTip).
        bool dark = Mathf.InverseLerp(4.3f, 6.5f, Day.Hour) * Mathf.InverseLerp(20.8f, 18.8f, Day.Hour) < 0.3f;
        bead.gameObject.SetActive(on && dark);
        if (on && dark)
        {
            var q = Beam().Points; var way = q[RodBeam.Nodes - 1] - q[RodBeam.Nodes - 2];
            bead.SetPositionAndRotation(q[RodBeam.Nodes - 1], way.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(way, rod.up) : rod.rotation);
            bead.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(eye.position, tip) / 0.7f, 1, 4);
        }
        // The float rod's last 55 cm are pale and matt on the blank itself (RodBuilder, "tip"): drawn over it as a ribbon in its own axis, the
        // tube and its wraps came through by turns, a black and white striped post (Logs/ev/forks-pile-fire).
    }

    bool laid;
    Rests rests;
    Transform own; // the rest of the angler's own making that the rod lies in
    float offered; // seconds it has been offered with the float: longer, the words would lie under it for as long as one fishes; the key still does it
    float layBlend, wander;
    Vector3 layButt, layFork;
    Quaternion layTurn;
    /// The rod is on the rest and the hands are free.
    public bool Laid => layBlend > 0.5f;
    /// It lies too many steps off for the hand to reach it: the buttons are not the rod's until one is back beside it.
    public bool Far => laid && Flat(transform.position - layButt).magnitude > 5;
    /// On its rest and within reach, and a fish has the bait: the left button is the strike, whatever the hands hold (Flask).
    public bool Rung => laid && !Far && Sim.Fish == FishState.Taking;
    /// It lies in a rest of one's own with the bell on its side twig.
    public bool Belled => laid && own && Gear.Level(Gear.Thing.Bell) > 0;
    /// Set by what the hands held as it is put away for that: the strike follows as soon as they are free.
    public bool Answers { get; set; }
    /// How far it is on its way down to the rest, 0 to 1.
    public float Lowered => layBlend;
    /// 0 to 1: the hand on its way down to the rod on the rest, to take it up; 0 at all other times.
    public float Picking => laid || !Laid ? 0 : Mathf.InverseLerp(1, 0.5f, layBlend);
    bool CanLay => Way == Tackle.Float && splashed && deep && !Sim.LineBroken && Sim.Fish is FishState.None or FishState.Approaching or FishState.Nibbling
        && !Kneeling && !Changing && rod.gameObject.activeSelf && (!Rower.Under || Rower.Under.Cradle);
    bool cradled; // it lies in the boat's fork (Boat.Cradle), and goes where the boat goes

    /// F (a face button on a pad) lays the waiting rod down, the ledger's in any stick, the float's in a rest of one's own; the strike, reeling, F beside it or coming back to it takes it up again.
    void Laying(float dt, bool pressed)
    {
        if (!pouch) pouch = GetComponent<Pouch>();
        if (!rests) rests = GetComponent<Rests>();
        if (!splashed) offered = 0;
        if (rests) (rests.Free, rests.Rings) = (false, 0);
        if (splashed && Way == Tackle.Float && Rower.Under && !Rower.Under.Cradle && rests && rests.Carried > 0) Hint.Once("rest aboard", "배에는 받침을 꽂을 데가 없습니다. 뭍에 내려 던지거나, 불가의 작업대에서 뱃전 걸이를 만드세요");
        if (!laid && layBlend == 0 && own) rests.Used = own = null;
        if (!laid && CanLay)
        {
            bool aboard = Rower.Under, far = false, stands = aboard || rests && rests.Near(transform.position, LayWay(), out far), has = !aboard && rests && rests.Carried > 0, carried = has && Refused(LayWay()) == null, can = Sim.Ledger || stands || carried;
            bool looked = rests && rests.Looked;
            if (rests) (rests.Looked, rests.Free) = (false, stands); // looked at, the stick names both keys itself
            if ((can || far || has) && !looked && (Sim.Ledger || (offered += dt) < 10))
                Hint.Offer(aboard ? "F  뱃전 걸이에 낚싯대 걸치기" : stands ? "F  받침에 낚싯대 걸치기" : carried ? "F  받침 꽂고 낚싯대 걸치기" : can ? "F  낚싯대 내려놓기" : has ? refused : "받침 곁으로 가면 낚싯대를 걸칠 수 있습니다");
            if (can && Controls.Pressed(Key.F) && !(pouch && pouch.Open)) Lay(); // with the cloth open F throws a handful (Pouch)
        }
        else if (laid)
        {
            float from = Flat(transform.position - layButt).magnitude;
            wander = Mathf.Max(wander, from);
            if (from < 1.5f && !Elsewhere) Hint.Offer("왼쪽 버튼  들어 채기        F  그냥 들기");
            // Read as well as heard, and from which side, already while it only mouths the bait, for the take itself lasts a second or two: once a bite, over whatever the hands are at (Camper offers its own words after this).
            // And once more when the mouthing turns into the take: the first words stood there still and spoke of a ring to come (Logs/walk/484).
            int rings = Sim.Fish == FishState.Taking ? 2 : Sim.Fish == FishState.Nibbling ? 1 : 0;
            if (rings > rang && (Far || Elsewhere || from > 1.5f)) Hint.Say(Crafts.Bells(Quarters[Mathf.RoundToInt(Vector3.SignedAngle(Flat(transform.forward), Flat(layButt - transform.position), Vector3.up) / 90) & 3], TryGetComponent<Camper>(out var camper) ? camper.Down : null, Sim.Fish == FishState.Taking, !Far));
            rang = rings == 0 ? 0 : Mathf.Max(rang, rings);
            if (rests) rests.Rings = Belled ? rings : 0;
            if (rings > 0 && Belled && Far) Gear.Used(Gear.Thing.Bell);
            // Taken up by the strike (left button), F or winding in, on a pad the same; coming back near it sprang it into the hand by itself, so not that.
            if (pressed || Reel || cradled != (bool)Rower.Under || from < 1.5f && !Elsewhere && Controls.Pressed(Key.F) || Way != Tackle.Float || Sim.LineBroken || !rod.gameObject.activeSelf) laid = false;
            if (cradled != (bool)Rower.Under) { layBlend = 0; lastTip = tip = PoseRod(swing); NewRig(); } // taken along into the boat, its line wound in: with the hands on the oars it would stand still, a fish at the bait with it
        }
        if (cradled && layBlend == 0 && !laid) cradled = false;
        if (cradled && Rower.Under) InCradle();
        layBlend = Mathf.MoveTowards(layBlend, laid ? 1 : 0, dt / (laid ? 1.4f : Laid ? 0.3f : 0.6f)); // up: 0.15 s for the hand to reach it, 0.3 s to lift it
    }

    float across; // degrees the rod is turned in the fork, towards its float
    /// The blank in the fork at the bow, the butt down on the boards between the thwarts, wherever the boat goes.
    void InCradle()
    {
        var hull = Rower.Under.transform;
        var way = Quaternion.Euler(-24, 22 + across, 0) * Vector3.forward;
        var fork = hull.InverseTransformPoint(Rower.Under.Cradle.position) + Vector3.up * 0.008f;
        (layFork, layButt) = (hull.TransformPoint(fork), hull.TransformPoint(fork - way * Rests.Behind));
        layTurn = Quaternion.LookRotation(layFork - layButt, hull.up);
    }

    void Cradled()
    {
        var to = Rower.Under.transform.InverseTransformPoint(Sim.FloatPosition) - new Vector3(0.33f, 0, 1.5f);
        across = thrown ? Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - 22, -14, 14) : 0;
        (own, laid, cradled, wander) = (null, true, true, 0);
        InCradle();
        Gear.Used(Gear.Thing.Cradle);
        Did?.Invoke(TackleSound.Change, tip);
    }

    /// Before the oars are taken the float rod goes into the boat's fork, if there is one; true once the hands are free of it.
    public bool ToCradle()
    {
        if (Way != Tackle.Float || !Rower.Under || !Rower.Under.Cradle || Sim.Stuck || Sim.LineBroken) return true;
        if (!rod.gameObject.activeSelf) { if (!thrown && !laid) { Cradled(); layBlend = 1; } return true; } // put there while one climbed in
        if (!laid) { if (Changing || Kneeling) return true; Cradled(); }
        return Laid;
    }
    public bool LiesInBoat => cradled && laid;
    /// As the save had it: there already, not laid down before one's eyes.
    public void LieInBoat() { ToCradle(); if (cradled) layBlend = 1; }
    /// The oars are in, and nothing is out: it is taken up again.
    public void FromCradle() { if (cradled && !thrown) laid = false; }

    int rang; // 1: said that it mouths the bait, 2: that it has it
    static readonly string[] Quarters = { "앞", "오른쪽", "뒤", "왼쪽" };

    string refused;
    Vector3 triedAt = Vector3.one * 1e6f, triedWay;
    /// Why no stick can be pushed into the bank here, null when one can.
    string Refused(Vector3 way)
    {
        if ((transform.position - triedAt).sqrMagnitude < 0.01f && Vector3.Dot(way, triedWay) > 0.999f) return refused;
        (triedAt, triedWay) = (transform.position, way);
        var (butt, fork) = Places(way);
        float low = GroundAt(butt), at = GroundAt(fork);
        if (low < Sim.FloatPosition.y - 0.03f) return refused = "여기는 물속이라 낚싯대를 걸칠 수 없습니다. 물가로 한 걸음 물러서세요";
        if (Mathf.Abs(low - at) > 0.5f) return refused = "여기는 가팔라 받침을 꽂을 수 없습니다. 더 평평한 물가에서 걸치세요";
        var data = ground.terrainData;
        var uv = fork - ground.transform.position;
        int res = data.alphamapResolution;
        var paint = data.GetAlphamaps(Mathf.Clamp((int)(uv.x / data.size.x * res), 0, res - 1), Mathf.Clamp((int)(uv.z / data.size.z * res), 0, res - 1), 1, 1); // layers: grass, forest, rock, pebble, snow, cliff
        bool rock = paint[0, 0, 2] + paint[0, 0, 5] > 0.6f || Physics.Raycast(new Vector3(fork.x, at + 1.2f, fork.z), Vector3.down, out var hit, 1.15f, ~0, QueryTriggerInteraction.Ignore) && hit.transform != transform;
        return refused = rock ? "여기는 바위라 받침이 들어가지 않습니다. 흙이나 자갈이 있는 물가에서 걸치세요" : null;
    }

    /// Where the hand's place on the rod and the fork come, on the ground: the butt on the bank a step before the angler, where the hand that sets it down is seen, the rest at the water's edge. Over a steep bank all of it stays beside the feet.
    (Vector3 butt, Vector3 fork) Places(Vector3 way)
    {
        var feet = transform.position + Quaternion.Euler(0, 115, 0) * way * 0.35f;
        float ahead = GroundAt(feet) - GroundAt(feet + way * 1.55f) > 0.9f ? -0.35f : 0.65f;
        return (feet + way * ahead, feet + way * (ahead + 0.9f));
    }

    /// Laid a little across, to the right hand side and pointing out: from where the angler stands it is seen along its length, not end on.
    Vector3 LayWay()
    {
        var way = Flat(Sim.FloatPosition - transform.position);
        return Quaternion.Euler(0, -25, 0) * (way.sqrMagnitude > 0.01f ? way.normalized : Flat(transform.forward).normalized);
    }

    void Lay()
    {
        if (Rower.Under)
        {
            Cradled();
            Hint.Once("laid aboard", "뱃전 걸이에 낚싯대를 걸쳐 두었다. 두 손이 비었습니다. 방울이 톡톡 울리다가 찌가 쑥 잠기며 세게 울리면 왼쪽 버튼으로 챕니다");
            return;
        }
        var way = LayWay();
        (layButt, layFork) = Places(way);
        layButt.y = GroundAt(layButt) + 0.15f; // the hand's place on it: reel and butt lie on the stones
        layFork.y = Mathf.Max(GroundAt(layFork), layButt.y - 0.1f) + 0.45f; // a short rest, knee high
        own = rests ? rests.Near(transform.position, way, out _) : null;
        if (own)
        {
            layFork = own.position + Vector3.up * 0.008f;
        }
        else if (rests && rests.Carried > 0 && Refused(way) == null)
        {
            layFork.y = Mathf.Min(layFork.y, GroundAt(layFork) + Rests.Tall);
            own = rests.Plant(layFork + Vector3.down * 0.008f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        }
        if (own)
        {
            // As a real one lies: its butt's end on the ground, the blank in the crotch, the reel hanging under it just clear of the stones.
            rests.Used = own;
            float behind = Made ? -rod.InverseTransformPoint(Made.tail.position).z : 0.3f;
            var end = layFork - way * (Rests.Behind + behind);
            layButt = layFork - way * Rests.Behind;
            layButt.y = Mathf.Max(Mathf.Lerp(GroundAt(end) + 0.015f, layFork.y, behind / (Rests.Behind + behind)), GroundAt(layButt) + 0.1f);
        }
        layTurn = Quaternion.LookRotation(layFork - layButt, Vector3.up);
        (laid, wander) = (true, 0);
        if (!Sim.Ledger) Hint.Once("laid float", "받침에 낚싯대를 걸쳐 두었다. 두 손이 비었습니다. 방울이 톡톡 울리면 낚싯대로 돌아오고, 찌가 쑥 잠기며 세게 울리면 왼쪽 버튼으로 챕니다");
        else Hint.Once("laid", "낚싯대를 걸쳐 두어 두 손이 비었다. 곁에서 기다리다가, 낚싯대 끝의 방울이 세게 울리면 왼쪽 버튼으로 챕니다");
        Did?.Invoke(TackleSound.Change, tip);
    }
    /// How much sooner a ledgered bait is found: by night the bottom feeders go round the bed, by day less comes along it.
    float Ledgering => Day.Hour is > 20 or < 5 ? 1.6f : 0.8f;
    /// On the hook of the float; None when it is bare, which fishes as it always did.
    public Food Bait { get; private set; } = None;
    public const Food None = (Food)(-1);
    public bool Thrown => thrown;
    /// The float hangs at the tip of the rod and the hook can be taken in the hand.
    public bool HookAtHand => Way == Tackle.Float && !thrown && !Changing && over == 0 && Sim.Fish == FishState.None && !Kneeling;
    /// A fish is on the hook or has the bait in its mouth: with the rod put away for something else the fight would stand still.
    public bool Fighting => Sim?.Fish is FishState.Taking or FishState.Hooked || chase?.State == ChaseState.Taken;
    /// Fighting, or the fish is still in the hands, neither kept nor let go: nothing else is taken up meanwhile. Not when the rod lies on its rest out of reach; beside it a fish at its bait comes first, or a look at the kettle would take the strike.
    public bool Engaged => Fighting && !Far || Holding || Kneeling;
    /// The rod can be put away for another.
    public bool Idle => isActiveAndEnabled && !Elsewhere && !Changing && !Kneeling && over == 0 && Sim.Fish == FishState.None;

    Transform onHook;
    Threaded threaded;
    GameObject[] shapes;

    /// Puts bait on the hook, or with None takes away what is left of it.
    public void PutOn(Food bait)
    {
        Bait = bait;
        threaded?.Clear();
        threaded = null;
        onHook = null;
        if (bait == None || !Baiting.Is(bait)) { Bait = None; return; }
        shapes ??= GetComponent<Pouch>().shapes;
        onHook = Instantiate(shapes[(int)bait]).transform;
        threaded = new Threaded(onHook, Baiting.Stiff(bait));
        const float size = 0.012f; // of the rig's hook, which hangs by its eye
        var line = new Vector3[BaitLine.Points];
        if (Baiting.Stiff(bait)) BaitLine.Skewer(line, size, threaded.Long, BaitLine.Seat(size));
        else BaitLine.OnHook(line, size, threaded.Long, BaitLine.Room(size, threaded.Long), Vector3.back, bait == Food.Worm ? 1 : 0.3f, 1);
        threaded.Lay(line);
        onHook.gameObject.SetActive(rod && rod.gameObject.activeSelf && Way == Tackle.Float); // a journey taken up baits it perhaps before there is a rod; Dress shows it then
    }

    /// Of a fish that is kept, a strip of the belly is cut for bait, while there is room for it.
    void Cut()
    {
        if (TryGetComponent<Pouch>(out var pouch) && !pouch.Full && pouch.Count(Food.Scrap) < 3) pouch.Put(Food.Scrap);
    }

    /// For sound: what happened, and where.
    public event System.Action<TackleSound, Vector3> Did;

    /// What the fish are offered; see Species.
    public Offer Offered => Way == Tackle.Fly ? Offer.Fly : Way == Tackle.Lure ? Offer.Lure : Bait switch { Food.Worm => Offer.Worm, Food.Caddis => Offer.Caddis, Food.Hopper => Offer.Hopper, Food.Scrap => Offer.SmallFish, _ => Offer.Plain };

    float RodLength => Made ? Made.length : Way == Tackle.Fly ? 2.75f : Way == Tackle.Lure ? 2.2f : 2.6f;
    /// The rod of Tools/make_rods.py for the way fished, or null where none was given (the tests): then the old tube is drawn.
    RodModel Made => models != null ? models[Way == Tackle.Float ? 0 : Way == Tackle.Lure ? 1 : 2] : null;
    RodModel[] models;
    /// The fly line is out and nothing hangs on it yet.
    bool Flying => Way == Tackle.Fly && Sim.Fish == FishState.None && over == 0 && !Kneeling;
    bool Following => chase != null || parting > 0;
    bool Changing => change < 1;
    /// How far the rod is put down while another lure is tied on.
    float Away => Changing && !trading ? (Fitting ? 0.12f : 1) * Mathf.Pow(Mathf.Sin(change * Mathf.PI), 0.7f) : 0;

    // --- one rod for another: the hand sets the old one down in its place and brings the new one up from there
    Transform into, outOf; // where they stand on the rest at the camp; null: the pack on the back
    System.Action swapped;
    /// How far up from its grip a rod that leans on the rest is taken, metres: as it is set down it slips so far through the hand.
    public const float Slip = 0.55f;
    bool trading; // one rod for another, not a lure
    public bool Exchanging => Changing && trading;
    public float Exchanged => change;
    /// Where the next rod stands, or null if it comes from the back.
    public Transform OutOf => outOf;
    Transform Place => change < 0.5f ? into : outOf;
    /// 1 while a rod is in its place, 0 in the hand before the angler.
    float Settled => Exchanging ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 0.1f, Mathf.Abs(change - 0.5f))) : 0;
    public float Slid => Place ? Slip * Settled : 0;

    void PutAway()
    {
        float t = Settled;
        if (Place is { } place && place) { rod.SetPositionAndRotation(Vector3.Lerp(rod.position, place.position, t), Quaternion.Slerp(rod.rotation, place.rotation, t)); return; }
        // Upright before the shoulder first, where it is seen in the hand, then down beside the hip into the pack.
        var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        float near = Mathf.Abs(change - 0.5f) * 2, a = Mathf.SmoothStep(0, 1, (1 - near) / 0.5f), b = Mathf.SmoothStep(0, 1, (0.5f - near) / 0.42f);
        rod.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(rod.position, eye.position + level * new Vector3(0.2f, -0.24f, 0.42f), a), eye.position + level * new Vector3(0.34f, -0.72f, 0.05f), b),
            Quaternion.Slerp(rod.rotation, level * Quaternion.Euler(-82, 0, 0), a));
    }

    /// The body goes down with a rod that is set on its rest or to a fish drawn ashore, and comes up again. Not while something else has the eyes.
    void Stooping(float dt)
    {
        var to = Vector3.zero;
        if (laid && layBlend < 0.55f) to = new Vector3(0, -0.72f, 0.12f) * Mathf.SmoothStep(0, 1, layBlend / 0.4f);
        else if (Picking > 0) to = new Vector3(0, -0.3f, 0.05f); // a quick dip for it: at a strike no more
        else if (Exchanging && Place is { } place && place)
        {
            // As far as the arm needs to be there: the eye half a metre above and behind the hand.
            var hand = place.position + place.forward * Slip;
            to = Vector3.ClampMagnitude(transform.InverseTransformPoint(hand + Flat(transform.position - hand).normalized * 0.4f + Vector3.up * 0.55f) - Vector3.up * Camper.Standing, 0.95f) * Settled;
        }
        // To a fish at the feet the head goes down with the shoulders (Bowed): left up there, it saw both sleeves end in the water like stumps.
        else if (ashore && Sim.Fish == FishState.Landed && lift < Taken + 0.1f)
            to = new Vector3(0, -0.88f, 0.1f) * (Settings.HeadMovement * Mathf.SmoothStep(0, 1, lift / Taken));
        bool leant = Leaning(Mathf.Min(dt, 0.033f));
        if (to == Vector3.zero && bent == Vector3.zero && !leant) return;
        if (ashore && to == Vector3.zero && Sim.Fish == FishState.Landed) // up again after the fish, not before it: the arm stretched down to it and the end of the shoulder came into view
        {
            bent = Vector3.SmoothDamp(bent, to, ref rising, 0.28f, 1.4f, dt);
            if (bent.sqrMagnitude < 1e-6f) bent = rising = Vector3.zero;
        }
        else bent = to == Vector3.zero ? Vector3.MoveTowards(bent, to, dt * 1.3f) : Vector3.MoveTowards(bent, to, dt * 2.5f);
        if (!Elsewhere && !Kneeling && !Rower.Under) eye.localPosition = Vector3.up * Camper.Standing + bent + leans;
    }
    Vector3 bent, rising, leans, leanSpeed;
    float nodded;

    /// The body's weight behind the arm: back with the rod, forward with the throw, back again at a strike, and over within the second. Never to the side, and none with the
    /// head's movement turned off in the settings. The nod waits for the lure to be gone: it must not turn the throw. Whether the eye has to be put.
    bool Leaning(float dt)
    {
        bool throws = Way != Tackle.Fly && load <= 0 && (throwIn > 0 || thrown) && Followed < 0.5f;
        var want = Elsewhere || Kneeling || Rower.Under ? Vector3.zero
            : load > 0 && Way != Tackle.Fly ? new Vector3(0, 0.008f, -0.013f) * Mathf.SmoothStep(0, 1, load / 0.4f)
            : throws ? new Vector3(0, -0.012f, 0.027f)
            : clock - struckAt < 0.35f ? new Vector3(0, 0.003f, -0.017f) : Vector3.zero;
        want *= Settings.HeadMovement;
        bool was = leans != Vector3.zero;
        leanSpeed += ((want - leans) * 144 - leanSpeed * 24) * dt;
        leans += leanSpeed * dt;
        if (want == Vector3.zero && leans.sqrMagnitude < 1e-8f) leans = leanSpeed = Vector3.zero;
        float nod = Mathf.Lerp(nodded, throws && throwIn <= 0 ? 0.5f * Settings.HeadMovement : 0, 1 - Mathf.Exp(-9 * dt));
        if (walker) walker.Pitch += nod - nodded;
        nodded = nod;
        return was || leans != Vector3.zero;
    }

    // --- another lure, fly or float on the end of the line, as the left hand sees to it. Only seen: the rig itself changes when it always did.
    const float FitSwap = 0.55f, FitDone = 1.05f;
    float fitting = -1, fitted; // seconds into it; how far the end of the line is in the fingers, 0 to 1
    /// The fingers have the end of the line, and where.
    public bool Fitting => fitting >= 0;
    /// They come up with the new one, from below the view.
    public bool FitUp => fitting >= FitSwap;
    public Vector3 FitAt => eye.TransformPoint(Vector3.Lerp(new(-0.05f, -0.11f, 0.4f), new(-0.2f, -0.5f, 0.28f), fitting < FitSwap ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.22f, FitSwap, fitting)) : Mathf.SmoothStep(1, 0, Mathf.InverseLerp(FitSwap, 0.85f, fitting))));

    void Fit(float dt)
    {
        if (fitting >= 0 && ((fitting += dt * Gear.Loose) > FitDone || thrown || Kneeling || load > 0 || Sim.Fish != FishState.None || Flying && cast.Casting)) fitting = -1;
        var at = FitAt;
        fitted = Mathf.MoveTowards(fitted, Fitting ? 1 : 0, dt / (Fitting ? 0.22f : thrown || load > 0 ? 0.08f : 0.4f));
        line.widthMultiplier = 1 - 0.6f * fitted; // it was made wide enough for afar
        if (fitted == 0) return;
        float t = Mathf.SmoothStep(0, 1, fitted);
        if (!Fitting) at = fitLast; else fitLast = at;
        var up = (tip - at).normalized;
        var end = Way == Tackle.Fly ? fly : Way == Tackle.Lure ? lure : Sim.Ledger ? sinker : bobber;
        // Held by its eye, or a float by the stem.
        var held = at - (Way == Tackle.Lure ? up * 0.027f : Way == Tackle.Float && !Sim.Ledger ? Vector3.up * 0.075f : Vector3.zero);
        var moved = (held - end.position) * t;
        end.SetPositionAndRotation(end.position + moved, Quaternion.Slerp(end.rotation, Way == Tackle.Float ? Quaternion.identity : Quaternion.LookRotation(up), t));
        int n = line.positionCount - (Way == Tackle.Float ? 2 : 1); // the last one of the float's line is the hook
        for (int i = 1; i < line.positionCount; i++)
        {
            float u = Mathf.Min(1, i / (float)n);
            line.SetPosition(i, i > n ? line.GetPosition(i) + moved : Vector3.Lerp(line.GetPosition(i), Vector3.Lerp(tip, at, u) + Vector3.down * (0.5f * u * (1 - u)), t));
        }
        if (Way != Tackle.Float) return;
        if (rigHook) rigHook.position += moved;
        if (onHook) onHook.position += moved;
    }
    Vector3 fitLast;

    /// The left hand on the fly line, and how far its fingers are opened.
    /// It hangs low by the hip and comes up only to strip and to haul.
    // The pull begins right behind the rod hand's forefinger, where the line runs over it (hands): fixed in the eye's space the left hand began
    // at the very bottom edge of the view, and the line could end in the air. Not while the rod hand is up in the cast: the left hand stays
    // low by the waist to haul, where it went up with the forefinger and filled the view.
    // It pulls back towards the angler, down and a little to the left, as in the film PRDEdGVEF9s (reference-rods.md): right down to the hip it was out of the view after a tenth of a second.
    public Vector3 LineHand => eye.TransformPoint(Vector3.Lerp(new(-0.12f, -0.38f, 0.34f), Vector3.Lerp(new(-0.075f, -0.26f, 0.47f), eye.InverseTransformPoint(Forefinger()) + new Vector3(-0.035f, 0.004f, -0.02f), atFinger) + new Vector3(-0.11f, 0.01f, -0.07f) * Drawn + new Vector3(-0.03f, -0.17f, -0.08f) * Haul, Mathf.SmoothStep(0, 1, atLine)));
    float atLine, atFinger; // atFinger only while it strips: in a cast it would go along with the rod hand and lie over it
    /// The haul as it is seen, 0 to 1: with each stroke the line hand pulls down towards the hip and drifts back up to the rod as the loop goes out. Only the hand: the line's own speed is FlyLine's.
    float Haul => hauled is > 0 and < 0.8f ? (hauled < 0.16f ? Mathf.SmoothStep(0, 1, hauled / 0.16f) : Mathf.SmoothStep(1, 0, (hauled - 0.16f) / 0.64f)) : 0;
    float hauled = -1;
    public float LineOpen => strip > 0.5f ? Mathf.Sin((strip - 0.5f) * 2 * Mathf.PI) : 0;
    public float Drawn => Mathf.SmoothStep(0, 1, strip < 0.5f ? strip * 2 : 2 - strip * 2);
    const float Lift = 0.5f; // seconds the rod comes up from the water before the back stroke
    float lifting; bool raising, takingSlack, tookSlack, landed, drifted; // the last two: this cast has come down on water, and it has been said that it drifted out
    /// How many pulls the left hand has made since the line was last cast: the loops that hang from it (Hands).
    public int Strips { get; private set; }
    /// 0 to 1: the rod coming up from the water before a back cast.
    public float Lifting => Mathf.SmoothStep(0, 1, Mathf.Clamp01(lifting / Lift));
    /// Degrees the lift has raised the rod: up to 25 over the lift, given back over the back stroke that starts from there, which carries it on.
    float LiftAngle => lifting <= 0 ? 0 : lifting < Lift || !cast.Back ? 25 * Lifting : 25 * (1 - Mathf.SmoothStep(0, 1, cast.Since / 0.35f));
    const float Pull = 0.5f, PullSeconds = 0.85f, QuickPull = 0.42f; // metres of line and seconds for one pull of the hand and its way back; quick, with nothing on
    float stripping; // seconds the hand has been stripping without a break

    FlyLine cast;
    public FlyLine FlyCast => cast;
    Chase chase;
    Species comer;
    Tackle next;
    bool nextWooden;
    readonly List<int> behind = new();
    float brushed;
    MeshRenderer blankLook;
    Renderer[] spinning;
    Transform flyReel, flySpool, flyKnob, fly, lure, spoon, minnowLure;
    LineRenderer loose, looseOn; // the second from where the line turns round the left hand's finger to the reel
    Material flyLine, flyLineStill, flyLineWound, flyBlank, lureBlank;
    /// The fly line's look: left out of the temporal upscaling while it flies (or the blending with earlier frames wiped out a loop crossing many
    /// times its own width in a frame), in it while it lies or a fish is on. Left out, it was drawn at two thirds of the resolution with no edge
    /// smoothing at all, and a line of two pixels fell into dashes, pale and green by turns, from the grip to the fish (03-rods-flytakefull).
    Material FlyLineLook => Flying && cast != null && cast.Casting ? flyLine : flyLineStill;
    Matrix4x4 lastEye;
    Vector3 lastLure, lastStood;
    Quaternion lureTurn = Quaternion.identity;
    float change = 1, strip, pullOf, patience, drag, parting, moving, wobble;
    bool lies, tugged, fronted;
    /// The fly line lies out straight ahead in the air (the lighter tug in front).
    public bool Ahead { get; private set; }
    float thin; // seconds the fly has lain in water of the brook too thin for any fish since it was thrown; 9 once it was said, or it has met better water
    CharacterController self;

    void MakeTackle()
    {
        Save.Part("tied flies", () => Tied, list => { Tied.Clear(); if (list != null) Tied.AddRange(list); }); // before the fly on the line, which may be one of them
        KeepNotes();
        Save.Part("fly", () => Pattern, p => Tie(p));
        Save.Part("nymph", () => Nymph, on => { Nymph = on; if (on) LookNymph(); });
        Save.Part("other lures", () => others, n => { others = n; PaintLures(); });
        Save.Part("carved lures", Carving.Kept, Carving.Restore); // before the one on the line
        Save.Part("carved on the line", () => Carved, i => Wear(Carving.There(i) ? i : -1));
        Save.Part("ledger", () => Ledger, on => { Ledger = on; if (Sim != null && Way == Tackle.Float && Sim.Ledger != on) NewRig(); });
        Save.Part("pressure", () => Pressure.All, list => { Pressure.All.Clear(); if (list != null) Pressure.All.AddRange(list); }, list => list?.FindAll(t => !Land.Gone(t.at)).ConvertAll(t => { t.at = Land.At(t.at, out _); return t; }));
        Save.Part("retrieves", () => Retrieve.Learnt, list => { Retrieve.Learnt.Clear(); if (list != null) Retrieve.Learnt.AddRange(list); });
        self = GetComponent<CharacterController>();
        cast = new FlyLine(eye.position + Vector3.up);
        lastEye = eye.localToWorldMatrix;
        Material Paint(Material from, Color colour, float smooth, float metal = 0)
        {
            var m = new Material(from);
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            return m;
        }
        // The yellow that such lines are dyed in to be seen against forest, water and sky; ShowFly lets it shine by day.
        flyLine = Paint(rodSkin, lineYellow, 0.2f);
        flyLine.SetFloat("_EmissiveExposureWeight", 0);
        // Its edges fade over the outer quarter of its width on either side: drawn hard, two pixels wide and bright, it showed steps all along both
        // sides (leader-0900b). Drawn half again as wide (Angler.Widen, LayInner, the loose line) for it, so that it reads as wide as before.
        var edge = new Texture2D(1, 16, TextureFormat.RGBA32, false, true) { name = "Fly line edge", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int i = 0; i < 16; i++) edge.SetPixel(0, i, new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(i + 0.5f, 15.5f - i) / 4)));
        edge.Apply(false, true);
        flyLineWound = new Material(flyLine) { name = "Fly line, wound" }; // on the reel: a mesh, whose own UVs the edge would stripe
        flyLine.SetTexture("_BaseColorMap", edge);
        flyLineStill = new Material(flyLine) { name = "Fly line, still" };
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(flyLineStill);
        // In the air it crosses many times its own width in a frame, and the blending with earlier frames would wipe it out.
        // HDRP leaves only things out of that which it draws as transparent; the rod's material is one already (MirrorBuilder.AfterWater).
        flyLine.SetFloat("_ExcludeFromTUAndAA", 1);
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(flyLine);
        flyBlank = Paint(rodSkin, new Color(0.2f, 0.1f, 0.03f), 0.8f);
        lureBlank = Paint(rodSkin, new Color(0.12f, 0.025f, 0.02f), 0.75f);
        var steel = Paint(rodSkin, new Color(0.55f, 0.55f, 0.56f), 0.8f, 1);
        var brass = Paint(rodSkin, new Color(0.8f, 0.56f, 0.24f), 0.86f, 1);

        spinning = rod.GetComponentsInChildren<Renderer>().Where(r => r != blankLook && !r.sharedMaterials.Any(m => m.name.Contains("cork"))).ToArray();
        flyReel = new GameObject("Fly reel").transform;
        flyReel.SetParent(rod, false);
        flyReel.SetLocalPositionAndRotation(new Vector3(0, -0.052f, 0.02f), Quaternion.Euler(0, 180, 90)); // the handle on the left, for the left hand
        flySpool = new GameObject("Fly spool").transform;
        flySpool.SetParent(flyReel, false);
        flyKnob = new GameObject("Fly knob").transform;
        flyKnob.SetParent(flySpool, false);
        flyKnob.localPosition = new Vector3(0.026f, -0.025f, 0);
        fly = new GameObject("Fly").transform;
        // A dry fly: a brown body, a hackle that stands on the water, and a white wing that shows it to the angler.
        var feather = flyFeather = Paint(flySkin ? flySkin : whiteSkin, new Color(0.33f, 0.2f, 0.1f), 0.2f);
        lure = new GameObject("Lure").transform;
        (spoon, minnowLure) = (new GameObject("Spoon").transform, new GameObject("Minnow").transform);
        foreach (var one in new[] { spoon, minnowLure }) one.SetParent(lure, false);
        if (tackle)
        {
            var looks = new Dictionary<string, Material>
            {
                ["steel"] = steel, ["lure"] = lureSkin ? lureSkin : brass, ["lip"] = lipSkin ? lipSkin : rodSkin,
                ["feather"] = feather, ["rib"] = Paint(whiteSkin, new Color(0.1f, 0.08f, 0.05f), 0.35f), ["wing"] = wingLook = Paint(flySkin ? flySkin : whiteSkin, new Color(0.97f, 0.97f, 0.95f), 0.25f),
                ["frame"] = Paint(rodSkin, new Color(0.17f, 0.17f, 0.18f), 0.6f, 0.8f), ["line"] = flyLineWound, ["grip"] = Paint(whiteSkin, new Color(0.32f, 0.2f, 0.11f), 0.5f),
            };
            wingLook.SetFloat("_EmissiveExposureWeight", 0);
            looks["hair"] = Paint(flySkin ? flySkin : whiteSkin, new Color(0.92f, 0.88f, 0.8f), 0.3f);
            foreach (var m in new[] { feather, looks["hair"] }) m.SetFloat("_TransmissionMask", 0); // only a wing is thin enough for light to pass: with it the hair went green and the body orange
            looks["varnish"] = Paint(whiteSkin, new Color(0.015f, 0.013f, 0.012f), 0.85f);
            looks["plate"] = Paint(whiteSkin, new Color(0.15f, 0.08f, 0.035f), 0.55f);
            looks["amber"] = Paint(whiteSkin, new Color(0.34f, 0.22f, 0.1f), 0.45f);
            Piece("flyreel", flyReel, looks);
            Piece("flyspool", flySpool, looks);
            looks["hazel"] = Paint(whiteSkin, new Color(0.3f, 0.23f, 0.15f), 0.3f);
            looks["hazel_cut"] = Paint(whiteSkin, new Color(0.72f, 0.62f, 0.44f), 0.25f);
            looks["glow"] = tipGlow; // bright by night, as the float's tip
            rest = Piece("rest", new GameObject("Rod rest").transform, looks).parent;
            bead = Piece("bead", new GameObject("Tip bead").transform, looks).parent;
            rest.gameObject.SetActive(false);
            bead.gameObject.SetActive(false);
            looks["insert"] = Paint(rodSkin, new Color(0.07f, 0.07f, 0.08f), 0.92f, 0.3f);
            looks["snake"] = Paint(rodSkin, new Color(0.14f, 0.14f, 0.15f), 0.82f, 1);
            looks["wood"] = Paint(whiteSkin, new Color(0.24f, 0.13f, 0.06f), 0.75f);
            corks = rod.GetComponentsInChildren<Renderer>().Where(r => r != blankLook && r.sharedMaterials.Any(m => m.name.Contains("cork"))).ToArray();
            looks["cork"] = corks.SelectMany(r => r.sharedMaterials).First(m => m.name.Contains("cork")); // the same cork as the spinning grip
            flyGrip = Piece("flygrip", rod, looks);
            var hooked = new GameObject("Hook on the float rig").transform;
            rigHook = Piece("baithook", hooked, looks).parent;
            rigHook.gameObject.SetActive(false);
            // Black thread on the spinning rods, olive on the fly rod, as each is whipped.
            spinGuides = Guides("Guides", looks, Paint(rodSkin, SpinThread, 0.75f), SpinRings);
            flyGuides = Guides("Fly guides", looks, Paint(rodSkin, FlyThread, 0.7f), FlyRings);
            looks["bead"] = Paint(rodSkin, new Color(0.85f, 0.62f, 0.25f), 0.85f, 1); // the nymph's gold bead
            // What swims is drawn opaque: through the water HDRP shows only what was drawn before the transparents, and on rodSkin's material the
            // spoon's blade, the hooks and the bead were gone under the surface, only the red bead left (Logs/tackle-edit/02-rods-lureseen).
            foreach (var k in new[] { "steel", "bead" }) looks[k] = Paint(whiteSkin, looks[k].GetColor("_BaseColor"), Mathf.Min(0.72f, looks[k].GetFloat("_Smoothness")), looks[k].GetFloat("_Metallic")); // a little dulled, as a used spoon is: the sun's highlight spreads into the flash a fish sees
            // Fly hooks are bronzed: in the bright steel of the lures' they took the blue of the sky like painted plastic.
            var dressed = new Dictionary<string, Material>(looks) { ["steel"] = Paint(whiteSkin, new Color(0.17f, 0.12f, 0.075f), 0.55f, 1) };
            flyLooks = new[] { Piece("fly" + Light, fly, dressed), Piece("fly_small" + Light, fly, dressed), Piece("fly_large" + Light, fly, dressed), Piece("fly_moth" + Light, fly, dressed), Piece("fly_caddis" + Light, fly, dressed), Piece("larva" + Light, fly, dressed), Piece("nymph", fly, dressed) };
            for (int i = 1; i < flyLooks.Length; i++) flyLooks[i].gameObject.SetActive(false);
            // A post of bright yarn stands up out of the dry flies, as on a parachute pattern: what an angler ties in to see his fly at all. Without
            // it the fly at 6 m was two pale strokes of 6 pixels that the words told the player to watch (notebook's first five minutes, 2026-12-25).
            postLook = Paint(whiteSkin, PostColour, 0.3f);
            postLook.SetFloat("_EmissiveExposureWeight", 0);
            posts = new Transform[Sunk];
            for (int i = 0; i < Sunk; i++)
            {
                if (i == LookOf(new Dressing(Hatches.Moth, 1), false) || i == LookOf(new Dressing(Hatches.Caddis, 1), false)) continue; // these have none: their own wings are seen
                var post = Shape(PrimitiveType.Cylinder, postLook, flyLooks[i], new Vector3(0, 0.0039f, -0.0022f), new Vector3(0.0028f, 0.0033f, 0.0028f), 0);
                post.GetComponent<MeshFilter>().sharedMesh = tuft ??= Tuft(54, 0.25f, 0.02f); // a tuft, not a column: grown far out, a cylinder was a small brick at 9 m
                post.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                posts[i] = post.transform;
            }
            // Each its own copy of the paint, which flashes in the sun (Glint) in its own colours: the spoon's metal white and gold, the minnow's flank paler, less than the spoon.
            Material[] Own(string name, Transform parent)
            {
                var body = Piece(name, parent, looks).GetComponent<MeshRenderer>();
                var copy = new Material(looks["lure"]);
                copy.SetFloat("_EmissiveExposureWeight", 0);
                copy.SetFloat("_AlbedoAffectEmissive", 1);
                body.sharedMaterials = body.sharedMaterials.Select(m => m == looks["lure"] ? copy : m).ToArray();
                return new[] { copy };
            }
            (glints, flanks) = (Own("spoon", spoon), Own("minnow", minnowLure));
            PaintLures(); // a journey taken up may have set them before
            // White hair tied round the tail hook, as on many a real lure: the fish strike at it, and through brown water it is what the angler sees.
            // Without it the brass in the guide's circle could not be told from the stones (notebook's reader, 2026-12-28).
            hairLook = Paint(whiteSkin, HairColour, 0.25f);
            hairLook.SetFloat("_EmissiveExposureWeight", 0);
            var hairBack = Paint(whiteSkin, new Color(0.02f, 0.025f, 0.02f), 0.25f);
            MakeCarved();
            hairs = new[] { spoon, minnowLure, carved }.Where(l => l).Select(l =>
            {
                var hair = Shape(PrimitiveType.Cylinder, hairLook, l, Vector3.zero, Vector3.one, -90); // its tips to the tail
                hair.GetComponent<MeshFilter>().sharedMesh = hairTuft ??= Tuft(24, 0.45f, 0.07f);
                hair.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Dark over white, as many are tied: over pale gravel the dark back shows, over dark water the white (at 6 m the white alone was one pebble more).
                var back = Shape(PrimitiveType.Cylinder, hairBack, hair, new Vector3(0, 0.05f, 0.3f), new Vector3(1, 1, 0.6f), 0);
                back.GetComponent<MeshFilter>().sharedMesh = hairTuft;
                back.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return hair;
            }).ToArray();
            Hair(1, 1);
            looks["cord"] = netCord = cordSkin ? Paint(cordSkin, NetCordDry, 0.15f) : Paint(whiteSkin, NetCordDry, 0.15f); // green-grey nylon, dark when wet
            looks["netrim"] = netRim = Paint(whiteSkin, new Color(0.62f, 0.63f, 0.62f), 0.55f, 0.9f); // bare aluminium; the rod's own skin is drawn after the water (MirrorBuilder), and what of the hoop is under it was gone
            net = Piece("net", new GameObject("Landing net").transform, looks).parent;
            netBag = Piece("netbag", net, looks);
            net.gameObject.SetActive(false);
        }
        else
        {
            Transform Disc(Material m, float x, float wide, float thick) => Shape(PrimitiveType.Cylinder, m, flyReel, new Vector3(0, x, 0), new Vector3(wide, thick, wide), 0);
            Disc(steel, 0.013f, 0.076f, 0.0016f); Disc(steel, -0.013f, 0.076f, 0.0016f); Disc(flyLineWound, 0, 0.062f, 0.012f); Disc(rodSkin, 0, 0.02f, 0.018f);
            Shape(PrimitiveType.Cube, steel, rod, new Vector3(0, -0.013f, 0.02f), new Vector3(0.008f, 0.012f, 0.05f), 0).SetParent(flyReel, true);
            Shape(PrimitiveType.Cylinder, rodSkin, flySpool, new Vector3(0.026f, -0.022f, 0), new Vector3(0.009f, 0.008f, 0.009f), 0);
            Part("Hook", Tube.Hook(0.011f), steel, fly);
            Part("Body", Tube.Along(new[] { new Vector3(0, 0, -0.011f), new Vector3(0, 0.0002f, -0.008f), new Vector3(0, 0.0004f, -0.004f), Vector3.zero }, t => 0.0011f + 0.0008f * t, 8), feather, fly);
            for (int i = 0; i < 14; i++)
            {
                var spoke = Quaternion.Euler(0, 0, i * 360 / 14f) * Vector3.up;
                Part("Hackle", Tube.Along(new[] { new Vector3(0, 0, -0.002f), spoke * 0.007f + Vector3.back * (0.001f + 0.002f * (i % 2)) }, t => 0.00028f * (1.2f - t), 4), feather, fly);
            }
            foreach (int side in new[] { -1, 1 })
                Part("Wing", Tube.Along(new[] { new Vector3(0, 0.001f, -0.002f), new Vector3(side * 0.0022f, 0.006f, -0.003f), new Vector3(side * 0.0038f, 0.0115f, -0.004f) }, t => 0.0018f * Mathf.Sin(0.5f + t * 2.4f), 6, 0.4f), whiteSkin, fly);
            Minnow(minnowLure, colour => Paint(whiteSkin, colour, 0.55f), steel);
            Part("Blade", Tube.Spoon(0.055f), brass, spoon);
            Shape(PrimitiveType.Sphere, redSkin, spoon, new Vector3(0, 0.0006f, 0.013f), new Vector3(0.009f, 0.0016f, 0.009f), 0);
            for (int i = 0; i < 3; i++) Part("Hook", Tube.Hook(0.013f), steel, spoon).SetLocalPositionAndRotation(new Vector3(0, 0, -0.03f), Quaternion.Euler(0, 0, i * 120));
        }

        indicator = new GameObject("Indicator").transform;
        var yarn = new Material(whiteSkin);
        yarn.SetColor("_BaseColor", new Color(1, 0.45f, 0.05f));
        yarn.SetColor("_EmissiveColor", new Color(1, 0.45f, 0.05f) * 0.25f);
        yarn.SetFloat("_EmissiveExposureWeight", 0);
        if (tackle) Piece("indicator", indicator, new() { ["yarn"] = yarn, ["rubber"] = Paint(whiteSkin, new Color(0.05f, 0.05f, 0.05f), 0.5f) });
        else Shape(PrimitiveType.Sphere, yarn, indicator, new Vector3(0, 0.006f, 0), new Vector3(0.022f, 0.016f, 0.022f), 0);
        indicator.gameObject.SetActive(false);
        Bounce.On(indicator);
        loose = new GameObject("Loose line").AddComponent<LineRenderer>();
        loose.sharedMaterial = flyLineStill;
        loose.shadowCastingMode = ShadowCastingMode.Off;
        loose.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        loose.widthMultiplier = 0.0013f; // a 5-weight line is round and 1 to 1.5 mm thick: at 2 mm a flat ribbon near by
        looseOn = Instantiate(loose, loose.transform);
        Bounce.On(fly); Bounce.On(lure); Bounce.On(flyReel);
        if (rods != null && rods.Length == 3 && rods.All(r => r))
        {
            models = rods.Select(r => { var m = Instantiate(r, rod); m.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); m.gameObject.SetActive(false); return m; }).ToArray();
            foreach (var m in models) Bounce.On(m); // lit as the hand that holds them
            Gear.Changed += ShowGear;
            ShowGear();
        }
        if (Nymph) LookNymph(); else Tie(Pattern); // a journey taken up tied it above, before there was a fly to look at
        Dress();
    }

    Transform flyGrip, rigHook, spinGuides, flyGuides;
    Renderer[] corks;
    (Transform look, float t, float size, Transform[] wraps)[] guides;
    /// Each guide: the piece, its share of the rod's length, its size against the model's 10 mm ring. The camp's rods have the same (TackleBuilder).
    public static readonly (string piece, float t, float size)[] SpinRings = { ("guide", 0.22f, 1.6f), ("guide", 0.33f, 1.1f), ("guide", 0.44f, 0.8f), ("guide", 0.54f, 0.62f), ("guide", 0.63f, 0.52f), ("guide", 0.71f, 0.46f), ("guide", 0.79f, 0.42f), ("guide", 0.86f, 0.4f), ("guide", 0.93f, 0.38f), ("tiptop", 1, 1) },
        FlyRings = { ("guide", 0.2f, 1.2f), ("guide", 0.27f, 0.9f), ("snake", 0.36f, 0.75f), ("snake", 0.45f, 0.68f), ("snake", 0.53f, 0.62f), ("snake", 0.61f, 0.57f), ("snake", 0.68f, 0.53f), ("snake", 0.75f, 0.5f), ("snake", 0.82f, 0.47f), ("snake", 0.88f, 0.45f), ("snake", 0.94f, 0.43f), ("tiptop", 1, 1) };
    public static readonly Color SpinThread = new(0.03f, 0.03f, 0.035f), FlyThread = new(0.16f, 0.17f, 0.07f);
    public static float Thick(float t) => Mathf.Lerp(0.0075f, 0.0012f, Mathf.Sqrt(t)); // the blank's radius from butt to tip

    /// The guides of one rod, each at a share of its length and a size against the 10 mm ring of the model; BuildRod puts them on the blank.
    Transform Guides(string name, Dictionary<string, Material> looks, Material thread, params (string piece, float t, float size)[] list)
    {
        var parent = new GameObject(name).transform;
        parent.SetParent(rod, false);
        var whipped = new Dictionary<string, Material> { ["wrap"] = thread };
        guides = (guides ?? new (Transform, float, float, Transform[])[0]).Concat(list.Select(g =>
        {
            var look = Piece(g.piece, parent, looks);
            look.localScale = Vector3.one * g.size;
            var wraps = g.piece == "tiptop" ? new Transform[0] : new[] { Piece("wrap", parent, whipped), Piece("wrap", parent, whipped) };
            foreach (var r in look.GetComponentsInChildren<Renderer>().Concat(wraps.Select(w => w.GetComponent<Renderer>()))) r.shadowCastingMode = ShadowCastingMode.Off; // a few millimetres
            return (look, g.t, g.size, wraps);
        })).ToArray();
        return parent;
    }

    /// Shows the rod that is in the hand and hides the others.
    void Dress()
    {
        if (!fly || !loose || !lure || !flyReel || !rod || !spoon || !minnowLure || !bobber || !blankLook || !line || !sinker || !eye || models != null && models.Any(m => !m)) return; // also while the game closes, its parts going in any order
        bool inHand = rod.gameObject.activeSelf;
        foreach (var r in spinning) r.enabled = Way != Tackle.Fly;
        flyReel.gameObject.SetActive(Way == Tackle.Fly);
        if (flyGrip && spinGuides && flyGuides && rigHook)
        {
            // The fly rod has its own butt; the spinning rods share theirs and their guides.
            flyGrip.gameObject.SetActive(Way == Tackle.Fly);
            foreach (var r in corks) r.enabled = Way != Tackle.Fly;
            spinGuides.gameObject.SetActive(Way != Tackle.Fly);
            flyGuides.gameObject.SetActive(Way == Tackle.Fly);
            rigHook.gameObject.SetActive(inHand && Way == Tackle.Float);
        }
        blankLook.sharedMaterial = Way == Tackle.Fly ? flyBlank : Way == Tackle.Lure ? lureBlank : rodSkin;
        if (models != null)
        {
            // The rods of make_rods.py: only the one fished, and none of the old tube, grips, reels and guides.
            for (int i = 0; i < models.Length; i++) models[i].gameObject.SetActive(models[i] == Made);
            blankLook.enabled = false;
            foreach (var r in spinning.Concat(corks ?? new Renderer[0])) r.enabled = false;
            foreach (var t in new[] { flyReel, flyGrip, spinGuides, flyGuides }) if (t) t.gameObject.SetActive(false);
            beam = null; // its length and guides are the new rod's
        }
        line.sharedMaterial = Way == Tackle.Fly ? flyLineStill : lineSkin;
        fly.gameObject.SetActive(inHand && Way == Tackle.Fly);
        loose.gameObject.SetActive(inHand && Way == Tackle.Fly);
        lure.gameObject.SetActive(inHand && Way == Tackle.Lure && !Bare);
        spoon.gameObject.SetActive(!Minnowy);
        minnowLure.gameObject.SetActive(Minnowy && !(Carved >= 0 && carved));
        LookCarved();
        if (Way != Tackle.Float) { bobber.gameObject.SetActive(false); sinker.gameObject.SetActive(false); if (rest) { rest.gameObject.SetActive(false); bead.gameObject.SetActive(false); } }
        if (onHook) onHook.gameObject.SetActive(inHand && Way == Tackle.Float);
        if (rest && !inHand) { rest.gameObject.SetActive(false); bead.gameObject.SetActive(false); }
        if (!inHand && chase != null) Lose();
        if (inHand && Way == Tackle.Fly && Sim != null && Sim.Fish == FishState.None) cast.Reset(PoseRod(0), eye.forward);
    }

    /// With every new rig: nothing follows, nothing is stuck, and the line hangs from the tip.
    void Settle()
    {
        (chase, parting, lies, strip) = (null, 0, false, 0);
        (chafe, warned) = (0, false);
        patience = Way == Tackle.Fly ? Random.Range(4f, 11f) : Random.Range(5f, 14f);
        lastLure = tip;
        cast?.Reset(tip);
    }

    /// Takes up another rod with a short movement. False while there is a fish or line in the water.
    /// `into` and `outOf` are the places of the two on the rest, null for the back; `swapped` is called when the one is down and the other in the hand.
    public bool Change(Tackle to, Transform into = null, Transform outOf = null, System.Action swapped = null)
    {
        Ready();
        if (Changing || Kneeling || over != 0 || Sim.Fish != FishState.None || Way == to) return false;
        if (thrown || Fighting) { Hint.Say("먼저 오른쪽 버튼으로 줄을 감아 들이세요"); return false; } // a fly is never `thrown`, and a fish may have it in its mouth
        if (chase != null) Lose();
        (next, nextWooden, change, trading) = (to, Plain, 0, true);
        (this.into, this.outOf, this.swapped) = (into, outOf, swapped);
        Did?.Invoke(TackleSound.Change, rod.position);
        return true;
    }

    /// Set up even if it has never been on (see Start).
    void Ready() { if (!started) Start(); }

    /// Ties on the other lure, with the same short movement.
    public bool Tie(bool wooden)
    {
        Ready();
        if (Way != Tackle.Lure || Plain == wooden && Carved < 0 && !Bare || Changing || Kneeling || over != 0 || Sim.Fish != FishState.None || thrown) return false;
        (next, nextWooden, tying, trading, change, fitting) = (Way, wooden, true, false, 0, 0);
        Did?.Invoke(TackleSound.Change, rod.position);
        return true;
    }

    /// The lure on the line, or the one that was, to be held in the hand.
    public Transform LureCopy(Transform parent)
    {
        var copy = Instantiate(Carved >= 0 && carved ? carved : Minnowy ? minnowLure : spoon, parent, false);
        copy.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        copy.gameObject.SetActive(true);
        return copy;
    }
    /// The ring at its nose that the line goes through (Tools/make_tackle.py).
    public Vector3 LureRing => Minnowy ? new(0, 0.0005f, 0.0376f) : new(0, 0.0002f, 0.0303f);

    /// Carved from a hand's breadth of wood: a dark back, a pale belly, an eye, and the lip that makes it dive.
    static void Minnow(Transform root, System.Func<Color, Material> paint, Material steel)
    {
        Vector3 At(float t) => new(0, 0, 0.034f - t * 0.068f);
        var path = Enumerable.Range(0, 41).Select(i => At(i / 40f)).ToArray();
        Part("Belly", Tube.Along(path, Tube.Carved, 16, 1.35f), paint(new Color(0.8f, 0.74f, 0.58f)), root);
        Part("Back", Tube.Along(path.Select((p, i) => p + Vector3.up * (Tube.Carved(i / 40f) * 0.42f)).ToArray(), t => Tube.Carved(t) * 0.96f, 16, 1.12f), paint(new Color(0.1f, 0.16f, 0.1f)), root);
        Part("Stripe", Tube.Along(path.Skip(6).Take(29).Select(p => p + Vector3.down * 0.001f).ToArray(), t => Tube.Carved(0.15f + t * 0.7f) + 0.00015f, 16, 0.42f), paint(new Color(0.55f, 0.16f, 0.07f)), root);
        foreach (int side in new[] { -1, 1 })
            Part("Eye", Tube.Along(Enumerable.Range(0, 5).Select(i => new Vector3(side * (0.003f + i * 0.0006f), 0.002f, 0.0265f)).ToArray(), t => 0.0017f * Mathf.Sin(0.5f + t * 2.2f), 8), paint(new Color(0.02f, 0.02f, 0.02f)), root);
        Shape(PrimitiveType.Cube, steel, root, new Vector3(0, -0.008f, 0.036f), new Vector3(0.011f, 0.0008f, 0.014f), 38);
        foreach (float z in new[] { 0.006f, -0.034f })
            for (int i = 0; i < 3; i++) Part("Hook", Tube.Hook(0.01f), steel, root).SetLocalPositionAndRotation(new Vector3(0, z > 0 ? -0.0075f : 0, z), Quaternion.Euler(z > 0 ? -50 : 0, 0, i * 120));
    }

    /// The left button while something is out. True when the rod strikes or twitches.
    bool TapStrikes => Way == Tackle.Lure && Hold && chase != null && chase.Tapped(clock - tappedAt);
    float tappedAt = -9; // clock of the last twitch of the lure

    bool Struck()
    {
        if (Sim.Fish != FishState.None) return true;
        if (Way == Tackle.Lure)
        {
            if (Bare) { Hint.Say("줄 끝에 루어가 없다. " + (Spares > 0 ? "휠을 굴려 주머니의 새 루어를 다세요" : "야영지의 낚싯대 받침에 걸린 루어를 보고 E로 새로 다세요")); return false; }
            if (Sim.Stuck) Shake();
            if (chase?.State == ChaseState.Taken) Strike();
            else if (jigging) Sim.Jerk(1.8f, 0.3f); // lifted some 55 cm, to flutter down again
            else if (splashed) { Sim.Dart(1.8f, 0.12f); darted = 0.35f; } // a twitch: the lure darts aside and on, and flashes
            return true;
        }
        if (chase == null) return false;
        if (chase.State == ChaseState.Coming) { Lose(); return false; } // it was still far off and only misses the fly
        Strike();
        if (Sim.Fish != FishState.None) load = -1; // this press was the strike, not a back cast; struck at nothing and held on, the line goes back with it (FlyTick)
        return true;
    }

    void Strike()
    {
        bool rose = chase.State == ChaseState.Taken;
        var at = chase.At;
        if (chase.Strike())
        {
            chase = null;
            Sim.Bottom = waterAt - GroundAt(at);
            thrown = splashed = deep = true; // before it is hooked: the place is noted then
            Sim.Hook(at, kg, might, comer.nature);
            TeachLie(at);
            if (oldOne) oldOne.Hooked();
            if (Way == Tackle.Lure && !jigging && style != Style.None)
            {
                Retrieve.Took(comer.name, style, Wooden, Carved >= 0);
                Hint.Once("retrieve", $"{Retrieve.Names[(int)style]}에 물었다. 좋아하는 감는 법은 물고기마다 달라 수첩에 적어 둡니다   N  수첩");
            }
            return;
        }
        string fly = Nymph ? "님프를" : "파리를", sign = Nymph ? "털뭉치가 멈칫할" : "물이 튀며 파리가 사라질";
        Say(rose ? "너무 빨랐다. 입을 다물기 전에 챘다. 파리를 삼키면 '하나' 하고 왼쪽 버튼으로 챕니다" : $"너무 일렀다. 물고기는 {fly} 보기만 했다. {sign} 때까지 기다렸다가 챕니다");
        if (life && !Nymph) life.Get<Rings>().Drop(new Vector3(cast.Fly.x, waterAt, cast.Fly.z), 0.6f, 0.25f); // where the fly was torn away
        Lose();
    }
    float might;

    void Lose()
    {
        chase = null;
        parting = 1.3f;
        patience = Random.Range(6f, 15f);
    }

    /// The fly or the lure while a fish can see it at work, else null.
    public Vector3? Worked => chase != null || Sim.Fish != FishState.None || over != 0 || Changing || Kneeling ? null
        : Way == Tackle.Fly ? lies ? cast.Fly : null : Way == Tackle.Lure && splashed && !Sim.Stuck && moving > 0.15f ? Sim.FloatPosition : null;
    /// How fast the fly is pulled across the water by its line, m/s.
    public float Dragging => drag;
    /// The fly line where it lies on the water, without the leader, which is too fine to frighten; false for a piece in the air.
    public bool LineAt(int i, out Vector3 at) { at = default; int k = i + FlyLine.LeaderPieces; if (Way != Tackle.Fly || !lies || k >= cast.Count) return false; at = cast.Points[k]; return at.y < cast.Water[k] + 0.05f; }
    public Chase Pursuit => chase;
    /// For the guide: the fly line with the fly rod in the hand; the float or the lure has come down on water; a line of any rod is out.
    public FlyLine Loop => Way == Tackle.Fly ? cast : null;
    public bool InWater => splashed;
    /// Out of the water and all but wound in: a press strikes until the last of it is in, and throws nothing.
    public bool Almost => thrown && Sim.LineLength < 2 && (Way == Tackle.Lure || Sim.FloatPosition.y > waterAt + 0.15f);
    public bool LineOut => Way == Tackle.Fly ? lies : thrown && Sim is { LineLength: > 3 }; // thrown: a quick turn of the body swings line off the reel

    /// A fish in sight goes after the fly or the lure. Returns the body it wears from now on, or null when it cannot.
    public Fish Pursue(Species who, float weight, float strength, Vector3 from, bool bold)
    {
        if (Worked is not { } bait || only != null && only != who.name) return null;
        Be(who, weight);
        (comer, might, oldOne) = (who, strength, null);
        Begin(from, bait, bold);
        return fish;
    }

    /// It is seen to again by whoever sent it.
    public void Yield()
    {
        parting = 0;
        if (Sim.Fish == FishState.None) fish.gameObject.SetActive(false);
    }

    /// Somebody has seen the fly or the lure.
    void Come(Vector3 bait)
    {
        // The one that holds there in plain sight is the one it is about.
        if (life && life.Get<Holding>().Watched(bait)) { patience = 3; return; }
        if (OldTrout.Taking(bait, Way) is { } old)
        {
            comer = Species.Of(old.kind);
            Be(comer, old.kg);
            might = comer.might + comer.pull * old.kg;
            oldOne = old;
        }
        else
        {
            (comer, oldOne) = (Choose(waterAt - GroundAt(bait), out might), null);
            foreach (var o in OldTrout.All) o.Tried(bait); // at its lie but not at its hour: a clue for the notebook
        }
        patience = 4;
        if (comer == null) return;
        if (Way == Tackle.Fly && Nymph) // deep and close along the drift, not round it from the open water as for a dry fly
        {
            if (Approach.Nymph(bait, waterAt, cast.Flow[0], GroundAt, () => Random.value) is { } near) Begin(near, bait, false);
            return;
        }
        for (int i = 0; i < 16; i++)
        {
            var from = bait + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * (Way == Tackle.Fly ? Random.Range(1.2f, 2.4f) : jigging ? 1.5f : 5);
            float ground = GroundAt(from);
            if (ground > waterAt - 0.3f) continue;
            from.y = Mathf.Max(ground + 0.12f, Mathf.Min(bait.y, waterAt) - 1.2f);
            Begin(from, bait, false);
            return;
        }
    }

    bool followed; // the fish after the lure came up behind it
    void Begin(Vector3 from, Vector3 bait, bool bold)
    {
        followed = false;
        wrongFly = Way == Tackle.Fly && !Nymph && !Hatches.Matches(Dressed, Hatching); // a nymph is fished below what hatches
        soft = comer != null && Random.value < SoftTakes.Chance(comer.shy, comer.nature.hugs, Save.Clock(), Kinds(), Way == Tackle.Fly ? drag : moving);
        // The wary kinds look a fly over and often leave it; in a hatch all of them leave one unlike what is on the water.
        chase = new Chase(from, bait, Way == Tackle.Fly, Random.Range(1, int.MaxValue), bold, (comer != null ? 0.35f * comer.shy : 0) + (wrongFly ? 0.8f : 0), jigging && Way == Tackle.Lure);
        chase.Bumped += () => { bendSpeed += (Sim.Line[1] - Sim.Line[0]).normalized * 2.2f; Did?.Invoke(TackleSound.Bump, lure.position); };
        chase.Took += Took;
        fish.Weigh(kg);
        (lift, parting) = (0, 0);
    }

    bool soft; // this take is a soft one (SoftTakes), decided when the fish came
    /// A soft take is on: the fish has the fly or lure without a jolt.
    public bool SoftTake => soft && chase?.State == ChaseState.Taken;
    /// A hard take is on, not yet struck: the fish has turned on the lure and pulls.
    bool TakenHard => !soft && chase?.State == ChaseState.Taken;
    float tookAt; // the clock when the last hard take came
    Vector3 takeWay; // where the fish pulls after it took: off along the line, aside and down

    /// A soft take: no ring, no jolt. The tip twitches along the line, a light knock through the hands, and the fly or lure just stops.
    void TookSoftly()
    {
        var at = Way == Tackle.Fly ? cast.Fly : lure.position;
        bendSpeed += (Sim.Line[1] - Sim.Line[0]).normalized * (Way == Tackle.Fly ? 1.2f : 1.8f);
        Did?.Invoke(TackleSound.Bump, at);
        if (life && Way == Tackle.Fly) life.Get<Rings>().Drop(new Vector3(at.x, waterAt, at.z), 0.35f, 0.15f); // on running water too: Rings carries it down the current
        // The first one says what it looks like, the rest only that it came: the window is the same as any take's.
        if (!TapStrikes) Teach("soft", "약한 입질! 물고기가 살짝 물었다. 기다리지 말고 바로 왼쪽 버튼으로 챕니다", "약한 입질! 바로 왼쪽 버튼으로 챕니다");
    }

    void Took()
    {
        if (soft) { TookSoftly(); return; }
        if (Way == Tackle.Lure)
        {
            tookAt = clock;
            // It turns away with the lure, down and to one side: from the eye the tip goes down and over towards it. Pulled along the line, the
            // bend lay in the line of sight and 10 to 18 degrees of it were not seen (team-lead, 2026-12-25).
            var along = Sim.Line[1] - Sim.Line[0]; along.y = 0;
            along = along.sqrMagnitude > 1e-4f ? along.normalized : transform.forward;
            takeWay = (along * 0.5f + Vector3.Cross(Vector3.up, along) * (Random.value < 0.5f ? 0.6f : -0.6f) + Vector3.down * 0.65f).normalized;
            chase.Away = new Vector3(takeWay.x, 0, takeWay.z).normalized; // the fish goes where it pulls the rod
            bendSpeed += (Sim.Line[1] - Sim.Line[0]).normalized * 6;
            Did?.Invoke(TackleSound.Take, lure.position);
            if (jigging) Hint.Say("툭! 왼쪽 버튼으로 채세요"); // jigged, the take comes on the fall: a tick through the rod
            else if (!TapStrikes) Teach("lure-take", "덜컥! 왼쪽 버튼으로 채세요"); // the cue itself: the same words stand at the rod's tip and in the corner, the window is only 1.3 s
            return;
        }
        var at = cast.Fly;
        at.y = waterAt;
        if (Nymph) // taken deep: nothing breaks the surface, the indicator tells it
        {
            Did?.Invoke(TackleSound.Bump, at);
            Teach("nymph take", "털뭉치가 멈칫했다! 바로 왼쪽 버튼으로 챕니다");
            return;
        }
        Did?.Invoke(TackleSound.Rise, at);
        // The ring on a brook as on the lake: Rings hands it to the running water, which carries it down and lets it go within a metre or two.
        // Only the lake and the tarn had one, and a take on the brook was seen by nothing but five drops (notebook's first five minutes, 2026-12-25).
        if (life) life.Get<Rings>().Drop(at, Mathf.Lerp(0.7f, 1.6f, kg), 0.8f);
        if (life) life.Get<Rings>().Spray(at, 7, 0.35f); // a few thin drops: at full weight its foam lay there like a small white boat
        Teach("rise", "파리를 삼켰다! '하나' 하고 왼쪽 버튼으로 챕니다");
    }

    /// Everything about the other rods that goes on after the line has moved.
    /// The fly on the line: 0 to 2 the box's own (Hatches.Flies), from 3 on the ones tied at camp, in the order they were tied.
    public int Pattern { get; private set; }
    /// Flies tied at camp, as dressed (x the shade, y the size), saved.
    public readonly List<Vector2> Tied = new();
    /// How the fly on the line is dressed.
    public Dressing Dressed => Pattern < Hatches.Patterns.Length ? Hatches.Patterns[Pattern] : new Dressing(Tied[Pattern - 3].x, Tied[Pattern - 3].y);
    /// Its name, for hints and the notebook.
    public string FlyName => Nymph && !Larva ? "님프" : Pattern < Hatches.Flies.Length ? Hatches.Flies[Pattern] : TiedName(Pattern - 3);
    /// The nymph's look on the line, and the tuft of yarn above it.
    void LookNymph()
    {
        if (!flyFeather) return;
        flyFeather.SetColor("_BaseColor", Larva ? TiedTint(Pattern - 3) ?? Shade(Hatches.Larva) : new Color(0.3f, 0.25f, 0.13f)); // hare's ear
        fly.localScale = Vector3.one * (Larva ? Dressed.size : 1);
        if (flyLooks != null) for (int i = 0; i < flyLooks.Length; i++) flyLooks[i].gameObject.SetActive(i == (Larva ? Sunk : Sunk + 1));
    }
    Transform indicator;

    /// The box's fourth fly: a nymph under a tuft of yarn, fished deep in the stream by day. The other flies are kept as they were.
    public bool Nymph { get; private set; }
    /// The caddis larva tied at camp: one of the tied flies, but fished as the nymph is.
    bool Larva => Nymph && Pattern >= 3 && Dressed.shade == Hatches.Larva;
    /// The nymph's place on the wheel: after the box's three dry flies, before those tied at camp.
    int Slot => Nymph && !Larva ? 3 : Pattern < 3 ? Pattern : Pattern + 1;
    /// How much sooner a nymph is found: by day in the stream, where the fish keep low, more than a dry fly; elsewhere less.
    /// In the stream 0.8 of what it was before the fish could reach a nymph riding the bed (Chase.Beside), when nearly half as many again were taken of those that came (Newcomer, 2026-12-23).
    float Nymphing => InStream || Brook.InPool(cast.Fly) ? (Save.Clock() % 24 is > 8.5 and < 17 ? 1.35f : 0.88f) : 0.8f;
    /// The look of the fly on the line, for the tying at camp to copy.
    public Transform FlyLook => fly;
    Transform[] flyLooks; // the box's dry fly, the midge, the mayfly, the moth and the caddis tied at camp, then those that sink: the caddis larva and the box's nymph (Tools/make_tackle.py)
    const int Sunk = 5; // the first of these
    const string Light = "_far"; // a quarter of the barbs, for the rod and the water; in the hand the whole of it (FlyCopy)
    /// Which of the looks a dressing wears: the box's flies their own, a tied one by its size.
    static int LookOf(Dressing d, bool boxed) => boxed ? 0 : d.shade == Hatches.Larva ? Sunk : d.shade == Hatches.Moth ? 3 : d.shade == Hatches.Caddis ? 4 : d.size < 0.85f ? 1 : d.size > 1.15f ? 2 : 0;

    /// A fly as dressed, for the vice and the pouch: a copy of the one on the line with its own paint, its size and look.
    public Transform FlyCopy(Dressing d, Transform parent, Color? tint = null)
    {
        var copy = Instantiate(fly, parent, false);
        copy.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        copy.gameObject.SetActive(true);
        // One for each shade: the pouch lays its flies out anew every time it is opened.
        var colour = tint ?? Shade(d.shade);
        if (!feathers.TryGetValue(colour, out var paint))
        {
            feathers[colour] = paint = new Material(flyFeather);
            paint.SetColor("_BaseColor", colour);
        }
        // White enough to be found on the water, before the eyes the wing was a cut of paper: there a duller feather, whose fibres are seen. It lets little light through, or before the fire it was a flame itself.
        if (!wingNear && wingLook) { wingNear = new Material(wingLook); wingNear.SetColor("_EmissiveColor", Color.black); wingNear.SetFloat("_TransmissionMask", 0.08f); }
        // Held before the fire it is seen against the light, by the blue of the sky alone, and cream was green and white blue: after sunset it is dyed as the flames would, and a little of it shines, the paler the less.
        float dark = Mathf.InverseLerp(0.12f, 0, Day.ToSun(Day.Clock).y);
        var flames = Color.Lerp(Color.white, new Color(1, 0.82f, 0.7f), dark);
        if (wingNear) wingNear.SetColor("_BaseColor", new Color(0.84f, 0.83f, 0.81f) * Color.Lerp(flames, Color.white, 0.3f));
        if (tint != null)
        {
            paint.SetColor("_BaseColor", colour * flames);
            paint.SetFloat("_EmissiveExposureWeight", 0);
            paint.SetColor("_EmissiveColor", colour.linear * new Color(0.6f, 0.33f, 0.15f) * Mathf.Lerp(1, 0.33f, colour.linear.maxColorComponent) * dark);
        }
        foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => m == flyFeather ? paint : m == wingLook ? wingNear : m);
        if (flyLooks != null) for (int i = 0; i < flyLooks.Length; i++) 
            {
                var one = copy.GetChild(i);
                one.gameObject.SetActive(i == LookOf(d, false));
                foreach (Transform post in one) post.gameObject.SetActive(false); // the bright post is an aid for the eye on the water: in the hand it glowed beside the head
                if (one.gameObject.activeSelf && tackle.transform.Find(one.name.Split('(')[0].Replace(Light, "")) is { } whole) one.GetComponent<MeshFilter>().sharedMesh = whole.GetComponent<MeshFilter>().sharedMesh;
            }
        copy.localScale = Vector3.one * d.size;
        return copy;
    }
    Material wingNear;
    public Material FlyFeather => flyFeather;
    /// A new fly from the camp's vice: kept with the others and tied on.
    public void Keep(Dressing d) { Tied.Add(new Vector2(d.shade, d.size)); Tie(3 + Tied.Count - 1); }
    /// The feather's colour for a shade, the box's three exactly as before.
    public static Color Shade(float shade) => shade == Hatches.Larva ? new(0.4f, 0.37f, 0.29f) : shade == Hatches.Caddis ? new(0.25f, 0.16f, 0.09f) : shade == Hatches.Moth ? new(0.78f, 0.76f, 0.71f) : shade == Hatches.Hopper ? new(0.5f, 0.4f, 0.13f) : shade <= 0.35f ? Color.Lerp(new Color(0.06f, 0.06f, 0.07f), new Color(0.33f, 0.2f, 0.1f), shade / 0.35f) : Color.Lerp(new Color(0.33f, 0.2f, 0.1f), new Color(0.86f, 0.82f, 0.62f), (shade - 0.35f) / 0.65f);
    Material flyFeather;
    readonly System.Collections.Generic.Dictionary<Color, Material> feathers = new();
    Pouch pouch;
    bool wrongFly, jigging;
    /// The box's fly like what hatches now, by the name the wheel says.
    string Alike => Hatches.Flies[(int)Hatching];
    /// The lure worked up and down on the bottom under the boat.
    public bool Jigging => jigging;

    Insect Hatching => Hatches.Now(Save.Clock(), Weather.Now.Rain);

    /// Ties on one of the three flies: its body and hackle are coloured and sized like the insect it stands for.
    public void Tie(int pattern)
    {
        int all = Hatches.Flies.Length + Tied.Count;
        Pattern = (pattern % all + all) % all;
        Nymph = Pattern >= 3 && Dressed.shade == Hatches.Larva; // else a fly tied on takes the nymph's place
        if (!flyFeather) return;
        flyFeather.SetColor("_BaseColor", Pattern switch { 1 => new Color(0.06f, 0.06f, 0.07f), 2 => new Color(0.86f, 0.82f, 0.62f), 0 => new Color(0.33f, 0.2f, 0.1f), _ => TiedTint(Pattern - 3) ?? Shade(Dressed.shade) });
        fly.localScale = Vector3.one * (Pattern switch { 1 => 0.7f, 2 => 1.3f, 0 => 1, _ => Dressed.size });
        if (flyLooks != null) for (int i = 0; i < flyLooks.Length; i++) flyLooks[i].gameObject.SetActive(i == LookOf(Dressed, Pattern < 3));
    }

    /// With the float rod's hook at the hand, the wheel changes between the float and the lead on the bottom.
    float rigTurned = -1;
    void ChooseRig()
    {
        if (Way != Tackle.Float || !HookAtHand) return;
        if (!pouch) pouch = GetComponent<Pouch>();
        if (pouch && pouch.Open) return;
        // At the water, and once a fish has been caught by night on the float: before that the lantern is what matters, and this came first.
        if (idle > 1 && Day.Hour is (> 19.5f or < 5) && Catches.Count > 0 && Catches[^1].hours % 24 is > 19.5f or < 5)
            Hint.Once("ledger rig", "밤에는 휠로 찌 대신 봉돌(납 추)을 달아 바닥을 노릴 수 있습니다. 입질은 낚싯대 끝이 알려 줍니다");
        float wheel = Controls.Step;
        // Either way of the wheel (either shoulder on a pad) changes it, so that a newcomer told "the wheel" finds it at once; one long scroll
        // must not change it back and forth, so after a change the wheel must stand still for half a second (a Mac trackpad glides on for a second or two).
        if (wheel == 0) return;
        bool gliding = Time.time < rigTurned + 0.5f;
        rigTurned = Time.time;
        if (gliding) return;
        Ledger = !Ledger;
        (fitting, fitted) = (FitSwap, 1); // the hand comes up with it: flying down from the tip it was there before the hand
        NewRig();
        Did?.Invoke(TackleSound.Change, tip);
        Say(Ledger ? "봉돌을 달았다. 미끼가 바닥에 눕는다" : "찌를 달았다");
    }

    /// With the fly in the hand, the wheel goes through the box.
    void ChooseFly()
    {
        if (!pouch) pouch = GetComponent<Pouch>();
        if (Way != Tackle.Fly || !Idle || cast.Casting || (pouch && pouch.Open)) return;
        float wheel = Controls.Step;
        if (wheel == 0) return;
        if (cast.Out > FlyLine.Least + 0.8f) { Mend(); return; } // cast out, the same wheel mends the line, also while the fly rides on a stone or skips; hanging at the feet it still changes the fly
        int all = 4 + Tied.Count, to = ((Slot + (wheel > 0 ? 1 : -1)) % all + all) % all;
        (fitting, fitted) = (FitSwap, 1);
        if (to != 3) Tie(to < 3 ? to : to - 1);
        else { if (Larva) Pattern = 0; Nymph = true; LookNymph(); Hint.Once("nymph rig", "님프는 물벌레를 닮아 가라앉는 파리입니다. 물에 뜬 털뭉치가 멈칫하면 물고기가 문 것입니다"); }
        Did?.Invoke(TackleSound.Change, tip);
        Say(FlyName + "를 달았다");
    }

    /// The float, and the spool of the rod in the hand, for the work at the camp (Making).
    public Transform FloatLook => bobber;
    public Transform SpoolLook => Made ? Made.spool : flySpool;
    /// A float cut from a quill is slimmer and longer than the bought one.
    public static readonly Vector3 Quill = new(0.6f, 1.25f, 0.6f);
    static Vector3 FloatShape => Gear.Level(Gear.Thing.Float) > 0 ? Quill : Vector3.one;
    readonly Dictionary<Material, Material> polished = new();

    /// What was done to the gear is seen on it: the line greased to a dull amber, the reels bright with oil.
    void ShowGear()
    {
        if (!this) { Gear.Changed -= ShowGear; return; } // of a world left behind
        ShowMended();
        lineSkin.SetColor("_BaseColor", Color.Lerp(lineBare ??= lineSkin.GetColor("_BaseColor"), new Color(0.72f, 0.56f, 0.26f), 0.35f * Gear.Level(Gear.Thing.Line)));
        int oiled = Mathf.Min(3, Gear.Level(Gear.Thing.Reel)), greased = Gear.Level(Gear.Thing.Line);
        for (int i = 0; i < 2; i++) if (greased > 0 && !spooledLine[i] && models[i].spool.TryGetComponent<MeshFilter>(out var drawn)) { spooledLine[i] = Apart(drawn); polished[spooledLine[i]] = spooledLine[i]; }
        foreach (var r in models.SelectMany(m => m.GetComponentsInChildren<Renderer>(true)))
            r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m =>
            {
                if (!m || !m.name.StartsWith("reel_")) return m;
                if (!polished.ContainsValue(m)) { if (!polished.TryGetValue(m, out var own)) polished[m] = own = new Material(m); m = own; }
                bool line = System.Array.IndexOf(spooledLine, m) >= 0;
                m.SetFloat("_SmoothnessRemapMin", line ? 0.35f * greased : 0.12f * oiled);
                // Old grease and dust take the shine off the reel until it is wiped and oiled.
                if (!line) m.SetFloat("_SmoothnessRemapMax", 0.68f + 0.16f * oiled);
                m.SetColor("_BaseColor", line ? Color.Lerp(Color.white, new Color(0.8f, 0.52f, 0.2f), 0.5f * greased) : Color.Lerp(new Color(0.66f, 0.66f, 0.66f), Color.white, 0.5f * oiled));
                return m;
            });
    }
    Color? lineBare;
    readonly Material[] spooledLine = new Material[2]; // the line on the spools of the float and the spinning rod, once it is greased

    /// The line on a spool as a part of its own: what lies round the axle between the skirt and the lip (Tools/make_rods.py, `turns`).
    static Material Apart(MeshFilter spool)
    {
        var mesh = Instantiate(spool.sharedMesh);
        var at = mesh.vertices;
        bool On(int i) => at[i].z is > 0.0002f and < 0.0174f && new Vector2(at[i].x, at[i].y).magnitude is > 0.0145f and < 0.0216f;
        List<int> rest = new(), line = new();
        var all = mesh.GetTriangles(0);
        for (int i = 0; i < all.Length; i += 3) (On(all[i]) && On(all[i + 1]) && On(all[i + 2]) ? line : rest).AddRange(new[] { all[i], all[i + 1], all[i + 2] });
        mesh.subMeshCount = 2;
        mesh.SetTriangles(rest, 0);
        mesh.SetTriangles(line, 1);
        spool.sharedMesh = mesh;
        var r = spool.GetComponent<Renderer>();
        var skin = new Material(r.sharedMaterial);
        r.sharedMaterials = new[] { r.sharedMaterial, skin };
        return skin;
    }

    int others; // bit 0: the spoon on the line is the blackened one; bit 1: the minnow the silvered one
    bool Other => Carved >= 0 ? Carving.Rule(Carving.All[Carved]).other : (others & (Plain ? 2 : 1)) != 0;

    /// With the lure at the hand, the wheel changes between it, the same one in its other colours, once a catch has shown them (Openings), and those whittled by the fire.
    void ChooseLure()
    {
        if (Way != Tackle.Lure || !Idle || Bare || thrown) return;
        bool opened = Openings.Open(Plain ? Openings.Silver : Openings.Dark, Catches);
        if (!opened && !Carving.All.Exists(c => !c.Has(Carving.Cut.Lost))) return;
        if (!pouch) pouch = GetComponent<Pouch>();
        if (pouch && pouch.Open) return;
        if (idle > 1 && opened && Carved < 0) Hint.Once(Plain ? "silver lure" : "dark lure", Plain ? "휠로 은빛 잔고기 빛깔의 루어로 바꿔 달 수 있습니다" : "휠로 그을린 검은 스푼으로 바꿔 달 수 있습니다. 밤에 좋습니다");
        float wheel = Controls.Step;
        if (wheel == 0) return;
        bool gliding = Time.time < rigTurned + 0.5f; // as in ChooseRig
        rigTurned = Time.time;
        if (gliding) return;
        // The plain one, its other colour, then the carved ones in the order they were made.
        int bit = Plain ? 2 : 1, first = opened ? 2 : 1, all = first + Carving.All.Count, to = Carved >= 0 ? first + Carved : (others & bit) != 0 && opened ? 1 : 0;
        do to = (to + (wheel > 0 ? 1 : all - 1)) % all; while (to >= first && !Carving.There(to - first));
        if (to < first) others = to == 1 ? others | bit : others & ~bit;
        (fitting, fitted) = (FitSwap, 1);
        PaintLures();
        Wear(to - first);
        Did?.Invoke(TackleSound.Change, tip);
        Say(Carved >= 0 ? Carving.Name(Carving.All[Carved]) + "를 달았다" : (Wooden ? Other ? "은빛 나무 루어" : "나무 루어" : Other ? "검은 스푼" : "놋쇠 스푼") + (Wooden ? "를" : "을") + " 달았다");
    }

    /// Puts a carved lure on the line, or with -1 the bought one again.
    void Wear(int i)
    {
        Carved = Mathf.Max(-1, i);
        if (Sim != null && Way == Tackle.Lure) NewRig(); // it floats or sinks as it was made
        Dress();
    }

    /// A new one from the knife: into the box, and on the line unless that is out.
    public void Keep(Carving.Cut cut)
    {
        Carving.All.Add(cut);
        Spares--; // its hooks
        if (Way == Tackle.Lure && (thrown || over > 0 || Sim is { Fish: not FishState.None })) return; // not Idle: at the fire the rod is out of the hands
        Bare = false;
        Wear(Carving.All.Count - 1);
    }

    /// Soot over the brass; silver over the painted flanks, the dark back stays.
    void PaintLures()
    {
        foreach (var m in glints) m.SetColor("_BaseColor", (others & 1) != 0 ? new Color(0.09f, 0.09f, 0.095f) : Color.white);
        foreach (var m in flanks) m.SetColor("_BaseColor", (others & 2) != 0 ? new Color(1.1f, 1.25f, 1.9f) : Color.white);
    }

    float mended, rolling; // 1 to 0 while the mended line is seen on its way over
    readonly Vector3[] rolled = new Vector3[FlyLine.Room]; // from where the mend put each point back to where it was

    /// The rod tip rolls the line's belly over upstream (FlyLine.Mend), once in a moment; on still water there is nothing to mend against.
    void Mend()
    {
        if (Time.time - mended < 0.6f) return;
        var current = LineCurrent;
        mended = Time.time;
        if (current.magnitude < 0.15f) { Say("물이 거의 흐르지 않아 줄을 고칠 일이 없다"); return; }
        // A key pressed for nothing must say why, each refusal its own reason (FlyLine.MendRefused).
        if (!cast.Mend(-current, 1.5f))
        {
            Say(cast.MendRefused switch
            {
                1 => "줄이 물살과 나란히 놓여 고칠 휨이 없다. 물살을 가로질러 던지세요",
                3 => "줄에 여유가 없어 고칠 수 없다. 물살이 줄을 늦출 때 고치세요",
                _ => "물에 뜬 줄이 짧아 파리를 끌지도 않는다. 그대로 흘리세요", // measured: such lines dragged the fly 0.05 on average (MendProbe, 23 lines)
            });
            return;
        }
        rolling = 1;
        bendSpeed += Vector3.up * 0.4f; // a small lift of the tip: a sideways flick of the rod moved the tip and drew the fly after it
        Did?.Invoke(TackleSound.Mend, cast.Points[cast.Count / 2]);
    }

    /// The current under the line, on average.
    Vector3 LineCurrent
    {
        get
        {
            var current = Vector3.zero;
            for (int i = 0; i < cast.Count; i++) current += cast.Flow[i];
            current /= Mathf.Max(1, cast.Count);
            current.y = 0;
            return current;
        }
    }

    float reeled, starts, twitches;
    int lureCasts;
    bool bedded; // the spoon has reached the bed since this cast
    bool wasReeling;
    Style style, lastStyle;
    float styleHeld;

    /// Reads how the lure is being worked over the last few seconds (Retrieve) and tells the fish following it.
    void Work(float dt, bool pressed, Vector3 at)
    {
        float fade = Mathf.Exp(-dt / 3);
        reeled = Mathf.Lerp(Reel ? 1 : 0, reeled, fade);
        starts = Retrieve.Starts(starts, Reel && !wasReeling, dt);
        twitches *= fade;
        if (pressed && Sim.Fish == FishState.None) twitches++;
        wasReeling = Reel;
        style = Retrieve.Of(reeled, Mathf.RoundToInt(starts), Mathf.RoundToInt(twitches), at.y - Mathf.Max(GroundAt(at), Sim.Floor));
        // The first time each way of working it is kept up for a while, it is named: the four ways are learnt by doing them, not from a list.
        (styleHeld, lastStyle) = (style == lastStyle ? styleHeld + dt : 0, style);
        if (style != Style.None && splashed && !jigging && styleHeld > 1.5f && !Hint.Teaching && Hint.First("style " + (int)style)) Hint.Say("지금 이렇게 감고 있습니다: " + Retrieve.Names[(int)style]);
        if (chase != null && !jigging && comer != null) chase.Liking = Retrieve.Liking(comer.name, Cold, style) * Retrieve.LureLiking(comer.name, Wooden, Save.Clock(), Weather.Now.Cloud, Other);
        // The spoon reaching the bed after the count: the line goes slack, the tip springs back, a tick through the hands.
        if (!Wooden && splashed && !bedded && at.y <= Mathf.Max(Sim.Floor, under) + 0.03f)
        {
            bedded = true;
            bendSpeed -= (Sim.Line[1] - Sim.Line[0]).normalized * 1.5f;
            Did?.Invoke(TackleSound.Bump, at);
            if (waterAt - at.y > 1) Hint.Once("bottom", "툭, 루어가 바닥에 닿았다. 그때까지 센 수가 이곳의 깊이다. 걸리기 전에 오른쪽 버튼으로 감으세요");
        }
        if (!splashed) bedded = false;
    }

    bool Cold => Save.Clock() % 24 is < 8.5 or > 21 || (Kinds() & (Waters.Tarn | Waters.Fall)) != 0;

    void TackleTick(float dt, bool pressed)
    {
        ChooseFly();
        ChooseLure();
        float pace = (transform.position - lastStood).magnitude / dt;
        lastStood = transform.position;
        if (Sim.Fish != FishState.None || over != 0 || Kneeling) return;
        var bait = Way == Tackle.Fly ? cast.Fly : Sim.FloatPosition;
        if (Way == Tackle.Lure) Work(dt, pressed, bait);
        if (Way == Tackle.Fly) Drift(bait, dt); else Work(bait, dt);
        parting -= dt;
        if (chase == null) return;
        // The shy ones hear steps and see a shadow, as they do with the float.
        if (chase.State != ChaseState.Taken && comer.shy > 0 && (pace > 1.2f / comer.shy || comer.shy == 1 && last != pond && Shaded(bait)))
        {
            Lose();
            Say(pace > 1.2f / comer.shy ? "발소리에 놀라 달아났다" : "그림자가 물에 드리워 달아났다");
            Hint.Once("wary", "발소리와 그림자에 놀라 달아납니다. 천천히 다가가 가만히 서서 기다리세요");
            return; // or the reasons below would blame the fly or the way it was worked
        }
        bool had = chase.State == ChaseState.Taken;
        followed |= chase.State == ChaseState.Near && Way == Tackle.Lure && !jigging; // since it keeps up with a lure (Chase.Coming), one behind it is soon alongside
        chase.Tick(dt, bait, Way == Tackle.Fly ? drag * 0.6f : moving, GroundAt(chase.At), pressed);
        if (chase.State != ChaseState.Gone) return;
        if (had && soft) Teach("soft late", "늦었다. 약한 입질은 낚싯대 끝이 톡톡 떨릴 때 바로 왼쪽 버튼으로 채야 한다. 그대로 더 해 보세요", "늦었다. 낚싯대 끝이 톡톡 떨리면 바로 왼쪽 버튼으로 챕니다");
        else if (had) { if (Way == Tackle.Lure) Teach("late lure", "늦었다. 루어를 뱉어 버렸다. 감다가 덜컥하면 바로 왼쪽 버튼으로 챕니다", "늦었다. 덜컥하면 바로 왼쪽 버튼으로 챕니다"); else if (Nymph) Teach("late nymph", "늦었다. 님프를 뱉어 버렸다. 털뭉치가 멈칫하면 바로 왼쪽 버튼으로 챕니다", "늦었다. 털뭉치가 멈칫하면 바로 왼쪽 버튼으로 챕니다"); else Teach("late fly", "늦었다. 물고기가 파리를 뱉었다. 그대로 더 흘리다가, 물이 튀며 파리가 사라지면 '하나'만 하고 왼쪽 버튼으로 챕니다", "늦었다. 파리가 사라지면 '하나'만 하고 왼쪽 버튼으로 챕니다"); }
        // A fish that turned from a fly dragged across the water: the newcomer has to learn this, and nothing else shows it.
        else if (wrongFly) Teach("match", $"물 위의 날벌레와 다른 파리라 돌아섰다. 오른쪽 버튼으로 줄을 감아 들이고, 휠로 바꿔 {Alike}를 다세요", $"날벌레와 다른 파리라 돌아섰다. 줄을 감아 들이고 휠로 {Alike}를 다세요");
        // Looked over and left, the fly as it should be: a wary one, and another drift may bring it. On top it shows as a swirl under the fly.
        else if (Way == Tackle.Fly && chase.Refused)
        {
            if (!Nymph) Swirl(new Vector3(bait.x, waterAt, bait.z), 1.3f);
            string shy = Nymph ? "조심스러운 물고기가 님프를 보고 돌아섰다. 같은 물길로 몇 번 더 흘려 보세요" : "조심스러운 물고기가 파리를 보고 돌아섰다. 같은 물길로 몇 번 더 흘려 보세요";
            Teach("refused", shy, shy);
        }
        else if (Nymph && chase.Dragged) Teach("nymph drag", "님프가 줄에 끌려 물고기가 돌아섰다. 줄이 늘어질 때만 오른쪽 버튼을 짧게 눌러 당기세요", "님프가 끌려 물고기가 돌아섰다. 왼쪽 버튼으로 걷어 올려 다시 던지세요"); // no word of mending: measured, it eased the drag in no more than half the cases (MendOffer, 2026-12-22)
        // A fish that followed the lure in and turned: the way it was worked did not suit it, and that is what to change.
        else if (followed)
        {
            // Near the top it turns away with a swirl behind the lure.
            if (waterAt - bait.y < 1) Swirl(new Vector3(chase.At.x, waterAt, chase.At.z), 2.6f);
            string other = "따라오다 돌아섰다. " + style switch
            {
                Style.Twitch when InStream => "한두 걸음 옆에서, 다시 감으면서 톡톡 튕겨 보세요",
                _ when InStream => "이번에는 감으면서 왼쪽 버튼으로 톡톡 튕겨 보세요", // the brook's fish like nothing else (Retrieve.Liked), and so low over the bed all else counts as a slow roll
                Style.StopGo => "이번에는 감으면서 왼쪽 버튼으로 톡톡 튕겨 보세요",
                Style.Twitch or Style.SlowRoll => "이번에는 오른쪽 버튼을 꾹 누르고 고르게 감아 보세요",
                _ => "이번에는 오른쪽 버튼을 끊어 눌러, 감다가 멈추고 다시 감아 보세요",
            };
            Teach("follow", other, other);
        }
        else if (Way == Tackle.Fly && chase.Dragged) Teach("drag", "파리가 줄에 끌려 물고기가 돌아섰다. 줄이 늘어질 때만 오른쪽 버튼을 짧게 눌러 당기세요", "파리가 끌려 물고기가 돌아섰다. 왼쪽 버튼으로 걷어 올려 다시 던지세요");
        Lose();
    }

    void Swap(float dt)
    {
        if (!Changing) return;
        float before = change;
        change = Mathf.Min(1, change + dt / (!trading ? 1.1f / Gear.Loose : (Place ? 1.7f : 1.5f) / Gear.Handy));
        if (change >= 1) Gear.Used(trading ? Gear.Thing.Grip : Gear.Thing.Loops);
        if (before < 0.5f && change >= 0.5f) { TakeUp(next); if (trading) { swapped?.Invoke(); lastEye = eye.localToWorldMatrix; PoseRod(swing); Beam().Reset(rod.position, rod.rotation); lastTip = tip = BuildRod(); NewRig(); } }
        else if (change > 0.5f) NewRig(); // or what hangs at the tip would be flung about as the rod comes up
    }

    /// Without the movement, for a save that is read.
    public void TakeUp(Tackle to, bool quiet = false, bool wooden = false, bool bare = false)
    {
        Bare = quiet ? bare : Bare && !tying;
        if (tying) (Spares, Carved) = (Pocket, -1); // tied on at the camp's rest, where there are more
        tying = false;
        (Way, Plain, change) = (to, quiet ? wooden : nextWooden, quiet ? 1 : change);
        NewRig();
        Dress();
        if (quiet) return;
        // Said at once: queued behind the rest's own offer they were dropped unseen, and the fly cast is the least obvious thing in the game.
        if (Way == Tackle.Fly) Teach("fly", "물가에 서서 왼쪽 버튼을 누르면 줄이 뒤로 날아갑니다. 하나, 둘 세어 줄이 다 펴지면 놓아 앞으로 던집니다");
        else if (Way == Tackle.Lure) Teach("lure", float.IsNaN(Brook.Level(transform.position + transform.forward * 4)) ? "물가에 서서 왼쪽 버튼을 오래 눌렀다 놓으면 멀리 던집니다. 그다음은 오른쪽 버튼으로 감으며 낚습니다" : "왼쪽 버튼을 짧게 눌렀다 놓으면 웅덩이 안에 던집니다. 그다음은 오른쪽 버튼으로 감으며 낚습니다"); // at a brook "longer, further" threw it over the water
    }

    // --- the fly

    int flown;

    /// Where the fly comes down if the line, now behind, is thrown forward; and where it is flying to, until it lies. Within half a metre from 1 s of the back cast on (WalkCheck.FlyRing); it draws no cast shorter.
    Vector3? FlyLands()
    {
        if (cast is not { Casting: true }) return null;
        var ahead = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        var p = transform.position + ahead * (cast.Reaching + 0.85f);
        p.y = Mathf.Max(GroundAt(p), Level(p) is var level && level > GroundAt(p) ? level : float.NegativeInfinity);
        return p;
    }

    float FlyTick(float dt)
    {
        // After a fish, or getting up from the water, the rod is somewhere else: the line hangs from it anew instead of being dragged there in one frame.
        if (Time.frameCount - flown > 1) { lastEye = eye.localToWorldMatrix; cast.Reset(PoseRod(0), eye.forward); lifting = 0; }
        flown = Time.frameCount;
        bool back = Hold && load >= 0 && !Changing;
        // From the water the rod first comes up smoothly from its low rest, the line peeling off towards the angler; the stroke only when most
        // of it is off. Held at once into the stroke from the tip by the water, the line was torn off it in one jerk.
        // Let go while the rod still comes up, nothing is cast and the rod sinks again: said why, once. Held on, the cast from the water goes
        // further than it did without the lift (13.1 to 13.8 m against 12.6 to 13.0, TackleCheck.RodFlyCasts "pickup").
        // Struck at a fish that only looked, or a moment too soon: the rod sweeps up as for any strike and the fly jumps off the water. Held on,
        // that is the lift of the next cast, as an angler's strike at nothing goes over into one; let go, the rod sinks again.
        float struck = clock - struckAt;
        bool missed = struck < 0.3f, raises = back || missed;
        if (!raises && raising && lifting is > 0 and < Lift && struck > 1) Teach("lift", "줄이 물에서 떨어지는 동안 왼쪽 버튼을 누르고 있다가, 줄이 뒤로 다 펴지면 놓으세요", "줄이 물에서 다 떨어지기 전에 놓았다. 왼쪽 버튼을 더 오래 누르세요");
        raising = raises;
        if (!raises) lifting = cast.Casting ? 0 : Mathf.Max(0, Mathf.Min(lifting, Lift) - dt * 0.7f);
        else if (lifting > 0 || cast.Wet && !cast.Casting) lifting = Mathf.Min(lifting + dt * (missed ? 1.5f : 1), back ? 9 : Lift * 0.6f); // a tap: a short lift, or five metres of line came back over the angler's head
        if (lifting > 0 && lifting < Lift) back = false;
        if (back && !cast.Back)
        {
            // From the water a back cast lifts some 7.5 m (FlyLine.Lifted) and hauls the rest; with 13 to 15 m out the stage saw it lay the line behind.
            if (cast.Wet && cast.Length > 12) Teach("long lift", "줄이 너무 길게 나가 있어 다 들어 올리지 못한다. 오른쪽 버튼으로 조금 감아 들인 뒤 던지세요");
            Threw?.Invoke(0.35f); lies = landed = drifted = false; hauled = 0; Strips = 0;
        }
        if (!back && cast.Back) { Threw?.Invoke(0.3f + 0.5f * cast.Loaded); hauled = 0; } // why it fell in a heap: Guide.Flown
        if (hauled >= 0) hauled += dt;
        if (back && chase != null && chase.State != ChaseState.Taken) Lose();

        // The hand draws line past the reel and goes back for more.
        // The fly down, the left hand takes up the slack at once: a pull or two until the line out is the way to the fly and some 3 % more.
        // Only the slack: the fly does not move for it, so its drift, the take and the strike are as they were (Chase reads the fly's way and
        // speed, FishingSim.Hook the distance to the fish, not this length).
        float slack = cast.Length - Vector3.Distance(tip, cast.Fly) * 1.03f;
        if (!cast.Wet || cast.Casting || back) takingSlack = false;
        else if (!tookSlack && slack > 0.35f) (takingSlack, tookSlack) = (true, true);
        // A pull is begun only while there is a whole pull's slack left: the last ones drew the fly 0.7 m back when the line came tight.
        if (takingSlack && slack < Pull && strip == 0) takingSlack = false;
        if (cast.Casting) tookSlack = false;
        bool pulls = (Reel || takingSlack) && !back && !Changing && cast.Length > FlyLine.Least + 0.05f;
        float before = Drawn;
        if (pulls || strip > 0)
        {
            if (strip == 0 && pulls) Did?.Invoke(TackleSound.Strip, LineHand);
            // Nothing on and nothing coming, after a second of it the hand strips quickly, as an angler gathers line to cast again or change the
            // fly: some 1.2 m a second instead of 0.6, the cast of 13 m in in about ten seconds. With a fish about, the slow even pulls as before.
            stripping = pulls ? stripping + dt : 0;
            strip += dt / (takingSlack || stripping > 1 && chase == null && Sim.Fish == FishState.None ? QuickPull : PullSeconds);
            if (strip >= 1) { strip = 0; Strips++; }
            if (Reel && (stripping > 1 || !cast.Wet)) cast.Shorten(); // not a pull or two at the slack of a drift
        }
        atLine = Mathf.MoveTowards(atLine, back || cast.Casting || strip > 0 || Haul > 0 ? 1 : 0, dt / (back || strip > 0 ? 0.25f : 0.6f));
        atFinger = Mathf.MoveTowards(atFinger, strip > 0 ? 1 : 0, dt / 0.2f);
        pullOf = strip is > 0 and < 0.5f ? Mathf.Max(0, Drawn - before) * Pull / dt : 0;
        if (Reel) pullOf = Mathf.Max(pullOf, 1e-4f); // nor is line fed after the fly (FlyLine.Pay) while the hand goes back for more

        for (int i = 0; i < cast.Count; i++)
        {
            var p = cast.Points[i];
            float ground = GroundAt(p), level = Level(p);
            cast.Water[i] = level > ground - 0.35f ? level : float.NaN; // the stream's bed is drawn a little above the map's ground
            cast.Flow[i] = level > ground && p.y < level + 0.5f ? Brook.Drift(new Vector3(p.x, level, p.z)) * Mathf.Clamp01((level - ground) / 0.3f) : Vector3.zero;
            if (p.y - ground < 2.2f && Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var under, 0.6f, ~0, QueryTriggerInteraction.Ignore) && under.collider != self) ground = Mathf.Max(ground, under.point.y);
            cast.Ground[i] = ground + 0.008f;
        }
        (cast.Body, cast.BodyTop) = (transform.position, eye.position.y + 0.12f);
        Matrix4x4 was = lastEye, now = eye.localToWorldMatrix;
        lastEye = now;
        // From the tip to where the eye looks, as far out as the fly will come down: the rod is held to the right, so a line parallel to the look
        // would land a metre right. Aimed 13 m out, a cast of 9 came down 0.3 m right of the look. The stroke's plane is turned to it, and the
        // line goes along that plane (FlyLine.Turn). No turning by the line's length any more: that made up for the leaned back cast throwing
        // the fly aside, which FlyLine now takes out where it starts, and on a pickup of 10 m it threw the fly 2 m right.
        var look = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        cast.Aim = Vector3.ProjectOnPlane(eye.position + look * (cast.Reaching + 0.85f) - tip, Vector3.up).normalized;
        cast.Sinks = Nymph ? 0.6f : 0;
        // The fish has the fly: the nymph's indicator stops, dips or is drawn off; a dry fly is gone from the top, and the leader twitches after the mouth.
        cast.Mouth = chase?.State == ChaseState.Taken ? chase.At + (Nymph ? Vector3.zero : Vector3.down * 0.06f) : null;
        int had = cast.Count;
        if (rolling == 1) cast.Points.CopyTo(rolled, 0); // the mend is in the line, not yet in its points
        // The rod is carried through the stroke in the line's own small steps, and the line pulls on it in the same steps: the rod loads
        // as the stroke draws the line, and unloads into it at the stop (RodBeam). The eye's own move in the frame is shared out over them.
        // FlyLine's pull reaches 12 N where the line is torn off the water; a 5-weight never pulls a rod much past 2.5 N in a cast.
        const float FlyPull = 2.5f;
        var rodBeam = Beam();
        float done = 0;
        cast.Tick(dt, (angle, t) =>
        {
            PoseRod(angle);
            var butt = eye.InverseTransformPoint(rod.position);
            rodBeam.Hold(Vector3.Lerp(was.MultiplyPoint3x4(butt), now.MultiplyPoint3x4(butt), t), rod.rotation);
            if (t > done)
            {
                rodBeam.Line(Mathf.Min(cast.Tension, FlyPull), cast.Points[cast.Count - 1] - rodBeam.Tip);
                rodBeam.Tick((t - done) * dt);
                done = t;
            }
            return rodBeam.Tip;
        }, back, pullOf);
        beamFlown = true;
        if (rolling == 1) for (int i = 0; i < rolled.Length; i++) rolled[i] = i < Mathf.Min(had, cast.Count) ? rolled[i] - cast.Points[i] : Vector3.zero;
        rolling = Mathf.MoveTowards(rolling, 0, dt / 0.4f);
        Brush(dt);
        // The line lies straight behind: felt as a tug, which is the moment for the forward cast. It cannot be seen from here.
        bool ripe = cast.Ripe;
        if (ripe && !tugged) { bendSpeed += (cast.Points[cast.Count - 1] - tip).normalized * 5; Did?.Invoke(TackleSound.Strip, tip); }
        tugged = cast.Back && (tugged || ripe);
        // Thrown forward in the air, the line lies out straight ahead: felt as a lighter tug, the moment to go back again if it is not to come
        // down. Waited on with twelve metres out, it lay on the water and the back cast had to lift it all (TackleCheck.RodFlyFar).
        Ahead = !cast.Back && cast.Casting && cast.Since > 0.4f && cast.Straight > 0.85f && !cast.Wet && Vector3.Dot(cast.Fly - tip, cast.Aim) > 0;
        if (Ahead && !fronted) { bendSpeed += (cast.Points[cast.Count - 1] - tip).normalized * 3; Did?.Invoke(TackleSound.Strip, tip); }
        fronted = cast.Casting && !cast.Back && (fronted || Ahead);
        return cast.Swing;
    }

    /// Branches behind the angler, or before him: the line only strokes them, but that cast is spoiled.
    void Brush(float dt)
    {
        brushed -= dt;
        if (!cast.Casting || cast.Wet || brushed > 0 || !life || life.Woods == null || cast.Length < FlyLine.Least + 0.5f) return;
        life.Woods.Near(transform.position, 16, behind);
        foreach (int tree in behind)
        {
            if (!life.Woods.IsTree(tree)) continue;
            var foot = life.Woods.At(tree);
            for (int i = 0; i < cast.Count - 3; i += 2)
            {
                var off = cast.Points[i] - foot;
                // A bare trunk below, the lower branches from a man's height on.
                if (new Vector2(off.x, off.z).magnitude > (off.y > 2.2f ? 1.1f : 0.3f) || off.y is < 0 or > 14) continue;
                cast.Spoil();
                brushed = 1;
                bendSpeed += (cast.Points[i] - tip).normalized * 4;
                Did?.Invoke(TackleSound.Branch, cast.Points[i]);
                Teach("branch", "줄이 나뭇가지에 스쳤습니다. 뒤가 트인 곳에 서면 잘 나갑니다", "나뭇가지에 스쳤다. 뒤가 트인 곳으로 옮기세요");
                return;
            }
        }
    }

    /// Height of the water at a place, the waves of the lake taken as they are at the fly.
    float Level(Vector3 p) => Basins.Level(p) is var bath && !float.IsNaN(bath) ? bath : Brook.InPool(p) ? Brook.Floor : Brook.Level(p) is > 0.3f and var stream ? stream : last ? waterAt : Still(p);

    /// How soon a fish comes to what hangs there, for every rod.
    float Hunger(Vector3 at) => Appetite.At(Kinds(), waterAt - GroundAt(at) + Brook.Dip(at), Save.Clock()) * Appetite.Near(at, Time.time) * Pressure.Factor(at, Save.Clock()); // how soon only

    void Drift(Vector3 at, float dt)
    {
        // A nymph hangs on its tippet and always lags the surface a little: whether it drifts dead is read where the angler reads it, at the indicator.
        var slip = Nymph && cast.Indicator > 0 ? cast.SpeedAt(cast.Indicator) - cast.Flow[cast.Indicator] : cast.FlySpeed - cast.Flow[0];
        slip.y = 0;
        drag = Mathf.Lerp(drag, slip.magnitude, 1 - Mathf.Exp(-8 * dt));
        bool down = cast.Wet && !cast.Casting && waterAt - GroundAt(at) > 0.12f;
        if (down && !lies && cast.Out > FlyLine.Least + 0.8f)
        {
            Did?.Invoke(TackleSound.FlyDown, at);
            // The fly touching down leaves a small ring, the spot to watch: a little wider than a real one's, to be found 14 m off.
            if (life && !Nymph) life.Get<Rings>().Drop(new Vector3(at.x, waterAt, at.z), 0.6f, 0.25f);
            // Afloat again after a dry stone or a riffle: the same cast still, and it was not thrown too short.
            if (landed)
            {
                lies = down;
                if (!drifted && chase == null && Brook.Level(at) > 0.3f && !Species.Bites(Here(waterAt - GroundAt(at)))) { drifted = true; Say($"{(Nymph ? "님프가" : "파리가")} 얕은 데로 흘러 나왔다. 왼쪽 버튼을 눌러 걷어 올려, 웅덩이의 상류 쪽으로 다시 던지세요"); }
                return;
            }
            landed = true;
            thin = 0;
            if (Brook.Level(at) > 0.3f ? !Species.Bites(Here(waterAt - GroundAt(at))) : Silent(at)) { lies = down; return; }
            TeachSpate();
            TeachPressure(at);
            if (Hatching != Insect.None && !Nymph && !Hatches.Matches(Dressed, Hatching)) Hint.Once("hatch fly", $"물 위에 날벌레가 떼로 난다. 오른쪽 버튼으로 줄을 감아 들이고, 휠로 닮은 {Alike}를 고르세요");
            // Stripping drags the fly, and a dragged fly is refused: say to take in only the slack.
            if (Brook.Level(at) > 0.3f) Hint.Once("drift", "파리가 물살에 저절로 흐르게 두세요. 줄이 늘어질 때만 오른쪽 버튼을 짧게 눌러 당기세요");
            else Hint.Once("drift", "파리를 물 위에 가만히 두세요. 오른쪽 버튼을 짧게 누르면 파리가 조금 움직입니다");
        }
        lies = down;
        // On the brook the thin water may carry it on into the pool: told only when it has lain there for two seconds, and never under a fish that looks at it.
        if (down && thin < 9) thin = chase == null && Brook.Level(at) > 0.3f && !Species.Bites(Here(waterAt - GroundAt(at))) ? thin + dt : 9;
        if (thin is >= 2 and < 9) { thin = 9; Silent(at); }
        if (!down || chase != null || drag > 0.35f || cast.Out < FlyLine.Least + 0.8f || waterAt - GroundAt(at) + Brook.Dip(at) < 0.3f) return;
        float looking = Appetite.ForFly(Save.Clock() % 24);
        if (Nymph) looking *= Nymphing;
        else if (Hatching != Insect.None && Hatches.Matches(Dressed, Hatching)) looking *= 1.8f; // the fly they are looking for
        looking *= SeenFly;
        if ((patience -= dt * looking * Hunger(at) * Read(at).Bites * (1 + 0.8f * Grounds.In(at)) * Chum.Factor(at, Save.Clock())) < 0) Come(at);
    }

    void ShowFly(float dt)
    {
        // A smooth curve through the points of the chain. The chain turns over in one joint of 25 cm, which drew the loop as a sharp Z;
        // four passes of averaging round it into the U a real loop has. Drawing only: the fly and the end at the tip stay where they are.
        const int Between = 4; // 6 cm between drawn points: at 8 the rounded front still showed its facets
        int n = cast.Count * Between;
        System.Array.Copy(cast.Points, drawn, cast.Count);
        // A mend is reckoned in one step; it is seen to roll over through the air. At 1, the frame of the mend, the points are still the old ones.
        if (rolling is > 0 and < 1)
            for (int i = 0; i < cast.Count; i++) drawn[i] += rolled[i] * Mathf.SmoothStep(0, 1, rolling) + Vector3.up * (0.25f * rolled[i].magnitude * Mathf.Sin(rolling * Mathf.PI));
        // The piece next to the tip is rounded against the tip too: a stiff fly line hangs from the ring in a bow and lies down in a curve, where
        // through its own point it fell in a V onto the water.
        // Eight passes: with four the loop's front and the rod leg were tight corners between straight legs, a bent wire when seen from behind
        // flying out (Logs/walk/28/r4-again in agent-a6e85f35b0e8ac238).
        for (int pass = 0; pass < 8; pass++)
        {
            var before = drawn[0];
            for (int i = 1; i < cast.Count; i++) { var here = drawn[i]; drawn[i] = (before + 2 * here + (i + 1 < cast.Count ? drawn[i + 1] : tip)) * 0.25f; before = here; }
        }
        // The last metre to the tip again, eight more times: a thick line bends no tighter than some 25 cm from the ring down to the water.
        for (int pass = 0, from = Mathf.Max(1, cast.Count - 4); pass < 8; pass++)
        {
            var before = drawn[from - 1];
            for (int i = from; i < cast.Count; i++) { var here = drawn[i]; drawn[i] = (before + 2 * here + (i + 1 < cast.Count ? drawn[i + 1] : tip)) * 0.25f; before = here; }
        }
        // Then where it still turns hard, at the loop's front and where the leader turns over, again and again: the sim turns a joint by 90
        // degrees at most (FlyLine.Bend), and drawn through its points as they are that still showed as a corner from the eye.
        for (int pass = 0; pass < 12; pass++)
        {
            var before = drawn[0];
            for (int i = 1; i < cast.Count; i++)
            {
                Vector3 here = drawn[i], a = here - before, b = (i + 1 < cast.Count ? drawn[i + 1] : tip) - here;
                if (Vector3.Dot(a, b) < 0.9f * a.magnitude * b.magnitude) drawn[i] = (before + 2 * here + (i + 1 < cast.Count ? drawn[i + 1] : tip)) * 0.25f; // bent more than some 25 degrees
                before = here;
            }
        }
        // The leader, left out of Bend, still turned over in two corners in its last metre, a tick mark at the loop's end seen from the eye
        // (Logs/tackle-edit/18-rods-flyaim): over it and a little beyond, every bend of more than 15 degrees is rounded again, some 5 cm round.
        for (int pass = 0, upTo = Mathf.Min(cast.Count, FlyLine.LeaderPieces + 3); pass < 16; pass++)
        {
            var before = drawn[0];
            for (int i = 1; i < upTo; i++)
            {
                Vector3 here = drawn[i], next = i + 1 < cast.Count ? drawn[i + 1] : tip, a = here - before, b = next - here;
                if (Vector3.Dot(a, b) < 0.966f * a.magnitude * b.magnitude) drawn[i] = (before + 2 * here + next) * 0.25f;
                before = here;
            }
        }
        // Lying on the water, the line hangs from the tip in a slack curve and comes down onto the water in a bend, as a chain onto a floor: drawn
        // through the sim's pieces it met the water in a corner, a V under the tip (Logs/tackle-edit/03-rods-brookfly). From the last piece on the
        // water to the tip, a curve that leaves the water level and rises to the ring.
        if (cast.Wet && !cast.Casting)
        {
            int on = cast.Count - 1;
            while (on > 0 && drawn[on].y > waterAt + 0.03f) on--;
            if (on > 0 && on < cast.Count - 1)
            {
                Vector3 from = drawn[on], level = new Vector3(tip.x - from.x, 0, tip.z - from.z), bend = from + level * 0.55f;
                for (int i = on + 1; i < cast.Count; i++)
                {
                    float u = (i - on) / (float)(cast.Count - on);
                    drawn[i] = Vector3.Lerp(Vector3.Lerp(from, bend, u), Vector3.Lerp(bend, tip, u), u);
                }
            }
        }
        Vector3 At(int i) => i <= 0 ? tip : drawn[Mathf.Max(0, cast.Count - i)];
        line.positionCount = n + 1;
        for (int i = 0; i <= n; i++)
        {
            int k = i / Between;
            float t = i % Between / (float)Between;
            Vector3 a = At(k - 1), b = At(k), c = At(k + 1), d = At(k + 2);
            var p = b + 0.5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));
            // A floating line sits on the film, not in it: drawn at the water's height the small waves of the lake cut it into pieces.
            if (i > 0 && Mathf.Abs(p.y - waterAt) < 0.03f) p.y = Mathf.Max(p.y, waterAt + 0.012f);
            line.SetPosition(i, Rower.Under && i > 0 ? Rower.Under.Round(p) : p);
        }
        // Even 1.2 cm over the still level, the crests by the bank (2 cm) hid the piece nearest the tip (Logs/tackle-edit/21-rods-flywater): it rides them, a read every metre or so.
        if (cast.Wet) Afloat(n, Mathf.Clamp(Mathf.CeilToInt(cast.Length), 5, 12));
        // A thin ribbon catches little light of its own; a dyed one gives back more than falls on it, and nothing at night.
        float day = Mathf.InverseLerp(4.3f, 6.5f, Day.Hour) * Mathf.InverseLerp(20.8f, 18.8f, Day.Hour);
        // As the light goes it gives back less, faster than the day itself: at 19:30 it stood out as a glowing yellow wire (Logs/tackle-edit/02-rods-flywater).
        // With the sun: high, it gives back much; low and at 19:30, little, as bright as the pale pebbles, found but not a glowing wire.
        float sunUp = life && life.Sunward != Vector3.zero ? Mathf.Clamp01(life.Sunward.y / 0.4f) : 0;
        float lit = sunUp * sunUp * Weather.Now.Sun;
        float by = lit - Day.Moonlit; // sun or moon, never both
        if (Mathf.Abs(by - flyLit) > 0.01f)
        {
            flyLit = by;
            // Matt and as dark at dusk as all else: only what the sky gives, no glow of its own (at 0.06 to 0.55 it glowed in the dusk as if lit from inside). A little by a full moon, against which it was a dark hair on dark water.
            foreach (var m in new[] { flyLine, flyLineStill, flyLineWound }) m.SetColor("_EmissiveColor", lineYellow * Mathf.Lerp(0.04f * Day.Moonlit, 0.05f, lit));
            // Dyed pale, it still stood out at 19:30 as the brightest thing about: darker with the light, as the pale pebbles are.
            foreach (var m in new[] { flyLine, flyLineStill, flyLineWound }) m.SetColor("_BaseColor", lineYellow * Mathf.Lerp(0.55f, 1, Mathf.Sqrt(sunUp))); // the sky alone made a wire of it at 19:30 with 0.75; still found at 22:00 (HandsReview.FlySeen)
        }
        // Thicker than the float's line, as it is, down to a leader that is hardly there.
        float far = Vector3.Distance(eye.position, cast.Fly);
        // As thick as such a line is, but never thinner than two pixels, so that the loop can be followed in the air and the line on the water at dusk.
        var lens = eye.GetComponent<Camera>();
        float pixel = Pixel(lens); // a pixel's width a metre off
        // Two pixels for the line, one and a half for the leader: at 1.1 it fell into dashes as it crossed the pixels far off. Set in Widen,
        // along the line's length (Angler.cs).

        var rest = cast.Wet ? Quaternion.Euler(0, eye.eulerAngles.y + 200, 0) : Quaternion.LookRotation((cast.Points[1] - cast.Fly).normalized + Vector3.up * 0.001f);
        bool taken = chase?.State == ChaseState.Taken;
        // Taken, the dry fly is sucked under with the fish's mouth: gone from the top, as one sees it go (drawn on at its large size it sat on the ring).
        fly.SetPositionAndRotation(taken ? chase.At + (Nymph ? Vector3.zero : Vector3.down * 0.08f) : cast.Fly + Vector3.up * 0.003f, Quaternion.Slerp(fly.rotation, rest, 14 * dt));
        // Up to ten times its size far out: at 14 m and seven times the dry fly was a dark speck that took looking for (Logs/tackle-edit/01-rods-baitseye).
        fly.localScale = Vector3.one * (taken && !Nymph ? 1 : Dressed.shade >= Hatches.Moth ? Mathf.Clamp(far / 0.95f, 1, 15) : Mathf.Clamp(far / 1.4f, 1, 10)); // moth and caddis have no bright post: the wing has to be found alone
        // On the water the post is never under some 10 by 12 pixels, larger than life far out as the rule allows: at 8.7 m by dusk it was a speck
        // of four that could not be found in two seconds (notebook, 2026-12-25). Grown from its foot, which stays in the fly.
        if (posts != null)
            foreach (var post in posts)
            {
                if (!post) continue;
                float s = post.parent.lossyScale.x, on = cast.Wet && !cast.Casting && !taken && Sim.Fish == FishState.None && cast.Out > FlyLine.Least + 0.8f ? 1 : 0; // true size in a fish's mouth (whole3-fly-05-eye: a salmon brick at the release); // not hanging from the tip into the shallows at the feet, where it stood as a small orange hand
                // By night a third larger still: at 14 m under the full moon it was a small orange speck, found only just (shore, NightCheck.FullFly).
                float dark = Mathf.Lerp(1.35f, 1, day), wide = Mathf.Max(1, on * 10 * dark * pixel * far / (0.0028f * s)), tall = Mathf.Max(1, on * 12 * dark * pixel * far / (0.0066f * s));
                post.localScale = new Vector3(0.0028f * wide, 0.0033f * tall, 0.0028f * wide);
                post.localPosition = new Vector3(0, 0.0006f + 0.0033f * tall, -0.0022f); // on the shank, between wing and hackle: at the eye of the hook it hung in the air
            }
        bool marked = Nymph && cast.Indicator > 0;
        if (indicator.gameObject.activeSelf != marked) indicator.gameObject.SetActive(marked);
        if (marked)
        {
            var on = cast.Points[cast.Indicator];
            float away = Vector3.Distance(eye.position, on);
            // A tuft of 2 cm, kept as large in the eye far off as the float is, and so are its dips, or a take at the far side of a pool is not seen.
            if (on.y < waterAt) on.y = waterAt + (on.y - waterAt) * Mathf.Max(1, away / 3.5f);
            indicator.position = on;
            indicator.localScale = Vector3.one * Mathf.Clamp(away / 0.9f, 1, 20);
        }
        Slack(dt);
        ShowChase(dt);
    }

    readonly Vector3[] drawn = new Vector3[FlyLine.Room];
    float flyLit = -9; // the light the fly line was last given
    static readonly Color lineYellow = new(0.86f, 0.84f, 0.34f); // the dyed yellow of the films (jhRT61Ulz78), a little dull; at (0.95, 0.95, 0.3) a yellow rope, pale cream-olive (0.68, 0.66, 0.48) a grey hair on the lake at full size (HandsReview.FlySeen)


    /// Under the rod hand's forefinger, where the line is held against the cork: the finger's middle joint, a little towards the blank. Where
    /// the grip was guessed in the rod's own space, the line kinked in the air beside the finger on the new seats.
    Vector3 Forefinger()
    {
        if (!fingerBone && RightArm() is { } arm) fingerBone = arm.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "index_2");
        // Between the finger and the cork's underside, 13.5 mm below the blank's axis, under the finger's middle joint (hands, 6d92357f).
        return rod.TransformPoint(0, -0.0135f, fingerBone && fingerBone.gameObject.activeInHierarchy ? rod.InverseTransformPoint(fingerBone.position).z : 0.178f);
    }
    Transform fingerBone, fingerEnd;

    /// The right arm as Hands made it in the scene: Hands.right is its prefab, whose bones lie at the world's origin.
    static Arm RightArm() => FindObjectsByType<Arm>(FindObjectsSortMode.None).FirstOrDefault(a => a.side == 1);

    /// The rod hand's forefinger tip (its last bone), where it hooks the line for a cast; null without hands.
    Vector3? Fingertip()
    {
        if (!fingerEnd && RightArm() is { } arm) fingerEnd = arm.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "index_3");
        Forefinger(); // finds the middle bone
        // The last bone carries on as far again as the one before it, roughly: its pad, where the line lies.
        return fingerEnd && fingerBone && fingerEnd.gameObject.activeInHierarchy ? fingerEnd.position + (fingerEnd.position - fingerBone.position) * 0.7f : null;
    }

    /// From the ring nearest the hand through the fingers, down in a bight and back up to the reel.
    float crooked = 1, spooled, gripping;
    float taut;
    /// Where the left hand holds the fly line while a fish is on: behind the rod hand's forefinger, which pins the line to the grip, some 10 cm
    /// to its left, clear of the reel, 5 below and 3 back, going with the rod hand: lower it was under the edge of the view. The line runs from the first ring over that finger, through this hand, on to the reel.
    /// Winding, the hand is on the crank: the point eases over 0.3 s onto the line's straight way from the finger to the reel (Gripping to 0).
    public Vector3 LineGrip { get; private set; }
    /// 0 to 1: how much the left hand holds the fly line at LineGrip: a fish on the fly rod and not winding.
    public float Gripping => Way == Tackle.Fly ? gripping * Mathf.SmoothStep(0, 1, spooled) : 0;
    void Slack(float dt)
    {
        // While it is drawn in, the line runs under the index finger of the rod hand; for the cast that lets it go.
        crooked = Mathf.MoveTowards(crooked, Flying && cast.Casting ? 0 : 1, dt / 0.15f);
        // Hooked, the slack is wound up and the line runs straight to the reel.
        var first = guides?.FirstOrDefault(g => g.look.gameObject.activeInHierarchy).look; // it goes with the bent blank
        Vector3 ring = Made ? Made.guides[0].position : first ? first.TransformPoint(0, -0.012f, 0) : rod.TransformPoint(0, -0.012f, 0.62f), crook = Forefinger(),
            reel = Made ? Made.roller.position : flyReel.position + rod.forward * 0.03f;
        gripping = Mathf.MoveTowards(gripping, Reel ? 0 : 1, dt / 0.3f);
        LineGrip = Vector3.Lerp(Vector3.Lerp(crook, reel, 0.4f), crook + eye.rotation * new Vector3(-0.11f, -0.05f, -0.03f), gripping);
        var hand = Vector3.Lerp(LineHand, crook + Vector3.down * 0.03f, Mathf.SmoothStep(0, 1, fitted)); // the finger keeps it while the other hand is at the fly
        hand = Vector3.Lerp(hand, LineGrip, Mathf.SmoothStep(0, 1, spooled)); // and to where the left hand takes it as a fish comes on
        for (int i = 0; i < 6; i++) lay[i] = Vector3.Lerp(Vector3.Lerp(ring, hand, i / 5f), i < 4 ? Vector3.Lerp(ring, crook, i / 3f) : Vector3.Lerp(crook, hand, (i - 3) / 2f), crooked);
        // Pulled straight by the loop behind, it goes taut in the hand: the moment for the forward cast, while the rod is out of sight.
        taut = Mathf.MoveTowards(taut, Flying && cast.Ripe ? 1 : 0, dt / 0.08f);
        float hang = (0.16f + 0.22f * Drawn + 0.12f * Mathf.Min(Strips, 3)) * (1 - 0.85f * taut); // a loop more for each pull taken in
        for (int i = 1; i <= 20; i++)
        {
            float t = i / 20f;
            lay[AtHand + i] = Vector3.Lerp(hand, reel, t) + Vector3.down * (hang * 4 * t * (1 - t));
        }
        // A fish on: over the forefinger and through the left hand to the reel. Straight from the ring to the reel, and eased there from the
        // bight, it stood out from the rod in a zigzag for 0.4 s after the strike (Logs/tackle-edit/01-rods-flytakefull).
        // From the finger on it is one soft curve to the reel, a parabola through a middle point: where the left hand has it, while it does
        // (Thread, from Hands), else halfway, hanging a little and swaying while the reel is not wound. Two straight pieces met at the hand's
        // place in a hard corner beside the reel, also with no hand there (Logs/tackle-edit/12-rods-fights/fight-fly-1200-04); through the
        // hand's place with no hand, a hairpin to nothing (18-rods-fights).
        heldLine = Mathf.MoveTowards(heldLine, handOnLine, dt / 0.2f);
        handOnLine = 0;
        if (spooled > 0)
        {
            var middle = Vector3.Lerp(Vector3.Lerp(crook, reel, 0.5f) + (Vector3.down * 0.05f + eye.right * (0.012f * Mathf.Sin(clock * 2.3f))) * gripping, LineGrip, heldLine);
            float a = Vector3.Distance(crook, middle), b = Vector3.Distance(middle, reel), at = Mathf.Clamp(a / Mathf.Max(a + b, 1e-4f), 0.15f, 0.85f);
            for (int i = 0; i < 26; i++)
            {
                var on = Vector3.Lerp(ring, crook, i / 3f);
                if (i > 3)
                {
                    float t = i <= AtHand ? at * (i - 3) / 2f : at + (1 - at) * (i - AtHand) / 20f;
                    on = crook * ((t - at) * (t - 1) / at) + middle * (t * (t - 1) / (at * (at - 1))) + reel * (t * (t - at) / (1 - at));
                }
                lay[i] = Vector3.Lerp(lay[i], on, Mathf.SmoothStep(0, 1, spooled));
            }
        }
        Thread(default, default, default, 0);
    }
    const int AtHand = 5, Round = 9; // the point of `lay` in the left hand, and the points that take its place round the finger
    float handOnLine, heldLine; // how far the left hand has the line round its finger, as Hands last said (Thread), and that eased
    readonly Vector3[] lay = new Vector3[26], strand = new Vector3[26 + Round - 1];

    /// The left hand draws the line on (Hands, once its fingers stand): round the inside of the index finger's middle bone, from `joint` to `next`, as a cord
    /// lies that is pulled round something round. In one point it turned in a sharp corner in the air beside the finger. `hold` 0: as Slack laid it.
    public void Thread(Vector3 joint, Vector3 next, Vector3 palm, float hold)
    {
        if (!loose) return;
        handOnLine = Mathf.Max(handOnLine, hold);
        System.Array.Copy(lay, strand, AtHand);
        // Spread along the line's own way: all in one point, a finger half round it made a hairpin of them.
        for (int i = 0; i < Round; i++) { float s = 1.8f * i / (Round - 1) - 0.9f; strand[AtHand + i] = Vector3.Lerp(lay[AtHand], lay[AtHand + (s < 0 ? -1 : 1)], Mathf.Abs(s)); }
        var off = Vector3.zero;
        if (hold > 0)
        {
            const float thick = 0.0085f; // the finger there and half the line
            Vector3 axis = (next - joint).normalized, middle = Vector3.Lerp(joint, next, 0.7f) + palm * 0.001f, from = lay[3] - middle, to = lay[AtHand] + (lay[AtHand + 1] - lay[AtHand]) * 20 - middle;
            // In the plane of its two ends, but never so far along the finger that it leaves this bone, the finger's outline is an ellipse; flattened along `v` by `slant` it is a circle.
            var n = Vector3.Cross(from, to).normalized;
            n = Vector3.RotateTowards(Vector3.Dot(n, axis) < 0 ? -axis : axis, n, 38 * Mathf.Deg2Rad, 0);
            Vector3 u = Vector3.Cross(n, axis).normalized, v = Vector3.Cross(n, u);
            float slant = Mathf.Abs(Vector3.Dot(n, axis));
            Vector2 a = new(Vector3.Dot(from, u), Vector3.Dot(from, v) * slant), b = new(Vector3.Dot(to, u), Vector3.Dot(to, v) * slant);
            float apart = Vector2.SignedAngle(a, b) * Mathf.Deg2Rad, way = -Mathf.Sign(apart), leaves = Mathf.Acos(Mathf.Min(1, thick / a.magnitude)), comes = Mathf.Acos(Mathf.Min(1, thick / b.magnitude));
            float start = Mathf.Atan2(a.y, a.x) + way * leaves, sweep = way * Mathf.Max(0, 2 * Mathf.PI - Mathf.Abs(apart) - leaves - comes);
            for (int i = 0; i < Round; i++)
            {
                float t = start + sweep * i / (Round - 1);
                var round = middle + thick * (Mathf.Cos(t) * u + Mathf.Sin(t) / slant * v);
                strand[AtHand + i] = Vector3.Lerp(strand[AtHand + i], round, hold);
                off = (round - lay[AtHand]) * hold;
            }
            strand[AtHand - 1] = Vector3.Lerp(lay[AtHand - 1], (lay[AtHand - 2] + strand[AtHand]) / 2, hold);
        }
        for (int i = AtHand + 1; i < lay.Length; i++) strand[i + Round - 1] = lay[i] + off * (1 - (i - AtHand) / 20f);
        // Where the line runs straight away from the eye or towards it, one ribbon turns its back or its edge from there on: all the way to the reel nothing was seen. Two meet there.
        int turn = AtHand;
        float along = 0;
        for (int i = AtHand; hold > 0 && i < AtHand + Round - 1; i++)
            if (Mathf.Abs(Vector3.Dot((strand[i + 1] - strand[i]).normalized, (strand[i] - eye.position).normalized)) is var a && a > along) (turn, along) = (i + 1, a);
        loose.positionCount = turn + 1;
        for (int i = 0; i <= turn; i++) loose.SetPosition(i, strand[i]);
        looseOn.positionCount = strand.Length - turn;
        for (int i = turn; i < strand.Length; i++) looseOn.SetPosition(i - turn, strand[i]);
        (looseOn.sharedMaterial, looseOn.widthMultiplier, looseOn.enabled) = (loose.sharedMaterial, loose.widthMultiplier, loose.enabled);
    }

    // --- the lure

    /// What the float says where nothing will come, said for the fly and the lure too: they were silent, and a newcomer waited in vain.
    /// True when it said something: the teaching of that rod then waits for a cast into living water, so neither line hides the other.
    const string ShallowFly = "너무 얕습니다. 먼저 오른쪽 버튼을 누르고 줄을 끝까지 감은 뒤, 개울의 깊은 웅덩이로 걸어가세요";
    /// The fly or the lure last came down where it is too shallow for a fish: for the corner's words.
    public bool Thin { get; private set; }
    bool Silent(Vector3 at)
    {
        if (Way == Tackle.Fly && cast.Out < FlyLine.Least + 0.8f) return true; // hanging from the tip into the water at one's feet, not thrown: at the ring itself one was sent to look for a pool
        float depth = waterAt - GroundAt(at);
        var spot = Here(depth);
        // Not while a fish is at the fly or lure: "물살이 얕다" was said as one looked it over (notebook).
        string why = chase != null ? null : spot.waters == 0 ? "따뜻한 물이라 물고기가 없다. 줄을 감아 들이고 호수나 개울에 던지세요" : depth < 0.3f && spot.waters != Waters.Stream ? Way == Tackle.Fly ? ShallowFly : Shallow
            : !Species.Bites(spot) ? spot.waters == Waters.Stream ? Quiet(spot) : spot.waters == Waters.Lake && Species.Bites(Here(depth + 3)) ? Way != Tackle.Fly ? Shallow : ShallowFly : "물이 조용하다. 지금은 아무것도 먹지 않는 듯하다. 다른 물이나 해 질 녘이 낫다" : null;
        if (why != null) Say(why);
        Thin = why != null && why.StartsWith("너무 얕");
        return why != null;
    }

    void LureDown()
    {
        (deep, Sim.Spooling) = (true, !Wooden);
        if (Silent(Sim.FloatPosition)) return;
        TeachSpate();
        TeachPressure(Sim.FloatPosition);
        if (Rower.Under) Hint.Once("trail", "오른쪽 버튼을 짧게 누르면 줄이 더 풀리지 않습니다. 배가 흘러가면 루어가 따라옵니다");
        if (Wooden) { Teach("minnow", "나무 루어는 물에 뜹니다. 오른쪽 버튼으로 감으면 헤엄쳐 내려가고, 멈추면 떠오릅니다"); return; }
        // The second cast on: the ways of working it, once the first has taught the reel and the strike.
        if (++lureCasts > 1 && !Rower.Under) Hint.Once("retrieve ways", "오른쪽 버튼을 꾹 또는 끊어 누르며 감고, 감으며 왼쪽 버튼으로 톡톡 튕겨 보세요");
        else if (waterAt - GroundAt(Sim.FloatPosition) < 1.5f) Teach("lure-shallow", InStream ? "가라앉기 전에 바로 오른쪽 버튼으로 감으면서, 왼쪽 버튼으로 톡톡 튕기세요" : "물이 얕으니 가라앉기 전에 오른쪽 버튼으로 바로 감으세요");
        else Teach("lure-sink", "잠깐 가라앉힌 뒤 오른쪽 버튼으로 감으세요");
    }

    void Work(Vector3 at, float dt)
    {
        float ground = GroundAt(at);
        if (Brook.Bed(new Vector2(at.x, at.z), out float seen)) ground = Mathf.Max(ground, seen); // the terrain lies under the bed one sees there, and the lure sank through it
        Sim.Floor = ground + 0.02f;
        moving = Mathf.Lerp(moving, (at - lastLure).magnitude / dt, 1 - Mathf.Exp(-10 * dt));
        lastLure = at;
        if (!splashed || at.y > waterAt + (Wooden ? 0.05f : 0)) return;
        Snag(at, ground, dt);
        // The blade beats as it is drawn through the water, down to the hand.
        if ((Reel || Rower.Under) && !Sim.Stuck) bendSpeed += Vector3.up * (Mathf.Sin(clock * 55 * (Carved >= 0 ? Flutter / 1.35f : 1)) * (Stout ? 13 : 9) * Mathf.Min(moving, 1) * dt);
        if (chase?.State == ChaseState.Taken)
        {
            Sim.Carry(chase.At, tip, waterAt);
            bendSpeed += (Sim.Line[1] - Sim.Line[0]).normalized * (Mathf.PerlinNoise(clock * 9, 3) * 34 * dt);
            return;
        }
        // Jigging: a still boat, the lure straight under the rod tip, deep, near the bed.
        float deepHere = waterAt - ground;
        jigging = !Wooden && Rower.Under && Rower.Under.Sim.Velocity.magnitude < 0.4f && deepHere > 3 && at.y - ground < 1.5f && Lies.Under(tip, at);
        if (jigging) Hint.Once("jig", "바닥에 닿았다. 오른쪽 버튼으로 줄을 거두고, 왼쪽 버튼으로 툭 들었다 놓으세요");
        if (chase != null || Sim.Stuck || moving < 0.15f) return;
        float good = Appetite.ForLure(Save.Clock() % 24, waterAt - at.y, InStream);
        if (jigging) good *= 2; // worked where the deep fish are, all the time it is in the water
        if ((patience -= dt * good * Hunger(at) * Read(at).Bites * (1 + 0.8f * Grounds.In(at)) * Chum.Factor(at, Save.Clock())) < 0 && Sim.LineLength > (jigging ? 2.5f : 5)) Come(at);
    }

    float darted; // seconds left of a twitch's dart, for the lure's sideways kick

    void ShowLure(float dt)
    {
        if (Way == Tackle.Fly)
        {
            // In the corner of the mouth, no larger than it is; the rest of the way it hangs on the line.
            fly.SetPositionAndRotation(Sim.Fish is FishState.Hooked or FishState.Landed ? lipAt : Sim.HookPosition, Quaternion.LookRotation((tip - Sim.HookPosition).normalized + Vector3.up * 0.001f));
            fly.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(eye.position, fly.position) / 1.6f, 1, 7);
            Slack(dt);
            Glint(fly.position, dt, true); // keeps the spoon dark
            return;
        }
        bool held = Sim.Fish is FishState.Hooked or FishState.Landed; // let go again it hangs at the end of the line
        var at = held ? lipAt : Sim.FloatPosition; // in the corner of the mouth (Show)
        var along = (Sim.Line[^2] - Sim.Line[^1]).normalized;
        if (along.sqrMagnitude < 0.5f) along = Vector3.up;
        // Seen from the eye: never shorter than some 14 px of a 1440 picture out to 12 m and beyond, growing smoothly, its true size within 4 m.
        float away = Vector3.Distance(eye.position, at), seen = Mathf.Clamp(14f / 1440 * 2 * Mathf.Tan(Lens.fieldOfView * 0.5f * Mathf.Deg2Rad) * away / (Minnowy ? 0.07f : 0.055f), 1, 4);
        // On the bed it lies along it: drawn along the line it stood with its tail in the stones, and only the hook showed.
        float room = held ? 1 : Mathf.Clamp01((at.y - Mathf.Max(Sim.Floor - 0.02f, under)) / (0.055f * seen));
        if (along.y > room)
        {
            var flat = Flat(along);
            if (flat.sqrMagnitude < 1e-4f) flat = Flat(lureTurn * Vector3.forward);
            along = flat.normalized * Mathf.Sqrt(1 - room * room) + Vector3.up * room;
        }
        wobble += dt * (Sim.Stuck ? 0 : 4 + 22 * Mathf.Min(moving, 1.2f));
        float beat = splashed && !Sim.Stuck ? Mathf.Clamp01(moving * 2) : 0;
        // The spoon rocks from side to side; the minnow wags its tail, nose down.
        if (Minnowy && splashed && beat < 0.2f && room >= 1) along = Vector3.ProjectOnPlane(along, Vector3.up).normalized;
        var want = Quaternion.LookRotation(along) * (Minnowy ? Quaternion.Euler(16 * beat, Mathf.Sin(wobble * Flutter) * (Carved < 0 ? 17 : Stout ? 27 : 9) * beat, Mathf.Sin(wobble * Flutter + 0.8f) * (Carved < 0 ? 13 : Stout ? 9 : 24) * beat)
            : Quaternion.Euler((30 + 16 * Mathf.Sin(wobble * 0.5f)) * beat, Mathf.Cos(wobble) * 20 * beat, Mathf.Sin(wobble) * 55 * beat));
        // Drawn nose down against the pull, as a wound spoon swims: its broad side then turns towards the bank at each beat, where lying level it
        // showed the eye only its edge.
        // A twitch throws it on its side and off the line for a moment, the flash a fish turns on; a pause lets a spoon flutter down,
        // rocking slowly as a leaf falls, and a minnow rise nose up.
        darted = Mathf.Max(0, darted - dt);
        float sinking = splashed && !Wooden && !Sim.Stuck && !held && !Reel && darted <= 0 ? Mathf.Clamp01((at.y - Mathf.Max(GroundAt(at), under) - 0.05f) / 0.1f) * Mathf.Clamp01(waterAt - at.y) : 0;
        if (sinking > 0) { wobble += dt * 6 * sinking; want *= Quaternion.Euler(0, 0, Mathf.Sin(wobble * 0.9f) * (Minnowy ? 14 : 50) * sinking); }
        if (darted > 0) want *= Quaternion.Euler(0, 38 * Mathf.Sin(darted / 0.35f * Mathf.PI) * (Mathf.Repeat(wobble, 2) < 1 ? 1 : -1), 70 * darted / 0.35f);
        lureTurn = Quaternion.Slerp(lureTurn, want, 1 - Mathf.Exp(-25 * dt));
        // Skimming at the top it was cut by the water's surface and not drawn through it: held a little under, as deep as its drawn size needs.
        var drawn = at;
        if (splashed && !held && GroundAt(at) < waterAt - 0.1f && at.y > waterAt - 0.035f * seen && at.y < waterAt + 0.05f) drawn.y = waterAt - 0.035f * seen;
        lure.SetPositionAndRotation(drawn - lureTurn * LureRing * seen, lureTurn);
        lure.localScale = Vector3.one * seen;
        // As the fly's post: never under some 12 by 24 pixels where it swims, larger than life far out.
        float dot = splashed && !held ? Pixel(Lens) * away / seen : 0;
        Hair(Mathf.Max(1, dot * 12 / HairWide), Mathf.Max(1, dot * 24 / HairLong));
        Glint(drawn, dt, held);
        Wake(at, dt, held);
        if (!held && !Kneeling) ShowChase(dt);
    }

    Material[] glints = new Material[0], flanks = new Material[0];
    const float HairWide = 0.009f, HairLong = 0.02f;
    static readonly Color HairColour = new(0.95f, 0.93f, 0.87f);
    Material hairLook;
    Transform[] hairs; // on the tail hooks of the spoon and the minnow
    /// Grown from its root, which stays at the hook.
    void Hair(float wide, float tall)
    {
        if (hairs == null) return;
        bool feather = Carved >= 0 && carved && !Carving.All[Carved].Has(Carving.Cut.Hair);
        if (Carved >= 0 && carved)
        {
            // At four metres the twelve by twenty-four pixels were a fan larger than the lure: what one whittled is known by its body.
            var tail = Carving.Tail(Stout, HairWide * wide, HairLong * tall);
            (wide, tall) = (tail.wide / HairWide, tail.tall / HairLong);
            if (feather) (Stout ? stoutVanes : slimVanes).localScale = new Vector3(Mathf.Max(1, tail.wide / 0.0106f), Mathf.Max(1, tail.wide / 0.0106f), Mathf.Max(1, tail.tall / 0.034f));
        }
        for (int i = 0; i < hairs.Length; i++)
        {
            if (i == 2 && hairs[i].gameObject.activeSelf == feather) hairs[i].gameObject.SetActive(!feather);
            hairs[i].localScale = new Vector3(HairWide * wide, HairLong / 2 * tall, HairWide * wide); // the mesh is 2 long and 1 wide
            hairs[i].localPosition = new Vector3(0, 0, (i == 0 ? -0.032f : i == 2 && Stout ? -0.030f : -0.038f) - HairLong / 2 * tall);
        }
    }
    Material wingLook; // the dry fly's pale wing, which gives back the sky's light by day (Glow)
    Material postLook; // the dry fly's post of bright yarn, standing up out of the film (Glow)
    static readonly Color PostColour = new(0.96f, 0.64f, 0.47f); // hi-vis salmon, as real parachute posts are: white is lost in the glare of the water
    Transform[] posts; // the posts of the dry flies, kept from going under a few pixels far out (ShowFly)
    static Mesh tuft, hairTuft; // the fly's yarn, open; the lure's hair, close

    /// The post's yarn as tied: eight fibres from a narrow foot, spread and frayed at the top and leaning a little to one side, in the
    /// cylinder's room (radius 0.5, height -1 to 1) so that it takes its place and scale. Darker below: the normals there turn down, away from the sky.
    static Mesh Tuft(int Fibres, float low, float thick)
    {
        // Single hairs with gaps between, a fan wider at the top, drawn to points of uneven height: eight thick ones closed up into a block of wood (the reader of 2026-12-28).
        var random = new System.Random(7);
        float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        var points = new Vector3[Fibres * 7];
        var tris = new int[Fibres * 9 * 3];
        int t = 0;
        for (int f = 0; f < Fibres; f++)
        {
            float a = f * 2.4f + R(-0.3f, 0.3f), spread = 0.6f * Mathf.Sqrt((f + 0.5f) / Fibres), high = R(low, 1);
            var out_ = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 foot = out_ * (spread * 0.1f) + Vector3.down, tip = out_ * spread + Vector3.up * high, belly = Vector3.Lerp(foot, tip, 0.8f);
            var axis = (tip - foot).normalized;
            var across = Vector3.Cross(axis, Vector3.forward).normalized;
            var other = Vector3.Cross(axis, across);
            for (int k = 0; k < 3; k++)
            {
                float u = k * Mathf.PI * 2 / 3;
                var round = across * Mathf.Cos(u) + other * Mathf.Sin(u);
                points[f * 7 + k] = foot + round * thick * 0.5f;
                points[f * 7 + 3 + k] = belly + round * thick;
            }
            points[f * 7 + 6] = tip;
            for (int k = 0; k < 3; k++)
            {
                int a0 = f * 7 + k, a1 = f * 7 + (k + 1) % 3, b0 = a0 + 3, b1 = a1 + 3;
                (tris[t++], tris[t++], tris[t++]) = (a0, a1, b0); // outward, as Unity winds a front face
                (tris[t++], tris[t++], tris[t++]) = (a1, b1, b0);
                (tris[t++], tris[t++], tris[t++]) = (b0, b1, f * 7 + 6);
            }
        }
        var mesh = new Mesh { name = "Fly post tuft", vertices = points, triangles = tris };
        mesh.RecalculateNormals();
        var normals = mesh.normals;
        for (int i = 0; i < normals.Length; i++) normals[i] = (normals[i] + Vector3.down * (0.8f * Mathf.InverseLerp(0.2f, -1, points[i].y))).normalized;
        mesh.normals = normals;
        mesh.RecalculateBounds();
        return mesh;
    }
    float glinted, lureWakeIn;

    /// The blade meeting the sun (or the moon) at the eye: a short bright flash at each beat it turns through, irregular as the spoon is curved,
    /// strong at a twitch, slow on the pause. None in shade, none deep down, none at night without the moon. How spoons are seen 10 m off.
    void Glint(Vector3 at, float dt, bool held)
    {
        if (glints.Length == 0) return;
        float flash = 0;
        if (!held && lure.gameObject.activeInHierarchy)
        {
            var sunward = life ? life.Sunward : Vector3.zero;
            float light = sunward != Vector3.zero ? Weather.Now.Sun : 0;
            if (light <= 0 && day && day.moon && day.moon.isActiveAndEnabled && day.moon.transform.forward.y < -0.05f) (sunward, light) = (-day.moon.transform.forward, 0.12f * Weather.Now.Sun);
            float deep = waterAt - at.y;
            if (light > 0 && deep < 1.5f && !Shaded(at) && !Physics.Raycast(at + Vector3.up * Mathf.Max(0.05f, deep + 0.05f), sunward, 80))
            {
                var half = (sunward + (eye.position - at).normalized).normalized;
                // A curved blade gives back over some 30 degrees; both faces are bright metal.
                float face = Mathf.Abs(Vector3.Dot(half, lureTurn * (Minnowy ? Vector3.right : Vector3.up)));
                flash = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.86f, 0.97f, face)) * light * Mathf.Lerp(1, 0.35f, Mathf.Clamp01(deep / 1.5f)) * (Wooden ? 0.5f : 1);
            }
        }
        // It comes and goes within 0.05 to 0.1 s as the blade turns through.
        glinted = Mathf.Max(flash, glinted - dt / 0.06f);
        // Brighter with the distance, a little over life, so that the glare of it carries through the water's top as a real one's does to the eye.
        float far = Mathf.Max(1, Vector3.Distance(eye.position, at) / 4);
        foreach (var m in Minnowy ? flanks : glints) m.SetColor("_EmissiveColor", new Color(1, 0.97f, 0.9f) * (9 * far * glinted));
    }
    Day day => dayFound ? dayFound : dayFound = FindAnyObjectByType<Day>();
    Day dayFound;

    /// A lure running near the top pushes a small bulge and wake, and the line's way into the water cuts along it as it comes.
    void Wake(Vector3 at, float dt, bool held)
    {
        if (!life || held || !splashed || Sim.Stuck || (lureWakeIn -= dt) > 0) return;
        float deep = waterAt - at.y;
        if (moving < 0.35f || GroundAt(at) > waterAt - 0.08f) return;
        lureWakeIn = Random.Range(0.06f, 0.12f);
        var rings = life.Get<global::Rings>();
        var way = tip - at; way.y = 0;
        if (deep < 0.12f) rings.Cut(new Vector3(at.x, waterAt, at.z), way.normalized, Mathf.Min(moving, 2), 0.5f);
        var l = Sim.Line;
        for (int i = 1; i < l.Length; i++)
            if (l[i - 1].y > waterAt && l[i].y <= waterAt)
            {
                var cut = Vector3.Lerp(l[i - 1], l[i], (l[i - 1].y - waterAt) / Mathf.Max(l[i - 1].y - l[i].y, 1e-4f));
                if ((cut - at).sqrMagnitude > 0.25f) rings.Cut(cut, way.normalized, Mathf.Min(moving, 2), 0.3f);
                break;
            }
    }

    /// A fish turning away under the top: the swirl of Risers, seen and heard.
    void Swirl(Vector3 at, float reach)
    {
        if (life) life.Get<Rings>().Drop(at, reach, 0.45f);
        FishWater.Say(FishWater.Mark.Swirl, at, kg, 0.5f, true, 1, comer?.model);
    }

    void ShowChase(float dt)
    {
        bool seen = Following && Sim.Fish == FishState.None;
        if (Keeping && !seen) return;
        if (fish.gameObject.activeSelf != seen && Sim.Fish == FishState.None) fish.gameObject.SetActive(seen);
        if (!seen) return;
        fish.Veil(0, 0, 9, Way == Tackle.Fly && !Nymph ? -0.8f : 0); // from above a trout is its dark back, by day and in the evening: brighter than the bed (0.5 to 1.3 tried) it was a pale scrap. Over dark stones its shadow and the ring tell it
        if (chase != null) { leaving = chase.At; way = chase.Velocity; fish.Swim(chase.At, chase.State == ChaseState.Taken ? 0.8f : 0.15f, dt); return; }
        // Off and down until it cannot be made out any more.
        way = Vector3.Lerp(way, (leaving - eye.position).normalized * 2.2f + Vector3.down * 0.8f, 1 - Mathf.Exp(-5 * dt));
        leaving += way * dt;
        leaving.y = Mathf.Max(leaving.y, GroundAt(leaving) + 0.08f);
        fish.Swim(leaving, 0.6f, dt);
    }
    Vector3 leaving, way;
}
