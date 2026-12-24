using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// Runs when a face of Assets/Art/Climb/Wall is imported, so that nothing made here has to be kept in the repository. Marks on every vertex how sharp the scan
/// is there and whether it lies on an edge or in a corner, and adds a finer skin of the first level for eyes at arm's length: "<name>_NEAR".
/// Hands touch LOD0 itself; the skin stays within Most of it.
class Rind : AssetPostprocessor
{
    const string Folder = "Assets/Art/Climb/Wall/";
    const float Longest = 0.16f; // a face has over four times the area one sees, in its folds: half of this would make two million triangles of one
    public const float Most = 0.006f;

    /// Raise this with every change below, or faces that are already imported stay as they were. It imports all models of the project again;
    /// a new userData in the .meta of the faces ("rind 8") imports only these.
    public override uint GetVersion() => 7;

    [StructLayout(LayoutKind.Sequential)]
    struct Corner { public float3 at; public uint normal, tangent, colour; public float2 uv; }

    void OnPostprocessModel(GameObject root)
    {
        if (!assetPath.StartsWith(Folder)) return;
        var pitch = WallBuilder.Find(System.IO.Path.GetFileNameWithoutExtension(assetPath));
        var bellies = pitch.bold ? new Bellies(root.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0")).sharedMesh.vertices, pitch) : null;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            var look = filter.GetComponent<MeshRenderer>();
            var sizes = look.sharedMaterials.Select(m => m.name.StartsWith("mountainside") ? 2048f : 4096).ToArray();
            var skin = new Skin(filter.sharedMesh, sizes);
            if (bellies != null) skin.Bend(filter.sharedMesh, bellies);
            skin.Blunt(filter.sharedMesh);
            var joints = new Joints(skin);
            if (filter.name.EndsWith("_LOD0"))
            {
                var near = new GameObject(filter.name.Replace("_LOD0", "_NEAR"));
                near.transform.SetParent(filter.transform.parent, false);
                near.transform.SetLocalPositionAndRotation(filter.transform.localPosition, filter.transform.localRotation);
                near.transform.localScale = filter.transform.localScale;
                var fine = new Skin(filter.sharedMesh, sizes);
                for (int pass = 0; pass < 3; pass++) fine.Split();
                var mesh = fine.Write(joints);
                mesh.name = near.name;
                mesh.UploadMeshData(true); // only the graphics card needs it
                context.AddObjectToAsset(mesh.name, mesh);
                near.AddComponent<MeshFilter>().sharedMesh = mesh;
                near.AddComponent<MeshRenderer>().sharedMaterials = look.sharedMaterials;
            }
            filter.sharedMesh.colors32 = skin.Marks(joints);
        }
    }

    /// Where the large shape of a face stands out from or falls back behind its even lean, on a grid of half metres. The two direct routes lean so little that
    /// every belly of theirs hung over, and arms gave out below it however good the holds were: most of that is taken back.
    class Bellies
    {
        const float Cell = 0.5f, Share = 0.75f;
        const int Reach = 2; // cells
        readonly float[,] off;
        readonly int w, h;

        public Bellies(Vector3[] points, WallBuilder.Pitch p)
        {
            (w, h) = (Mathf.CeilToInt(p.wide / Cell) + 9, Mathf.CeilToInt(p.high / Cell) + 9);
            off = new float[w, h];
            var sum = new float[w, h];
            foreach (var v in points)
            {
                if (v.y < -0.5f || v.y > p.high - 0.6f) continue;
                int x = Mathf.RoundToInt(v.x / Cell) + w / 2, y = Mathf.RoundToInt(v.y / Cell) + 4;
                for (int j = -Reach; j <= Reach; j++)
                    for (int i = -Reach; i <= Reach; i++)
                    {
                        if (x + i < 0 || y + j < 0 || x + i >= w || y + j >= h) continue;
                        float weight = Mathf.Max(0, Reach + 1 - Mathf.Sqrt(i * i + j * j));
                        off[x + i, y + j] += weight * (v.z + v.y * p.Slope); // the model looks along +z
                        sum[x + i, y + j] += weight;
                    }
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float up = (y - 4) * Cell;
                    off[x, y] *= sum[x, y] == 0 ? 0 : Share / sum[x, y] * Mathf.SmoothStep(0, 1, up / 1.5f) * Mathf.SmoothStep(0, 1, (p.high - 0.8f - up) / 2);
                }
        }

