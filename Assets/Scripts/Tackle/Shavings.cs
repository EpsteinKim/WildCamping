using UnityEngine;

/// What the knife takes off (Whittling): with each stroke a thin ribbon of pale wood that climbs over the blade from the edge and rolls up, and a dark flake of bark. They drop between the hands and lie by the fire
/// until more have fallen than there is room for or one has walked off. What has come down is one mesh, three curls for each that was seen to fall; all made once; a chore only so that the camp's clock moves it, it never has the hands.
public class Shavings : Chore
{
    const int Most = 12;
    const float Off = 0.6f, Drag = 6, Leave = 12; // share of the stroke at which the curl comes off; per second: light things sink slowly; m
    readonly Transform[] bits = new Transform[Most]; // even: curl, odd: flake
    readonly Vector3[] speed = new Vector3[Most];
    readonly Quaternion[] lies = new Quaternion[Most];
    readonly float[] floor = new float[Most];
    readonly bool[] falls = new bool[Most];
    const int Heap = 24; // curls on the ground
    const float Unrolls = 1.35f; // they open a little as they fall
    readonly Vector3[] lain = new Vector3[Heap * Rows * 4];
    readonly System.Collections.Generic.List<Vector3> rolled = new(Rows * 4);
    Mesh heap;
    GameObject litter;
    int laid;
    int next, grows = -1; // the curl on the edge, or -1
    float last;
    bool cut;

    public override string Offer(CampSpot spot) => "";
    public override void Use(CampSpot spot) { }

    /// Once a frame while the wood is cut: the edge, the way up the blade to its back, the way off its upper side, and how far through the stroke it is, 0 to 1.
    public void Cut(Vector3 edge, Vector3 back, Vector3 off, float stroke)
    {
        if (!bits[0]) Make();
        cut = true;
        if (stroke < last) Drop();
        last = stroke;
        if (stroke >= Off) { Drop(); return; }
        if (stroke < 0.12f) return;
        if (grows < 0)
        {
            grows = next;
            next = (next + 2) % Most;
            Show(grows + 1, edge, back, off);
            Let(grows + 1, back * 0.1f + off * 0.35f);
            Show(grows, edge, back, off);
        }
        bits[grows].SetPositionAndRotation(edge, Quaternion.LookRotation(back, off));
        Roll(grows, Mathf.Lerp(0.004f, Longest, Mathf.Pow((stroke - 0.12f) / (Off - 0.12f), 1.2f)));
    }

    const int Rows = 34;
    const float Longest = 0.06f;
    readonly Mesh[] ribbons = new Mesh[Most];
    static readonly Vector3[] at = new Vector3[Rows * 4];

    /// The ribbon as long as it is now: thick at the edge, where it is still wood, up over the bevel, then in a roll before the blade's middle, so that its back is seen in one line, that is tightest at the end that came off first.
    void Roll(int i, float length)
    {
        float y = 0, z = 0, turn = 13 * Mathf.Deg2Rad, step = length / (Rows - 1), side = i % 4 == 0 ? 1 : -1, open = 0.0062f + 0.0003f * (i * 5 % 7);
        for (int k = 0; k < Rows; k++)
        {
            float u = k * step, left = length - u;
            float half = 0.0027f * Mathf.Lerp(0.3f, 1, Mathf.SmoothStep(0, 1, left / 0.012f)) * (1 + 0.10f * Mathf.Sin(u * 700 + i)), thick = Mathf.Lerp(0.0009f, 0.00028f, u / 0.005f), x = side * (0.16f * u + 0.0004f * Mathf.Sin(u * 260 + i));
            var up = new Vector3(0, Mathf.Cos(turn), -Mathf.Sin(turn)) * thick;
            var p = new Vector3(x, y, z);
            var across = new Vector3(half, 0, 0);
            (at[k * 4], at[k * 4 + 1], at[k * 4 + 2], at[k * 4 + 3]) = (p - across, p + across, p + across + up, p - across + up);
            y += Mathf.Sin(turn) * step;
            z += Mathf.Cos(turn) * step;
            turn += step * Mathf.Clamp01((u - 0.003f) / 0.004f) / Mathf.Max(0.0025f, open - 0.05f * u);
        }
        ribbons[i].SetVertices(at);
        ribbons[i].RecalculateNormals();
    }

