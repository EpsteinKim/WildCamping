using UnityEngine;
using UnityEngine.InputSystem;

/// The landing net, for a fish of a kilo and more, if the angler wants it: F (a face button on a pad) sinks the net in the water before the
/// angler, and the tired fish is reeled in and led over the hoop with the rod held up. Without the net sunk every fish comes out at the tip as it
/// always did, and so where the net cannot reach the water (a high bank, the boat). Nothing before the landing changes (FishingSim.NetOnly).
public partial class Angler
{
    /// From this weight the net is offered.
    public const float NetKg = 1;
    // The model's grip end, from the middle of the hoop: its pole is bent up 40 degrees at the yoke (make_tackle.py).
    static readonly Vector3 GripEnd = new(0, 0.9642f, -1.3991f), Yoke = new(0, 0, -0.25f);
    static readonly float NetPole = GripEnd.magnitude, Bent = Mathf.Atan2(GripEnd.y, -GripEnd.z) * Mathf.Rad2Deg;

    Transform net, netBag;
    Material netCord, netRim;
    static readonly Color NetCordDry = new(0.62f, 0.62f, 0.5f), NetCordWet = new(0.45f, 0.46f, 0.36f);
    bool netDown, netted;
    float netBlend, netUp, netWet = -1, fetching;
    Vector3 lastHoop;
    static readonly int NetAtId = Shader.PropertyToID("_NetAt");

    /// The left hand is on the net: from the moment it is fetched, but not while it winds, until it goes over to the fish.
    public bool OnNet => netted ? netUp < Taken || TailFirst && !InHand : netBlend > 0 && (Leads || unwound >= Lull);
    /// The last two metres: nobody winds any more, the raised rod leads the spent fish over the hoop and the left hand has the pole (youtube efl1nLhFZ-0, 45 to 56 s). The button is the same.
    /// Off again as it runs.
    public bool Leads { get; private set; }
    float netLead; // 0 to 1: the rod hand out to the side and back, out of the way
    /// 0 to 1: the fish that is led rolls up to the top and lies there on its side, pale flank up (same recording, 52 to 55 s). Only drawn there: the sim leads it a hand's breadth under.
    public float Topped { get; private set; }
    Vector3 ledAt;
    /// From the key until the hoop is in the water: one hand cannot fetch the net and wind.
    bool Fetching => netDown && Sim.Net == null && fetching < 1.5f;
    /// Set by Hands: the hand has all but reached the pole.
    [System.NonSerialized] public bool Poled;
    /// Where on the pole it holds, looking towards the hoop.
    public Pose NetHold { get; private set; }
    /// The fish is tired and the net within its reach: what to do is said here, not by the guide.
    public bool Nets { get; private set; }
    const float Lull = 0.4f; // seconds without winding until the hand goes back to the net
    Vector3 slid; // from its place in the bag to where it was when it came over the hoop: it slides in, or it leapt half a metre in one frame
    float unwound = 1, netHip;
    float stoop;
    float netHeld = NetPole; // from the hoop to the hand along the pole: less than all of it in deep water (NetReach)
    /// How far the hand on the pole is lowered now, on its way to NetBend.
    public float Stoop => stoop;
    Vector3 lastRaised, lastArm;

