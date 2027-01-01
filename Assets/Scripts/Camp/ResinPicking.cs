using System.Collections.Generic;
using UnityEngine;

/// Dry resin on a spruce, picked off with the fingers (Tools/handoff/making-hands.md 2): standing at arm's length, the left palm on the bark; the right works a lump loose with thumb and two fingers and takes it down to the pouch, three times.
/// Forage keeps where it is and what comes of it; this lays it on the bark and shows the hands.
public class ResinPicking : Handwork
{
    public const float Long = 3 * One;
    const float One = 1.7f, Stands = 0.5f; // s a lump; m from the bark to the feet
    const int Rows = 14, Across = 6;

    /// Where it lies on a trunk: its middle, where the bark looks there, and a place on the bark for the other hand.
    public struct Place { public Vector3 at, outward, brace, braceOut; }

    // --- on the bark

    static readonly Dictionary<GameObject, Vector3[]> barks = new(); // corners of the trunk's triangles at the height of the breast, in the tree's own space

    static Vector3[] Bark(GameObject look)
    {
        if (barks.TryGetValue(look, out var known)) return known;
        var near = look.GetComponent<LODGroup>().GetLODs()[0].renderers[0];
        var (mesh, own) = (near.GetComponent<MeshFilter>().sharedMesh, look.transform.worldToLocalMatrix * near.transform.localToWorldMatrix);
        var at = System.Array.ConvertAll(mesh.vertices, own.MultiplyPoint3x4);
        var corners = new List<Vector3>();
        for (int part = 0; part < mesh.subMeshCount; part++)
        {
            if (!near.sharedMaterials[part].name.EndsWith("_bark")) continue;
            var faces = mesh.GetTriangles(part);
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = at[faces[i]], b = at[faces[i + 1]], c = at[faces[i + 2]];
                if (Mathf.Max(a.y, b.y, c.y) > 0.4f && Mathf.Min(a.y, b.y, c.y) < 3 && a.x * a.x + a.z * a.z < 0.36f) { corners.Add(a); corners.Add(b); corners.Add(c); }
            }
        }
        return barks[look] = corners.ToArray();
    }

    static readonly Dictionary<GameObject, Vector3[]> boughs = new(); // every fourth corner of the needles low enough to hang before the eyes

    /// No needles of this tree hang between the bark at `at` and the eyes of one who stands before it or comes from there, `far` metres; `outward` level.
    public static bool Open(GameObject look, Pose stand, Vector3 scale, Vector3 at, Vector3 outward, float far)
    {
        if (!boughs.TryGetValue(look, out var low))
        {
            var near = look.GetComponent<LODGroup>().GetLODs()[0].renderers[0];
            var (mesh, own) = (near.GetComponent<MeshFilter>().sharedMesh, look.transform.worldToLocalMatrix * near.transform.localToWorldMatrix);
            var (all, found) = (mesh.vertices, new List<Vector3>());
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                if (near.sharedMaterials[part].name.EndsWith("_bark")) continue;
                var faces = mesh.GetTriangles(part);
                for (int i = 0; i < faces.Length; i += 4) if (own.MultiplyPoint3x4(all[faces[i]]) is { y: < 4 } p) found.Add(p);
            }
            boughs[look] = low = found.ToArray();
        }
        var right = Vector3.Cross(Vector3.up, outward);
        var to = Matrix4x4.TRS(stand.position, stand.rotation, scale);
        int within = 0;
        foreach (var p in low)
        {
            var d = to.MultiplyPoint3x4(p) - at;
            if (d.y is > -0.6f and < 0.75f && Mathf.Abs(Vector3.Dot(d, right)) < 0.45f && Vector3.Dot(d, outward) is > -0.05f and var deep && deep < far && ++within > 3) return false;
        }
        return true;
    }

    /// The lower two metres of a spruce, broken off long ago: the tree's own trunk, its corners above the break brought down to it, and the grey wood of the break. It stays where it is put.
    public static void Snag(GameObject look, Pose stand, int seed, Angler angler)
    {
        float Break(float turn) => 2.05f + 0.16f * Mathf.Sin(turn + seed) + 0.09f * Mathf.Sin(3 * turn + 2 * seed) + 0.05f * Mathf.Sin(7 * turn);
        var near = look.GetComponent<LODGroup>().GetLODs()[0].renderers[0];
        var (whole, own) = (near.GetComponent<MeshFilter>().sharedMesh, look.transform.worldToLocalMatrix * near.transform.localToWorldMatrix);
        var at = System.Array.ConvertAll(whole.vertices, own.MultiplyPoint3x4);
        int bark = System.Array.FindIndex(near.sharedMaterials, m => m.name.EndsWith("_bark"));
        var (kept, faces, all) = (new List<int>(), new List<int>(), whole.GetTriangles(bark));
        var now = new Dictionary<int, int>();
        bool Off(Vector3 p) => p.x * p.x + p.z * p.z > (p.y > 0.36f ? 0.04f : 0.36f); // no boughs: the trunk stays within 18 cm, and what was left of them hung beside it
        bool Over(Vector3 p) => p.y > Break(Mathf.Atan2(p.x, p.z));
        for (int i = 0; i < all.Length; i += 3)
        {
            Vector3 a = at[all[i]], b = at[all[i + 1]], c = at[all[i + 2]];
            if (Off(a) || Off(b) || Off(c) || Over(a) && Over(b) && Over(c)) continue;
            for (int k = 0; k < 3; k++)
            {
                if (!now.TryGetValue(all[i + k], out int n)) { now[all[i + k]] = n = kept.Count; kept.Add(all[i + k]); }
                faces.Add(n);
            }
        }
        T[] Of<T>(T[] from) => from.Length == 0 ? from : System.Array.ConvertAll(kept.ToArray(), i => from[i]);
        var mesh = new Mesh { name = "Broken trunk", vertices = System.Array.ConvertAll(Of(at), p => { p.y = Mathf.Min(p.y, Break(Mathf.Atan2(p.x, p.z))); return p; }) };
        (mesh.uv, mesh.uv2, mesh.colors) = (Of(whole.uv), Of(whole.uv2), Of(whole.colors));
        mesh.SetTriangles(faces, 0);
        mesh.normals = System.Array.ConvertAll(Of(whole.normals), n => own.MultiplyVector(n).normalized);
        mesh.RecalculateTangents();
        // The break: a ring on the bark and the rotten middle lower than it.
        const int sides = 24;
        var (ring, inner) = (new Vector3[sides + 1], new List<int>());
        float wide = 0;
        for (int i = 0; i < sides; i++)
        {
            float turn = i * 2 * Mathf.PI / sides;
            var way = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
            float r = Hit(Bark(look), way + Vector3.up * Break(turn), -way, out float far) ? 1 - far : wide;
            wide = wide == 0 ? r : Mathf.Min(r, wide * 1.15f); // not out along a branch
            ring[i] = way * wide + Vector3.up * Break(turn);
            inner.AddRange(new[] { i, (i + 1) % sides, sides });
        }
        ring[sides] = Vector3.up * 1.9f;
        var broken = new Mesh { name = "Break", vertices = ring };
        broken.SetTriangles(inner, 0);
        broken.RecalculateNormals();
        var snag = new GameObject("Broken spruce trunk").transform;
        snag.SetPositionAndRotation(stand.position, stand.rotation);
        foreach (var (m, skin) in new[] { (mesh, near.sharedMaterials[bark]), (broken, angler.Stained(new Color(0.36f, 0.3f, 0.23f), 0.1f)) }) Angler.Part(m.name, m, skin, snag).gameObject.AddComponent<Shed>().mesh = m;
        var body = snag.gameObject.AddComponent<CapsuleCollider>();
        (body.radius, body.height, body.center) = (wide, 2.2f, Vector3.up * 1.05f);
        var group = snag.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(0.015f, snag.GetComponentsInChildren<Renderer>()) }); // gone from some 130 m on
        group.RecalculateBounds();
        Debug.Log($"SNAG {faces.Count / 3 + sides} triangles, {wide:0.00} m thick, at {stand.position}");
    }

    static bool Hit(Vector3[] faces, Vector3 from, Vector3 way, out float far)
    {
        far = float.MaxValue;
        for (int i = 0; i < faces.Length; i += 3)
        {
            Vector3 a = faces[i], u = faces[i + 1] - a, v = faces[i + 2] - a, p = Vector3.Cross(way, v);
            float d = Vector3.Dot(u, p);
            if (Mathf.Abs(d) < 1e-9f) continue;
            var s = from - a;
            float x = Vector3.Dot(s, p) / d;
            if (x is < 0 or > 1) continue;
            var q = Vector3.Cross(s, u);
            float y = Vector3.Dot(way, q) / d, t = Vector3.Dot(v, q) / d;
            if (y >= 0 && x + y <= 1 && t > 0 && t < far) far = t;
        }
        return far < float.MaxValue;
    }

    /// A run of it down the side of a tree that looks `way`, its middle at the height `high` in the world; three lumps on it. Null where the bark is too uneven or a branch stands there.
    public static Transform Run(GameObject look, Pose stand, Vector3 scale, Vector3 way, float high, int seed, Angler angler, Transform root, out Place place, out Transform[] lumps)
    {
        (place, lumps) = (default, null);
        var faces = Bark(look);
        var into = Matrix4x4.TRS(stand.position, stand.rotation, scale).inverse;
        var up = stand.rotation * Vector3.up;
        float round = 0;
        bool On(float height, float turn, out Vector3 at, out Vector3 outward)
        {
            outward = Quaternion.AngleAxis(turn, Vector3.up) * way;
            var middle = stand.position + up * ((height - stand.position.y) / up.y);
            bool hit = Hit(faces, into.MultiplyPoint3x4(middle + outward), into.MultiplyVector(-outward), out float far);
            at = middle + outward * (1 - far);
            if (hit && round == 0) round = 1 - far;
            return hit && Mathf.Abs(1 - far - round) < 0.035f;
        }
        if (!On(high, 0, out place.at, out place.outward) || round < 0.08f || !On(high + 0.05f, 30 * 0.2f / Mathf.Max(0.16f, round), out place.brace, out place.braceOut)) return null;
        if (On(high + 0.16f, 30 * 0.2f / Mathf.Max(0.16f, round), out var above, out var aboveOut)) (place.brace, place.braceOut) = (above, aboveOut); // over the hand that picks: beside it the left thumb lay on the resin, tip to tip with the right one
        // As on photographs of spruces: orange brown where it is thick, a whitish crust only along the edge, thin tongues beside it that end in a drop, and the bark dark round it.
        var (points, uvs, sides, spots) = (new List<Vector3>(), new List<Vector2>(), new List<int>(), new Vector3[3]);
        bool Tongue(float top, float tall, float half, float beside, int rows, int across, bool drop)
        {
            int first = points.Count;
            for (int r = 0; r < rows; r++)
            {
                float k = r / (rows - 1f), wide = drop ? half * (0.75f + 0.25f * Mathf.Sin(r * 2.1f + seed) + 0.7f * Mathf.Exp(-60 * (k - 0.93f) * (k - 0.93f) * 4)) * Mathf.Min(1, (1 - k) * 14 + 0.15f)
                    : 0.004f + half * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.7f)) * (0.75f + 0.25f * Mathf.Sin(r * 2.3f + seed) + 0.15f * Mathf.Sin(r * 4.1f));
                float aside = beside + (drop ? 0.004f : 0.009f) * Mathf.Sin(k * 5 + seed);
                for (int c = 0; c < across; c++)
                {
                    float x = c * 2 / (across - 1f) - 1;
                    if (!On(high + top - tall * k, (aside + x * wide * (1 + 0.2f * Mathf.Sin(r * 3.7f + 2 * x + seed))) / round * Mathf.Rad2Deg, out var at, out var outward)) { points.RemoveRange(first, points.Count - first); uvs.RemoveRange(first, uvs.Count - first); return false; }
                    // Knobbly, thick in the middle, its edges in the bark.
                    points.Add(at + outward * (Mathf.Abs(x) > 0.99f ? -0.0015f : (drop ? 0.35f + 0.4f * k : 0.6f + 0.3f * Mathf.Sin(r * 1.9f + c * 2.6f + seed)) * 0.0075f * (1 - x * x)));
                    uvs.Add(new Vector2(c / (across - 1f), (top - tall * k) / 0.25f));
                    if (!drop && c == across / 2 && (r is 4 or 7 or 10)) spots[(r - 4) / 3] = at + outward * 0.007f;
                }
            }
            for (int r = 0; r < rows - 1; r++) for (int c = 0; c < across - 1; c++)
            {
                int p = first + r * across + c, q = p + across;
                sides.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q });
            }
            return true;
        }
        if (!Tongue(0.125f, 0.25f, 0.015f, 0, Rows, Across, false)) return null;
        // A tongue that would hang over a branch is left out.
        Tongue(-0.09f, 0.13f, 0.0045f, 0.004f, 10, 4, true);
        Tongue(0.02f, 0.17f, 0.004f, -0.02f, 11, 4, true);
        Tongue(0.08f, 0.11f, 0.005f, 0.023f, 9, 4, true);
        var run = new GameObject("Resin on the bark").transform;
        run.SetParent(root, false);
        run.position = place.at;
        Mesh Shaped(string name, List<Vector3> at, List<Vector2> uv, List<int> faces, int middle, Vector3 outward)
        {
            var mesh = new Mesh { name = name, vertices = at.ConvertAll(p => p - run.position).ToArray(), uv = uv.ToArray() };
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            if (Vector3.Dot(mesh.normals[middle], outward) < 0) { faces.Reverse(); mesh.SetTriangles(faces, 0); mesh.RecalculateNormals(); }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
        if (!dull)
        {
            (dull, clear) = (angler.Stained(Color.white, 0.45f), angler.Stained(new Color(0.4f, 0.22f, 0.08f), 0.55f));
            dull.SetTexture("_BaseColorMap", Amber());
            if (Object.FindAnyObjectByType<HotStone>(FindObjectsInactive.Include) is { stain: { } fat }) { (wet = new Material(fat)).SetColor("_BaseColor", new Color(0.045f, 0.026f, 0.012f, 0.75f)); wet.SetFloat("_Smoothness", 0.35f); }
        }
        Transform Lay(string name, Mesh m, Material skin) { var part = Angler.Part(name, m, skin, run); part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; part.gameObject.AddComponent<Shed>().mesh = m; return part.transform; }
        Lay("Run", Shaped("Resin", points, uvs, sides, Across * (Rows / 2) + Across / 2, place.outward), dull);
        // The bark it soaked into: a soft dark patch a little larger than all of it.
        if (wet)
        {
            const int down = 9, wideways = 7;
            var (on, uv, patch) = (new List<Vector3>(), new List<Vector2>(), new List<int>());
            for (int r = 0; r < down; r++) for (int c = 0; c < wideways; c++)
            {
                float u = c / (wideways - 1f), v = r / (down - 1f);
                if (!On(high + 0.19f - 0.5f * v, (u - 0.5f) * 0.13f / round * Mathf.Rad2Deg, out var at, out var outward)) at = stand.position + up * ((high + 0.19f - 0.5f * v - stand.position.y) / up.y) + outward * round; // over the foot of a bough
                on.Add(at + outward * 0.001f); uv.Add(new Vector2(u, v));
                if (r > 0 && c > 0) { int q = on.Count - 1, p = q - wideways; patch.AddRange(new[] { p - 1, p, q - 1, p, q, q - 1 }); }
            }
            Lay("Stained bark", Shaped("Stain", on, uv, patch, on.Count / 2, place.outward), wet);
        }
        lumps = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            lumps[i] = Lay("Lump", Melting.Lump(0.009f + 0.001f * ((seed + i) % 3), seed % 50 + i), clear);
            lumps[i].SetPositionAndRotation(spots[i], Quaternion.LookRotation(Quaternion.AngleAxis(25 * Mathf.Sin(seed + i * 2), place.outward) * Vector3.down, place.outward));
        }
        var group = run.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(0.012f, run.GetComponentsInChildren<Renderer>()) }); // gone from some 18 m on
        group.RecalculateBounds();
        return run;
    }
    static Material dull, clear, wet;

    /// Across it: crust, amber, brown in the middle, amber, crust; blotched along it, so that no edge is a line.
    static Texture2D Amber()
    {
        const int wide = 32, tall = 128;
        var made = new Texture2D(wide, tall, TextureFormat.RGBA32, true) { name = "Resin", wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Mirror };
        for (int y = 0; y < tall; y++)
            for (int x = 0; x < wide; x++)
            {
                float edge = Mathf.Abs((x + 0.5f) * 2 / wide - 1) + 0.5f * (Mathf.PerlinNoise(x * 0.23f, y * 0.13f) - 0.5f), spot = Mathf.PerlinNoise(x * 0.4f + 40, y * 0.3f);
                var amber = Color.Lerp(new Color(0.2f, 0.1f, 0.045f), new Color(0.48f, 0.29f, 0.13f), Mathf.InverseLerp(0.1f, 0.75f, edge + 0.6f * (spot - 0.5f)));
                made.SetPixel(x, y, Color.Lerp(amber, new Color(0.74f, 0.67f, 0.56f), Mathf.InverseLerp(0.5f, 0.8f, edge) * (0.5f + 0.5f * spot)));
            }
        made.Apply(true, true);
        return made;
    }

    // --- the hands

    readonly Walker walker;
    readonly CharacterController body;
    readonly Transform self, tips, palm;
    readonly Transform[] lumps;
    readonly Place place;
    readonly Vector3 from, to, ahead;
    readonly Quaternion facing, reaches;
    readonly HandHold onLump, onBark;
    readonly float walks;
    float gone;
    /// So many are off the bark.
    public int Off { get; private set; }

    public ResinPicking(Forage forage, Camper camper, Place place, Transform[] lumps) : base(forage, camper)
    {
        (this.place, this.lumps, self, walker, body) = (place, lumps, forage.transform, forage.GetComponent<Walker>(), forage.GetComponent<CharacterController>());
        ahead = -place.outward;
        facing = Quaternion.LookRotation(ahead);
        (from, to) = (self.position, place.at + place.outward * Stands);
        to.y = camper.ground.SampleHeight(to) + camper.ground.transform.position.y;
        walks = Mathf.Clamp(Vector3.ProjectOnPlane(to - from, Vector3.up).magnitude / 1.2f, 0.4f, 1.6f);
        (walker.Seated, body.enabled) = (true, false);
        Transform New(string name) { var t = new GameObject(name).transform; t.SetParent(root, false); return t; }
        (tips, palm) = (New("Lump in the fingers"), New("Palm on the bark"));
        // From the right, the thumb below and before it: so the wrist is nearly straight (Tools/hands/twig_hold.py with Grips.Take: 5 degrees).
        var way = Quaternion.LookRotation(new Vector3(-0.4f, 0, 0.9f));
        reaches = facing * way;
        onLump = HandHold.Pinch(tips, Vector3.zero, Vector3.forward, Quaternion.Inverse(way) * new Vector3(-0.46f, -0.87f, -0.2f), Grips.Take);
        onBark = new HandHold(palm, Vector3.zero, Vector3.forward);
        onBark.Pose(-1).Thumb = new Vector3(0.45f, -0.1f, 0.89f); // along the forefinger, as on a round trunk
        (onLump.Elbow, onBark.Elbow) = (facing * new Vector3(0.35f, -0.75f, -0.55f), facing * new Vector3(-0.4f, -0.8f, -0.45f));
        Pick(0, 0);
        Lean(0);
    }

    Vector3 Home(int side) => eye.position + facing * new Vector3(side * 0.16f, -0.5f, 0.14f); // the pouch, below the view

    public override bool Comes(float dt)
    {
        gone += dt;
        self.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, gone / walks));
        walker.Toward(place.at - eye.position, 1 - Mathf.Exp(-5 * dt));
        return gone > walks;
    }

    /// The palm comes to the bark from before it, the fingers up and inwards, a little round the trunk.
    void Lean(float there)
    {
        var fingers = Vector3.ProjectOnPlane(facing * new Vector3(0.45f, 1, 0), place.braceOut);
        palm.SetPositionAndRotation(Vector3.Lerp(Home(-1), place.brace + place.braceOut * (0.05f * (1 - Ease(0.75f, 1, there))), Ease(0, 0.85f, there)), Quaternion.LookRotation(fingers, -place.braceOut));
    }

    void Pick(int n, float k)
    {
        var lump = lumps[n];
        bool off = Off > n;
        if (!off) lies = lump.position;
        // To it, worked to and fro until it gives, off with a small jerk, and down.
        float there = Ease(0, 0.3f, k), down = Ease(0.68f, 0.98f, k), works = Mathf.InverseLerp(0.38f, 0.44f, k) * (k < 0.61f ? 1 : 0), rock = works * Mathf.Sin((k - 0.38f) * One * 2 * Mathf.PI * 3.1f);
        var on = lies + place.outward * (0.005f + 0.045f * (1 - Ease(0.18f, 0.33f, k)) + 0.03f * Ease(0.61f, 0.66f, k)) + facing * new Vector3(0.0015f * rock, 0, 0);
        tips.SetPositionAndRotation(Vector3.Lerp(Home(1), on, there * (1 - down)), Quaternion.AngleAxis(9 * rock, place.outward) * Quaternion.AngleAxis(25 * down, facing * Vector3.right) * reaches);
        onLump.Closed = Mathf.Lerp(0.72f, 1, Ease(0.3f, 0.38f, k));
        if (!off && k >= 0.61f)
        {
            Off++;
            lump.SetParent(tips, true);
            Bounce.On(lump);
        }
        if (off && k > 0.97f) lump.gameObject.SetActive(false);
    }
    Vector3 lies;

    public override void Show(float dt, float t, float length)
    {
        int n = Mathf.Min(2, (int)(t / One));
        for (int i = 0; i < n; i++) if (lumps[i].gameObject.activeSelf && Off > i) lumps[i].gameObject.SetActive(false);
        Pick(n, t / One - n);
        Lean(Mathf.Clamp01(t / 0.6f));
        walker.Toward(place.at - eye.position, 1 - Mathf.Exp(-3 * dt));
        (camper.Held[0], camper.Held[1]) = (onBark, onLump);
    }

    public override bool After(float dt, float t)
    {
        foreach (var lump in lumps) lump.gameObject.SetActive(false);
        Lean(1 - Mathf.Clamp01(t / 0.5f));
        camper.Held[0] = onBark;
        return t < 0.5f;
    }

    public override void Clear()
    {
        (walker.Seated, body.enabled) = (false, true);
        base.Clear();
    }
}
