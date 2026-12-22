using UnityEngine;
using UnityEngine.InputSystem;

/// The landing net. A fish of a kilo and more is not swung out on the line: F (a face button on a pad) sinks the net in the water before the
/// angler, and the tired fish has to be reeled in and led over the hoop with the rod held up. Smaller fish come out as they always did,
/// and so does a heavy one where the net cannot reach the water (a high bank, the boat). Nothing before the landing changes (FishingSim.NetOnly).
public partial class Angler
{
    /// From this weight the line would not hold the fish lifted out.
    public const float NetKg = 1;
    // The model's grip end, from the middle of the hoop: its pole is bent up 40 degrees at the yoke (make_tackle.py).
    static readonly Vector3 GripEnd = new(0, 0.9642f, -1.3991f);
    static readonly float NetPole = GripEnd.magnitude, Bent = Mathf.Atan2(GripEnd.y, -GripEnd.z) * Mathf.Rad2Deg;

    Transform net, netBag;
    Material netCord, netRim;
    static readonly Color NetCordDry = new(0.5f, 0.47f, 0.36f), NetCordWet = new(0.27f, 0.26f, 0.2f);
    bool netDown, netted;
    float netBlend, netUp, netHang, netWet = -1;
    Vector3 lastHoop;
    Vector3? bagged; // where the fish lay in the bag when it was taken out of it; null when it came out on the line

    /// The net is in the left hand, 0 to 1 of the way into the water; the hands can take its grip.
    public float NetHeld => netted ? 1 - netUp * netUp : netBlend;
    /// The end of the net's pole, where the left hand holds it.
    public Vector3 NetGrip => net ? net.TransformPoint(GripEnd) : Vector3.zero;

    void Netting(float dt)
    {
        bool heavy = Sim.Fish == FishState.Hooked && kg >= NetKg && !Rower.Under && net;
        var hoop = heavy ? NetHoop() : null;
        Sim.NetOnly = hoop != null; // where the net cannot reach the water the fish comes out at the tip as before
        if (hoop == null) netDown = false;
        else if (Sim.Stamina < 0.4f && Flat(Sim.FishPosition - transform.position).magnitude < 10)
        {
            Hint.Once("net", "큰 물고기는 뜰채로: F로 담그고 감아 테 위로 이끄세요");
            Hint.Offer(netDown ? "오른쪽 버튼  감기        대를 들어 뜰채 위로        F  뜰채 거두기" : "F  뜰채 담그기");
            if (Controls.Pressed(Key.F)) { netDown = !netDown; Did?.Invoke(netDown ? TackleSound.NetIn : TackleSound.NetOut, hoop.Value); }
        }
        netBlend = Mathf.MoveTowards(netBlend, netDown ? 1 : 0, dt / 0.7f);
        Sim.Net = netDown && netBlend > 0.95f ? hoop : null;
        if (!net) return;
        // In the net: it comes up out of the water with the fish and is laid aside as the fish is taken in the arms.
        if (netted)
        {
            float was = netUp;
            netUp = Mathf.MoveTowards(netUp, 1, dt / 0.9f);
            if (was < 0.2f && netUp >= 0.2f) Did?.Invoke(TackleSound.Netted, net.position); // the weight of the fish comes out of the water
            if (netUp >= 1) netHang += dt; // held up a moment, dripping, before the fish is taken out
            if (life && netUp > 0.2f && Random.value < dt * 14) life.Get<Rings>().Drip(netBag.TransformPoint(Random.insideUnitCircle.x * 0.15f, -0.43f, Random.insideUnitCircle.y * 0.15f));
        }
        if (netted && netHang > 0.9f) { netted = false; Did?.Invoke(TackleSound.NetLaid, NetGrip); } // laid aside: the pole down on the stones
        // Wet from the water it was in, dark and shining, and dry again in a couple of minutes.
        float wet = netBlend > 0.9f || netted ? 1 : Mathf.Max(0, netWet - dt / 120);
        if (netCord && Mathf.Abs(wet - netWet) > 0.01f)
        {
            netWet = wet;
            netCord.SetColor("_BaseColor", Color.Lerp(NetCordDry, NetCordWet, wet));
            netCord.SetFloat("_Smoothness", Mathf.Lerp(0.15f, 0.7f, wet));
            netRim.SetFloat("_Smoothness", Mathf.Lerp(0.55f, 0.88f, wet));
        }
        bool shown = netBlend > 0 || netted;
        net.gameObject.SetActive(shown);
        if (!shown) return;
        var grip = eye.TransformPoint(new Vector3(-0.22f, -0.32f, 0.5f));
        var level = Flat(Quaternion.Euler(0, -9, 0) * eye.forward).normalized;
        var held = (level + Vector3.up * 0.2f).normalized; // out of the water: held out before the angler at the height of the hand
        if (hoop is { } h) lastHoop = h;
        var into = (lastHoop - grip).normalized;
        var way = Vector3.Slerp(held, into, Mathf.SmoothStep(0, 1, netBlend));
        // Lifted with the fish: out just over the water and towards the angler, the head about level, so that the bag hangs under it and the fish is seen in it.
        if (netted) way = Vector3.Slerp(way, (level - Vector3.up * 0.5f).normalized, Mathf.SmoothStep(0, 1, netUp));
        // The head turned away from the angler, and tipped about the yoke as far as the pole is steeper or flatter than its bend.
        var ahead = Flat(way).sqrMagnitude > 1e-4f ? Flat(way) : level;
        var turn = Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(Mathf.Asin(Mathf.Clamp(-way.y, -1, 1)) * Mathf.Rad2Deg - Bent, 0, 0);
        net.SetPositionAndRotation(grip - turn * GripEnd, turn);
        net.localScale = Vector3.one;
        if (netBag) netBag.localScale = new Vector3(1, netted ? 1 + Sag * Mathf.SmoothStep(0, 1, netUp * 3) : 1, 1); // the bag drawn down by the fish as it leaves the water
    }

