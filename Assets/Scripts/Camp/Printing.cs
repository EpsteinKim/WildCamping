using System.Linq;
using UnityEngine;

/// A fish printed on cloth (FishPrint, PrintLine): kneeling, a sheet spread before the knees, the fish on its side with the head to the left; both hands lay the cloth over it by its far corners, the left one lies flat on it, the right dabs
/// a rag of charcoal from head to tail and the fish comes out where it went; then the cloth is taken up by the same corners, the print to the eye. A fish let go is drawn first, faintly, and worked over on the bare cloth.
/// From films of gyotaku and what is written on the dabbed kind (Tools/handoff/making-hands.md 8).
public class Printing : Handwork
{
    const float High = 0.44f, Back = 0.2f, Before = 0.52f; // m: the eyes over the cloth and behind its middle; its middle from the feet
    const float Laid = 0.65f, From = 0.8f; // s: the cloth lies; the first dab
    const int Dabs = 8, Nx = 48, Ny = 18;
    static readonly Color Coal = new(0.012f, 0.011f, 0.01f);

    readonly Walker walker;
    readonly CharacterController body;
    readonly Transform self, frame, rag, left, right, flat;
    readonly HandHold onLeft, onRight, onRag, onCloth;
    readonly RenderTexture shown;
    readonly Material skin, brush;
    readonly Mesh sheet;
    readonly Vector3[] at = new Vector3[(Nx + 1) * (Ny + 1)];
    readonly float[] bump = new float[(Nx + 1) * (Ny + 1)];
    readonly float length, wide, apart; // of the sheet, m; half the way between the hands
    readonly Vector3 inward, side, stands, kneels;
    readonly Rect fish, place; // of the fish on the sheet, 0 to 1; of its picture on the prints
    float gone, down, lean, raised = -1;
    int dabbed = -1;

    public static bool Can(Making making, Camper camper) => Ink.Paint && !camper.Seated && camper.ground && StuffBox.Camp().ContainsKey("tarp");

    public Printing(Making making, Camper camper, Catch c) : base(making, camper)
    {
        (self, walker, body) = (making.transform, making.GetComponent<Walker>(), making.GetComponent<CharacterController>());
        (length, place, fish) = PrintLine.On(c);
        wide = length * PrintLine.Wide;
        apart = Mathf.Min(0.24f, length / 2 - 0.02f);
        float Ground(Vector3 p) => camper.ground.SampleHeight(p) + camper.ground.transform.position.y;
        // The free ground nearest to where one looks.
        Vector3 ahead = Vector3.ProjectOnPlane(self.forward, Vector3.up).normalized, best = -ahead;
        var room = new Vector3(length / 2 + 0.08f, 0.12f, wide / 2 + 0.08f);
        for (int i = 0; i < 24; i++)
        {
            var way = Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 15, 0) * ahead;
            var spot = self.position + way * Before;
            spot.y = Ground(spot);
            if ((spot - camper.fire.transform.position).magnitude < 0.6f + length / 2) continue;
            bool free = true;
            foreach (var hit in Physics.OverlapBox(spot + Vector3.up * 0.16f, room, Quaternion.LookRotation(way), ~0, QueryTriggerInteraction.Ignore)) free &= hit is TerrainCollider || hit.transform == self;
            if (!free) continue;
            best = way;
            break;
        }
        (inward, side) = (best, Vector3.Cross(Vector3.up, best));
        var middle = self.position + best * Before;
        Vector3 On(float x, float z) { var p = middle + side * x + best * z; p.y = Ground(p); return p; }
        var normal = Vector3.Cross(On(0, wide / 2) - On(0, -wide / 2), On(length / 2, 0) - On(-length / 2, 0)).normalized;
        frame = new GameObject("Cloth on the ground").transform;
        frame.SetParent(root, false);
        frame.SetPositionAndRotation(On(0, 0), Quaternion.LookRotation(Vector3.ProjectOnPlane(best, normal), normal));
        float over = 0;
        for (int i = 0; i < 35; i++) over = Mathf.Max(over, frame.InverseTransformPoint(On((i % 7 / 6f - 0.5f) * length, (i / 7 / 4f - 0.5f) * wide)).y);
        frame.position += normal * (over + 0.012f);
        stands = Vector3.up * Camper.Standing;
        kneels = self.position + best * (Before - Back) + Vector3.up * (frame.position.y - self.position.y + High + 0.25f * (length - 0.62f));
        walker.Seated = true;
        body.enabled = false;

        // A spare piece of canvas under it, its edges on the ground.
        var under = Grid(12, 8, (u, v) => { var p = new Vector3((u - 0.5f) * (length + 0.14f), -0.003f, (v - 0.5f) * (wide + 0.14f)); if (u is 0 or 1 || v is 0 or 1) p.y = Mathf.Min(p.y, frame.InverseTransformPoint(On(p.x, p.z)).y + 0.008f); return p; });
        if (StuffBox.Camp().TryGetValue("tarp", out var tarp)) Lies("Canvas under it", under, tarp);

