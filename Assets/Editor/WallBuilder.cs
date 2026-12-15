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
        P("p01", 60.4f, 1627.0f, 428, -5.6f, 14, 15, 76),
        P("p02", 94.9f, 1637.1f, 461, 4.8f, 17, 14, 77),
        P("p03", 66.2f, 1654.7f, 496, 0.7f, 12, 13, 76),
        P("p04", 83.8f, 1659.4f, 508, 9.9f, 13, 13, 77),
        P("p05", 100, 1668.2f, 526, -0.7f, 16, 15, 78),
        P("p06", 78.0f, 1678.2f, 552, -15.9f, 15, 14, 77),
        P("p07", 47.6f, 1885.8f, 775, -95.2f, 19, 15, 78),
        P("p08", 52.5f, 1908.3f, 807, -45.1f, 18, 14, 77),
        P("p09", 24.4f, 1891.1f, 839, -71.1f, 18, 14, 78),
        P("p10", -79.3f, 1926.9f, 919, -149.2f, 17, 15, 77),
        P("p11", -29.7f, 1838.1f, 985, -89.2f, 19, 14, 78),
        P("p12", -66.6f, 1818.7f, 1139, -126.1f, 14, 14, 77),
        P("d03", 46.4f, 1656, 496, -14.3f, 25, 14, 82, true),
        P("d11", -32.6f, 1821.2f, 985, -109.1f, 25, 14, 83, true),
    };

    static Pitch P(string name, float x, float z, float y, float yaw, float high, float wide, float lean, bool bold = false) =>
        new() { name = name, foot = new Vector3(x, y, z), into = Quaternion.Euler(0, yaw, 0) * Vector3.forward, high = high, wide = wide, lean = lean, bold = bold };

    public static Pitch Find(string name) => Pitches.First(p => p.name == name);

    /// Walked stretches between the pitches: x, height, z and half the width of the level part. Each begins and ends on the ledge of a pitch.
    public static readonly Vector4[][] Ways =
    {
        new[] { W(46, 271.5f, 1474), W(50.9f, 285.7f, 1499.1f), W(57.7f, 296, 1516.5f), W(65, 302.6f, 1525.8f), W(72.7f, 308.6f, 1533.5f), W(80.4f, 314.5f, 1540.9f), W(88.5f, 320, 1546.6f), W(79.8f, 325.1f, 1549.6f), W(71.3f, 329.9f, 1551.6f), W(62.9f, 334.7f, 1553.2f), W(54.6f, 339.3f, 1554.4f), W(46.2f, 344.0f, 1555.9f), W(37.9f, 348.7f, 1557.0f), W(46.5f, 355.5f, 1565.7f), W(55.2f, 362.1f, 1574), W(64.0f, 368.7f, 1581.9f), W(73.1f, 374.9f, 1588.5f), W(82.4f, 380.7f, 1593.1f), W(91.6f, 386.0f, 1596.3f), W(100.7f, 391.3f, 1599.1f), W(92.6f, 396.2f, 1602.8f), W(84.5f, 401.1f, 1606.4f), W(76.4f, 406, 1609.7f), W(67.2f, 411.7f, 1614.4f), W(57.8f, 417.3f, 1618.3f), W(48.4f, 422.7f, 1620.9f), W(52.4f, 425.2f, 1622.9f), W(56.5f, 427.6f, 1624.4f), W(57.2f, 428, 1624.5f), W(60.6f, 428, 1624.8f) },
        new[] { W(59.8f, 442, 1633.2f), W(63.2f, 442, 1633), W(68.3f, 445.5f, 1632.8f), W(77, 451.3f, 1633.0f), W(85.8f, 457.2f, 1633.6f), W(91.3f, 461, 1634.4f), W(94.7f, 461, 1634.9f) },
        new[] { W(95.4f, 478, 1643.8f), W(92.1f, 478, 1644.5f), W(85.8f, 482.8f, 1646), W(76.4f, 490.7f, 1650.4f), W(69.5f, 496, 1651.8f), W(66.1f, 496, 1652.5f) },
        new[] { W(66.1f, 496, 1652.5f, 2.6f), W(56.6f, 496, 1653.9f, 2.6f), W(47, 496, 1653.9f, 2.6f) },
        new[] { W(66.2f, 508, 1660.4f, 2.2f), W(74.8f, 508, 1658.5f, 2.2f), W(83.4f, 508, 1657.2f, 2.2f) },
        new[] { W(44.9f, 521, 1662.1f, 2.8f), W(54.9f, 521, 1662, 2.8f), W(64.9f, 521, 1662.2f, 2.8f), W(74.9f, 521, 1663.2f, 2.8f), W(84.8f, 521, 1665.0f, 2.8f) },
        new[] { W(84.8f, 521, 1665.0f, 2.2f), W(88.2f, 521, 1665.2f, 2.2f), W(92.4f, 523.5f, 1665.3f, 2.2f), W(96.6f, 526, 1665.7f, 2.2f), W(100, 526, 1666.0f, 2.2f) },
        new[] { W(99.9f, 542, 1674.4f), W(96.6f, 542, 1675), W(89.3f, 547, 1676.4f), W(82.0f, 552, 1676.2f), W(78.6f, 552, 1676.1f) },
        new[] { W(76.2f, 567, 1684.1f), W(79.2f, 567, 1685.8f), W(85.6f, 572.7f, 1689.5f), W(95.0f, 581, 1694.6f), W(104.2f, 588.6f, 1698.1f), W(93.3f, 598.2f, 1704), W(83.5f, 605.8f, 1704.6f), W(91.4f, 616.3f, 1715.6f), W(100.6f, 625.8f, 1723.8f), W(109.9f, 634.6f, 1730.1f), W(101.7f, 641.1f, 1731.7f), W(95, 646.3f, 1730.6f), W(88.3f, 651.6f, 1729.6f), W(94.6f, 658.3f, 1735.4f), W(98.9f, 665.7f, 1744.0f), W(101.4f, 673.3f, 1753.5f), W(101.4f, 674.8f, 1755.4f), W(101.2f, 676.3f, 1757.4f), W(103.8f, 683.4f, 1766.2f), W(108, 689, 1772) },
        new[] { W(108, 689, 1772, 3), W(110.3f, 693.8f, 1779.3f, 3), W(112.9f, 698.4f, 1786.2f, 3), W(115.1f, 703.3f, 1793.5f, 3), W(106.5f, 715.8f, 1811.4f, 3), W(98.7f, 727.8f, 1828.8f, 3), W(96.3f, 735.2f, 1840.3f, 3), W(93.6f, 739, 1845.7f, 3), W(80.4f, 748.4f, 1852.7f, 3), W(69.9f, 756.5f, 1860.2f, 3), W(63.3f, 763.0f, 1868, 3), W(60.4f, 766.3f, 1872.6f, 3), W(57.4f, 769.7f, 1877.1f, 3), W(54.1f, 773.2f, 1881.6f, 3), W(52.2f, 775, 1883.6f, 3), W(49.8f, 775, 1886, 3) },
        new[] { W(40.9f, 794, 1885.2f), W(41.5f, 794, 1888.5f), W(42.6f, 798.0f, 1894.4f), W(47.2f, 803.7f, 1901.8f), W(51.3f, 807, 1904.8f), W(54.1f, 807, 1906.8f) },
        new[] { W(47.6f, 825, 1913.2f), W(45.2f, 825, 1910.8f), W(40.2f, 829, 1905.9f), W(32.5f, 834.9f, 1899), W(28.4f, 839, 1893.1f), W(26.5f, 839, 1890.3f) },
        new[] { W(18.2f, 857, 1893.2f, 2.2f), W(20.7f, 857, 1895.5f, 2.2f), W(25.5f, 859.9f, 1899.7f, 2.2f), W(32.2f, 864.4f, 1906.9f, 2.2f), W(29.6f, 867.0f, 1912.2f, 2.2f), W(21.2f, 873.2f, 1922.9f, 2.2f), W(14, 877, 1927, 2.2f) },
        new[] { W(11, 877, 1932, 3.2f), W(16, 877, 1932, 3.2f) },
        new[] { W(14, 877, 1927, 2.8f), W(5.9f, 880.8f, 1927.5f, 2.8f), W(-3, 884.9f, 1927.2f, 2.8f), W(-12.6f, 889.4f, 1925.8f, 2.8f), W(-22.2f, 894, 1923.3f, 2.8f), W(-31.7f, 898.6f, 1921.5f, 2.8f), W(-40.5f, 902.7f, 1922.5f, 2.8f), W(-46.1f, 905.5f, 1925.1f, 2.8f), W(-52.5f, 908.6f, 1926.7f, 2.8f), W(-59.1f, 911.7f, 1927.4f, 2.8f), W(-68.6f, 916.1f, 1928.3f, 2.8f), W(-74.8f, 919, 1928.6f, 2.8f), W(-78.2f, 919, 1928.8f, 2.8f) },
        new[] { W(-82.7f, 936, 1921.1f), W(-79.9f, 936, 1919.2f), W(-75.3f, 938.9f, 1915.9f), W(-68.5f, 943.7f, 1909.2f), W(-62.1f, 948.7f, 1901.9f), W(-58.3f, 953, 1894.4f), W(-54.2f, 957.2f, 1887.1f), W(-49.9f, 961.4f, 1880.1f), W(-46.6f, 965.3f, 1873.4f), W(-42.7f, 969, 1867.3f), W(-38.3f, 972.6f, 1861.7f), W(-32.8f, 976.4f, 1856.7f), W(-26.6f, 982.8f, 1845.6f), W(-27.1f, 985, 1841.4f), W(-27.5f, 985, 1838) },
        new[] { W(-27.5f, 985, 1838, 2.5f), W(-31.1f, 985, 1830.2f, 2.5f), W(-30.5f, 985, 1821.9f, 2.5f) },
        new[] { W(-36.5f, 1004, 1838.2f), W(-38.6f, 1004, 1840.8f), W(-41.7f, 1007.3f, 1844.5f), W(-48.2f, 1012.4f, 1847.4f), W(-54.8f, 1017.4f, 1850.4f), W(-63.6f, 1024.1f, 1854), W(-71.9f, 1030.7f, 1858.3f), W(-79.2f, 1037.2f, 1864.1f), W(-87.4f, 1044, 1869.1f), W(-94.8f, 1050, 1873.5f), W(-102, 1056, 1878), W(-109.6f, 1062, 1882.1f), W(-118.7f, 1068.4f, 1882.2f), W(-129, 1076, 1879) },
        new[] { W(-129, 1076, 1879), W(-118.9f, 1083.2f, 1878.3f), W(-109.4f, 1090.5f, 1874.7f), W(-102.3f, 1097.8f, 1867.2f), W(-96.1f, 1105.3f, 1858.8f), W(-91.4f, 1111, 1852.4f), W(-86.4f, 1116.7f, 1846.1f), W(-82.8f, 1122.4f, 1839), W(-79.2f, 1128.1f, 1831.8f), W(-72.5f, 1134.8f, 1825.2f), W(-67.6f, 1139, 1821.9f), W(-64.8f, 1139, 1820) },
        new[] { W(-38.1f, 1010, 1819.3f), W(-38.3f, 1010, 1822.7f), W(-38.6f, 1009.4f, 1827.5f), W(-39, 1008.4f, 1835.8f), W(-41.7f, 1007.3f, 1844.5f) },
        new[] { W(-71.4f, 1153, 1815.2f), W(-73.5f, 1153, 1817.9f), W(-76.6f, 1156, 1821.6f), W(-82.9f, 1160.8f, 1826), W(-86.7f, 1164.7f, 1831.1f), W(-90.7f, 1168.7f, 1836.1f), W(-96.6f, 1173.2f, 1840.3f), W(-102.8f, 1177.7f, 1844.1f), W(-117.8f, 1188.6f, 1835.0f), W(-114.9f, 1193, 1828.5f), W(-111.7f, 1197.5f, 1822.0f), W(-109.5f, 1200.4f, 1817.8f), W(-112, 1204.9f, 1811) },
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
        Rubble(root);
        Waymarks(root);
        var beds = root.gameObject.AddComponent<Bivouacs>();
        beds.sleeper = player.GetComponent<Sleeper>();
        beds.bags = Camps.Select(c => Bivouac(root, c.at, c.yaw)).Append(beds.sleeper.bag).ToArray();
        Summit(root, player);
        Air(player, root);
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
        var loose = new bool[d, w]; // cut walls, off the ledges and away from the faces
        var broad = Landscape.Blur(h, 6);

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
                float x = (x0 + i) * cell - half, z = (z0 + j) * cell - half, mean = broad[j, i] * Landscape.Height + Landscape.Bottom;
                // The teeth of the mountain are too rough to walk between: near the way it keeps only its large shape.
                float apart = float.MaxValue;
                foreach (var (a, b, _, _) in level)
                {
                    Vector2 A = new(a.x, a.z), along = new Vector2(b.x, b.z) - A, q = new Vector2(x, z) - A;
                    apart = Mathf.Min(apart, (q - along * Mathf.Clamp01(Vector2.Dot(q, along) / Mathf.Max(0.01f, along.sqrMagnitude))).sqrMagnitude);
                }
                float y = Mathf.Lerp(mean, h[j, i] * Landscape.Height + Landscape.Bottom, Soft(9, 24, Mathf.Sqrt(apart)));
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
                float most = float.MaxValue, least = float.MinValue, near = float.MaxValue, flat = 0, share = 0;
                float ragged = (Mathf.PerlinNoise(x / 5.3f + 70, z / 5.3f + 70) - 0.5f) * 1.1f;
                foreach (var (a, b, wa, wb) in level)
                {
                    Vector2 A = new(a.x, a.z), along = new Vector2(b.x, b.z) - A, q = new Vector2(x, z) - A;
                    float t = Mathf.Clamp01(Vector2.Dot(q, along) / Mathf.Max(0.01f, along.sqrMagnitude)), away = (q - along * t).magnitude - Mathf.Lerp(wa, wb, t) - ragged * 0.5f;
                    if (away > 12) continue;
                    // Cut and filled steeper than the mountain itself, so that both run out soon.
                    float here = Mathf.Lerp(a.y, b.y, t);
                    // On the valley side nothing may stand between the ledge and the view.
                    bool outside = mean < here;
                    most = Mathf.Min(most, here + Mathf.Max(0, away) * (outside && away < 9 ? 0.25f : 8));
                    if (behind < 0.5f || here < y + 1) least = Mathf.Max(least, here - Mathf.Max(0, away) * 7);
                    near = Mathf.Min(near, away);
                    // Where two level pieces meet they run into each other.
                    float inside = Mathf.Max(0, 0.6f - away);
                    flat += here * inside * inside;
                    share += inside * inside;
                }
                y = near <= 0 ? flat / share : Mathf.Max(Mathf.Min(y, most), Mathf.Min(least, most));
                if (near <= 0.5f) y += (Mathf.PerlinNoise(x / 2.7f, z / 2.7f) - 0.5f) * 0.09f;
                walked[j, i] = Mathf.Clamp01(1 - near / 1.5f);
                loose[j, i] = near > 0.8f && near < 11 && behind < 0.1f;
                h[j, i] = (y - Landscape.Bottom) / Landscape.Height;
            }
        });
        // The grid cannot follow the edges of a steep cut and makes flutes of them; a little weathering takes those away.
        for (int pass = 0; pass < 3; pass++)
        {
            var was = (float[,])h.Clone();
            for (int j = 1; j < d - 1; j++)
                for (int i = 1; i < w - 1; i++)
                    if (loose[j, i]) h[j, i] = (was[j, i] * 4 + (was[j - 1, i] + was[j + 1, i] + was[j, i - 1] + was[j, i + 1]) * 2 + was[j - 1, i - 1] + was[j - 1, i + 1] + was[j + 1, i - 1] + was[j + 1, i + 1]) / 16;
        }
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

    // ---- what stands on it ----

    static readonly System.Random rng = new(23);
    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static Vector3 On(Vector3 p, float up = 0) => new(p.x, Y(p.x, p.z) + up, p.z);

    static GameObject Stone(Transform root, Vector3 at, float size, int kind = -1, bool solid = true)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{World}rock_{(kind < 0 ? rng.Next(13) : kind)}_look.prefab"), root);
        go.transform.SetPositionAndRotation(On(at), Quaternion.Euler(R(-12, 12), R(0, 360), R(-12, 12)));
        go.transform.localScale = Vector3.one * size;
        if (!solid) foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return go;
    }

    /// Rubble where the ledges meet the wall above them, out of the way of the feet.
    static void Rubble(Transform root)
    {
        foreach (var way in Ways)
            for (int i = 1; i < way.Length; i++)
            {
                Vector3 a = way[i - 1], b = way[i], along = b - a;
                along.y = 0;
                float length = along.magnitude;
                along /= length;
                var side = Vector3.Cross(Vector3.up, along);
                for (float t = R(1, 5); t < length; t += R(2.5f, 7))
                {
                    var mid = Vector3.Lerp(a, b, t / length);
                    float half = Mathf.Lerp(way[i - 1].w, way[i].w, t / length);
                    // The uphill side.
                    var up = Y(mid.x + side.x * (half + 2), mid.z + side.z * (half + 2)) > Y(mid.x - side.x * (half + 2), mid.z - side.z * (half + 2)) ? side : -side;
                    var at = mid + up * (half + R(0.1f, 0.5f));
                    if (Pitches.Any(p => Vector3.ProjectOnPlane(at - p.foot, Vector3.up).magnitude < p.wide / 2 && Mathf.Abs(at.y - p.foot.y) < p.high + 3)) continue;
                    float size = 0.18f + Mathf.Pow(R(0, 1), 2.5f) * 0.75f;
                    Stone(root, On(at, -0.12f * size), size);
                }
            }
    }

    /// Whoever was here before set up a few stones where each pitch begins.
    static void Waymarks(Transform root)
    {
        foreach (var p in Pitches)
        {
            if (p.bold) continue;
            var at = p.At(p.wide / 2 - 5.2f, 0, 1.1f);
            for (int k = 0, n = 4; k < n; k++)
            {
                var s = Stone(root, at, 0.17f - 0.032f * k, 6 + rng.Next(7), false);
                s.transform.SetPositionAndRotation(On(at, 0.115f * k - 0.012f * k * k), Quaternion.Euler(R(-5, 5), R(0, 360), R(-5, 5)));
            }
        }
    }

    public static readonly (string name, Vector3 at, float yaw)[] Camps =
    {
        ("low", new Vector3(66, 521, 1663), 182), ("shoulder", new Vector3(14, 877, 1932.6f), 70), ("summit", new Vector3(-64.8f, 1139, 1820.2f), 100),
    };

    /// A low wall against the wind, a bag, and a stone to sit on with the view ahead.
    static Transform Bivouac(Transform root, Vector3 at, float yaw)
    {
        var turn = Quaternion.Euler(0, yaw, 0); // the way one looks
        GameObject Put(string asset, Vector3 off, float spin, float size = 1)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(asset), root);
            go.transform.SetPositionAndRotation(On(at + turn * off, 0.01f), turn * Quaternion.Euler(0, spin, 0));
            go.transform.localScale = Vector3.one * size;
            return go;
        }
        var bag = Put(World + "camp_bag.prefab", new Vector3(-1.9f, 0, -0.5f), 90);
        bag.AddComponent<CampSpot>().kind = CampSpot.Kind.Bed;
        Put(World + "camp_thermos.prefab", new Vector3(0.75f, 0, 0.1f), 40);
        var seat = Stone(root, at + turn * new Vector3(0.2f, 0, -0.2f), 0.42f, 9);
        seat.transform.rotation = turn;
        Physics.SyncTransforms();
        float top = On(at).y + 0.3f;
        if (seat.GetComponent<Collider>().Raycast(new Ray(seat.transform.position + Vector3.up * 3, Vector3.down), out var hit, 5)) top = hit.point.y;
        var spot = seat.AddComponent<CampSpot>();
        spot.kind = CampSpot.Kind.Seat;
        spot.top = seat.transform.InverseTransformPoint(new Vector3(seat.transform.position.x, top, seat.transform.position.z));
        for (int i = 0; i < 9; i++) Stone(root, at + turn * new Vector3(-3 + i * 0.42f, 0, -1.35f + R(-0.1f, 0.1f)), R(0.22f, 0.34f), 6 + rng.Next(7));
        for (int i = 0; i < 5; i++)
        {
            var s = Stone(root, at + turn * new Vector3(-2.8f + i * 0.5f, 0, -1.38f), R(0.18f, 0.26f), 6 + rng.Next(7));
            s.transform.position += Vector3.up * 0.2f;
        }
        return bag.transform;
    }

    static void Summit(Transform root, GameObject player)
    {
        var cairn = GameObject.Find("cairn");
        var top = cairn.transform.position + Vector3.up;
        Physics.SyncTransforms();
        for (float a = 0; a < 0.12f; a += 0.03f)
            for (int k = 0; k < 8; k++)
                if (cairn.GetComponent<Collider>().Raycast(new Ray(cairn.transform.position + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * a + Vector3.up * 6, Vector3.down), out var hit, 7) && hit.point.y > top.y) top = hit.point;
        var mine = cairn.AddComponent<SummitStone>();
        mine.player = player.transform;
        mine.stone = Stone(root, new Vector3(Sites.Summit.x + 1.15f, 0, Sites.Summit.y - 0.75f), 0.11f, 7, false).transform;
        mine.stone.name = "My stone";
        mine.place = new Pose(top + Vector3.down * 0.005f, Quaternion.Euler(3, 130, -4));
        mine.hand = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Hands/arm_R.prefab").GetComponent<Arm>();
        mine.sounds = Clips("Camp/log_");
    }

    static AudioClip[] Clips(string start) =>
        AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith("Assets/Audio/" + start)).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();

    static void Air(GameObject player, Transform root)
    {
        var heights = player.AddComponent<Heights>();
        heights.howl = Clips("Ambience/wind_high")[0];
        heights.drift = Flakes("Blown snow", root, 2.2f, 1, 260);
        var climber = player.GetComponent<Climber>();
        climber.touches = Clips("Steps/cliff_");
        climber.strikes = Clips("Camp/pick_");

        // A bank of cloud hangs on the mountain below its last third; one climbs out of it into the light.
        foreach (var (at, size, thick) in new[] { (new Vector3(-60, 985, 1860), new Vector3(330, 46, 300), 34f), (new Vector3(30, 905, 1985), new Vector3(420, 40, 170), 60f), (new Vector3(120, 800, 1700), new Vector3(300, 34, 260), 90f) })
        {
            var fog = new GameObject("Cloud").AddComponent<LocalVolumetricFog>();
            fog.transform.SetParent(root, false);
            fog.transform.position = at;
            fog.parameters.size = size;
            fog.parameters.meanFreePath = thick;
            fog.parameters.albedo = Color.white;
            fog.parameters.volumeMask = AssetDatabase.LoadAssetAtPath<Texture3D>(World + "Mist.asset");
            fog.parameters.textureTiling = new Vector3(size.x / 130, 1, size.z / 130);
            float a = Wind.Heading * Mathf.Deg2Rad;
            fog.parameters.textureScrollingSpeed = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.2f / 130;
            fog.parameters.positiveFade = fog.parameters.negativeFade = new Vector3(0.25f, 0.4f, 0.25f);
            fog.parameters.distanceFadeStart = 220;
            fog.parameters.distanceFadeEnd = 300;
        }
    }

    static ParticleSystem Flakes(string name, Transform root, float life, float size, int most)
    {
        var ps = new GameObject(name).AddComponent<ParticleSystem>();
        ps.transform.SetParent(root, false);
        var main = ps.main;
        main.startLifetime = life;
        main.startSize = size;
        main.startSpeed = 0;
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = most;
        var rate = ps.emission;
        rate.rateOverTime = 0;
        var grow = ps.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.3f, 1, 1.5f));
        var curl = ps.noise;
        curl.enabled = true;
        curl.strength = 0.7f;
        curl.frequency = 0.6f;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(0.4f, 0.55f), new GradientAlphaKey(0, 1) });
        var colour = ps.colorOverLifetime;
        colour.enabled = true;
        colour.color = fade;
        var look = ps.GetComponent<ParticleSystemRenderer>();
        look.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(World + "camp_smoke.mat");
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        look.maxParticleSize = 2;
        return ps;
    }
}
