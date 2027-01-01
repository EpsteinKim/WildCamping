using System.Collections.Generic;
using UnityEngine;

/// The sounding lead (수심추, Gear.Thing.Plumb): a weight on a marked line, let down beside the boat at rest till it finds the bed, and hauled up hand over hand. In the wax of its foot sticks what the bed is made of.
/// What it found is written down (Beds) and stands in the notebook's drawing of the place, where depth lines join what has been sounded (WaterPage). It tells of the bed only: no fish minds it.
public class Sounding : Chore
{
    enum Act { None, Stow, Take, Run, Feel, Haul, Show, Back }

    // m. Small boats used leads of 1.4 to 3.6 kg, six- or eight-sided, narrower at the top, with a hollow 2.5 to 4 cm deep in the foot; this one weighs some 1.5 kg. How wide the hollow was no source says.
    const float High = 0.135f, Foot = 0.0235f, Top = 0.0135f, Hollow = 0.0135f, Ring = 0.2f; // Ring: where the hand takes the line, above the foot
    const float Sinks = 2, Hauls = 1.9f, Pull = 0.7f; // m/s, m/s and m of line at a pull
    static readonly Vector3 Aboard = new(0.03f, -0.05f, 0.34f), Coil = new(0.17f, -0.04f, 0.33f); // the boat's space
    static readonly Vector3 Outside = new(-0.9f, 0.44f, 0.2f), Low = new(-0.84f, 0.42f, 0.18f), Drawn = new(-0.44f, 0.58f, 0.4f), Feeds = new(-0.42f, 0.5f, 0.46f), Rail = new(-0.84f, 0.43f, 0.18f);

    Rower rower;
    Angler angler;
    Boat boat;
    Wildlife life;
    Transform lead, coil, grip, other, shown;
    readonly List<Transform> marks = new();
    GameObject[] foot; // what sticks to it, by Stuck
    HandHold onLine, onLine2, onLead;
    LineRenderer line;
    int built;
    Act act;
    float t, deep, falls, hauled, outAtFirst;
    bool over, told;
    Vector3 bed;
    string stuck;
    static readonly string[] Stuck = { Beds.Silt, Beds.Grit, Beds.Weed, Beds.Bare };

    public override bool Busy => act != Act.None;

