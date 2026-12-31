using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A fish printed on cloth (FishPrint, PrintLine): kneeling, a sheet spread before the knees, the fish on its side with the head to the left; both hands lay the cloth over it by its far corners, the left one lies flat on it, the right dabs
/// a rag of charcoal from head to tail and the fish comes out where it went; then the cloth is taken up by the same corners, the print to the eye. A fish let go is drawn first, faintly, and worked over on the bare cloth.
/// From films of gyotaku and what is written on the dabbed kind (Tools/handoff/making-hands.md 8).
public class Printing : Handwork
{
    const float High = 0.44f, Back = 0.2f, Before = 0.52f; // m: the eyes over the cloth and behind its middle; its middle from the feet
    const float Laid = 0.65f, From = 0.8f; // s: the cloth lies; the first dab
    const int Dabs = 8, Nx = 48;
    static readonly Color Coal = new(0.012f, 0.011f, 0.01f);

    readonly Walker walker;
    readonly CharacterController body;
    readonly Transform self;
    readonly Catch kept;
    readonly IEnumerator<int> ready; // the search for the place and all that lies there, a little in every frame
    Transform frame, cloth, rag, left, right, flat;
    HandHold onLeft, onRight, onRag, onCloth;
    RenderTexture shown;
    Material skin, brush;
    Mesh sheet;
    readonly int Ny; // rows of the cloth, of some 2 cm
    readonly Vector3[] at;
    readonly float[] bump;
    readonly (float from, float to)[] bands; // of the day's cloth (PrintLine.OnDay); null for a sheet of its own
    readonly float size, shows; // how long the fish is, m; how much of it is on the cloth, 0 to 1
    readonly float length, wide, apart; // of the sheet, m; half the way between the hands
    readonly Vector3 stands = Vector3.up * Camper.Standing, from; // `from`, `to`: the feet
    Vector3 inward, side, kneels, to;
    float walks;
    bool found; // all is there: one can go
    readonly Rect fish, place; // of the fish on the sheet, 0 to 1; of its picture on the prints
    float gone, down, lean, raised = -1;
    int dabbed = -1;

    public static bool Can(Making making, Camper camper) => Ink.Paint && !camper.Seated && camper.ground && PrintLine.Canvas();

    public Printing(Making making, Camper camper, Catch c, bool day) : base(making, camper)
    {
        (self, walker, body) = (making.transform, making.GetComponent<Walker>(), making.GetComponent<CharacterController>());
        if (day) (length, wide, place, fish, size, bands) = PrintLine.OnDay(c);
        else
        {
            (length, place, fish) = PrintLine.On(c);
            (wide, size) = (length * PrintLine.Wide, FishPrint.Long(c));
        }
        shows = Mathf.Min(1, (1 - fish.x) / fish.width);
        Ny = day ? Mathf.CeilToInt(wide / 0.02f) : 18;
        (at, bump) = (new Vector3[(Nx + 1) * (Ny + 1)], new float[(Nx + 1) * (Ny + 1)]);
        apart = Mathf.Min(0.24f, length / 2 - 0.02f);
        (kept, from, to) = (c, self.position, self.position);
        walker.Seated = true;
        body.enabled = false;
        ready = Ready();
    }

