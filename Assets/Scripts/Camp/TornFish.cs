using System.Collections.Generic;
using UnityEngine;

/// The torn end of a dried fish that lies along z with its snout ahead, its back towards -x: the skin with a ragged rim, and in it the flesh, a cap with short fibres drawn out of it.
/// After photographs of harðfiskur and dried pollack: matt, paler than the skin, frayed into fibres of 1 to 5 mm that lie together in tufts.
public static class TornFish
{
    const int Rays = 24, Fibres = 96; // 600 triangles
    /// Radius in the picture of the cut steak (Tools: steak_white_cooked_d.jpg) that is still flesh, and its dark patch, for the rim of skin.
    const float Disc = 0.42f;
    static readonly Vector2 Dark = new(0.5f, 0.09f);

    static float Ragged(Vector3 v, float cut) => cut + 0.002f * Mathf.Sin(v.x * 700) + 0.0012f * Mathf.Sin(v.x * 1900 + v.y * 900);

    /// `left` becomes `whole` without what lies ahead of `cut`, `flesh` what is seen there.
    public static void Tear(Mesh whole, Mesh left, Mesh flesh, float cut)
    {
        var at = whole.vertices;
        int body = whole.subMeshCount > 1 && whole.GetIndexCount(1) > whole.GetIndexCount(0) ? 1 : 0; // the other one is fins
        var faces = whole.GetTriangles(body);
        // Where the plane of the cut goes through the skin.
        var line = new List<Vector2>();
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        for (int i = 0; i < faces.Length; i += 3)
            for (int e = 0; e < 3; e++)
            {
                Vector3 a = at[faces[i + e]], b = at[faces[i + (e + 1) % 3]];
                if (a.z > cut == b.z > cut) continue;
                Vector2 p = Vector3.Lerp(a, b, (cut - a.z) / (b.z - a.z));
                line.Add(p); (low, high) = (Vector2.Min(low, p), Vector2.Max(high, p));
            }
        Skin(whole, left, at, body, cut);
        flesh.Clear();
        if (line.Count < 6) return; // ahead of the snout: whole
        Vector2 mid = (low + high) / 2, half = (high - low) / 2;
        var reach = new float[Rays];
        for (int k = 0; k < Rays; k++)
        {
            Vector2 d = Way(k * 2 * Mathf.PI / Rays);
            for (int i = 0; i < line.Count; i += 2)
            {
                Vector2 p = (line[i] - mid) / half, e = (line[i + 1] - mid) / half - p;
                float across = Cross(d, e), s = Cross(p, d) / across, t = Cross(p, e) / across;
                if (across != 0 && s is >= 0 and <= 1) reach[k] = Mathf.Max(reach[k], t);
            }
            if (reach[k] < 0.2f) reach[k] = k > 0 ? reach[k - 1] : 1;
        }
        float Reach(float angle)
        {
            float k = Mathf.Repeat(angle / (2 * Mathf.PI), 1) * Rays; int i = (int)k % Rays;
            return Mathf.Lerp(reach[i], reach[(i + 1) % Rays], k - (int)k);
        }
        Vector3 On(float angle, float share, float z) { Vector3 p = mid + half * Way(angle) * (Reach(angle) * share); p.z = z; return p; }

        // The flesh.
        var chance = new System.Random(Mathf.RoundToInt(cut * 1000));
        float Any(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        var (points, uvs, tris) = (new List<Vector3>(), new List<Vector2>(), new List<int>());
        int Put(Vector3 p, Vector2 uv) { points.Add(p); uvs.Add(uv); return points.Count - 1; }
        Vector2 Seen(float angle, float share) { var d = Way(angle); return new Vector2(0.5f + Disc * share * d.y, 0.5f - Disc * share * d.x); } // the back is up in the picture
        void Face(int a, int b, int c, Vector3 towards)
        {
            bool turned = Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), towards) < 0;
            tris.Add(a); tris.Add(turned ? c : b); tris.Add(turned ? b : c);
        }
        // A dark line under the skin's edge, then a plug that reaches back into the skin, so that no gap of the rim looks into an empty fish.
        var rings = new (float share, float z, bool dark)[] { (0.96f, -0.0035f, true), (0.88f, -0.0035f, true), (0.7f, -0.007f, false), (0.94f, -0.0008f, false), (0.7f, 0, false), (0.38f, 0, false) };
        foreach (var (share, z, dark) in rings)
            for (int k = 0; k < Rays; k++)
            {
                float angle = k * 2 * Mathf.PI / Rays;
                Put(On(angle, share, cut + z + (dark ? 0 : Any(-0.0012f, 0.0012f))), dark ? Dark : Seen(angle, share));
            }
        int heart = Put(new Vector3(mid.x, mid.y, cut + 0.001f), Seen(0, 0));
        for (int k = 0; k < Rays; k++)
        {
            int j = (k + 1) % Rays;
            foreach (int r in new[] { 0, 2, 3, 4 })
            {
                Vector3 towards = r == 2 ? (Vector3)Way((k + 0.5f) * 2 * Mathf.PI / Rays) : Vector3.forward;
                Face(r * Rays + k, r * Rays + j, (r + 1) * Rays + k, towards);
                Face(r * Rays + j, (r + 1) * Rays + j, (r + 1) * Rays + k, towards);
            }
            Face(5 * Rays + k, 5 * Rays + j, heart, Vector3.forward);
        }
        // Flat shreds, bent once, with blunt ends; the material shows both sides. One to seven lie together and lean and bend alike.
        float about = 0, inwards = 0, length = 0, turn = 0; Vector2 lean = default, bend = default;
        for (int n = 0, more = 0; n < Fibres; n++, more--)
        {
            if (more == 0)
            {
                more = chance.Next(1, 8);
                (about, inwards, length, turn) = (Any(0, 2 * Mathf.PI), Mathf.Sqrt(Any(0.02f, 0.86f)), Mathf.Lerp(0.0015f, 0.005f, Any(0, 1) * Any(0.3f, 1)), Any(0, Mathf.PI));
                lean = Way(about) * inwards * 0.15f + new Vector2(Any(-0.15f, 0.15f), Any(-0.15f, 0.15f));
                bend = new Vector2(Any(-0.3f, 0.3f), Any(-0.3f, 0.3f));
            }
            Vector3 foot = On(about, inwards, cut - 0.0012f) + new Vector3(Any(-0.0011f, 0.0011f), Any(-0.0008f, 0.0008f));
            Vector3 way = new Vector3(lean.x + Any(-0.1f, 0.1f), lean.y + Any(-0.1f, 0.1f), 1) * (length * Any(0.5f, 1.1f) + 0.0012f), side = Way(turn + Any(-0.4f, 0.4f)) * Any(0.0002f, 0.00045f);
            int first = points.Count;
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = foot + way * (k / 2f) + (k == 2 ? (Vector3)bend * way.z : Vector3.zero), wide = side * (1 - 0.3f * k);
                Put(p - wide, Seen(about, inwards * (1 - 0.1f * k))); Put(p + wide, Seen(about + 0.1f, inwards * (1 - 0.1f * k)));
            }
            for (int k = first; k < first + 4; k += 2) { Face(k, k + 1, k + 2, Way(about)); Face(k + 1, k + 3, k + 2, Way(about)); }
        }
        flesh.SetVertices(points); flesh.SetUVs(0, uvs); flesh.SetTriangles(tris, 0);
        flesh.RecalculateNormals(); flesh.RecalculateTangents(); flesh.RecalculateBounds();
    }

    /// The body is cut along the ragged line itself, through its triangles: their own edges are too coarse for it. A fin that is cut goes altogether, or bits of it hang in the air.
    static void Skin(Mesh whole, Mesh left, Vector3[] at, int body, float cut)
    {
        var (points, normals, tangents, uvs) = (new List<Vector3>(at), new List<Vector3>(whole.normals), new List<Vector4>(whole.tangents), new List<Vector2>(whole.uv));
        var over = new float[at.Length];
        for (int i = 0; i < at.Length; i++) over[i] = at[i].z - Ragged(at[i], cut);
        var made = new Dictionary<(int, int), int>();
        int Between(int a, int b)
        {
            if (a > b) (a, b) = (b, a);
            if (made.TryGetValue((a, b), out int i)) return i;
            float t = over[a] / (over[a] - over[b]);
            points.Add(Vector3.Lerp(points[a], points[b], t)); normals.Add(Vector3.Lerp(normals[a], normals[b], t).normalized);
            tangents.Add(Vector4.Lerp(tangents[a], tangents[b], t)); uvs.Add(Vector2.Lerp(uvs[a], uvs[b], t));
            return made[(a, b)] = points.Count - 1;
        }
        // Points are split along the seams: the same place is the same point.
        var up = new Dictionary<Vector3, Vector3>(); var bitten = new HashSet<Vector3>();
        Vector3 Root(Vector3 p) { while (up.TryGetValue(p, out var next) && next != p) p = next; return p; }
        var parts = new List<int>[whole.subMeshCount]; var ring = new List<int>(4);
        for (int s = 0; s < parts.Length; s++)
        {
            var all = whole.GetTriangles(s); var kept = parts[s] = new List<int>(all.Length);
            if (s != body)
            {
                for (int i = 0; i < all.Length; i += 3) for (int e = 1; e < 3; e++) { Vector3 a = Root(at[all[i]]), b = Root(at[all[i + e]]); up[a] = b; up[b] = b; }
                foreach (int i in all) if (over[i] > 0) bitten.Add(Root(at[i]));
            }
            for (int i = 0; i < all.Length; i += 3)
            {
                if (s != body && bitten.Contains(Root(at[all[i]]))) continue;
                ring.Clear();
                for (int e = 0; e < 3; e++)
                {
                    int a = all[i + e], b = all[i + (e + 1) % 3];
                    if (over[a] <= 0) ring.Add(a);
                    if (over[a] <= 0 != over[b] <= 0) ring.Add(Between(a, b));
                }
                for (int k = 2; k < ring.Count; k++) { kept.Add(ring[0]); kept.Add(ring[k - 1]); kept.Add(ring[k]); }
            }
        }
        left.Clear();
        left.SetVertices(points); left.SetNormals(normals); left.SetTangents(tangents); left.SetUVs(0, uvs);
        left.subMeshCount = parts.Length;
        for (int s = 0; s < parts.Length; s++) left.SetTriangles(parts[s], s);
    }

    static Vector2 Way(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle));
    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}