    public override void Tick(float dt, Press press)
    {
        if (!cut) Drop(); // the knife was put down in the middle of a stroke
        cut = false;
        if (litter && litter.activeSelf && (litter.transform.position - transform.position).sqrMagnitude > Leave * Leave) { litter.SetActive(false); System.Array.Clear(lain, 0, lain.Length); }
        for (int i = 0; i < Most; i++)
        {
            var bit = bits[i];
            if (!bit || !bit.gameObject.activeSelf || i == grows) continue;
            if (!falls[i]) { if ((bit.position - transform.position).sqrMagnitude > Leave * Leave) bit.gameObject.SetActive(false); continue; }
            speed[i].y -= (9.81f + speed[i].y * Drag) * dt;
            if (i % 2 == 0) bit.localScale = Vector3.one * Mathf.MoveTowards(bit.localScale.x, Unrolls, dt);
            var at = bit.position + speed[i] * dt;
            falls[i] = at.y > floor[i];
            if (!falls[i]) at.y = floor[i];
            bit.SetPositionAndRotation(at, falls[i] ? Quaternion.AngleAxis(400 * dt, lies[i] * Vector3.right) * bit.rotation : lies[i]);
            if (!falls[i] && i % 2 == 0) Strew(i);
        }
    }

    void Drop()
    {
        if (grows < 0) return;
        Let(grows, Vector3.down * 0.9f - Vector3.ProjectOnPlane(bits[grows].forward, Vector3.up).normalized * 0.4f); // off the blade, down and a little outward, before the knees
        grows = -1;
    }

    void Show(int i, Vector3 at, Vector3 along, Vector3 up)
    {
        falls[i] = false;
        bits[i].SetPositionAndRotation(at, Quaternion.LookRotation(along, up));
        bits[i].localScale = Size(i);
        bits[i].gameObject.SetActive(true);
    }

    void Let(int i, Vector3 way)
    {
        falls[i] = true;
        speed[i] = way + new Vector3(Mathf.Sin(i * 5.1f), 0, Mathf.Cos(i * 3.7f)) * 0.3f;
        var from = bits[i].position;
        // Where it comes down: it sinks at g / Drag, and drifts all the while.
        float high = Physics.Raycast(from, Vector3.down, out var ground, 3, ~0, QueryTriggerInteraction.Ignore) ? ground.distance : 1.2f;
        bool hit = Physics.Raycast(from + new Vector3(speed[i].x, 0, speed[i].z) * (high * Drag / 9.81f), Vector3.down, out ground, 3, ~0, QueryTriggerInteraction.Ignore);
        floor[i] = hit ? ground.point.y + 0.001f : from.y - 1.2f;
        lies[i] = Quaternion.FromToRotation(Vector3.up, hit ? ground.normal : Vector3.up) * Quaternion.Euler(0, i * 137, i % 2 == 0 ? i * 13 % 50 - 25 : i % 4 == 1 ? 180 : 0);
    }

