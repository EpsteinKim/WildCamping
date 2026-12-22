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

    Transform net;
    bool netDown, netted;
    float netBlend, netUp;
    Vector3 lastHoop;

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
            Hint.Once("net", "큰 물고기는 뜰채로 뜹니다. F로 뜰채를 물에 담그고, 지친 물고기를 감아 와 대를 들어 뜰채 위로 이끄세요");
            Hint.Offer(netDown ? "오른쪽 버튼  감기        대를 들어 뜰채 위로        F  뜰채 거두기" : "F  뜰채 담그기");
            if (Controls.Pressed(Key.F)) { netDown = !netDown; Did?.Invoke(netDown ? TackleSound.NetIn : TackleSound.NetOut, hoop.Value); }
        }
        netBlend = Mathf.MoveTowards(netBlend, netDown ? 1 : 0, dt / 0.7f);
        Sim.Net = netDown && netBlend > 0.95f ? hoop : null;
        if (!net) return;
        // In the net: it comes up out of the water with the fish and is laid aside as the fish is taken in the arms.
        if (netted) netUp = Mathf.MoveTowards(netUp, 1, dt / 0.9f);
        if (netted && netUp >= 1) { netted = false; Did?.Invoke(TackleSound.NetLaid, NetGrip); } // laid aside: the pole down on the stones
        bool shown = netBlend > 0 || netted;
        net.gameObject.SetActive(shown);
        if (!shown) return;
        var grip = eye.TransformPoint(new Vector3(-0.22f, -0.32f, 0.5f));
        var level = Flat(Quaternion.Euler(0, -9, 0) * eye.forward).normalized;
        var held = (level + Vector3.up * 0.2f).normalized; // out of the water: held out before the angler at the height of the hand
        if (hoop is { } h) lastHoop = h;
        var into = (lastHoop - grip).normalized;
        var way = Vector3.Slerp(held, into, Mathf.SmoothStep(0, 1, netBlend));
        if (netted) way = Vector3.Slerp(way, held, Mathf.SmoothStep(0, 1, netUp));
        // The head turned away from the angler, and tipped about the yoke as far as the pole is steeper or flatter than its bend.
        var ahead = Flat(way).sqrMagnitude > 1e-4f ? Flat(way) : level;
        var turn = Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(Mathf.Asin(Mathf.Clamp(-way.y, -1, 1)) * Mathf.Rad2Deg - Bent, 0, 0);
        net.SetPositionAndRotation(grip - turn * GripEnd, turn);
        net.localScale = Vector3.one * (netted ? Mathf.Lerp(1, 0.9f, netUp) : 1);
    }

    /// The middle of the hoop in the water, at the end of the pole from the left hand and a little to the left; null where it cannot reach.
    Vector3? NetHoop()
    {
        var grip = eye.TransformPoint(new Vector3(-0.22f, -0.32f, 0.5f));
        float rim = waterAt + 0.015f, drop = (grip.y - rim) / NetPole;
        if (drop is < 0.1f or > 0.95f) return null; // the water out of reach below, or the angler standing in it to the chest
        var level = Flat(Quaternion.Euler(0, -9, 0) * eye.forward).normalized;
        var at = grip + level * (NetPole * Mathf.Sqrt(1 - drop * drop));
        // The hoop just out at the top of the water, where it is seen; the bag
        // hangs below, and in the shallows at the edge lies on the bottom.
        float bed = GroundAt(at);
        at.y = rim;
        return bed < waterAt - 0.14f ? at : null;
    }

    /// Landed: in the net it was.
    void Netted()
    {
        if (!Sim.NetOnly) return;
        (netted, netUp, netDown) = (true, 0, false);
        Did?.Invoke(TackleSound.Netted, lastHoop);
    }
}
