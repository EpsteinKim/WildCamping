using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// The willow hoop (Gear.Thing.Hoop, Hoops) that lies on the water before the camp to be cast into. Its cord goes round a stone out there and back to a stake on the bank: hauled hand over hand, it moves out or in.
/// Every cast meant for it is told by how much it missed. It is only a mark on the water: fish and line do not know of it.
public class HoopAfloat : Chore
{
    const float Hauls = 4, Least = 2.2f, Near = 4.5f, Hand = 2.4f; // m/s it moves; s at the cord at least; m from the stake a cast is thrown from, and the stake is reached from
    const float Thick = 0.013f, Lay = 0.017f; // m: of one osier, and how far it lies from the middle of the three

    Angler angler;
    Wildlife life;
    Transform stake, hoop, grip, other, shown;
    readonly GameObject[] cloths = new GameObject[3];
    HandHold onCord, onCord2;
    LineRenderer cord;
    Vector3 over;
    bool found, down, came;
    float t = -1, lasts, from, far;
    Glow.Shape mark;

    public override bool Busy => t >= 0;
    public Vector3? Stake => stake && stake.gameObject.activeSelf ? stake.position : null;
    /// For the hands that cast at it in a check.
    public Vector3 Middle => hoop.position;
    Vector3 At(float metres) => stake.position + over * metres;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        angler = GetComponent<Angler>();
        Gear.Changed -= Stand; Gear.Changed += Stand;
        if (angler) { angler.Did -= Down; angler.Did += Down; }
        Save.Part("hoop", Hoops.Keep, kept => { Hoops.Restore(kept); t = -1; Stand(); Rest(); });
        Stand();
    }

    void OnDestroy() { Gear.Changed -= Stand; if (angler) angler.Did -= Down; }

    /// The fly has its own word for coming down; float and lure are watched (Tick).
    void Down(TackleSound what, Vector3 at) { if (what == TackleSound.FlyDown) Judge(at); }

    // ---- the thing itself

    void Stand()
    {
        if (!this) { Gear.Changed -= Stand; return; } // of a world left behind
        bool made = Gear.Level(Gear.Thing.Hoop) > 0;
        if (made && !found && Bankside.Find(camper, out var at, out over)) { found = true; PutUp(at); }
        if (!found) return;
        stake.gameObject.SetActive(made); hoop.gameObject.SetActive(made); cord.gameObject.SetActive(made);
        if (made) { Tie(); Rest(); }
    }

    void PutUp(Vector3 at)
    {
        stake = new GameObject("Stake of the hoop").transform;
        stake.SetPositionAndRotation(at, Quaternion.LookRotation(over));
        var wood = Wood;
        Angler.Small("Stake", Tube.Along(new[] { new Vector3(0, -0.15f, 0), new Vector3(0.004f, 0.2f, -0.01f), new Vector3(-0.003f, 0.5f, -0.035f), new Vector3(0, 0.78f, -0.07f) }, k => 0.026f - 0.005f * k, 10), wood, stake).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
        var turns = new Vector3[70];
        for (int i = 0; i < turns.Length; i++) { float a = i / 69f * 10 * Mathf.PI; turns[i] = new Vector3(Mathf.Cos(a) * 0.027f, 0.6f + 0.045f * i / 69f, -0.046f + Mathf.Sin(a) * 0.027f); }
        Angler.Small("Cord round the stake", Tube.Along(turns, _ => 0.004f, 5), Rope, stake);
        hoop = Woven(null, true);
        foreach (var r in hoop.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        cord = new GameObject("Cord of the hoop").AddComponent<LineRenderer>();
        (cord.positionCount, cord.widthMultiplier, cord.sharedMaterial, cord.shadowCastingMode) = (14, 0.008f, Rope, ShadowCastingMode.Off);
        Anchoring.Twist(cord);
        grip = new GameObject("On the hoop's cord").transform;
        other = new GameObject("Further along the hoop's cord").transform;
        onCord = new HandHold(grip, Vector3.zero, Vector3.right, new Vector3(0, 1, 0.1f), 0.006f) { Tucked = true };
        onCord2 = new HandHold(other, Vector3.zero, Vector3.right, new Vector3(0, 1, 0.1f), 0.006f) { Tucked = true };
    }

    /// Peeled osiers, paler than those of the trap: it has to be found on dark water 15 m off.
    Material Wood
    {
        get
        {
            if (peeled) return peeled;
            if (!TryGetComponent<Trap>(out var trap) || !trap.Willow) return peeled = angler.Stained(new Color(0.62f, 0.5f, 0.33f), 0.2f);
            peeled = new Material(trap.Willow) { name = "peeled osier" };
            peeled.SetColor("_BaseColor", trap.Willow.GetColor("_BaseColor") * new Color(2.2f, 2.1f, 1.85f, 1));
            return peeled;
        }
    }
    Material peeled;
    Material Rope => TryGetComponent<Anchoring>(out var anchor) && anchor.rope ? anchor.rope : angler.Stained(new Color(0.4f, 0.33f, 0.22f), 0.1f);

    /// For the hands that make it (Making): without the cloths.
    public Transform Look() { if (shown) Pot.Discard(shown.gameObject); shown = Woven(transform, false); shown.gameObject.SetActive(false); return shown; }

    /// Three osiers laid round each other into a ring, tied in four places; the ends stand off a little where they were tucked in. In its own plane x and z, its middle the origin.
    Transform Woven(Transform parent, bool dressed)
    {
        var all = new GameObject("Willow hoop").transform;
        all.SetParent(parent, false);
        const int steps = 132, turns = 11;
        Vector3 Rim(float a, float r, float y) => new(Mathf.Cos(a) * (Hoops.Wide + r), y, Mathf.Sin(a) * (Hoops.Wide * 0.97f + r));
        var rods = new List<CombineInstance>();
        for (int s = 0; s < 3; s++)
        {
            var path = new Vector3[steps + 6];
            for (int i = 0; i < path.Length; i++)
            {
                float a = (i - 3) * 2 * Mathf.PI / steps + s * 2.1f, w = a * turns + s * 2 * Mathf.PI / 3, end = Mathf.Max(0, Mathf.Abs(i - path.Length / 2f) - steps / 2f) / 3;
                path[i] = Rim(a, Mathf.Cos(w) * Lay + 0.006f * Mathf.Sin(a * 3 + s) + 0.02f * end, Mathf.Sin(w) * Lay + 0.012f * end);
            }
            rods.Add(new CombineInstance { mesh = Tube.Along(path, k => Thick * (1.1f - 0.35f * k), 7), transform = Matrix4x4.identity });
        }
        var mesh = new Mesh { name = "Osiers" };
        mesh.CombineMeshes(rods.ToArray());
        foreach (var r in rods) Pot.Discard(r.mesh);
        Angler.Small("Osiers", mesh, Wood, all);
        var ties = new List<CombineInstance>();
        for (int k = 0; k < 4; k++) ties.Add(new CombineInstance { mesh = Wrap(k * Mathf.PI / 2, 0.05f, 6, 0.0042f), transform = Matrix4x4.identity });
        var bound = new Mesh { name = "Ties" };
        bound.CombineMeshes(ties.ToArray());
        foreach (var r in ties) Pot.Discard(r.mesh);
        Angler.Small("Ties", bound, Rope, all);
        // Bands of white birch bark on the far side and the two flanks: what is seen of it at dusk with no guide ring.
        var bands = new List<CombineInstance>();
        foreach (int a in new[] { 22, 67, 113, 158, -22, -158 }) 
        {
            // One turn of bark drawn tight round all three rods, its two edges standing off a little.
            var along = new Vector3[9];
            for (int i = 0; i < along.Length; i++) along[i] = Rim(a * Mathf.Deg2Rad + (i / 8f - 0.5f) * 0.15f / Hoops.Wide, 0, 0);
            bands.Add(new CombineInstance { mesh = Tube.Along(along, k => Lay + Thick * (1.12f + 0.25f * Mathf.Pow(Mathf.Abs(2 * k - 1), 6)), 12), transform = Matrix4x4.identity });
        }
        var barks = new Mesh { name = "Birch bark" };
        barks.CombineMeshes(bands.ToArray());
        foreach (var r in bands) Pot.Discard(r.mesh);
        Angler.Small("Birch bark", barks, angler.Stained(new Color(0.74f, 0.71f, 0.64f), 0.2f), all);
        if (!dressed) return all;
        // Each strip a broad wrapping and a tail that lies out along the water, far enough from each other to be counted from the bank.
        var dyes = new[] { new Color(0.5f, 0.05f, 0.035f), new Color(0.06f, 0.16f, 0.42f), new Color(0.72f, 0.48f, 0.07f) };
        for (int k = 0; k < 3; k++)
        {
            float a = -Mathf.PI / 2 + (k - 1) * 0.75f; // on the side towards the bank
            var cloth = new List<CombineInstance> { new() { mesh = Wrap(a, 0.13f, 4, 0.019f, 0.3f), transform = Matrix4x4.identity } };
            var tail = new Vector3[9];
            for (int i = 0; i < tail.Length; i++) tail[i] = Rim(a + 0.06f + 0.012f * Mathf.Sin(i * 1.1f + k), 0.03f + i * 0.022f, 0.036f - 0.003f * i + 0.006f * Mathf.Sin(i * 1.4f + k));
            cloth.Add(new CombineInstance { mesh = Tube.Along(tail, _ => 0.024f, 6, 0.12f), transform = Matrix4x4.identity });
            var dyed = new Mesh { name = "Strip of cloth" };
            dyed.CombineMeshes(cloth.ToArray());
            foreach (var r in cloth) Pot.Discard(r.mesh);
            cloths[k] = Angler.Small("Strip of cloth", dyed, angler.Stained(dyes[k], 0.15f), all);
        }
        return all;

        Mesh Wrap(float at, float wide, int times, float thick, float flat = 1)
        {
            var path = new Vector3[times * 10 + 1];
            for (int i = 0; i < path.Length; i++) { float u = i / (path.Length - 1f), w = u * times * 2 * Mathf.PI, r = Lay + Thick + thick * 0.4f; path[i] = Rim(at + (u - 0.5f) * wide / Hoops.Wide, Mathf.Cos(w) * r, Mathf.Sin(w) * r); }
            return Tube.Along(path, _ => thick, 6, flat);
        }
    }

    void Tie() { for (int i = 0; i < 3; i++) if (cloths[i]) cloths[i].SetActive(i < Hoops.Learnt); }

    /// Where it belongs when nobody hauls.
    void Rest()
    {
        if (!found) return;
        far = Hoops.At < 0 ? 0 : Hoops.Far[Hoops.At];
        Lie();
    }

    /// On the bank it leans on its stake; on the water it goes up and down with it.
    void Lie()
    {
        float lean = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0, 3.5f, far));
        var flat = At(Mathf.Max(far, 0.1f));
        float level = 0;
        if (Application.isPlaying && far > 3 && (life || (life = FindAnyObjectByType<Wildlife>())) && (flat - eye.position).sqrMagnitude < 70 * 70) level = life.WaterAt(flat);
        flat.y = Mathf.Max(level + 0.012f, Bankside.Height(camper.ground, flat) + 0.03f);
        float now = Application.isPlaying ? Time.time : 0;
        var swims = Quaternion.Euler(1.1f * Mathf.Sin(now * 1.3f), far * 4 + 8 * Mathf.Sin(now * 0.11f), 1.1f * Mathf.Sin(now * 1.07f + 1));
        var side = Quaternion.LookRotation(over) * new Vector3(0, 0, -0.16f);
        var leans = stake.position + side + Vector3.up * (Hoops.Wide * 0.94f);
        leans.y = Mathf.Max(leans.y, Bankside.Height(camper.ground, leans) + Hoops.Wide * 0.96f);
        hoop.SetPositionAndRotation(Vector3.Lerp(flat, leans, lean), Quaternion.Slerp(Quaternion.LookRotation(over) * swims, Quaternion.LookRotation(over) * Quaternion.Euler(-76, 0, 0), lean));
        Lead();
    }

    /// The cord: from the stake, through the hands while they haul, into the water and under it.
    void Lead()
    {
        var top = stake.TransformPoint(0, 0.62f, -0.02f);
        var dips = At(4.5f); dips.y = -0.25f;
        bool hauls = Busy;
        int n = cord.positionCount;
        for (int i = 0; i < n; i++)
        {
            float k = i / (n - 1f);
            Vector3 p;
            if (!hauls) p = Vector3.Lerp(top, dips, k) + Vector3.down * (0.25f * Mathf.Sin(Mathf.PI * k));
            else
            {
                var (upper, lower) = grip.position.y > other.position.y ? (grip.position, other.position) : (other.position, grip.position);
                p = i < 5 ? Vector3.Lerp(top, upper, i / 5f) + Vector3.down * (0.22f * Mathf.Sin(Mathf.PI * i / 5f)) : i == 5 ? upper : i == 6 ? lower : Vector3.Lerp(lower, dips, (i - 6f) / (n - 7));
            }
            cord.SetPosition(i, p);
        }
    }

    // ---- the cord in the hands

    bool Here(float within) => found && stake.gameObject.activeSelf && Vector3.ProjectOnPlane(stake.position - transform.position, Vector3.up).sqrMagnitude < within * within;

    bool Reached()
    {
        if (Busy || Rower.Under || !Here(Hand) || walker.HandsFull || angler && (angler.Thrown || angler.LineOut || angler.Engaged)) return false;
        var to = stake.position + Vector3.up * 0.5f - eye.position;
        return Vector3.Angle(to, eye.forward) < 24;
    }

    public override string Offer(CampSpot spot)
    {
        if (spot || !Reached()) return "";
        int next = Hoops.Next;
        return next < 0 ? "E  고리 거둬들이기" : Hoops.At < 0 ? $"E  고리를 {Hoops.Far[next]} m 앞에 띄우기" : $"E  고리를 {Hoops.Far[next]} m로 보내기";
    }

    public override void Use(CampSpot spot)
    {
        if (spot || !Reached()) return;
        from = far;
        Hoops.Move(Hoops.Next);
        float to = Hoops.At < 0 ? 0 : Hoops.Far[Hoops.At];
        (t, lasts) = (0, Mathf.Max(Least, Mathf.Abs(to - from) / Hauls));
    }

    public override void Tick(float dt, Press press)
    {
        if (!found || !stake.gameObject.activeSelf) return;
        if (Busy) Haul(dt);
        else if ((stake.position - transform.position).sqrMagnitude < 70 * 70) Lie();
        if (Hoops.At < 0 || !angler) return;
        // Where it came down, once: a rig that is wound in and thrown again is another cast.
        bool wet = angler.isActiveAndEnabled && angler.Way != Tackle.Fly && angler.InWater && angler.Sim is { Fish: FishState.None };
        if (wet && !down && !Busy) Judge(angler.Sim.FloatPosition);
        down = wet || angler.InWater;
        // The ring of light the guide lays on it, for the eye that looks for a hoop 15 m off and by night.
        if (Settings.Now.guide > 0 && Here(Near) && !Busy && !angler.Engaged && !angler.Laid) mark = Glow.At(hoop.position + Vector3.up * 0.06f, Hoops.Wide, Glow.Warm, 0.2f, -1.3f, mark);
    }

    void Judge(Vector3 at)
    {
        if (Hoops.At < 0 || !Here(Near) || Rower.Under) return;
        var eyes = Vector3.ProjectOnPlane(hoop.position - transform.position, Vector3.up); // as it looks from where one stands, not from the stake
        var off = Vector3.ProjectOnPlane(at - hoop.position, Vector3.up);
        float beyond = Vector3.Dot(off, eyes.normalized), right = Vector3.Dot(off, Vector3.Cross(Vector3.up, eyes.normalized));
        if (!Hoops.Aimed(beyond, right)) return;
        Hint.Say(Hoops.Cast(beyond, right, angler.Way != Tackle.Fly, out bool tied));
        if (tied) Tie();
    }

    void Haul(float dt)
    {
        t += dt;
        float k = Ease(0.35f, lasts - 0.1f, t);
        far = Mathf.Lerp(from, Hoops.At < 0 ? 0 : Hoops.Far[Hoops.At], k);
        // Hand over hand: while one draws, the other reaches down. At the height of the hips, the cord coming up out of the water.
        float turn = Mathf.Max(0, t - 0.3f) * 1.9f;
        Reach(grip, onCord, turn % 2, new(-0.07f, -0.56f, 0.62f), new(-0.2f, -0.34f, 0.3f));
        Reach(other, onCord2, (turn + 1) % 2, new(0.05f, -0.56f, 0.62f), new(0.16f, -0.34f, 0.3f));
        Lie();
        camper.Held[0] = onCord;
        camper.Held[1] = onCord2;
        if (t < lasts) return;
        t = -1;
        Rest();
        if (Hoops.At < 0) return;
        Hint.Say(angler && angler.Way == Tackle.Fly ? "고리가 떴다. 여기 서서 다섯 번 던져 보세요. 세 번 들어가면 익힌 것입니다"
            : "왼쪽 버튼을 누르고 있다가, 하늘색 고리가 버들 고리와 겹치면 놓으세요. 다섯 번에 세 번이면 됩니다");

        void Reach(Transform hand, HandHold hold, float p, Vector3 low, Vector3 drawn)
        {
            var frame = Quaternion.Euler(0, eye.eulerAngles.y, 0);
            float s = p < 1 ? p : Mathf.SmoothStep(1, 0, p - 1);
            hand.SetPositionAndRotation(eye.position + frame * (Vector3.Lerp(low, drawn, s) + (p < 1 ? Vector3.zero : new Vector3(0, 0.07f, 0.03f) * Mathf.Sin(Mathf.PI * (p - 1)))), frame * Quaternion.FromToRotation(Vector3.right, drawn - low));
            hold.Closed = p < 1 ? 1 : 1 - 0.35f * Mathf.Sin(Mathf.PI * (p - 1));
        }
    }
}