        public float At(Vector3 v)
        {
            float x = Mathf.Clamp(v.x / Cell + w / 2, 0, w - 1.001f), y = Mathf.Clamp(v.y / Cell + 4, 0, h - 1.001f);
            int i = (int)x, j = (int)y;
            return Mathf.Lerp(Mathf.Lerp(off[i, j], off[i + 1, j], x - i), Mathf.Lerp(off[i, j + 1], off[i + 1, j + 1], x - i), y - j);
        }
    }

    /// How far a point stands in front of the other scans that its own runs through (below 0: behind them), for Rock.hlsl to break the line where they meet:
    /// that line was straight, as cut with a knife, and no rock is.
    class Joints
    {
        const float Reach = 0.16f; // as long as the edges of the near skin, or a point far behind would not be known as such
        readonly Skin skin;
        readonly int[] scan;
        readonly Dictionary<Vector3Int, List<(int a, int b, int c)>> cells = new();

        public Joints(Skin skin)
        {
            this.skin = skin;
            scan = skin.Scans();
            foreach (var t in skin.tris)
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = skin.place[t[i]], b = skin.place[t[i + 1]], c = skin.place[t[i + 2]];
                    Vector3Int low = Cell(Vector3.Min(skin.at[a], Vector3.Min(skin.at[b], skin.at[c]))), high = Cell(Vector3.Max(skin.at[a], Vector3.Max(skin.at[b], skin.at[c])));
                    for (int x = low.x; x <= high.x; x++)
                        for (int y = low.y; y <= high.y; y++)
                            for (int z = low.z; z <= high.z; z++)
                            {
                                if (!cells.TryGetValue(new(x, y, z), out var list)) cells[new(x, y, z)] = list = new();
                                list.Add((a, b, c));
                            }
                }
        }

        static Vector3Int Cell(Vector3 p) => Vector3Int.FloorToInt(p / Reach);