    void Netting(float dt)
    {
        Nets = false;
        bool heavy = Sim.Fish == FishState.Hooked && kg >= NetKg && !Rower.Under && net;
        var hoop = heavy ? NetHoop() : null;
        if (hoop == null) netDown = false;
        if (!heavy) Hint.Drop(NetWords, "net"); // landed or lost: the net is no longer to be had
        else if (hoop is { } place && (netDown || Sim.Stamina < 0.4f && Flat(Sim.FishPosition - transform.position).magnitude < 10)) // once sunk it can always be taken back
        {
            Nets = true;
            // Once, while it can be done: shown at once, not queued for later, when it may no longer apply.
            if (!netDown && Hint.First("net")) Hint.Explain(NetWords);
            if (netDown) Hint.Drop("물고기가 걸렸다!", "hooked"); // the reel is told by the offer under the net now
            Hint.Offer(netDown ? "오른쪽 버튼  뜰채 위로 끌어오기        F  뜰채 거두기" : "지쳐서 가까이 왔다   F  뜰채 담그기");
            if (Controls.Pressed(Key.F)) { netDown = !netDown; Did?.Invoke(netDown ? TackleSound.NetIn : TackleSound.NetOut, hoop.Value); }
        }
        // Only with the net on its way down or in the water: not sunk, or put away again, the fish comes out at the tip as before.
        Sim.NetOnly = netDown;
        // It waits behind the shoulder until the hand has been there for it: it came round into view by itself, and the hand closed on it only over the water.
        fetching = netDown && netBlend > 0 ? fetching + dt : 0;
        if (!netDown || netBlend == 0 || Poled || fetching > 0.8f) netBlend = Mathf.MoveTowards(netBlend, netDown ? 1 : 0, dt / Gear.Dips);
        // To another side of a stone it is drawn through the water in some 0.3 s. Only the turn aside is eased: turning and walking it does not trail behind.
        if (hoop is { } h)
        {
            netTurn = netBlend > 0 ? Mathf.SmoothDamp(netTurn, netAside, ref netTurning, 0.1f, Mathf.Infinity, dt) : netAside;
            hoop = lastHoop = Grip + Quaternion.Euler(0, netTurn - netAside, 0) * (h - Grip);
            netHeld = Mathf.Min(NetPole, (h - Grip + Vector3.up * NetBend).magnitude);
        }
        Sim.Net = netDown && netBlend > 0.95f ? hoop : null; // where it is seen, or the fish would come up beside it
        if (!net) return;
        // In the net: it comes up out of the water with the fish, as fast as the fish does, and drops away as the hands take the fish.
        if (netted)
        {
            float was = netUp;
            netUp = Mathf.MoveTowards(netUp, InHand || Keeping || Kneeling || Sim.Fish != FishState.Landed ? 1 : Taken, dt / (Big ? 1.9f : 1.1f) * (netHip > 0 ? 0.3f : 1)); // hardly up before the hand is back from the reel, or the net rises by itself
            if (was < 0.15f && netUp >= 0.15f) Did?.Invoke(TackleSound.Netted, net.position); // the weight of the fish comes out of the water
            if (life && netUp > 0.15f && netUp < Taken && Random.value < dt * 14) life.Get<Rings>().Drip(netBag.TransformPoint(Random.insideUnitCircle.x * 0.15f, -0.43f * netBag.localScale.y, Random.insideUnitCircle.y * 0.15f));
        }
        if (netted && (Keeping || Kneeling)) netUp = Mathf.Max(netUp, Taken); // the fish is already on its way elsewhere
        if (netted && netUp >= 1) { netted = false; Did?.Invoke(TackleSound.NetLaid, Grip); Gear.Used(Gear.Thing.Net); } // laid aside: the pole down on the stones
        Leads = netBlend >= 1 && !netted && Sim.Fish == FishState.Hooked && Sim.Stamina <= 0.2f && Flat(Sim.FishPosition - lastHoop).magnitude < (Leads ? 2.6f : 2);
        netLead = Mathf.MoveTowards(netLead, Leads || netted ? 1 : 0, dt / 0.6f);
        float under = Topped;
        Topped = Mathf.MoveTowards(Topped, Leads ? 1 : 0, dt / 0.6f);
        if (life && under < 1 && Topped == 1) life.Get<Rings>().Drop(new Vector3(Sim.FishPosition.x, waterAt, Sim.FishPosition.z), 0.8f + fish.Length, 1); // it rolls over at the top
        // Winding takes the left hand. It leaves the end of the pole against the hip, under the forearm; the hoop stays where it is.
        unwound = Reel && netBlend > 0 && !Leads ? 0 : unwound + dt;
        netHip = Mathf.MoveTowards(netHip, netBlend >= 1 && !netted && !Leads && unwound < Lull + 0.2f ? 1 : 0, dt / 0.4f);
        // Wet from the water it was in, dark and shining, and dry again in a couple of minutes.
        float wet = netBlend > 0.9f || netted ? 1 : Mathf.Max(0, netWet - dt / 120);
        if (netCord && Mathf.Abs(wet - netWet) > 0.01f)
        {
            netWet = wet;
            Mesh(Color.Lerp(NetCordDry, NetCordWet, wet));
            netCord.SetFloat("_Smoothness", Mathf.Lerp(0.15f, 0.7f, wet));
            netRim.SetFloat("_Smoothness", Mathf.Lerp(0.55f, 0.88f, wet));
        }
        stoop = Mathf.MoveTowards(stoop, netBlend > 0 && (hoop != null || netted) ? NetBend : 0, dt * 1.2f);
        bool shown = netBlend > 0 || netted;
        net.gameObject.SetActive(shown);
        Shader.SetGlobalVector(NetAtId, new Vector4(lastHoop.x, lastHoop.y, lastHoop.z, 0.25f * (netted ? Mathf.Clamp01(1 - 3 * netUp) : netBlend))); // the water draws it unbroken
        if (!shown) { netHip = 0; return; }
        var turned = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        // The bag drawn down by the fish as it leaves the water, half resting on the thighs when it is held there, and empty again once the hands have it.
        if (netBag) netBag.localScale = new Vector3(1, Mathf.MoveTowards(netBag.localScale.y, netted && !InHand ? 1 + Sag * Mathf.SmoothStep(0, 1, netUp * 3) * (1 - 0.7f * Mathf.SmoothStep(0, 1, netUp / Taken)) : 1, dt * 1.5f), 1);
        if (netted) { Raise(turned); return; }

        float t = Mathf.SmoothStep(0, 1, netBlend);
        // From behind the left shoulder round to the front and down on the water; the hand comes up from beside the hip.
        var grip = Grip + turned * new Vector3(-0.2f, -0.35f, -0.3f) * (1 - t) + Vector3.down * (stoop * t);
        var into = (lastHoop - Vector3.Lerp(grip, Hip(turned), Mathf.SmoothStep(0, 1, netHip))).normalized;
        var held = turned * new Vector3(-0.35f, 0.2f, 0.9f).normalized;
        var way = Vector3.Slerp(Vector3.Slerp(turned * new Vector3(-0.85f, 0.25f, -0.45f).normalized, held, t), Vector3.Slerp(held, into, t), t);
        PutNet(netHip > 0 ? lastHoop - way * NetPole : grip - way * (NetPole - netHeld), way);
        HoldPole(grip);
    }

