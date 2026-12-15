using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// The long climb from the foot of the north wall to the summit: cuts ledges and ramps into the mountain, sets the scanned faces of Tools/make_wall.py
/// between them, and furnishes the bivouacs and the summit. Call after GroundBuilder.Refine: the ledges need the finer height grid.
public static class WallBuilder
{
    const string Art = "Assets/Art/Climb/Wall/", World = "Assets/World/";

    public class Pitch
    {
        public string name;
        public Vector3 foot;       // where the rock meets the ledge it starts from
        public Vector3 into;       // level, towards the mountain
        public float high, wide, lean;
        public bool bold;
        public Vector3 Right => Vector3.Cross(Vector3.up, into);
        public float Slope => Mathf.Tan((90 - lean) * Mathf.Deg2Rad);
        public float Depth => high * Slope + 0.55f; // from the foot to where the ground on top begins
        public Vector3 Top => foot + into * (Depth + 1.8f) + Vector3.up * high;
        public Vector3 At(float side, float up, float near) => foot + Right * side + Vector3.up * up - into * near;
    }

    // Sizes as in Tools/make_wall.py. Yaw is the way the climber looks. The bold ones leave from and end at ledges of the safer line.
    public static readonly Pitch[] Pitches =
    {
        P("p01", 62, 1614, 425, 0, 14, 15, 76), P("p02", 94, 1630, 463, 0, 17, 14, 77), P("p03", 65, 1651, 503, -4, 12, 13, 76), P("p04", 80, 1652.5f, 515, 4, 13, 13, 77),
        P("p05", 98, 1661, 541, 4, 16, 15, 78), P("p06", 77, 1678, 571, 0, 15, 14, 77),
        P("p07", 49.5f, 1888, 775, -90, 19, 15, 78), P("p08", 49, 1909, 810, -84, 18, 14, 77), P("p09", 32, 1892, 839, -90, 18, 14, 78),
        P("p10", -83, 1921, 919, 195, 17, 15, 77), P("p11", -28, 1837.5f, 985, 255, 19, 14, 78), P("p12", -73.5f, 1815, 1141, 270, 14, 14, 77),
        P("d03", 48, 1651, 503, -6, 25, 14, 82, true), P("d11", -33, 1823, 985, 262, 25, 14, 83, true),
    };

    static Pitch P(string name, float x, float z, float y, float yaw, float high, float wide, float lean, bool bold = false) =>
        new() { name = name, foot = new Vector3(x, y, z), into = Quaternion.Euler(0, yaw, 0) * Vector3.forward, high = high, wide = wide, lean = lean, bold = bold };

    public static Pitch Find(string name) => Pitches.First(p => p.name == name);

    /// Walked stretches between the pitches: x, height, z and half the width of the level part. Each begins and ends on the ledge of a pitch.
    public static readonly Vector4[][] Ways =
    {
        new[] { W(46, 271.5f, 1474), W(95, 291, 1503), W(45, 333, 1541), W(100, 376, 1578), W(80, 396, 1592), W(52, 418, 1604), W(62, 425, 1611, 2.5f) },
        new[] { W(62, 439, 1621.5f), W(78, 450, 1624), W(94, 463, 1627.5f, 2.5f) },
        new[] { W(94, 480, 1638), W(78, 491, 1643), W(65, 503, 1648, 2.6f), W(46, 503, 1648, 2.6f) },
        new[] { W(65, 515, 1657), W(80, 515, 1650, 2.4f) },
        new[] { W(46, 528, 1658, 2.6f), W(58, 528, 1661, 3), W(80, 528, 1659, 2.4f), W(97, 541, 1657.5f, 2.6f) },
        new[] { W(98, 557, 1668), W(88, 564, 1671), W(77, 571, 1675, 2.6f) },
        new[] { W(77, 586, 1685), W(98, 594, 1692), W(91, 605, 1703), W(104, 621, 1717), W(94, 637, 1730), W(106, 655, 1744), W(98, 671, 1757), W(108, 688, 1770), W(106, 708, 1800, 3), W(92, 737, 1838, 3), W(78, 755, 1868, 3), W(64, 769, 1882, 3), W(52, 775, 1888, 2.8f) },
        new[] { W(43.5f, 794, 1888), W(47, 804, 1900), W(52, 810, 1909, 2.5f) },
        new[] { W(43, 828, 1909), W(38, 834, 1900), W(35, 839, 1892, 2.5f) },
        new[] { W(26, 857, 1892), W(31, 866, 1905), W(32, 877, 1920, 3), W(14, 877, 1927, 4.5f), W(-12, 880, 1928, 3), W(-38, 886, 1926, 3), W(-60, 901, 1925, 2.6f), W(-82, 918, 1925, 2.6f) },
        new[] { W(-84.5f, 936, 1913), W(-67, 949, 1896), W(-54, 961, 1876), W(-41, 973, 1856), W(-25, 984.5f, 1840, 2.6f), W(-29, 985, 1823, 2.6f) },
        new[] { W(-35.5f, 1004, 1835), W(-39, 1010, 1822), W(-36, 1004.5f, 1834), W(-58, 1021, 1846), W(-75, 1034, 1853), W(-87, 1044, 1863), W(-98, 1053, 1870), W(-113, 1065, 1876), W(-129, 1077, 1879, 2.4f),
            W(-114, 1091, 1868), W(-102, 1103, 1856), W(-93, 1114, 1846), W(-87, 1122, 1837), W(-81, 1131, 1827), W(-71.5f, 1141, 1816, 3) },
        new[] { W(-79, 1155, 1815), W(-87, 1163, 1822), W(-93, 1170, 1828), W(-99, 1176, 1833), W(-106, 1183, 1838), W(-114, 1190, 1838), W(-120, 1196, 1830, 2), W(-116, 1203, 1818, 2.5f), W(-112, 1204.9f, 1811, 3) },
    };