        if (camper.Bag.Any(f => f.kind == c.kind && Mathf.Abs(f.kg - c.kg) < 1e-3f)) Fish(c);
        shown = new RenderTexture(1024, 360, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = true, anisoLevel = 8 };
        brush = new Material(Ink.Paint) { mainTexture = Resources.Load<Texture2D>("fishprints") };
        var was = RenderTexture.active;
        RenderTexture.active = shown;
        GL.Clear(false, true, Color.white);
        RenderTexture.active = was;
        skin = PrintLine.Sailcloth();
        skin.SetTexture("_BaseColorMap", shown);
        if (bump.Max() == 0) Dab(new Vector2(0.5f, 0.5f), 9, 0.2f); // as it was measured
        sheet = Grid(Nx, Ny, (u, v) => new Vector3((u - 0.5f) * length, 0, (v - 0.5f) * wide));
        sheet.MarkDynamic();
        Lies("Cloth", sheet, skin);
        Lay(1);

        rag = new GameObject("Rag of charcoal").transform;
        left = new GameObject("Left corner").transform;
        right = new GameObject("Right corner").transform;
        flat = new GameObject("Hand on the cloth").transform;
        foreach (var t in new[] { rag, left, right, flat }) t.SetParent(root, false);
        rag.rotation = Down(1);
        making.Rag(rag, Quaternion.Inverse(rag.rotation) * Quaternion.LookRotation(best));
        onLeft = HandHold.Pinch(left, Vector3.zero, Vector3.forward, new Vector3(-0.5f, -0.87f, 0));
        onRight = HandHold.Pinch(right, Vector3.zero, Vector3.forward, new Vector3(0.5f, -0.87f, 0));
        onRag = HandHold.Pinch(rag, Vector3.zero, Vector3.forward, new Vector3(0.5f, -0.87f, 0));
        onCloth = new HandHold(flat, Vector3.zero, Vector3.forward); // an open palm; turned over it lies on the cloth
        (onLeft.Elbow, onRight.Elbow, onRag.Elbow, onCloth.Elbow) = (Beside(-1), Beside(1), Beside(1), Beside(-1));
    }

    Vector3 Beside(int hand) => side * (hand * 0.5f) - inward * 0.8f;
    /// As Melting holds its twig: over what it takes, the wrist hardly bent.
    Quaternion Down(int hand) => Quaternion.LookRotation(Vector3.down * 0.87f - inward * 0.43f - side * (hand * 0.25f), inward);
    Vector3 Home(int hand) => eye.position + side * (hand * 0.27f) + Vector3.down * 0.42f - inward * 0.05f;

    void Lies(string name, Mesh mesh, Material of)
    {
        var part = Part(name, mesh, of);
        part.SetParent(frame, false);
    }

    /// The kept fish itself on its side, and how high the cloth will lie over it.
    void Fish(Catch c)
    {
        var pole = Object.FindAnyObjectByType<Drying>();
        int model = System.Array.IndexOf(Species.Models, Species.Of(c.kind).model);
        if (!pole || model < 0) return;
        var of = angler.fishes[model];
        var mesh = pole.near[model];
        float size = FishPrint.Long(c), thick = 0;
        var r = of.round;
        for (int k = 0; k * 10 + 9 < r.Length; k++) thick = Mathf.Max(thick, r[k * 10 + 5]);
        // The middle of its picture and its own lie on each other.
        var centre = mesh.bounds.center;
        var middle = new Vector3((fish.center.x - 0.5f) * length, 0, (fish.center.y - 0.5f) * wide);
        var lies = new GameObject("Fish").transform;
        lies.SetParent(frame, false);
        lies.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.forward);
        lies.localScale = Vector3.one * size;
        lies.localPosition = middle + Vector3.up * (thick * size) - lies.localRotation * new Vector3(0, centre.y, centre.z) * size;
        Angler.Small("Fish to print", mesh, null, lies).GetComponent<MeshRenderer>().sharedMaterials = Drying.Looks(of)[1].sharedMaterials;
        int cuts = r.Length / 10 - 1;
        for (int j = 0; j <= Ny; j++) for (int i = 0; i <= Nx; i++)
        {
            float x = (i / (float)Nx - 0.5f) * length, z = (j / (float)Ny - 0.5f) * wide, s = ((x - middle.x) / size - centre.z) * cuts, y = (z - middle.z) / size + centre.y; // the snout at 0, the tail behind it
            if (s < 0 || s > cuts) continue;
            int k = Mathf.Min((int)s, cuts - 1);
            float Cut(int n) => Mathf.Lerp(r[k * 10 + n], r[k * 10 + 10 + n], s - k);
            float off = y - Cut(0), q = 1 - Mathf.Pow(off / Mathf.Max(1e-4f, off > 0 ? Cut(1) : Cut(9)), 2);
            if (q > 0) bump[j * (Nx + 1) + i] = (thick + Cut(5) * Mathf.Sqrt(q)) * size + 0.003f;
        }
        // It hangs from the edge of the fish to the ground.
        for (int pass = 0; pass < 6; pass++)
            for (int j = 1; j < Ny; j++) for (int i = 1; i < Nx; i++)
            {
                int p = j * (Nx + 1) + i;
                bump[p] = Mathf.Max(bump[p], 0.24f * (bump[p - 1] + bump[p + 1] + bump[p - Nx - 1] + bump[p + Nx + 1]));
            }
    }

    static Mesh Grid(int nx, int ny, System.Func<float, float, Vector3> where)
    {
        var (at, uv, along, sides) = (new Vector3[(nx + 1) * (ny + 1)], new Vector2[(nx + 1) * (ny + 1)], new Vector4[(nx + 1) * (ny + 1)], new int[nx * ny * 6]);
        for (int j = 0, n = 0; j <= ny; j++) for (int i = 0; i <= nx; i++)
        {
            int p = j * (nx + 1) + i;
            float u = i / (float)nx, v = j / (float)ny;
            (at[p], uv[p], along[p]) = (where(u, v), new Vector2(u, v), new Vector4(1, 0, 0, -1));
            if (i == nx || j == ny) continue;
            foreach (int k in new[] { p, p + nx + 1, p + 1, p + 1, p + nx + 1, p + nx + 2 }) sides[n++] = k;
        }
        var mesh = new Mesh { name = "Cloth", vertices = at, uv = uv, tangents = along, triangles = sides };
        mesh.RecalculateNormals();
        return mesh;
    }

    /// The cloth from lying (0) to hanging from the hands before the eye (1), turned over like a page about its near edge, but limp.
    void Lay(float up)
    {
        if (Mathf.Abs(up - raised) < 1e-4f) return;
        raised = up;
        float a = up * 98 * Mathf.Deg2Rad, reach = wide * (1 - 0.16f * Mathf.Sin(Mathf.PI * up));
        var edge = new Vector2(-wide / 2 + reach * Mathf.Cos(a), reach * Mathf.Sin(a)); // of the far edge: inward, and up
        float low = 0, high = wide;
        for (int i = 0; i < 18; i++) // so much still lies on the ground
        {
            float g = (low + high) / 2;
            if (Vector2.Distance(edge, new Vector2(g - wide / 2, 0)) > 0.95f * (wide - g)) high = g; else low = g;
        }
        float lies = up == 0 ? wide : low;
        Vector2 foot = new(lies - wide / 2, 0), bend = foot + new Vector2(0.4f * Vector2.Distance(foot, edge), 0);
        for (int j = 0; j <= Ny; j++)
        {
            float s = j / (float)Ny * wide, k = lies >= wide ? 0 : Mathf.Clamp01((s - lies) / (wide - lies));
            var p = s <= lies ? new Vector2(s - wide / 2, 0) : (1 - k) * (1 - k) * foot + 2 * k * (1 - k) * bend + k * k * edge;
            for (int i = 0; i <= Nx; i++)
            {
                int n = j * (Nx + 1) + i;
                float x = i / (float)Nx - 0.5f, sag = up * 0.012f * Mathf.Cos(Mathf.PI * Mathf.Clamp(x * length / apart / 2, -0.5f, 0.5f)) * k; // between the hands
                at[n] = new Vector3(x * length, Mathf.Max(p.y - sag, bump[n] * (1 - k)), p.x);
            }
        }
        sheet.SetVertices(at);
        sheet.RecalculateNormals();
        sheet.RecalculateBounds();
    }

    /// Charcoal on the cloth round here, in shares of the fish: its print shows as far as the rag went.
    void Dab(Vector2 middle, float round, float dark)
    {
        var was = RenderTexture.active;
        RenderTexture.active = shown;
        GL.PushMatrix();
        GL.LoadOrtho();
        brush.SetPass(0);
        GL.Begin(GL.TRIANGLES);
        void Point(int i, float r, float strong)
        {
            float a = i * Mathf.PI / 10;
            var p = middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 3) * (r * round); // the picture is three times as long as high
            (p.x, p.y) = (Mathf.Clamp01(p.x), Mathf.Clamp01(p.y));
            GL.Color(new Color(Coal.r, Coal.g, Coal.b, strong * dark));
            GL.TexCoord2(place.x + place.width * p.x, place.y + place.height * p.y);
            GL.Vertex3(fish.x + fish.width * p.x, fish.y + fish.height * p.y, 0);
        }
        for (int i = 0; i < 20; i++)
        {
            Point(i, 0, 1); Point(i, 0.55f, 1); Point(i + 1, 0.55f, 1);
            Point(i, 0.55f, 1); Point(i, 1, 0); Point(i + 1, 1, 0);
            Point(i, 0.55f, 1); Point(i + 1, 1, 0); Point(i + 1, 0.55f, 1);
        }
        GL.End();
        GL.PopMatrix();
        RenderTexture.active = was;
    }

    static Vector2 Spot(int i) => new((i + 0.5f) / Dabs, i % 2 == 0 ? 0.6f : 0.42f);
    Vector3 OnCloth(Vector2 spot)
    {
        float u = fish.x + fish.width * spot.x, v = fish.y + fish.height * spot.y;
        int n = Mathf.RoundToInt(v * Ny) * (Nx + 1) + Mathf.RoundToInt(u * Nx);
        return frame.TransformPoint((u - 0.5f) * length, bump[n], (v - 0.5f) * wide);
    }

    public override bool Comes(float dt)
    {
        gone += dt;
        Kneel(Ease(0, 0.7f, gone), 0, dt);
        Hands(1);
        return gone > 0.7f;
    }

    /// `dt` 0: getting up, the eyes are free.
    void Kneel(float how, float to, float dt)
    {
        (down, lean) = (how, to);
        if (dt > 0) walker.Toward(frame.position + side * to - eye.position, 1 - Mathf.Exp(-6 * dt));
        eye.localPosition = Vector3.Lerp(stands, self.InverseTransformPoint(kneels + side * to), how);
    }

    /// Both hands at the far corners.
    void Hands(float there)
    {
        foreach (int hand in new[] { -1, 1 })
        {
            int i = Mathf.RoundToInt((hand * apart / length + 0.5f) * Nx);
            (hand < 0 ? left : right).SetPositionAndRotation(Vector3.Lerp(Home(hand), frame.TransformPoint(at[Ny * (Nx + 1) + i] + new Vector3(0, -0.006f, 0)), there), Down(hand));
        }
        (camper.Held[0], camper.Held[1]) = (onLeft, onRight);
    }

    public override void Show(float dt, float t, float length)
    {
        float each = (length - 0.12f - From) / Dabs, f = (t - From) / each;
        int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, Dabs - 1);
        Vector2 now = Spot(i), last = Spot(Mathf.Max(0, i - 1));
        float k = Mathf.Clamp01(f - i);
        var to = Vector3.Lerp(OnCloth(last), OnCloth(now), Ease(0, 0.45f, k));
        Kneel(1, 0.55f * Vector3.Dot(to - frame.position, side) * Ease(Laid, From + 0.3f, t), dt); // the body goes with the hand
        Lay(1 - Ease(0, Laid, t));
        if (t < Laid) { Hands(1); return; }
        // Down on it at half of its time, pressed, and off again.
        float off = f < 0 ? 0.05f : 0.022f * (1 - Ease(0.25f, 0.5f, k) + Ease(0.75f, 1, k));
        rag.position = Vector3.Lerp(Home(1), to + Vector3.up * (0.03f + off), Ease(Laid - 0.25f, From + 0.1f, t));
        if (f >= 0 && k > 0.5f && dabbed < i) { dabbed = i; Dab(now, 0.17f, 0.92f); if (i == Dabs - 1) Dab(new Vector2(0.5f, 0.5f), 9, 0.35f); }
        // The left hand flat on the near edge, under the belly, before the rag.
        var rest = frame.TransformPoint(Mathf.Max(-apart, (fish.x - 0.5f) * this.length + 0.05f), 0.004f, -wide / 2 + 0.045f);
        flat.SetPositionAndRotation(Vector3.Lerp(left.position, rest, Ease(Laid, Laid + 0.25f, t)), Quaternion.LookRotation(inward * 0.75f + side * 0.6f, -frame.up));
        (camper.Held[0], camper.Held[1]) = (onCloth, onRag);
    }

    /// Taken up by its far corners, the print to the eye, and away with it.
    public override bool After(float dt, float t)
    {
        const float end = 0.95f;
        if (rag.gameObject.activeSelf) rag.gameObject.SetActive(false);
        Kneel(1, lean * Mathf.Exp(-9 * dt), dt);
        Lay(Ease(0.2f, 0.75f, t));
        Hands(Ease(0, 0.2f, t));
        return t < end;
    }

    public override bool Leaves(float dt)
    {
        Kneel(Mathf.MoveTowards(down, 0, dt / 0.6f), 0, 0);
        if (down > 0) return true;
        walker.Seated = false;
        body.enabled = true;
        return false;
    }

    public override void Clear()
    {
        base.Clear();
        shown.Release();
        foreach (var made in new Object[] { shown, brush, skin }) Pot.Discard(made);
    }
}