    /// Where the end of the pole rests against the hip, the hoop where it is in the water. Held further down, its end is under the arm already and it stays there.
    Vector3 Hip(Quaternion turned)
    {
        var hip = eye.position + turned * new Vector3(-0.27f, 0, 0.12f);
        float off = Mathf.Min(Flat(lastHoop - hip).magnitude, NetPole * 0.97f);
        return Vector3.Lerp(Grip + Vector3.down * stoop, lastHoop - Flat(lastHoop - hip).normalized * off + Vector3.up * Mathf.Sqrt(NetPole * NetPole - off * off), Mathf.InverseLerp(0.85f, 1, netHeld / NetPole));
    }

    /// Up with the fish in it: the left hand slides down the pole towards the hoop, as one does with a weight in it, and the pole goes back past the hip.
    void Raise(Quaternion turned)
    {
        float up = Mathf.SmoothStep(0, 1, netUp / Taken), off = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Taken, 1, netUp));
        if (netUp <= Taken)
        {
            // Before the belt, where the other hand reaches down into the bag; held still until it has the fish.
            lastRaised = Vector3.Lerp(lastHoop, eye.position + turned * new Vector3(-0.02f, -0.47f, 0.42f), up);
            // From the hip, where winding left the pole, as from the hand: at once in the hand it would throw the bag and the fish 17 cm aside. The pole soon
            // lies low, or its end swings past the eyes as the hand slides down it.
            var from = Vector3.Lerp(Grip + Vector3.down * stoop, Hip(turned), Mathf.SmoothStep(0, 1, netHip)) - lastHoop;
            lastArm = Vector3.Slerp(from.normalized, turned * new Vector3(-0.58f, 0.2f, -0.79f), Mathf.SmoothStep(0, 1, up * 2)) * Mathf.Lerp(from.magnitude, 0.4f, up);
        }
        // Laid aside from wherever it was: the fish may be kept before the net is all the way up.
        // Down first and then aside, or the side of the bag is drawn across the fish.
        var hoop = lastRaised + turned * new Vector3(-0.5f * off, -1.1f, -0.1f * off) * off;
        var hand = hoop + lastArm;
        var way = (hoop - hand).normalized;
        PutNet(hoop - way * NetPole, way);
        HoldPole(hand);
    }

    /// On the pole itself where it passes nearest to `hand`. It is bent at the yoke: the straight line from its end to the middle of the hoop runs up to 8 cm beside it.
    void HoldPole(Vector3 hand)
    {
        Vector3 yoke = net.TransformPoint(Yoke), pole = net.TransformPoint(GripEnd) - yoke;
        float length = pole.magnitude;
        pole /= length;
        NetHold = new(yoke + pole * Mathf.Clamp(Vector3.Dot(hand - yoke, pole), 0.15f, length - 0.11f), Quaternion.LookRotation(-pole, Vector3.up));
    }

    /// The pole's end at a place and the pole along `way`. The head is turned away from the angler, and tipped about the yoke as far as the pole is steeper or flatter than its bend.
    void PutNet(Vector3 end, Vector3 way)
    {
        var turn = Quaternion.LookRotation(Flat(way).sqrMagnitude > 1e-4f ? Flat(way) : Flat(eye.forward), Vector3.up) * Quaternion.Euler(Mathf.Asin(Mathf.Clamp(-way.y, -1, 1)) * Mathf.Rad2Deg - Bent, 0, 0);
        net.SetPositionAndRotation(end - turn * GripEnd, turn);
    }

    /// Where the left hand holds the end of the pole before it bends down (Stoop); the pitch of the view does not move it.
    Vector3 Grip => eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * NetReach.Hand;

    /// The middle of the hoop in the water, at the end of the pole from the left hand and a little to the left, or beside a stone that lies there; null
    /// where it cannot reach. Free of the pitch of the view: looking up or down does not move it, turning and walking do.
    Vector3? NetHoop()
    {
        var grip = Grip;
        (NetBend, netDeep) = (0, float.NaN);
        if (NetReach.Hoop(grip, waterAt + 0.015f, Flat(Quaternion.Euler(0, NetReach.Aside, 0) * eye.forward).normalized, NetPole, out float bend, netDown) is not { } ahead) return null;
        NetBend = bend;
        // Shallower, a tired fish lies on the stones short of it and cannot be drawn in: lifted at the tip as before. Once sunk, a step on does not take it out.
        float least = netDown ? 0.12f : 0.22f;
        // Once in the water it stays on the side it was put, as long as there is room.
        for (int i = netDown ? -1 : 0; i < Asides.Length; i++)
        {
            float aside = i < 0 ? netAside : Asides[i];
            var at = grip + Quaternion.Euler(0, aside, 0) * (ahead - grip);
            float deep = Room(at, least);
            if (float.IsNaN(netDeep) || deep > least) (netAt, netDeep) = (at, deep);
            if (deep <= least) continue;
            netAside = aside;
            return at;
        }
        return null;
    }

    static readonly float[] Asides = { 0, 10, -10, 20, -20 }; // degrees; to the right first, where the rod's tip is
    static readonly Vector3[] Rim = System.Array.ConvertAll(new[] { -1, 0, 4, 2, 6, 1, 3, 5, 7 }, i => i < 0 ? Vector3.zero : Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 0.25f); // with four sides only, a stone's corner came in between
    float netAside, netTurn, netTurning, netDeep; // the side it belongs on, and how far it has come there
    Vector3 netAt;

    /// How deep the water is over the bed and over any stone or log under the hoop, which the terrain does not know; no deeper than `least` is all that is asked.
    float Room(Vector3 at, float least)
    {
        float deep = waterAt - GroundAt(at);
        for (int i = 0; i < Rim.Length && deep > least; i++)
            if (Physics.Raycast(at + Rim[i] + Vector3.up * 3, Vector3.down, out var hit, 3.25f, ~(1 << Bather.Water), QueryTriggerInteraction.Ignore) && hit.collider is not (TerrainCollider or CharacterController))
                deep = Mathf.Min(deep, waterAt - hit.point.y);
        return deep;
    }

    const string NetWords = "F로 뜰채를 담가 큰 물고기를 뜰 수도 있습니다";

    /// Where NetHoop put the hoop last, or why it could not: for the plays that check it.
    public string NetWhy => float.IsNaN(netDeep) ? $"none: the hand {Grip.y - waterAt:0.00} m over the water, out of reach even bent"
        : $"{(netDeep > (netDown ? 0.12f : 0.22f) ? "at" : "none: too shallow at")} {netAt}, water {netDeep:0.00} m deep there, bent {NetBend:0.00}, aside {netAside:0}";

    /// How far down the angler bends to put the net in, in metres: from a rock or a high bank the hand goes lower (NetReach).
    public float NetBend { get; private set; }

    /// How much deeper the bag hangs with the fish in it: more for a heavier one.
    float Sag => Mathf.Lerp(0.15f, 0.4f, Mathf.InverseLerp(NetKg, 4, kg));

    /// The fish in the bag: across the hoop on its side, its middle at the bottom of the bag, the ends bent up by it. The snout, as Fish.Carry has it.
    (Vector3, Quaternion) InBag()
    {
        float depth = 0.43f * (netBag ? netBag.localScale.y : 1) - 0.06f;
        var middle = net.TransformPoint(0, -depth, -0.04f);
        // Raised, its tail points to the right and away, however the net is turned: so the right arm comes to it from the side and does not cover it.
        var across = Vector3.Slerp(net.right, Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.9f, 0, 0.43f), Mathf.SmoothStep(0, 1, netUp / Taken));
        return (middle - across * (fish.Length * 0.5f), Quaternion.LookRotation(-across, Vector3.Cross(across, net.up)));
    }

    /// Landed: in the net it was.
    void Netted()
    {
        (netted, netUp, netDown, lastRaised) = (true, 0, false, lastHoop);
        slid = fish.transform.position - InBag().Item1;
    }
}