    void Awake() => (rower, angler) = (GetComponent<Rower>(), GetComponent<Angler>());

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        Awake();
        Gear.Changed -= Stand; Gear.Changed += Stand;
        Stand();
    }

    void OnDestroy() => Gear.Changed -= Stand;

    // ---- the lead

    void Stand()
    {
        if (!this) { Gear.Changed -= Stand; return; } // of a world left behind
        int level = Gear.Level(Gear.Thing.Plumb);
        if (!boat) boat = rower ? rower.boat : null;
        if (level == built || !boat) return;
        foreach (var old in new[] { lead, coil, grip, other, line ? line.transform : null }) if (old) Pot.Discard(old.gameObject);
        foreach (var m in marks) Pot.Discard(m.gameObject);
        marks.Clear();
        (lead, line, built) = (null, null, level);
        if (level == 0) return;
        lead = Made(boat.transform);
        foot = new GameObject[Stuck.Length];
        for (int i = 0; i < foot.Length; i++) { foot[i] = Clings(i); foot[i].SetActive(false); }
        var cord = Cord;
        coil = Angler.Small("Coil", Turns(level), cord, boat.transform).transform;
        grip = new GameObject("On the lead line").transform; grip.SetParent(boat.transform, false);
        other = new GameObject("Further along the lead line").transform; other.SetParent(boat.transform, false);
        onLine = new HandHold(grip, Vector3.zero, Vector3.right, new Vector3(0, 1, 0.1f), 0.006f) { Tucked = true };
        onLine2 = new HandHold(other, Vector3.zero, Vector3.right, new Vector3(0, 1, 0.1f), 0.006f) { Tucked = true };
        onLead = new HandHold(lead, new Vector3(0, High * 0.74f, 0), Vector3.down, Vector3.right, 0.018f) { Tucked = true };
        line = new GameObject("Lead line").AddComponent<LineRenderer>();
        (line.positionCount, line.widthMultiplier, line.sharedMaterial, line.shadowCastingMode) = (34, 0.006f, cord, UnityEngine.Rendering.ShadowCastingMode.Off);
        Anchoring.Twist(line);
        line.gameObject.SetActive(false);
        var hide = TryGetComponent<Pouch>(out var pouch) && pouch.strap ? pouch.strap.GetComponentInChildren<Renderer>(true).sharedMaterial : cord;
        Material white = angler.Stained(new Color(0.62f, 0.58f, 0.5f), 0.1f), red = angler.Stained(new Color(0.42f, 0.07f, 0.05f), 0.1f);
        for (int i = 1; i <= Beds.Reach(level); i++)
        {
            var mark = new GameObject("Mark " + i).transform;
            mark.SetParent(boat.transform, false);
            bool fifth = i % 5 == 0;
            Tail(20);
            if (fifth && level > 1) Tail(-16);
            mark.gameObject.SetActive(false);
            marks.Add(mark);
            void Tail(float lean) => Angler.Small("Tail", Strip(level > 1 ? 0.012f : 0.02f, fifth ? 0.09f : 0.065f), level > 1 ? hide : fifth ? red : white, mark).transform.localRotation = Quaternion.Euler(0, 0, lean);
        }
        Rest();
    }

    Material Cord => TryGetComponent<Anchoring>(out var anchor) ? anchor.rope : angler.Stained(new Color(0.4f, 0.33f, 0.22f), 0.1f);

    void Rest()
    {
        if (!lead) return;
        lead.SetParent(boat.transform, false);
        lead.SetLocalPositionAndRotation(Aboard, Quaternion.Euler(0, 20, 0));
        coil.SetLocalPositionAndRotation(Coil, Quaternion.identity);
        coil.localScale = Vector3.one;
        line.gameObject.SetActive(false);
        foreach (var m in marks) m.gameObject.SetActive(false);
    }

    /// For the hands that make it (Making).
    public Transform Look() { if (shown) Pot.Discard(shown.gameObject); shown = Made(transform); shown.gameObject.SetActive(false); return shown; }

    /// Eight flat sides, poured: the foot with its hollow full of wax, and a loop of cord through the top. Its origin is the middle of the foot.
    Transform Made(Transform parent)
    {
        var all = new GameObject("Sounding lead").transform;
        all.SetParent(parent, false);
        var grey = angler.Stained(new Color(0.2f, 0.205f, 0.215f), 0.42f);
        Angler.Small("Lead", Lathe((Hollow, 0.004f), (Hollow, 0), (Foot - 0.002f, 0), (Foot, 0.003f), (Mathf.Lerp(Foot, Top, 0.5f), High * 0.5f), (Top, High - 0.006f), (Top - 0.004f, High), (0, High)), grey, all);
        Angler.Small("Wax", Lathe((0, 0.0012f), (Hollow * 0.6f, 0.0006f), (Hollow, 0.0022f)), angler.Stained(new Color(0.5f, 0.36f, 0.14f), 0.45f), all);
        var loop = new Vector3[13];
        for (int i = 0; i < loop.Length; i++) { float w = Mathf.PI * i / 12; loop[i] = new Vector3(Top * 0.75f * Mathf.Cos(w), High - 0.006f + 0.036f * Mathf.Max(0, Mathf.Sin(w)), 0); }
        Angler.Small("Loop", Tube.Along(loop, _ => 0.0035f, 7), Cord, all);
        return all;
    }

    /// Rings of eight corners from the foot up, (radius, height), each side its own flat face; a casting is never quite even.
    static Mesh Lathe(params (float r, float y)[] rings)
    {
        const int n = 8;
        var (at, sides) = (new List<Vector3>(), new List<int>());
        Vector3 Corner(int i, int k) { var (r, y) = rings[i]; float w = (k % n + 0.5f) * 2 * Mathf.PI / n; r *= 1 + 0.025f * Mathf.Sin(k % n * 2.3f + i); return new Vector3(Mathf.Cos(w) * r, y + 0.0004f * Mathf.Sin(k % n * 1.7f), Mathf.Sin(w) * r); }
        for (int i = 0; i + 1 < rings.Length; i++)
            for (int k = 0; k < n; k++)
            {
                int first = at.Count;
                at.AddRange(new[] { Corner(i, k), Corner(i + 1, k), Corner(i + 1, k + 1), Corner(i, k + 1) });
                sides.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        var mesh = new Mesh { name = "Lathe" };
        mesh.SetVertices(at); mesh.SetTriangles(sides, 0);
        var uv = new Vector2[at.Count];
        for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(at[i].x + at[i].z, at[i].y) * 8;
        mesh.uv = uv;
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh Turns(int level)
    {
        var path = new Vector3[level > 1 ? 241 : 145];
        for (int i = 0; i < path.Length; i++)
        {
            float w = i * Mathf.PI / 12, r = 0.085f + 0.012f * Mathf.Sin(i * 0.137f) + 0.006f * Mathf.Sin(i * 0.41f);
            path[i] = new Vector3(Mathf.Cos(w) * r + 0.008f * Mathf.Sin(i * 0.071f), 0.004f + i / 24 * 0.0065f + 0.003f * Mathf.Sin(i * 0.9f), Mathf.Sin(w) * r * 1.15f);
        }
        return Tube.Along(path, _ => 0.004f, 6);
    }

    /// A strip that hangs from the line, seen from both sides.
    static Mesh Strip(float wide, float far)
    {
        var (at, uv, sides) = (new List<Vector3>(), new List<Vector2>(), new List<int>());
        foreach (int s in new[] { 1, -1 })
            for (int i = 0; i < 5; i++)
            {
                float y = -far * i / 4, z = 0.006f * Mathf.Sin(i * 1.3f) + s * 0.0004f;
                at.Add(new Vector3(-wide / 2 * (1 + 0.1f * i % 2), y, z)); at.Add(new Vector3(wide / 2, y, z)); uv.Add(new Vector2(0, i / 4f)); uv.Add(new Vector2(0.3f, i / 4f));
                if (i == 4) continue;
                int first = at.Count - 2;
                foreach (int k in s > 0 ? new[] { 0, 1, 2, 1, 3, 2 } : new[] { 0, 2, 1, 1, 2, 3 }) sides.Add(first + k);
            }
        var mesh = new Mesh { name = "Strip", vertices = at.ToArray(), uv = uv.ToArray() };
        mesh.SetTriangles(sides, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents();
        return mesh;
    }

    /// What has stuck in the wax.
    GameObject Clings(int what)
    {
        var dice = new System.Random(what + 5);
        float R(float from, float to) => Mathf.Lerp(from, to, (float)dice.NextDouble());
        Vector3 On(float r) { float w = R(0, 6.28f); r *= Mathf.Sqrt(R(0, 1)); return new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r); }
        var some = new List<CombineInstance>();
        void Lump(Vector3 at, float r, float flat, int sides = 7) => some.Add(new CombineInstance { mesh = Tube.Along(new[] { at + Vector3.up * r * flat, at + Vector3.up * r * 0.5f * flat, at, at - Vector3.up * r * 0.5f * flat, at - Vector3.up * r * 0.8f * flat }, k => r * Mathf.Sqrt(Mathf.Max(0.02f, 1 - (2 * k - 1) * (2 * k - 1))), sides), transform = Matrix4x4.identity });
        Color skin;
        if (what == 0) { some.Add(new CombineInstance { mesh = Smear(), transform = Matrix4x4.identity }); skin = new Color(0.17f, 0.14f, 0.09f); }
        else if (what == 1) { for (int i = 0; i < 90; i++) Lump(On(Hollow), R(0.0006f, 0.0015f), 0.9f, 5); skin = new Color(0.42f, 0.38f, 0.3f); }
        else if (what == 2)
        {
            for (int s = 0; s < 3; s++)
            {
                var path = new Vector3[12];
                float w = s * 2.2f;
                for (int i = 0; i < path.Length; i++) path[i] = new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * (i * 0.0055f - 0.012f) + new Vector3(0.003f * Mathf.Sin(i * 0.8f + s), -0.0015f + (i > 5 ? (i - 5) * (i - 5) * 0.0009f : 0), 0.004f * Mathf.Sin(i * 0.6f));
                some.Add(new CombineInstance { mesh = Tube.Along(path, k => 0.0028f * (1 - 0.7f * k), 6, 0.25f), transform = Matrix4x4.identity });
            }
            skin = new Color(0.1f, 0.2f, 0.03f);
        }
        else { foreach (float x in new[] { -0.005f, 0.001f, 0.0045f }) some.Add(new CombineInstance { mesh = Tube.Along(new[] { new Vector3(x - 0.004f, 0.0006f, -0.009f), new Vector3(x, 0.0004f, 0), new Vector3(x + 0.003f, 0.0006f, 0.008f) }, _ => 0.0009f, 5), transform = Matrix4x4.identity }); skin = new Color(0.12f, 0.1f, 0.08f); }
        var mesh = new Mesh { name = Stuck[what] };
        mesh.CombineMeshes(some.ToArray());
        return Angler.Small(Stuck[what], mesh, angler.Stained(skin, what == 0 ? 0.5f : what == 1 ? 0.35f : 0.75f), lead);
    }

    /// Silt: a film pressed flat, thicker where it was picked up, over the edge of the hollow on one side.
    static Mesh Smear()
    {
        const int n = 28, rings = 9;
        var (at, sides) = (new List<Vector3>(), new List<int>());
        for (int i = 0; i <= rings; i++)
            for (int k = 0; k < n; k++)
            {
                float w = k * 2 * Mathf.PI / n, r = i / (float)rings, x = Mathf.Cos(w), z = Mathf.Sin(w);
                float rim = Hollow * (0.98f + 0.42f * Mathf.PerlinNoise(x * 1.3f + 7, z * 1.3f + 3) + 0.14f * Mathf.PerlinNoise(x * 4 + 20, z * 4 + 20));
                float thick = (0.0012f + 0.0034f * Mathf.PerlinNoise(x * r * 2.3f + 40, z * r * 2.3f + 40) + 0.0012f * Mathf.PerlinNoise(x * r * 8 + 60, z * r * 8 + 60)) * Mathf.Sqrt(1 - r * r);
                at.Add(new Vector3(x * r * rim, 0.0004f - thick, z * r * rim));
                if (i == rings) continue;
                int a = i * n + k, b = i * n + (k + 1) % n;
                sides.AddRange(new[] { a, a + n, b + n, a, b + n, b });
            }
        var mesh = new Mesh();
        mesh.SetVertices(at); mesh.SetTriangles(sides, 0); mesh.uv = new Vector2[at.Count];
        mesh.RecalculateNormals(); mesh.RecalculateTangents();
        if (mesh.normals[n * 3].y > 0) { sides.Reverse(); mesh.SetTriangles(sides, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); }
        return mesh;
    }

    // ---- over the side

    /// Looks down at the lead where it stands before the feet, the hands free.
    public bool Over()
    {
        if (!lead || Busy || !rower.Aboard || rower.Busy || Rower.Under != boat || walker.HandsFull || walker.Pitch < 18 || TryGetComponent<Anchoring>(out var anchor) && anchor.Moving) return false;
        if (Vector3.Angle(eye.forward, lead.position + Vector3.up * 0.05f - eye.position) > 18) return false;
        if (!rower.Loose && !angler.Engaged) Hint.Once("lead line", "줄을 끝까지 감아 들이면 수심추를 내릴 수 있습니다");
        return rower.Loose;
    }

    public override string Offer(CampSpot spot) => act == Act.None ? Over() ? "E  수심추 내리기" : "" : act == Act.Run && t > 1 ? "E  그만 올리기" : "";

    public override void Use(CampSpot spot)
    {
        if (act == Act.Run && t > 1) { Haul(false); return; }
        if (!Over()) return;
        if (!life) life = FindAnyObjectByType<Wildlife>();
        if (built < 2 && Day.IsNight && !(life && life.LampLit(boat.transform.TransformPoint(Outside)) > 0.25f)) { Hint.Say("어두워 천 눈표가 보이지 않습니다. 등불을 들거나 낮에 재 보세요"); return; }
        foreach (var f in foot) f.SetActive(false);
        (act, t, stuck, told) = (Act.Stow, 0, null, false);
    }

    void Haul(bool touched)
    {
        outAtFirst = Mathf.Max(0.1f, boat.Sim.At.y - lead.position.y);
        (act, t, hauled) = (Act.Haul, 0, 0);
        if (!touched) stuck = null;
        BoatSounds.Anchor(false, boat.transform.TransformPoint(Low), outAtFirst);
    }

    public override void Tick(float dt, Press press)
    {
        if (act == Act.None) return;
        if (!lead || Rower.Under != boat) { Rest(); act = Act.None; return; }
        if (act == Act.Stow && (!angler || angler.ToCradle())) act = Act.Take;
        if (act is Act.None or Act.Stow) return;
        if (act == Act.Run && t > 1 && press.leave) { Haul(false); return; }
        t += dt;
        var hull = boat.transform;
        float level = boat.Sim.At.y, lean = 1;
        var gaze = hull.TransformPoint(-0.85f, 0.15f, 0.3f);
        (onLine.Closed, onLine2.Closed) = (0.8f, 0);
        onLine.Elbow = Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.7f, -0.3f, -0.6f); // below the hand, as with any weight that hangs (Anchoring)
        onLine2.Elbow = null;
        onLead.Elbow = Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.35f, -0.6f, -0.45f);
        var up = Quaternion.FromToRotation(Vector3.right, Vector3.up);
        var runs = Quaternion.FromToRotation(Vector3.right, (Vector3.up + (Feeds - Low).normalized).normalized); // in over the forefinger from the other hand, out below the little one
        bool left = true, right = false;
        switch (act)
        {
            case Act.Take: // by the line just over it, across and over the rail
            {
                float k = Ease(0.55f, 1.35f, t);
                lean = k;
                gaze = Vector3.Lerp(hull.TransformPoint(Aboard), gaze, k);
                (grip.localPosition, grip.localRotation) = (Vector3.Lerp(Aboard + Vector3.up * Ring, Outside, k) + Vector3.up * (0.3f * Mathf.Sin(Mathf.PI * k)), up);
                onLine.Closed = Mathf.InverseLerp(0, 0.5f, t);
                Hang();
                if (t < 1.4f) break;
                bed = lead.position;
                deep = level - boat.Sim.Ground(bed);
                over = deep > Beds.Reach(built);
                (act, t, falls) = (Act.Run, 0, 0);
                break;
            }
            case Act.Run: // the line runs through the fingers
            {
                (grip.localPosition, grip.localRotation) = (Vector3.Lerp(Outside, Low, t * 2) + Vector3.up * (0.008f * Mathf.Sin(t * 17)), Quaternion.Slerp(up, runs, t * 2));
                (other.localPosition, other.localRotation) = (Feeds + new Vector3(0, 0.02f * Mathf.Sin(t * 8), 0), Quaternion.FromToRotation(Vector3.right, Feeds - Low));
                (onLine.Closed, onLine2.Closed, right) = (0.72f, Mathf.Min(0.75f, t * 2), true);
                float was = lead.position.y;
                falls = was > level ? falls + 9.8f * dt : Mathf.MoveTowards(Mathf.Min(falls, 3), Sinks, 6 * dt);
                float stop = level - Mathf.Min(deep, Beds.Reach(built)), y = Mathf.Max(stop, was - falls * dt);
                lead.position = new Vector3(bed.x, y, bed.z);
                lead.rotation = Quaternion.Euler(0, t * 30, 0);
                if (was > level && y <= level) { BoatSounds.Lead(true, new Vector3(bed.x, level, bed.z)); if (life) life.Get<Rings>()?.Drop(new Vector3(bed.x, level, bed.z), 0.5f, 0.35f); }
                Rumble.Hold(Buzz.Cut(1.6f));
                if (y > stop) break;
                (act, t) = (Act.Feel, 0);
                Touch();
                break;
            }
            case Act.Feel: // slack; lifted once and let down again, to be sure
            {
                float lift = Ease(0.45f, 0.8f, t) * (1 - Ease(0.95f, 1.15f, t));
                (grip.localPosition, grip.localRotation) = (Low + Vector3.up * (0.2f * lift), runs);
                (other.localPosition, other.localRotation) = (Feeds + Vector3.up * (0.1f * lift), Quaternion.FromToRotation(Vector3.right, Feeds - Low));
                (onLine.Closed, onLine2.Closed, right) = (1, 0.8f, true);
                if (!over) lead.position = new Vector3(bed.x, level - deep + 0.2f * lift, bed.z);
                if (t - dt < 1.15f && t >= 1.15f) Touch();
                if (t < 1.7f) break;
                if (!over) { stuck = At(bed, deep); foot[System.Array.IndexOf(Stuck, stuck)].SetActive(true); }
                Haul(true);
                break;
            }
            case Act.Haul: // hand over hand: while one draws, the other reaches down
            {
                hauled += Hauls * dt * Mathf.Min(1, t * 2);
                float turn = hauled / Pull;
                Reach(grip, onLine, turn % 2); Reach(other, onLine2, (turn + 1) % 2);
                onLine.Elbow = onLine2.Elbow = null;
                right = true;
                // It swings in under the hand as the boat has moved on.
                var hand = hull.TransformPoint(Outside);
                float y = level - outAtFirst + hauled, near = Mathf.Clamp01(hauled / outAtFirst);
                lead.position = new Vector3(Mathf.Lerp(bed.x, hand.x, near), y, Mathf.Lerp(bed.z, hand.z, near));
                lead.rotation = Quaternion.Euler(0, 200 * hauled, 0);
                if (y < level + 0.16f) break;
                BoatSounds.Lead(false, lead.position);
                (act, t) = (Act.Show, 0);
                break;
            }
            case Act.Show: // in over the rail on its line, taken in the right hand, and its foot turned to the eyes
            {
                float k = Ease(0, 0.8f, t), turned = Ease(0.75f, 1.35f, t);
                lean = 1 - k;
                var before = eye.position + Flat(new Vector3(0.05f, -0.2f, 0.42f));
                var held = Vector3.Lerp(hull.TransformPoint(Outside), before + Vector3.up * Ring, k) + Vector3.up * (0.1f * Mathf.Sin(Mathf.PI * k));
                (grip.position, grip.rotation) = (held, hull.rotation * up);
                Hang();
                // `up` of the lead away from the eyes and a little down.
                var seen = eye.position + Flat(new Vector3(0.02f, -0.065f, 0.22f));
                var away = (seen - eye.position).normalized + Vector3.down * 0.15f;
                var show = Quaternion.LookRotation(Vector3.Cross(Flat(Vector3.right), away), away);
                var upright = Quaternion.LookRotation(Vector3.Cross(Flat(Vector3.right), Vector3.up), Vector3.up);
                lead.SetPositionAndRotation(Vector3.Lerp(lead.position, seen, turned), Quaternion.Slerp(upright, show, turned));
                lead.rotation *= Quaternion.Euler(0, 9 * Mathf.Sin(Mathf.Max(0, t - 1.3f) * 2.2f), 0);
                onLead.Closed = Mathf.InverseLerp(0.35f, 0.8f, t);
                onLine.Closed = 1 - Mathf.InverseLerp(0.8f, 1.1f, t);
                left = t < 1.1f;
                camper.Held[1] = onLead;
                gaze = Vector3.Lerp(gaze, lead.position, k);
                if (t > 1.4f && !told) Tell();
                if (t < (stuck == null ? 1.5f : 3.4f)) break;
                (act, t) = (Act.Back, 0);
                (backFrom, backTurn) = (hull.InverseTransformPoint(lead.position), Quaternion.Inverse(hull.rotation) * lead.rotation);
                break;
            }
            case Act.Back:
            {
                float k = Ease(0, 0.9f, t);
                (lean, left) = (0, false);
                lead.SetLocalPositionAndRotation(Vector3.Lerp(backFrom, Aboard, k), Quaternion.Slerp(backTurn, Quaternion.Euler(0, 20, 0), Ease(0, 0.6f, t)));
                onLead.Closed = 1 - Mathf.InverseLerp(0.95f, 1.15f, t);
                camper.Held[1] = onLead;
                gaze = lead.position;
                if (t < 1.15f) break;
                Rest();
                act = Act.None;
                rower.Leaning = Vector3.zero;
                if (angler) angler.FromCradle();
                return;
            }
        }
        if (left) camper.Held[0] = onLine;
        if (right) camper.Held[1] = onLine2;
        rower.Leaning = new Vector3(-0.24f, -0.06f, 0.1f) * lean;
        walker.Toward(gaze - eye.position, 1 - Mathf.Exp(-5 * dt));
        Draw();

        void Hang() => lead.SetPositionAndRotation(grip.position + Vector3.down * Ring, hull.rotation * Quaternion.Euler(0, 20, 0));
        Vector3 Flat(Vector3 p) => Quaternion.Euler(0, transform.eulerAngles.y, 0) * p;
        void Reach(Transform hand, HandHold hold, float p) // 0 to 1 it draws, 1 to 2 it goes back down
        {
            float k = p < 1 ? p : Mathf.SmoothStep(1, 0, p - 1);
            hand.localPosition = Vector3.Lerp(Low, Drawn, k) + (p < 1 ? Vector3.zero : new Vector3(0, 0.07f, 0.03f) * Mathf.Sin(Mathf.PI * (p - 1)));
            hand.localRotation = Quaternion.FromToRotation(Vector3.right, Drawn - Low);
            hold.Closed = p < 1 ? 1 : 1 - 0.35f * Mathf.Sin(Mathf.PI * (p - 1));
        }
    }
    Vector3 backFrom;
    Quaternion backTurn;

    /// It is on the bed, or at the end of the line.
    void Touch()
    {
        Rumble.Kick(over ? Kick.Taut : Kick.Bottom, 0.8f);
        if (!over) BoatSounds.Knock(bed);
        if (t > 0) return;
        Hint.Say(over ? $"줄이 다 풀렸는데 바닥이 없다. {Beds.Reach(built):0} m보다 깊다" : "톡, 줄이 느슨해졌다. 추가 바닥에 닿았다");
    }

    void Tell()
    {
        told = true;
        if (stuck == null && !over) { Hint.Say("바닥에 닿기 전에 올렸다"); return; }
        Gear.Used(Gear.Thing.Plumb);
        int before = Beds.Sounded;
        bool news = Beds.Sound(bed.x, bed.z, deep, stuck ?? "", Beds.Reach(built), Save.Clock());
        string found = over ? $"깊이 {Beds.Reach(built):0} m 넘음" : $"깊이 {Beds.Deep(deep)}쯤, " + (stuck == Beds.Silt ? "밀랍에 앙금이 묻었다" : stuck == Beds.Grit ? "밀랍에 굵은 모래가 박혔다" : stuck == Beds.Weed ? "물풀이 걸려 올라왔다" : "묻은 것 없이 긁혔다. 돌이나 나무다");
        Hint.Say(found + (news ? ". 공책에 적었다" : ". 전에 잰 자리다"));
        if (news && before == 2) Hint.Once("sounded", "세 군데를 쟀습니다. 공책의 그 물 그림에 잰 데를 이은 깊이 선이 생깁니다");
    }

    /// What the bed is there, as it is drawn (Ground.hlsl: fine silt below the reach of the waves, clean grit above), or what lies and grows on it (Shallows).
    static string At(Vector3 p, float deep)
    {
        var c = Shallows.At(p);
        if (c.timber > 0.95f || c.stones > 0.95f) return Beds.Bare;
        if (c.weeds > 0.3f) return Beds.Weed;
        float drift = Mathf.PerlinNoise(p.x / 9.7f + 50, p.z / 9.7f + 50) * 0.5f + Mathf.PerlinNoise(p.x / 37 + 90, p.z / 37 + 90) * 0.5f;
        return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 2.6f, deep + (drift - 0.5f) * 3.2f)) > 0.5f ? Beds.Silt : Beds.Grit;
    }

    // ---- the line

    readonly Vector3[] knots = new Vector3[4];
    /// Lead, the lower hand, the upper hand, coil. The marks lie a metre apart along it, counted from the lead.
    void Draw()
    {
        bool drawn = act is Act.Run or Act.Feel or Act.Haul;
        line.gameObject.SetActive(true);
        knots[0] = lead.TransformPoint(0, High + 0.03f, 0);
        knots[3] = boat.transform.TransformPoint(Coil + new Vector3(0, 0.05f, 0));
        if (act == Act.Haul) (knots[1], knots[2]) = (boat.transform.TransformPoint(Rail), hauled / Pull % 2 < 1 ? grip.position : other.position);
        else if (drawn) (knots[1], knots[2]) = (grip.position, other.position);
        else knots[1] = knots[2] = Vector3.Lerp(knots[0], act == Act.Back || act == Act.Show && t > 1.1f ? knots[3] : grip.position, 0.999f);
        float slack = act == Act.Feel && !over ? 0.12f * Ease(0, 0.2f, t) * (1 - Ease(0.4f, 0.6f, t)) : 0;
        for (int i = 0; i < line.positionCount; i++)
        {
            int k = i < 20 ? 0 : i < 24 ? 1 : 2;
            float s = k == 0 ? i / 20f : k == 1 ? (i - 20) / 4f : (i - 24) / 9f;
            var p = Vector3.Lerp(knots[k], knots[k + 1], s);
            if (k == 0 && slack > 0) p += boat.transform.forward * (slack * Mathf.Sin(Mathf.PI * s * s) * (1 + 0.3f * Mathf.Sin(s * 9)));
            if (k == 2)
            {
                // From outside the boat it comes in over the rail, not through the planks.
                var hull = boat.transform;
                if (hull.InverseTransformPoint(knots[2]) is { x: < -0.74f } o) { var rail = hull.TransformPoint(-0.72f, Mathf.Max(0.43f, o.y - 0.25f), o.z + 0.03f); p = s < 0.34f ? Vector3.Lerp(knots[2], rail, s * 3) : Vector3.Lerp(rail, knots[3], s * 1.5f - 0.5f); }
                else p += Vector3.down * (0.16f * 4 * s * (1 - s) * Mathf.Clamp01((knots[2] - knots[3]).magnitude));
            }
            line.SetPosition(i, p);
        }
        float first = (knots[1] - knots[0]).magnitude, second = (knots[2] - knots[1]).magnitude;
        for (int i = 0; i < marks.Count; i++)
        {
            float far = i + 1;
            bool on = drawn && far < first + second;
            if (marks[i].gameObject.activeSelf != on) marks[i].gameObject.SetActive(on);
            if (!on) continue;
            var at = far < first ? Vector3.Lerp(knots[0], knots[1], far / first) : Vector3.Lerp(knots[1], knots[2], (far - first) / second);
            marks[i].SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(at - eye.position, Vector3.up), Vector3.up));
        }
        coil.localScale = new Vector3(1, Mathf.Lerp(1, 0.35f, first / Beds.Reach(built)), 1);
    }
}