    /// The curl that has come down goes into the heap, with two more like it: one beside it, one nearer, where the seat's front edge is.
    void Strew(int i)
    {
        var at = bits[i].position;
        var home = Vector3.ProjectOnPlane(transform.position - at, Vector3.up);
        bits[i].gameObject.SetActive(false);
        ribbons[i].GetVertices(rolled);
        if ((at - litter.transform.position).sqrMagnitude > 4) { System.Array.Clear(lain, 0, lain.Length); litter.transform.position = at; } // another place: what lay at the last one is gone
        litter.SetActive(true);
        for (int k = 0; k < 3; k++, laid = (laid + 1) % Heap)
        {
            float a = laid * 2.4f, far = 0.08f + 0.05f * (laid * 7 % 5);
            var to = at;
            if (k == 1) to += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * far;
            if (k == 2) to += home - home.normalized * (0.24f + 0.03f * (laid * 5 % 6)) + Vector3.Cross(home.normalized, Vector3.up) * (0.16f * Mathf.Sin(a));
            var up = Vector3.up;
            if (k > 0 && Physics.Raycast(to + Vector3.up * 0.7f, Vector3.down, out var on, 2, ~0, QueryTriggerInteraction.Ignore)) (to, up) = (on.point + on.normal * 0.001f, on.normal);
            var turn = k == 0 ? bits[i].rotation : Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, laid * 137 + 70, laid % 3 == 0 ? 80 : laid * 13 % 50 - 25);
            var ahead = Vector3.ProjectOnPlane(turn * Vector3.forward, up).normalized * 0.03f;
            if (!Physics.Raycast(to + ahead + Vector3.up * 0.05f, Vector3.down, 0.06f, ~0, QueryTriggerInteraction.Ignore)) to -= ahead; // it would stand out into the air over a board's edge
            to -= litter.transform.position;
            int whole = Rows - 1 - 8 * k; // the two others broke off shorter: one shape three times over was seen
            for (int v = 0; v < rolled.Count; v++) lain[laid * Rows * 4 + v] = to + turn * rolled[Mathf.Min(v / 4, whole) * 4 + v % 4] * Unrolls;
        }
        heap.SetVertices(lain);
        heap.RecalculateNormals();
        heap.RecalculateBounds();
    }

    /// No two flakes alike; the ribbons differ by themselves.
    static Vector3 Size(int i) => i % 2 == 0 ? Vector3.one : Vector3.one * (0.8f + 0.09f * (i * 5 % 7));

    void Make()
    {
        var angler = GetComponent<Angler>();
        for (int i = 0; i < Most; i++)
        {
            bits[i] = new GameObject(i % 2 == 0 ? "Curl of wood" : "Flake of bark").transform;
            var part = angler.CarvedPart(i % 2 == 0 ? "curl" : "flake", bits[i], angler.carvedSkin);
            part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bits[i].gameObject.SetActive(false);
            if (i % 2 == 0) part.GetComponent<MeshFilter>().sharedMesh = ribbons[i] = Ribbon(1);
            Bounce.On(bits[i]); // the same light as the wood it comes off: under the bare sky of dusk it was grey beside it
        }
        litter = new GameObject("Shavings on the ground");
        litter.AddComponent<MeshFilter>().sharedMesh = heap = Ribbon(Heap);
        var drawn = litter.AddComponent<MeshRenderer>();
        (drawn.sharedMaterial, drawn.shadowCastingMode) = (angler.carvedSkin, UnityEngine.Rendering.ShadowCastingMode.Off);
        litter.SetActive(false);
        Bounce.On(drawn);
    }

    /// Its under side, which slid over the steel, its upper side and the two rims, in the ribbon's place of the lure's picture (make_carved.py).
    static Mesh Ribbon(int many)
    {
        var uv = new Vector2[many * Rows * 4];
        var faces = new int[many * (Rows - 1) * 24];
        for (int k = 0; k < many * Rows; k++) for (int c = 0; c < 4; c++) uv[k * 4 + c] = new Vector2(0.885f + 0.075f * (c == 0 ? 0.02f : c == 1 ? 0.47f : c == 2 ? 0.53f : 0.97f), 0.51f + 0.48f * (k % Rows) / (Rows - 1));
        for (int k = 0, f = 0; k < many * Rows; k++) if (k % Rows < Rows - 1) for (int c = 0; c < 4; c++)
        {
            int a = k * 4 + c, b = k * 4 + (c + 1) % 4;
            foreach (int v in new[] { a, b, a + 4, b, b + 4, a + 4 }) faces[f++] = v;
        }
        var tangents = new Vector4[uv.Length];
        System.Array.Fill(tangents, new Vector4(1, 0, 0, 1));
        var mesh = new Mesh { name = "Ribbon of wood" };
        mesh.MarkDynamic();
        (mesh.vertices, mesh.uv, mesh.triangles, mesh.tangents, mesh.bounds) = (new Vector3[uv.Length], uv, faces, tangents, new Bounds(Vector3.zero, Vector3.one * 0.09f));
        return mesh;
    }

    void OnDestroy() { foreach (var ribbon in ribbons) if (ribbon) Pot.Discard(ribbon); if (heap) { Pot.Discard(heap); Pot.Discard(litter); } foreach (var bit in bits) if (bit) Pot.Discard(bit.gameObject); }
}