    static Vector4 W(float x, float y, float z, float half = 1.9f) => new(x, y, z, half);

    static Terrain ground;
    static float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;

    public static void Add(GameObject player, Terrain terrain)
    {
        ground = terrain;
        var root = new GameObject("North wall").transform;
        Carve();
        var crags = root.gameObject.AddComponent<Crags>();
        crags.player = player.transform;
        crags.faces = Pitches.Select(p => Face(p, root)).ToArray();
        Debug.Log("WALL ADDED"); // whoever builds the world saves it; saving here would keep the cuts of a mere trial
    }

    // ---- the mountain ----

    static readonly RectInt Area = new(-290, 1460, 520, 520); // x and z in metres, square

    static float Soft(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

    static void Carve()
    {
        var data = ground.terrainData;
        int n = data.heightmapResolution;
        float cell = data.size.x / (n - 1), half = Landscape.Size / 2;
        if (cell > 1.01f) throw new Exception("WallBuilder.Add comes after GroundBuilder.Refine");
        int x0 = Mathf.RoundToInt((Area.x + half) / cell), z0 = Mathf.RoundToInt((Area.y + half) / cell), w = Mathf.RoundToInt(Area.width / cell), d = Mathf.RoundToInt(Area.height / cell);
        var h = data.GetHeights(x0, z0, w, d);
        var walked = new float[d, w];
        var broad = Landscape.Blur(h, 4);

        // Every level piece of ground: a line with a width.
        var level = new List<(Vector3 a, Vector3 b, float wa, float wb)>();
        foreach (var way in Ways)
            for (int i = 1; i < way.Length; i++) level.Add((way[i - 1], way[i], way[i - 1].w, way[i].w));
        foreach (var p in Pitches)
        {
            float side = p.wide / 2 - 4;
            level.Add((p.At(-side, 0, 2.2f), p.At(side, 0, 2.2f), 2.2f, 2.2f));
            level.Add((p.At(-side, p.high - 0.1f, -p.Depth - 2.3f), p.At(side, p.high - 0.1f, -p.Depth - 2.3f), 1.9f, 1.9f));
        }

        Parallel.For(0, d, j =>
        {
            for (int i = 0; i < w; i++)
            {
                float x = (x0 + i) * cell - half, z = (z0 + j) * cell - half, y = h[j, i] * Landscape.Height + Landscape.Bottom;
                // Behind a face the ground follows the same lean, hidden under the rock in the middle and covering its ragged sides.
                float behind = 0;
                foreach (var p in Pitches)
                {
                    var off = new Vector3(x, 0, z) - new Vector3(p.foot.x, 0, p.foot.z);
                    float into = Vector3.Dot(off, p.into), side = Mathf.Abs(Vector3.Dot(off, p.Right));
                    if (side > p.wide / 2 + 8 || into < -1 || into > p.Depth + 1.2f) continue;
                    float weight = 1 - Soft(p.wide / 2 + 1.5f, p.wide / 2 + 8, side), deep = Mathf.Lerp(1.35f, -0.5f, Soft(p.wide / 2 - 1.9f, p.wide / 2 - 0.1f, side));
                    float wall = p.foot.y + Mathf.Clamp((into - deep) / p.Slope, 0, p.high - 0.1f);
                    y = Mathf.Lerp(y, wall, weight);
                    if (into < p.Depth + 0.4f) behind = Mathf.Max(behind, weight);
                }
                float most = float.MaxValue, least = float.MinValue, near = float.MaxValue, flat = 0;
                float ragged = (Mathf.PerlinNoise(x / 5.3f + 70, z / 5.3f + 70) - 0.5f) * 1.1f;
                foreach (var (a, b, wa, wb) in level)
                {
                    Vector2 A = new(a.x, a.z), along = new Vector2(b.x, b.z) - A, q = new Vector2(x, z) - A;
                    float t = Mathf.Clamp01(Vector2.Dot(q, along) / Mathf.Max(0.01f, along.sqrMagnitude)), away = (q - along * t).magnitude - Mathf.Lerp(wa, wb, t) - ragged * 0.5f;
                    if (away > 12) continue;
                    // Cut and filled steeper than the mountain itself, so that both run out soon.
                    float here = Mathf.Lerp(a.y, b.y, t);
                    // On the valley side nothing may stand between the ledge and the view.
                    bool outside = broad[j, i] * Landscape.Height + Landscape.Bottom < here;
                    most = Mathf.Min(most, here + Mathf.Max(0, away) * (outside && away < 9 ? 0.25f : 12));
                    if (behind < 0.5f || here < y + 1) least = Mathf.Max(least, here - Mathf.Max(0, away) * 8);
                    if (away < near) { near = away; flat = here; }
                }
                y = near <= 0 ? flat : Mathf.Max(Mathf.Min(y, most), Mathf.Min(least, most));
                if (near <= 0.5f) y += (Mathf.PerlinNoise(x / 2.1f, z / 2.1f) - 0.5f) * 0.22f;
                walked[j, i] = Mathf.Clamp01(1 - near / 1.5f);
                h[j, i] = (y - Landscape.Bottom) / Landscape.Height;
            }
        });
        data.SetHeights(x0, z0, h);
        Paint(data, walked, x0, z0);

        var origin = ground.transform.position;
        data.SetTreeInstances(data.treeInstances.Where(t =>
        {
            var p = Vector3.Scale(t.position, data.size) + origin;
            int i = Mathf.RoundToInt((p.x + half) / cell) - x0, j = Mathf.RoundToInt((p.z + half) / cell) - z0;
            if (i < 3 || j < 3 || i >= w - 3 || j >= d - 3) return true;
            for (int b = -3; b <= 3; b++) for (int a = -3; a <= 3; a++) if (walked[j + b, i + a] > 0) return false;
            return true;
        }).ToArray(), true);
    }

    /// Broken stone or snow on the ledges, bare rock where it is now steep.
    static void Paint(TerrainData data, float[,] walked, int x0, int z0)
    {
        int res = data.alphamapResolution, n = data.heightmapResolution, per = (n - 1) / res, ax = x0 / per, az = z0 / per, w = walked.GetLength(1) / per - 1, d = walked.GetLength(0) / per - 1;
        var paint = data.GetAlphamaps(ax, az, w, d);
        for (int j = 0; j < d; j++)
            for (int i = 0; i < w; i++)
            {
                float u = (ax + i + 0.5f) / res, v = (az + j + 0.5f) / res, y = data.GetInterpolatedHeight(u, v) + Landscape.Bottom;
                float level = 0;
                for (int b = 0; b < per; b++) for (int a = 0; a < per; a++) level += walked[j * per + b, i * per + a] / (per * per);
                float steep = Mathf.InverseLerp(48, 58, data.GetSteepness(u, v));
                float patch = Mathf.PerlinNoise((ax + i) / 3.1f, (az + j) / 3.1f), snow = level * (1 - steep) * Mathf.Clamp01(Soft(560, 800, y) * 1.3f - patch * 0.45f), stone = level * (1 - steep) * (1 - snow);
                void Blend(float amount, int a, int b, float share)
                {
                    if (amount <= 0) return;
                    for (int k = 0; k < paint.GetLength(2); k++) paint[j, i, k] *= 1 - amount;
                    paint[j, i, a] += amount * share; paint[j, i, b] += amount * (1 - share);
                }
                Blend(steep * (1 - 0.7f * paint[j, i, 4]), 2, 5, 0.5f);
                Blend(stone / Mathf.Max(0.01f, 1 - snow), 3, 2, patch * 0.3f);
                Blend(snow, 4, 4, 1);
            }
        data.SetAlphamaps(ax, az, paint);
    }

    // ---- the faces ----

    static MeshCollider Face(Pitch p, Transform root)
    {
        var face = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + p.name + ".fbx"), root);
        face.name = "Face " + p.name;
        face.transform.SetPositionAndRotation(p.foot, Quaternion.LookRotation(-p.into)); // the model looks along its own +z
        float[] until = { 0.55f, 0.2f, 0.06f, 0.012f };
        var lods = new LOD[4];
        MeshCollider solid = null;
        foreach (var r in face.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => Rock(m.name.Split('.')[0]));
            int level = r.name[^1] - '0';
            lods[level] = new LOD(until[level], new Renderer[] { r });
            if (level > 1) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the mountain behind casts the same shadow
            if (level != 0) continue;
            // Hands touch the same triangles that are seen up close.
            solid = r.gameObject.AddComponent<MeshCollider>();
            solid.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
            solid.enabled = false;
        }
        if (!face.TryGetComponent<LODGroup>(out var group)) group = face.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        return solid;
    }

    static Material Rock(string scan)
    {
        string path = Art + scan + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("WildCamping/Rock")), path);
        // The practice cliff has set the same pictures up.
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Climb/{scan}_d.jpg"));
        m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Climb/{scan}_n.jpg"));
        m.SetTexture("_GroundNoise", AssetDatabase.LoadAssetAtPath<Texture2D>(World + "Ground noise.asset"));
        m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_DoubleSidedEnable", 1); // the scans are open shells
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssetIfDirty(m);
        return m;
    }
}