    /// The middle of the hoop in the water, at the end of the pole from the left hand and a little to the left; null where it cannot reach.
    Vector3? NetHoop()
    {
        var grip = eye.TransformPoint(new Vector3(-0.22f, -0.32f, 0.5f));
        float rim = waterAt + 0.015f, drop = (grip.y - rim) / NetPole;
        if (drop is < 0.1f or > 0.95f) return null; // the water out of reach below, or the angler standing in it to the chest
        var level = Flat(Quaternion.Euler(0, -9, 0) * eye.forward).normalized;
        var at = grip + level * (NetPole * Mathf.Sqrt(1 - drop * drop));
        // The hoop just out at the top of the water, where it is seen; the bag hangs below.
        float bed = GroundAt(at);
        at.y = rim;
        return bed < waterAt - 0.22f ? at : null; // shallower, a tired fish lies on the stones short of it and cannot be drawn in: lifted at the tip as before
    }

    /// How much deeper the bag hangs with the fish in it: more for a heavier one.
    float Sag => Mathf.Lerp(0.15f, 0.4f, Mathf.InverseLerp(NetKg, 4, kg));

    /// The fish in the bag: across the hoop on its side, its middle at the bottom of the bag, the ends bent up by it. The snout, as Fish.Carry has it.
    (Vector3, Quaternion) InBag()
    {
        float depth = 0.43f * (netBag ? netBag.localScale.y : 1) - 0.06f;
        var middle = net.TransformPoint(0, -depth, -0.04f);
        return (middle - net.right * (fish.Length * 0.5f), Quaternion.LookRotation(-net.right, net.forward));
    }

    /// Landed: in the net it was.
    void Netted()
    {
        bagged = null;
        if (!Sim.NetOnly) return;
        (netted, netUp, netHang, netDown) = (true, 0, 0, false);
    }
}