        /// 0.5 where the scans meet, 1 from Reach in front of the other on, 0 behind it.
        public byte[] Of(Skin of)
        {
            var own = of.Scans();
            var all = new byte[own.Length];
            System.Threading.Tasks.Parallel.For(0, all.Length, i =>
            {
                Vector3 p = of.at[i];
                var home = Cell(p);
                float nearest = Reach, off = Reach;
                for (int k = 0; k < 27; k++)
                {
                    if (!cells.TryGetValue(home + new Vector3Int(k % 3 - 1, k / 3 % 3 - 1, k / 9 - 1), out var list)) continue;
                    foreach (var (a, b, c) in list)
                    {
                        if (scan[a] == own[i]) continue;
                        Vector3 u = skin.at[a], v = skin.at[b], w = skin.at[c], n = Vector3.Cross(v - u, w - u).normalized, way = p - Closest(p, u, v, w);
                        float far = way.magnitude, front = Vector3.Dot(way, n);
                        if (far >= nearest || Mathf.Abs(front) < far * 0.5f) continue; // past its rim: nothing to run through there
                        nearest = far;
                        off = far < 1e-5f ? 0 : Mathf.Sign(front) * far;
                    }
                }
                all[i] = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(0.5f + 0.5f * off / Reach));
            });
            return all;
        }

        static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 u = b - a, v = c - a, w = p - a;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), wu = Vector3.Dot(w, u), wv = Vector3.Dot(w, v), area = uu * vv - uv * uv;
            float s = (vv * wu - uv * wv) / Mathf.Max(1e-12f, area), t = (uu * wv - uv * wu) / Mathf.Max(1e-12f, area);
            if (s >= 0 && t >= 0 && s + t <= 1) return a + u * s + v * t;
            static Vector3 On(Vector3 p, Vector3 a, Vector3 b) => a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / Mathf.Max(1e-12f, (b - a).sqrMagnitude));
            Vector3 x = On(p, a, b), y = On(p, b, c), z = On(p, c, a);
            float dx = (p - x).sqrMagnitude, dy = (p - y).sqrMagnitude, dz = (p - z).sqrMagnitude;
            return dx <= dy && dx <= dz ? x : dy <= dz ? y : z;
        }
    }

    class Skin
    {
        readonly float[] sizes;
        readonly Bounds bounds;
        // Places: what lies at one point. Corners: places with their own spot in the picture.
        readonly List<Vector3> flat = new();
        public readonly List<Vector3> at = new();
        public readonly List<int> place = new();
        readonly List<Vector2> uv = new();
        readonly List<Vector4> tangent = new();
        public List<int>[] tris;
        Vector3[] normals;

        public Skin(Mesh mesh, float[] sizes)
        {
            this.sizes = sizes;
            bounds = mesh.bounds;
            var found = new Dictionary<Vector3Int, int>();
            foreach (var v in mesh.vertices)
            {
                var key = Vector3Int.RoundToInt(v * 10000);
                if (!found.TryGetValue(key, out int i)) { found[key] = i = at.Count; at.Add(v); flat.Add(v); }
                place.Add(i);
            }
            mesh.GetUVs(0, uv);
            mesh.GetTangents(tangent);
            tris = Enumerable.Range(0, mesh.subMeshCount).Select(s => mesh.GetTriangles(s).ToList()).ToArray();
            Normals();
        }

        /// Which scan every place belongs to: the lowest place that hangs together with it. Split keeps the places it finds, so a finer skin has the same names.
        public int[] Scans()
        {
            var low = Enumerable.Range(0, at.Count).ToArray();
            int Root(int i) { while (low[i] != i) i = low[i] = low[low[i]]; return i; }
            foreach (var t in tris)
                for (int i = 0; i < t.Count; i++)
                {
                    int a = Root(place[t[i]]), b = Root(place[t[i % 3 == 2 ? i - 2 : i + 1]]);
                    low[Mathf.Max(a, b)] = Mathf.Min(a, b);
                }
            return Enumerable.Range(0, at.Count).Select(Root).ToArray();
        }

        void Normals()
        {
            normals = new Vector3[at.Count];
            foreach (var t in tris)
                for (int i = 0; i < t.Count; i += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = place[t[i + k]];
                        Vector3 u = at[place[t[i + (k + 1) % 3]]] - at[a], v = at[place[t[i + (k + 2) % 3]]] - at[a];
                        normals[a] += Vector3.Cross(u, v).normalized * Vector3.Angle(u, v);
                    }
            for (int i = 0; i < normals.Length; i++) normals[i].Normalize();
        }

        public void Bend(Mesh mesh, Bellies bellies)
        {
            for (int i = 0; i < at.Count; i++) flat[i] = at[i] += Vector3.back * bellies.At(at[i]);
            Normals();
            mesh.normals = place.Select(i => normals[i]).ToArray();
        }

        /// Thinning the scans left needles and blades no thicker than paper. Each point that stands out too far from those around it goes back to where broken rock would end.
        public void Blunt(Mesh mesh)
        {
            const float Most = 0.5f; // of the length of the edges around it: a square corner of a block has less
            var around = new HashSet<int>[at.Count];
            for (int i = 0; i < around.Length; i++) around[i] = new();
            foreach (var t in tris)
                for (int i = 0; i < t.Count; i++)
                {
                    int a = place[t[i]], b = place[t[i % 3 == 2 ? i - 2 : i + 1]];
                    if (a != b) { around[a].Add(b); around[b].Add(a); }
                }
            var moved = new HashSet<int>();
            for (int pass = 0; pass < 6; pass++)
            {
                Normals();
                var to = at.ToArray();
                for (int i = 0; i < to.Length; i++)
                {
                    if (around[i].Count < 3) continue;
                    var mean = Vector3.zero;
                    float length = 0;
                    foreach (int k in around[i]) { mean += at[k]; length += Vector3.Distance(at[k], at[i]); }
                    var off = at[i] - mean / around[i].Count;
                    float far = off.magnitude, most = length / around[i].Count * Most;
                    if (far <= most || Vector3.Dot(off, normals[i]) < far * 0.5f) continue; // along the rim, or a hollow
                    to[i] -= off * (1 - most / far);
                    moved.Add(i);
                }
                for (int i = 0; i < to.Length; i++) at[i] = to[i];
            }
            Normals();
            for (int i = 0; i < at.Count; i++) flat[i] = at[i];
            var touched = new HashSet<int>(moved.SelectMany(i => around[i]).Concat(moved));
            var bent = mesh.normals;
            for (int i = 0; i < bent.Length; i++) if (touched.Contains(place[i])) bent[i] = normals[place[i]];
            mesh.vertices = place.Select(i => at[i]).ToArray();
            mesh.normals = bent;
            Debug.Log($"BLUNT {mesh.name}: {moved.Count} of {at.Count}");
        }

        static float Noise(Vector3 p) => Mathf.PerlinNoise(p.x * 23 + p.y * 7 + 300, p.z * 23 - p.y * 11 + 300) + Mathf.PerlinNoise(p.y * 23 + p.z * 9 + 300, p.x * 19 + p.z * 5 + 300) - 1;

        /// Halves every edge that is still too long. New points follow the bend between their ends, and a little chance, as broken rock does.
        public void Split()
        {
            var places = new Dictionary<(int, int), int>();
            var corners = new Dictionary<(int, int), int>();
            int Half(int a, int b)
            {
                int pa = place[a], pb = place[b];
                float length = Vector3.Distance(flat[pa], flat[pb]);
                if (length < Longest) return -1;
                var key = a < b ? (a, b) : (b, a);
                if (corners.TryGetValue(key, out int corner)) return corner;
                var line = pa < pb ? (pa, pb) : (pb, pa);
                if (!places.TryGetValue(line, out int p))
                {
                    Vector3 mid = (at[pa] + at[pb]) / 2, on = (flat[pa] + flat[pb]) / 2;
                    var bend = (normals[pa] * Vector3.Dot(at[pa] - mid, normals[pa]) + normals[pb] * Vector3.Dot(at[pb] - mid, normals[pb])) * 0.3f;
                    var rough = new Vector3(Noise(on), Noise(on + Vector3.one * 5), Noise(on + Vector3.one * 11)) * Mathf.Min(0.06f * length, 0.006f);
                    places[line] = p = at.Count;
                    flat.Add(on);
                    at.Add(on + Vector3.ClampMagnitude(mid + bend + rough - on, Most));
                }
                corners[key] = corner = place.Count;
                place.Add(p);
                uv.Add((uv[a] + uv[b]) / 2);
                var t = (tangent[a] + tangent[b]) / 2;
                tangent.Add(new Vector4(t.x, t.y, t.z, tangent[a].w));
                return corner;
            }
            for (int s = 0; s < tris.Length; s++)
            {
                var made = new List<int>(tris[s].Count * 2);
                void Add(int a, int b, int c) { made.Add(a); made.Add(b); made.Add(c); }
                for (int i = 0; i < tris[s].Count; i += 3)
                {
                    int a = tris[s][i], b = tris[s][i + 1], c = tris[s][i + 2], ab = Half(a, b), bc = Half(b, c), ca = Half(c, a);
                    // Turned until the cut edges come first.
                    for (int k = 0; k < 2 && !(ab >= 0 && (bc >= 0 || ca < 0) || ab < 0 && bc < 0 && ca < 0); k++) (a, b, c, ab, bc, ca) = (b, c, a, bc, ca, ab);
                    if (ab < 0) Add(a, b, c);
                    else if (bc < 0) { Add(a, ab, c); Add(ab, b, c); }
                    else if (ca < 0) { Add(ab, b, bc); Add(a, ab, bc); Add(a, bc, c); }
                    else { Add(a, ab, ca); Add(ab, b, bc); Add(ca, bc, c); Add(ab, bc, ca); }
                }
                tris[s] = made;
            }
            Normals();
        }

        public Color32[] Marks(Joints joints)
        {
            var joint = joints.Of(this);
            var sharp = new Vector2[at.Count]; // sum and weight
            var edge = new Vector2[at.Count];
            for (int s = 0; s < tris.Length; s++)
                for (int i = 0; i < tris[s].Count; i += 3)
                {
                    int a = tris[s][i], b = tris[s][i + 1], c = tris[s][i + 2];
                    Vector3 u = at[place[b]] - at[place[a]], v = at[place[c]] - at[place[a]];
                    // How fast the picture runs along the surface where it is stretched most.
                    float uu = u.sqrMagnitude, vv = v.sqrMagnitude, uv_ = Vector3.Dot(u, v), area = Mathf.Max(1e-10f, uu * vv - uv_ * uv_);
                    Vector2 du = uv[b] - uv[a], dv = uv[c] - uv[a];
                    float trace = (du.sqrMagnitude * vv - 2 * Vector2.Dot(du, dv) * uv_ + dv.sqrMagnitude * uu) / area, det = du.x * dv.y - du.y * dv.x;
                    float least = trace / 2 - Mathf.Sqrt(Mathf.Max(0, trace * trace / 4 - det * det / area));
                    float share = Mathf.InverseLerp(100, 500, Mathf.Sqrt(Mathf.Max(0, least)) * sizes[s]), weight = Mathf.Sqrt(area) + 1e-7f;
                    foreach (int k in new[] { place[a], place[b], place[c] }) sharp[k] += new Vector2(share, 1) * weight;
                    foreach (var (k, l) in new[] { (place[a], place[b]), (place[b], place[c]), (place[c], place[a]) })
                    {
                        var way = (at[l] - at[k]).normalized;
                        edge[k] += new Vector2(Vector3.Dot(normals[k], way), 1);
                        edge[l] += new Vector2(-Vector3.Dot(normals[l], way), 1);
                    }
                }
            var all = new Color32[at.Count];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = new Color(sharp[i].x / Mathf.Max(1e-9f, sharp[i].y), Mathf.Clamp01(0.5f - 1.3f * edge[i].x / Mathf.Max(1, edge[i].y)), 0);
                all[i].a = joint[i];
            }
            return place.Select(p => all[p]).ToArray();
        }

        public Mesh Write(Joints joints)
        {
            static uint Signed(Vector4 v)
            {
                uint One(float x) => (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(x, -1, 1) * 127);
                return One(v.x) | One(v.y) << 8 | One(v.z) << 16 | One(v.w) << 24;
            }
            var marks = Marks(joints);
            var data = new Corner[place.Count];
            for (int i = 0; i < data.Length; i++)
            {
                Vector3 n = normals[place[i]], t = Vector3.ProjectOnPlane(tangent[i], n).normalized;
                data[i] = new Corner { at = at[place[i]], normal = Signed(n), tangent = Signed(new Vector4(t.x, t.y, t.z, tangent[i].w)), colour = (uint)(marks[i].r | marks[i].g << 8 | marks[i].a << 24), uv = uv[i] };
            }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertexBufferParams(data.Length,
                new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4),
                new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            mesh.SetVertexBufferData(data, 0, 0, data.Length);
            mesh.subMeshCount = tris.Length;
            for (int s = 0; s < tris.Length; s++) mesh.SetTriangles(tris[s], s, false);
            mesh.bounds = bounds;
            mesh.Optimize();
            return mesh;
        }
    }
}