    /// A step of it takes well under a millisecond, but for the few that make a mesh or a picture. All at once it held the game still as the page closed.
    IEnumerator<int> Ready()
    {
        var c = kept;
        var loads = Application.isPlaying ? Resources.LoadAsync<Texture2D>("fishprints") : null; // while the place is looked for
        float Ground(Vector3 p) => camper.ground.SampleHeight(p) + camper.ground.transform.position.y;
        // The ground near by where least stands or lies, the nearest to where one stands and looks: pegs, guy lines and stones came up through the cloth.
        Vector3 ahead = Vector3.ProjectOnPlane(self.forward, Vector3.up).normalized, best = -ahead;
        var room = new Vector3(length / 2 + 0.1f, 0.12f, wide / 2 + 0.1f);
        var (things, one) = (new Dictionary<(int, int), (Vector3 at, float bad)>(), new List<Vector3>()); // the worst in every 10 cm
        var round = new Bounds(self.position + Vector3.up * 0.2f, new Vector3(5.4f, 1, 5.4f));
        void Thing(Vector3 p, float bad)
        {
            var cell = (Mathf.FloorToInt(p.x * 10), Mathf.FloorToInt(p.z * 10));
            if (!things.TryGetValue(cell, out var had) || had.bad < bad) things[cell] = (p, bad);
        }
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || !r.bounds.Intersects(round) || r.transform.IsChildOf(self) || !r.TryGetComponent<MeshFilter>(out var form) || form.sharedMesh is not { } mesh) continue;
            yield return 0;
            if (!r) continue;
            if (!mesh.isReadable || mesh.vertexCount > 60000) // most models of the built game are not: as wide as its box
            {
                var box = r.bounds;
                if (box.size.magnitude < 4) for (float x = box.min.x; x < box.max.x + 0.1f; x += 0.1f) for (float z = box.min.z; z < box.max.z + 0.1f; z += 0.1f)
                    if (new Vector3(Mathf.Min(x, box.max.x), box.center.y, Mathf.Min(z, box.max.z)) is var p && round.Contains(p)) Thing(p, 40);
                continue;
            }
            mesh.GetVertices(one);
            var there = r.localToWorldMatrix;
            for (int v = 0; v < one.Count; v++)
            {
                if (there.MultiplyPoint3x4(one[v]) is var p && round.Contains(p) && p.y - Ground(p) is > 0.02f and var over_) Thing(p, over_ > 0.06f ? 40 : 1); // a peg is worse than a pebble
                if (v % 1000 == 999) yield return 0;
            }
        }
        float least = float.MaxValue;
        for (int i = 0; i < 72; i++) // where one stands, a step off, two steps off
        {
            var way = Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * ((i % 24 + 1) / 2) * 15, 0) * ahead;
            var feet = from + way * (i / 24 * 0.7f);
            feet.y = Ground(feet);
            var spot = feet + way * Before;
            spot.y = Ground(spot);
            var across = Vector3.Cross(Vector3.up, way);
            float bad = i * 0.5f + ((spot - camper.fire.transform.position).magnitude < 0.6f + length / 2 ? 9e5f : 0);
            foreach (var hit in Physics.OverlapBox(spot + Vector3.up * 0.16f, room, Quaternion.LookRotation(way), ~0, QueryTriggerInteraction.Ignore)) if (hit is not TerrainCollider && hit.transform != self) bad += 9e4f;
            if (i >= 24) foreach (var hit in Physics.SphereCastAll(from + Vector3.up * 0.45f, 0.2f, way, i / 24 * 0.7f, ~0, QueryTriggerInteraction.Ignore)) if (hit.collider is not TerrainCollider && hit.transform != self) bad += 9e4f;
            foreach (var (p, how) in things.Values) if (p.y < spot.y + 0.6f && Mathf.Abs(Vector3.Dot(p - spot, way)) < room.z && Mathf.Abs(Vector3.Dot(p - spot, across)) < room.x) bad += how;
            if (bad < least) (least, best, to) = (bad, way, feet);
            yield return 0;
        }
        (inward, side) = (best, Vector3.Cross(Vector3.up, best));
        walks = Vector3.Distance(from, to) / 1.6f;
        var middle = to + best * Before;
        Vector3 On(float x, float z) { var p = middle + side * x + best * z; p.y = Ground(p); return p; }
        var normal = Vector3.Cross(On(0, wide / 2) - On(0, -wide / 2), On(length / 2, 0) - On(-length / 2, 0)).normalized;
        frame = new GameObject("Cloth on the ground").transform;
        frame.SetParent(root, false);
        frame.SetPositionAndRotation(On(0, 0), Quaternion.LookRotation(Vector3.ProjectOnPlane(best, normal), normal));
        float over = 0;
        for (int i = 0; i < 35; i++) over = Mathf.Max(over, frame.InverseTransformPoint(On((i % 7 / 6f - 0.5f) * length, (i / 7 / 4f - 0.5f) * wide)).y);
        frame.position += normal * (over + 0.012f);
        kneels = to + best * (Before - Back) + Vector3.up * (frame.position.y - to.y + High + 0.25f * (Mathf.Max(length, 1.7f * wide) - 0.62f));
        yield return 0;

        // A spare piece of canvas under it, its edges on the ground.
        var under = Grid(12, 8, (u, v) => { var p = new Vector3((u - 0.5f) * (length + 0.14f), -0.003f, (v - 0.5f) * (wide + 0.14f)); if (u is 0 or 1 || v is 0 or 1) p.y = Mathf.Min(p.y, frame.InverseTransformPoint(On(p.x, p.z)).y + 0.008f); return p; });
        Lies("Canvas under it", under, PrintLine.Canvas());

        if (camper.Bag.Any(f => f.kind == c.kind && Mathf.Abs(f.kg - c.kg) < 1e-3f)) for (var laid = Fish(c); laid.MoveNext();) yield return 0;
        yield return 0;
        while (loads is { isDone: false }) yield return 0;
        var ink = loads != null ? (Texture2D)loads.asset : Resources.Load<Texture2D>("fishprints");
        // Its smaller sizes made by hand: of themselves they came only with the first dab, and till then the cloth was black wherever it was seen small or aslant.
        shown = new RenderTexture(1024, bands != null ? Mathf.RoundToInt(1024 * wide / length) : 360, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false, anisoLevel = 8 };
        brush = new Material(Ink.Paint) { mainTexture = ink };
        var was = RenderTexture.active;
        RenderTexture.active = shown;
        GL.Clear(false, true, Color.white);
        RenderTexture.active = was;
        bool begun = bands != null && self.GetComponent<PrintLine>().Already(shown, bands);
        shown.GenerateMips();
        yield return 0;
        skin = PrintLine.Sailcloth();
        skin.SetTexture("_BaseColorMap", shown);
        if (begun) skin.SetColor("_BaseColor", Color.white); // the picture has the cloth's own colour
        if (bump.Max() == 0) Dab(new Vector2(0.5f, 0.5f), 9, 0.2f); // as it was measured
        if (bands is { Length: 3 }) Fold(bands[2].to - bands[2].from);
        sheet = Grid(Nx, Ny, (u, v) => new Vector3((u - 0.5f) * length, 0, (v - 0.5f) * wide));
        sheet.MarkDynamic();
        cloth = Lies("Cloth", sheet, skin);
        Limp();
        Lay(1);
        yield return 0;

        rag = new GameObject("Rag of charcoal").transform;
        left = new GameObject("Left corner").transform;
        right = new GameObject("Right corner").transform;
        flat = new GameObject("Hand on the cloth").transform;
        foreach (var t in new[] { rag, left, right, flat }) t.SetParent(root, false);
        rag.rotation = Down(1);
        // A ball of cloth tied off, black with charcoal, held by its neck.
        var ball = new Vector3[9];
        for (int i = 0; i < 9; i++) ball[i] = new Vector3(0.0012f * Mathf.Sin(i * 2.1f), 0.008f - 0.0045f * i, 0.0012f * Mathf.Sin(i * 1.3f));
        var pad = Part("Dabber", Tube.Along(ball, k => 0.0045f + 0.0145f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((k - 0.22f) / 0.86f)), 14), Skin(new Color(0.1f, 0.095f, 0.09f), 0.05f));
        pad.SetParent(rag, false);
        pad.localRotation = Quaternion.Inverse(rag.rotation) * Quaternion.LookRotation(best);
        onLeft = HandHold.Pinch(left, Vector3.zero, Vector3.forward, new Vector3(-0.5f, -0.87f, 0));
        onRight = HandHold.Pinch(right, Vector3.zero, Vector3.forward, new Vector3(0.5f, -0.87f, 0));
        onRag = HandHold.Pinch(rag, Vector3.zero, Vector3.forward, new Vector3(0.5f, -0.87f, 0));
        onCloth = new HandHold(flat, Vector3.zero, Vector3.forward); // an open palm; turned over it lies on the cloth
        (onLeft.Elbow, onRight.Elbow, onRag.Elbow, onCloth.Elbow) = (Beside(-1), Beside(1), Beside(1), Beside(-1));
        foreach (var h in new[] { onLeft, onRight, onRag, onCloth }) h.Tucked = true; // on the way down and up one looks straight down on the shoulders
        found = true;
    }

    Vector3 Beside(int hand) => side * (hand * 0.5f) - inward * 0.8f;
    /// As Melting holds its twig: over what it takes, the wrist hardly bent.
    Quaternion Down(int hand) => Quaternion.LookRotation(Vector3.down * 0.87f - inward * 0.43f - side * (hand * 0.25f), inward);
    Vector3 Home(int hand) => eye.position + side * (hand * 0.27f) + Vector3.down * 0.42f - inward * 0.25f; // behind the lower edge of the view, standing too

    Transform Lies(string name, Mesh mesh, Material of)
    {
        var part = Part(name, mesh, of);
        part.SetParent(frame, false);
        return part;
    }

    /// Only a skinned mesh remembers where each point of it was a frame ago. Drawn as a stiff thing the moving cloth left pale and dark streaks behind it on the canvas.
    void Limp()
    {
        Bounce.Off(cloth);
        var stiff = cloth.GetComponent<MeshRenderer>();
        stiff.enabled = false;
        Object.DestroyImmediate(stiff);
        (sheet.boneWeights, sheet.bindposes) = (System.Array.ConvertAll(at, _ => new BoneWeight { weight0 = 1 }), new[] { Matrix4x4.identity });
        var limp = cloth.gameObject.AddComponent<SkinnedMeshRenderer>();
        (limp.sharedMesh, limp.sharedMaterial, limp.bones, limp.rootBone, limp.shadowCastingMode) = (sheet, skin, new[] { cloth }, cloth, UnityEngine.Rendering.ShadowCastingMode.Off);
        limp.localBounds = new Bounds(Vector3.zero, Vector3.one * (2 * length)); // it does not follow the points by itself
        Bounce.On(cloth);
    }

    /// The kept fish itself on its side, and how high the cloth will lie over it.
    IEnumerator<int> Fish(Catch c)
    {
        var pole = Object.FindAnyObjectByType<Drying>();
        int model = System.Array.IndexOf(Species.Models, Species.Of(c.kind).model);
        if (!pole || model < 0) yield break;
        var of = angler.fishes[model];
        var mesh = pole.near[model];
        float thick = 0;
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
        // As high as the fish stands at each place, fins and all: its triangles laid out on the cloth's own grid.
        var (verts, faces) = (mesh.vertices, mesh.triangles);
        for (int v = 0; v < verts.Length; v++) verts[v] = lies.localPosition + lies.localRotation * verts[v] * size;
        for (int f = 0; f < faces.Length; f += 3)
        {
            if (f % 600 == 0) yield return 0;
            Vector3 a = verts[faces[f]], b = verts[faces[f + 1]], d = verts[faces[f + 2]];
            int fine = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((b - a).magnitude, (d - a).magnitude) / (0.6f * wide / Ny)), 1, 12);
            for (int m = 0; m <= fine; m++) for (int n = 0; n <= fine - m; n++)
            {
                var p = a + (b - a) * (m / (float)fine) + (d - a) * (n / (float)fine);
                int i = Mathf.FloorToInt((p.x / length + 0.5f) * Nx), j = Mathf.FloorToInt((p.z / wide + 0.5f) * Ny);
                if (i < 0 || j < 0 || i >= Nx || j >= Ny) continue;
                foreach (int k in new[] { 0, 1, Nx + 1, Nx + 2 }) bump[j * (Nx + 1) + i + k] = Mathf.Max(bump[j * (Nx + 1) + i + k], p.y + 0.004f);
            }
        }
        // It hangs from the edge of the fish to the ground.
        for (int pass = 0; pass < 6; pass++)
            for (int j = 1; j < Ny; j++) for (int i = 1; i < Nx; i++)
            {
                int p = j * (Nx + 1) + i;
                bump[p] = Mathf.Max(bump[p], 0.24f * (bump[p - 1] + bump[p + 1] + bump[p - Nx - 1] + bump[p + Nx + 1]));
            }
        // Where the fish runs off the cloth the rim goes over it in one soft bow: the highest round about, evened out, so that it never dips into the fish.
        const int Rim = 10, Near = 3;
        var (high, soft) = (new float[Ny + 1], new float[Ny + 1]);
        for (int i = Nx - Rim; i <= Nx; i++)
        {
            float Mean(float[] of, int j) { float sum = 0; for (int k = -Near; k <= Near; k++) sum += j + k > Ny ? 0 : of[Mathf.Max(0, j + k)]; return sum / (2 * Near + 1); }
            for (int j = 0; j <= Ny; j++) { high[j] = 0; for (int k = Mathf.Max(0, j - 2 * Near); k <= Mathf.Min(Ny, j + 2 * Near); k++) high[j] = Mathf.Max(high[j], bump[k * (Nx + 1) + i]); }
            for (int j = 0; j <= Ny; j++) soft[j] = Mean(high, j);
            for (int j = 0; j <= Ny; j++)
            {
                int p = j * (Nx + 1) + i;
                float even = Mathf.Lerp(bump[p], Mean(soft, j), (i - Nx + Rim) / (Rim * 0.7f));
                bump[p] = Mathf.Max(bump[p], even);
            }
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
                // Over the fish wherever it is just now above it.
                float row = Mathf.Clamp((p.x / wide + 0.5f) * Ny, 0, Ny - 1e-3f);
                int under = (int)row * (Nx + 1) + i;
                // The higher of the two rows: between them the back and the snout came through as it moved.
                at[n] = new Vector3(x * length, Mathf.Max(p.y - sag, up == 0 ? bump[n] : Mathf.Max(bump[under], bump[under + Nx + 1])), p.x);
            }
        }
        sheet.SetVertices(at);
        sheet.RecalculateNormals();
        sheet.RecalculateBounds();
    }

    /// An hour of the cloth is tucked away under what lies nearer, so many points of it (PrintLine.OnDay): that edge stands up a little, and its shadow is on what still looks out.
    void Fold(float nearer)
    {
        float all = bands.Sum(b => b.to - b.from), v = nearer / all, deep = 60 / all;
        for (int j = 0; j <= Ny; j++)
            if (v - j / (float)Ny is >= 0 and var off && off * wide < 0.06f)
                for (int i = 0; i <= Nx; i++) bump[j * (Nx + 1) + i] = Mathf.Max(bump[j * (Nx + 1) + i], 0.011f * (1 - off * wide / 0.06f));
        var was = RenderTexture.active;
        RenderTexture.active = shown;
        var ink = brush.mainTexture;
        brush.mainTexture = Texture2D.whiteTexture;
        GL.PushMatrix();
        GL.LoadOrtho();
        brush.SetPass(0);
        GL.Begin(GL.QUADS);
        void Band(float from, float to, float dark, float fades)
        {
            foreach (var (x, y, a) in new[] { (0, from, dark), (1, from, dark), (1, to, fades), (0, to, fades) }) { GL.Color(new Color(0.03f, 0.024f, 0.016f, a)); GL.TexCoord2(0.5f, 0.5f); GL.Vertex3(x, y, 0); }
        }
        Band(v, v + 3 / all, 0.85f, 0.75f);
        Band(v + 3 / all, v + deep, 0.7f, 0);
        GL.End();
        GL.PopMatrix();
        brush.mainTexture = ink;
        RenderTexture.active = was;
        shown.GenerateMips();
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
        shown.GenerateMips();
    }

    Vector2 Spot(int i) => new((i + 0.5f) / Dabs * shows, i % 2 == 0 ? 0.6f : 0.42f);
    Vector3 OnCloth(Vector2 spot)
    {
        float u = fish.x + fish.width * spot.x, v = fish.y + fish.height * spot.y;
        int n = Mathf.RoundToInt(v * Ny) * (Nx + 1) + Mathf.RoundToInt(u * Nx);
        return frame.TransformPoint((u - 0.5f) * length, bump[n], (v - 0.5f) * wide);
    }

    /// The highest the cloth lies round here, a finger's width to each side.
    Vector3 Top(float x, float z)
    {
        float high = 0;
        for (int k = 0; k < 9; k++)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(((x + 0.03f * (k % 3 - 1)) / length + 0.5f) * Nx), 0, Nx), j = Mathf.Clamp(Mathf.RoundToInt(((z + 0.03f * (k / 3 - 1)) / wide + 0.5f) * Ny), 0, Ny);
            high = Mathf.Max(high, bump[j * (Nx + 1) + i]);
        }
        return frame.TransformPoint(x, high + 0.003f, z);
    }

    public override bool Comes(float dt)
    {
        if (!found)
        {
            // Some tenths of a second, standing, the eyes going down to the ground before the feet.
            walker.Toward(self.forward * Before - stands, 1 - Mathf.Exp(-3 * dt));
            double until = Time.realtimeSinceStartupAsDouble + 0.002;
            while (Time.realtimeSinceStartupAsDouble < until && ready.MoveNext()) { }
            return false;
        }
        gone += dt;
        self.position = walks > 0 ? Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, gone / walks)) : to;
        Kneel(Ease(walks, walks + 0.7f, gone), 0, dt);
        // The cloth comes with the hands, from the body and with the knees: at once at their full reach, the shoulders were drawn into the view.
        cloth.position = frame.position + Hands(Ease(walks + 0.1f, walks + 0.65f, gone));
        return gone > walks + 0.7f;
    }

    /// `dt` 0: getting up, the eyes are free.
    void Kneel(float how, float to, float dt)
    {
        (down, lean) = (how, to);
        if (dt > 0) walker.Toward(frame.position + side * to - eye.position, 1 - Mathf.Exp(-6 * dt));
        eye.localPosition = Vector3.Lerp(stands, self.InverseTransformPoint(kneels + side * to), how);
    }

    /// Both hands at the far corners, or on their way there from the body; gives how far they still are from them.
    Vector3 Hands(float there)
    {
        var off = Vector3.zero;
        foreach (int hand in new[] { -1, 1 })
        {
            int i = Mathf.RoundToInt((hand * apart / length + 0.5f) * Nx);
            Vector3 corner = frame.TransformPoint(at[Ny * (Nx + 1) + i] + new Vector3(0, -0.006f, 0)), now = Vector3.Lerp(Home(hand), corner, there);
            (hand < 0 ? left : right).SetPositionAndRotation(now, Down(hand));
            off += (now - corner) / 2;
        }
        (camper.Held[0], camper.Held[1]) = (onLeft, onRight);
        return off;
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
        // The left hand flat before the snout, or on it where the fish fills the cloth: as high as the cloth lies there.
        float snout = (fish.x - 0.5f) * this.length, x = Mathf.Max(-0.3f, snout - 0.07f, -this.length / 2), z = x > snout ? 0.01f - wide / 2 : -0.22f * wide; // clear of the dabs
        Vector3 palm = Top(x, z), tips = Top(x + 0.02f, z + 0.1f);
        flat.SetPositionAndRotation(Vector3.Lerp(left.position, palm, Ease(Laid, Laid + 0.25f, t)), Quaternion.LookRotation(tips - palm, -frame.up));
        (camper.Held[0], camper.Held[1]) = (onCloth, onRag);
    }

    /// Taken up by its far corners as far as the print still looks to the eye.
    public override bool After(float dt, float t)
    {
        const float end = 0.95f, seen = 0.42f; // of the way up: hanging, one saw it from above on its edge
        if (rag.gameObject.activeSelf) rag.gameObject.SetActive(false);
        Kneel(1, lean * Mathf.Exp(-9 * dt), dt);
        Lay(seen * Ease(0.2f, 0.6f, t));
        Hands(Ease(0, 0.2f, t));
        return t < end;
    }

    public override bool Leaves(float dt)
    {
        Kneel(Mathf.MoveTowards(down, 0, dt / 0.6f), 0, 0);
        if (down > 0)
        {
            // All of it is drawn in under the view while one gets up; gone at once it was as if it had never been.
            frame.position -= inward * (dt * 2.2f);
            Hands(1);
            return true;
        }
        Away();
        walker.Seated = false;
        body.enabled = true;
        return false;
    }

    /// Not before one stands (Leaves).
    public override void Clear() { if (rag) rag.gameObject.SetActive(false); }

    void Away()
    {
        base.Clear();
        if (shown) shown.Release();
        foreach (var made in new Object[] { shown, brush, skin }) if (made) Pot.Discard(made); // broken off before all was there
    }
}
