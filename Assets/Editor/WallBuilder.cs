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
        P("p01", 60.5f, 1625.9f, 428, -5.5f, 14, 15, 76),
        P("p02", 94.8f, 1636.2f, 461, 5.1f, 17, 14, 77),
        P("p03", 66.2f, 1654.1f, 496, 0.8f, 12, 13, 76),
        P("p04", 83.6f, 1658.4f, 508, 10.9f, 13, 13, 77),
        P("p05", 100, 1667.3f, 526, -0.6f, 16, 15, 78),
        P("p06", 78.2f, 1677.4f, 552, -14.8f, 15, 14, 77),
        P("p07", 48.9f, 1885.9f, 775, -94.6f, 19, 15, 78),
        P("p08", 52.8f, 1908, 807, -45.5f, 18, 14, 77),
        P("p09", 24.8f, 1890.9f, 839, -71.4f, 18, 14, 78),
        P("p10", -78.8f, 1927.8f, 919, -149.6f, 17, 15, 77),
        P("p11", -29, 1838.0f, 985, -88.2f, 19, 14, 78),
        P("p12", -66.3f, 1818.9f, 1139, -126.1f, 14, 14, 77),
        P("d03", 46.6f, 1655.4f, 496, -14.4f, 25, 14, 82, true),
        P("d11", -32.1f, 1821.3f, 985, -108.7f, 25, 14, 83, true),
    };

    static Pitch P(string name, float x, float z, float y, float yaw, float high, float wide, float lean, bool bold = false) =>
        new() { name = name, foot = North(x, y, z), into = Quaternion.Euler(0, yaw, 0) * Vector3.forward, high = high, wide = wide, lean = lean, bold = bold };

    /// All of the wall is measured on the first land.
    internal static Vector3 North(float x, float y, float z) => new(x + Land.North.x, y, z + Land.North.y);

    public static Pitch Find(string name) => Pitches.First(p => p.name == name);

    /// Walked stretches between the pitches: x, height, z and half the width of the level part. Each begins and ends on the ledge of a pitch.
    public static readonly Vector4[][] Ways =
    {
        new[] { W(64, 272, 1477), W(68.6f, 286.7f, 1501.4f), W(73.6f, 296.8f, 1517.8f), W(79.7f, 303.7f, 1527.8f), W(86.6f, 309.9f, 1535.5f), W(93.8f, 315.4f, 1541.4f), W(93.3f, 316.9f, 1543.8f), W(93, 316.9f, 1545.3f), W(91.5f, 316.9f, 1545.3f), W(84.4f, 321.1f, 1545.6f), W(75.7f, 326.3f, 1547.7f), W(67.1f, 331.5f, 1549.4f), W(58.6f, 336.6f, 1550.9f), W(50.1f, 341.7f, 1552.2f), W(43.2f, 345.9f, 1553.3f), W(41.7f, 345.9f, 1553.5f), W(41.3f, 345.9f, 1554.9f), W(41, 346.5f, 1555.9f), W(40.7f, 346.5f, 1557.4f), W(42, 346.5f, 1558.0f), W(50, 351.8f, 1562.1f), W(58.5f, 358.5f, 1569.6f), W(67.1f, 365.2f, 1577.1f), W(75.8f, 371.7f, 1583.6f), W(84.7f, 377.7f, 1588.4f), W(93.5f, 383.3f, 1592.1f), W(100.8f, 387.8f, 1594.5f), W(102.2f, 387.9f, 1594.9f), W(102.3f, 387.9f, 1596.4f), W(102.3f, 388.4f, 1597.4f), W(102.4f, 388.5f, 1598.9f), W(100.9f, 388.5f, 1599.1f), W(93.4f, 392.9f, 1599.9f), W(84.6f, 398.5f, 1603.3f), W(77.3f, 403.1f, 1606.1f), W(75.9f, 403.1f, 1606.6f), W(75.9f, 403.1f, 1608.1f), W(75.8f, 403.7f, 1609.1f), W(75.8f, 403.7f, 1610.6f), W(74.3f, 403.7f, 1610.9f), W(66, 408.6f, 1612.1f), W(56.4f, 414.6f, 1614.9f), W(46.8f, 420.5f, 1617.6f), W(46.1f, 421.9f, 1620), W(45.8f, 422, 1621.4f), W(47.3f, 422, 1621.6f), W(53.3f, 425.5f, 1622.1f), W(57.4f, 428, 1623), W(60.7f, 428, 1623.7f) },
        new[] { W(59.9f, 442, 1632.1f), W(63.3f, 442, 1631.8f), W(68.3f, 445.4f, 1631.5f), W(76.9f, 451.2f, 1631.6f), W(85.7f, 457.2f, 1632.3f), W(91.2f, 461, 1633.4f), W(94.6f, 461, 1634) },
        new[] { W(95.4f, 478, 1642.8f), W(92, 478, 1643.5f), W(85.7f, 482.8f, 1644.7f), W(76.3f, 490.6f, 1649.3f), W(69.4f, 495.9f, 1651.1f), W(66.1f, 496, 1651.9f) },
        new[] { W(66.1f, 496, 1651.9f, 2.6f), W(56.6f, 496, 1653.1f, 2.6f), W(47.1f, 496, 1653.3f, 2.6f) },
        new[] { W(66.2f, 508, 1658.9f, 2.2f), W(74.7f, 508, 1657.7f, 2.2f), W(83.2f, 508, 1656.3f, 2.2f) },
        new[] { W(45, 521, 1661.5f, 2.8f), W(54.9f, 521, 1663.9f, 2.8f), W(64.9f, 521, 1662.1f, 2.8f), W(74.8f, 521, 1662.9f, 2.8f), W(84.7f, 521, 1664.1f, 2.8f) },
        new[] { W(84.7f, 521, 1664.1f, 2.2f), W(88.1f, 521, 1664.0f, 2.2f), W(92.3f, 523.4f, 1664, 2.2f), W(96.7f, 526, 1664.6f, 2.2f), W(100, 526, 1665.1f, 2.2f) },
        new[] { W(99.9f, 542, 1673.4f), W(96.6f, 542, 1674), W(89.4f, 547, 1675.2f), W(82.1f, 552, 1675.2f), W(78.7f, 552, 1675.2f) },
        new[] { W(76.6f, 567, 1683.4f), W(79.6f, 567, 1685), W(86.7f, 572.3f, 1689), W(97.2f, 579.7f, 1692.8f), W(105.7f, 585.3f, 1693.9f), W(107.2f, 585.3f, 1694.0f), W(107.6f, 585.3f, 1695.5f), W(107.9f, 585.9f, 1696.5f), W(108.2f, 586.0f, 1697.9f), W(106.8f, 586.0f, 1698.4f), W(99, 591.2f, 1700.7f), W(89.6f, 597.5f, 1702.5f), W(81.8f, 602.6f, 1701.4f), W(80.4f, 604.2f, 1703.4f), W(79.5f, 604.2f, 1704.6f), W(80.7f, 604.2f, 1705.5f), W(88.0f, 610.3f, 1711.2f), W(96.2f, 617.3f, 1718), W(104.8f, 623.6f, 1722.2f), W(113.3f, 629.6f, 1725.8f), W(113.7f, 631.2f, 1728.3f), W(113.9f, 631.2f, 1729.8f), W(112.4f, 631.2f, 1730), W(105.8f, 635.5f, 1730.8f), W(97.9f, 640.8f, 1730), W(90.3f, 645.8f, 1728.6f), W(82.5f, 650.9f, 1727.7f), W(80.9f, 652.6f, 1729.6f), W(79.9f, 652.6f, 1730.8f), W(81.3f, 652.6f, 1731.3f), W(89.2f, 658, 1734.1f), W(97.3f, 666.1f, 1743.4f), W(101.5f, 674, 1754.7f), W(105.4f, 681.9f, 1766.2f), W(110, 689, 1776) },
        new[] { W(110, 689, 1776, 3), W(112.9f, 692.3f, 1780.1f, 3), W(115.5f, 695.7f, 1784.9f, 3), W(117.7f, 699.4f, 1790.1f, 3), W(109.9f, 711.6f, 1807.3f, 3), W(100.4f, 724.9f, 1825.6f, 3), W(97.2f, 733.7f, 1838.9f, 3), W(93.6f, 738.4f, 1845.3f, 3), W(80.8f, 747.9f, 1852.5f, 3), W(70.0f, 756.4f, 1860.1f, 3), W(63.1f, 763.2f, 1868, 3), W(60.2f, 766.7f, 1872.6f, 3), W(57.2f, 770.2f, 1877.1f, 3), W(54.2f, 773.6f, 1881.6f, 3), W(53, 775, 1883.3f, 3), W(51.1f, 775, 1886.1f, 3) },
        new[] { W(42.1f, 794, 1885.4f), W(42.8f, 794, 1888.7f), W(44, 797.8f, 1894.0f), W(48, 803.7f, 1901.5f), W(51.7f, 806.9f, 1904.4f), W(54.4f, 807, 1906.4f) },
        new[] { W(47.9f, 825, 1912.8f), W(45.5f, 825, 1910.4f), W(40.6f, 829, 1905.5f), W(32.9f, 834.9f, 1898.7f), W(28.8f, 839.0f, 1893), W(26.9f, 839, 1890.2f) },
        new[] { W(18.5f, 857, 1893, 2.2f), W(21, 857, 1895.4f, 2.2f), W(25.6f, 860.1f, 1899.7f, 2.2f), W(31.2f, 864.1f, 1905.7f, 2.2f), W(32.2f, 864.1f, 1906.8f, 2.2f), W(31.6f, 864.1f, 1908.2f, 2.2f), W(29.7f, 866.3f, 1912.3f, 2.2f), W(21.2f, 873, 1923.1f, 2.2f), W(14, 877, 1927, 2.2f) },
        new[] { W(-49, 905, 1930.5f, 3), W(-43, 904, 1930, 3) },
        new[] { W(14, 877, 1927, 2.8f), W(5.9f, 880.8f, 1927.5f, 2.8f), W(-3, 885.0f, 1927.1f, 2.8f), W(-12.6f, 889.5f, 1925.7f, 2.8f), W(-22.2f, 894.1f, 1923.2f, 2.8f), W(-31.8f, 898.7f, 1921.4f, 2.8f), W(-40.5f, 902.8f, 1922.4f, 2.8f), W(-46.2f, 905.7f, 1925.0f, 2.8f), W(-52.5f, 908.7f, 1926.6f, 2.8f), W(-59.2f, 911.9f, 1927.3f, 2.8f), W(-68.4f, 916.2f, 1928.5f, 2.8f), W(-74.3f, 919, 1929.2f, 2.8f), W(-77.7f, 919, 1929.6f, 2.8f) },
        new[] { W(-82.2f, 936, 1922), W(-79.3f, 936, 1920.2f), W(-74.5f, 938.8f, 1917.2f), W(-67.5f, 943.6f, 1910.7f), W(-61.0f, 948.4f, 1903.7f), W(-56.8f, 952.6f, 1896.2f), W(-52.6f, 956.9f, 1888.8f), W(-48.2f, 961.0f, 1881.8f), W(-45.2f, 964.7f, 1875.1f), W(-41.7f, 968.3f, 1868.9f), W(-37.4f, 971.7f, 1863.6f), W(-31.4f, 975.7f, 1858.2f), W(-25.3f, 982.2f, 1846.8f), W(-26.2f, 985.0f, 1841.3f), W(-26.8f, 985, 1838) },
        new[] { W(-26.8f, 985, 1838, 2.5f), W(-30.3f, 985, 1830.3f, 2.5f), W(-30.0f, 985, 1822, 2.5f) },
        new[] { W(-35.8f, 1004, 1838.3f), W(-37.7f, 1004, 1841.1f), W(-40.8f, 1006, 1845.7f), W(-47, 1008.6f, 1849.2f), W(-50.8f, 1010, 1850.4f), W(-54, 1010, 1851.5f) },
        new[] { W(-54, 1010, 1851.5f), W(-53.3f, 1010, 1852.4f), W(-52.4f, 1010, 1853.6f), W(-53.0f, 1010, 1853.9f), W(-53.8f, 1010, 1854.2f), W(-60.8f, 1015.6f, 1857), W(-68.9f, 1022.2f, 1860.7f), W(-76.9f, 1029.4f, 1866.4f), W(-85.6f, 1036.9f, 1871.5f), W(-93.5f, 1043.4f, 1875.5f), W(-101.0f, 1049.8f, 1880.0f), W(-108.6f, 1056.3f, 1884.3f), W(-120, 1064.8f, 1883.4f), W(-131, 1074, 1877.6f), W(-134, 1074, 1876) },
        new[] { W(-134, 1074, 1876), W(-130.5f, 1074, 1874.1f) },
        new[] { W(-130.5f, 1074, 1874.1f), W(-127.3f, 1074, 1875.3f), W(-119, 1080.5f, 1878.3f), W(-108.9f, 1088.2f, 1875.8f), W(-101.8f, 1096.0f, 1867.9f), W(-95.5f, 1104, 1859.3f), W(-90.7f, 1109.9f, 1852.9f), W(-85.8f, 1115.8f, 1846.6f), W(-82.2f, 1121.7f, 1839.4f), W(-78.7f, 1127.7f, 1832.2f), W(-72.1f, 1135.4f, 1825.5f), W(-67.3f, 1139.0f, 1822.2f), W(-64.5f, 1139, 1820.2f) },
        new[] { W(-37.6f, 1010, 1819.5f), W(-38.3f, 1010, 1828.1f), W(-39.3f, 1010, 1836.7f), W(-45.5f, 1010, 1846), W(-54, 1010, 1851.5f) },
        new[] { W(-64, 1139, 1818.5f, 2.6f), W(-61.8f, 1139, 1815.4f, 2.7f) },
        new[] { W(-71.1f, 1153, 1815.4f), W(-73.3f, 1153, 1818), W(-76.5f, 1156.1f, 1821.7f), W(-83, 1161.2f, 1825.9f), W(-86.8f, 1165.3f, 1831), W(-90.9f, 1169.4f, 1836), W(-96.7f, 1174.1f, 1840.2f), W(-103, 1178.8f, 1843.9f), W(-116.4f, 1188.9f, 1835.7f), W(-117.7f, 1189, 1835), W(-117.1f, 1189, 1833.6f), W(-115.1f, 1192.5f, 1828.5f), W(-112, 1197.1f, 1822), W(-109.7f, 1200.3f, 1817.7f), W(-112, 1204.9f, 1811) },
    };

    static Vector4 W(float x, float y, float z, float half = 1.9f) => new(x + Land.North.x, y, z + Land.North.y, half);

    internal static Terrain ground;
    static float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;

    public static void Add(GameObject player, Terrain terrain)
    {
        ground = terrain;
        rocks.Clear();
        var root = new GameObject("North wall").transform;
        Carve();
        // The ground's openness was worked out before the ledges were cut: a ledge notched into the wall kept the slope's light and showed as a pale ruled line from afar.
        TarnRock.Shade(ground, Area.x, Area.y, Area.width);
        var crags = root.gameObject.AddComponent<Crags>();
        crags.player = player.transform;
        crags.faces = Pitches.Select(p => Shell(p.name, root, p.foot, Quaternion.LookRotation(-p.into), 1)).Concat(Outcrops(root)).ToArray(); // the models look along their own +z
        Rubble(root);
        Blocks(root);
        if (!Land.Small) Waymarks(root); // on the small land the mountain is only looked at
        var beds = root.gameObject.AddComponent<Bivouacs>();
        beds.sleeper = player.GetComponent<Sleeper>();
        beds.bags = (Land.Small ? Camps[..0] : Camps).Select(c => Bivouac(root, c.at, c.yaw)).Append(beds.sleeper.bag).ToArray();
        if (!Land.Small) Summit(root, player);
        Air(player, root);
        Debug.Log("WALL ADDED"); // whoever builds the world saves it; saving here would keep the cuts of a mere trial
    }

    // ---- the mountain ----

    static readonly RectInt Area = new(-290 + (int)Land.North.x, 1460 + (int)Land.North.y, 520, 520); // x and z in metres, square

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
        float[,] broad = Landscape.Blur(h, 6), whole = Landscape.Blur(h, 22);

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
                float x = (x0 + i) * cell - half, z = (z0 + j) * cell - half, mean = broad[j, i] * Landscape.Height + Landscape.Bottom, X = x - Land.North.x, Z = z - Land.North.y; // the last two for the noise, which keeps its shapes
                // The teeth of the mountain are too rough to walk between: near the way it keeps only its large shape.
                float apart = float.MaxValue;
                foreach (var (a, b, _, _) in level)
                {
                    Vector2 A = new(a.x, a.z), along = new Vector2(b.x, b.z) - A, q = new Vector2(x, z) - A;
                    apart = Mathf.Min(apart, (q - along * Mathf.Clamp01(Vector2.Dot(q, along) / Mathf.Max(0.01f, along.sqrMagnitude))).sqrMagnitude);
                }
                apart = Mathf.Sqrt(apart);
                float y = Mathf.Lerp(mean, h[j, i] * Landscape.Height + Landscape.Bottom, Soft(9, 24, apart));
                // Which way the mountain as a whole rises here.
                float Whole(int di, int dj) => whole[Mathf.Clamp(j + dj, 0, d - 1), Mathf.Clamp(i + di, 0, w - 1)];
                var rise = new Vector2(Whole(3, 0) - Whole(-3, 0), Whole(0, 3) - Whole(0, -3));
                // In place of the teeth: ribs and gullies, and beds that stand out or fall back. Metres towards the valley, so that steep ground keeps its steepness.
                float rib = Mathf.PerlinNoise(X / 15 + 20, Z / 15 + 20) - 0.5f, bed = Mathf.PerlinNoise(mean / 8 + rib * 2, (X + Z) / 45 + 50) - 0.5f;
                y += Mathf.Min(3.5f, rise.magnitude * Landscape.Height / (6 * cell)) * (rib * 5 + bed * 3) * Soft(3, 9, apart) * (1 - Soft(35, 60, apart));
                // The cairn, the pages and the blocks at both ends already stand on their ground.
                float own = Mathf.Max(1 - Soft(6, 11, Vector2.Distance(new Vector2(x, z), Sites.Summit)), 1 - Soft(17, 22, Vector2.Distance(new Vector2(x, z), Sites.Foot))), old = h[j, i];
                // Behind a face the ground follows the same lean, hidden under the rock in the middle and covering its sides, here more, there less.
                bool under = false; // a face, or so close to its side that the two must fit
                float behind = 0, before = 0, cover = Mathf.PerlinNoise(X / 2.9f + 30, Z / 2.9f + y / 5 + 30) * 2.2f;
                foreach (var p in Pitches)
                {
                    var off = new Vector3(x, 0, z) - new Vector3(p.foot.x, 0, p.foot.z);
                    float into = Vector3.Dot(off, p.into), side = Mathf.Abs(Vector3.Dot(off, p.Right));
                    before = Mathf.Max(before, 1 - Soft(0, 5, Mathf.Max(side - p.wide / 2, -7 - into, into - p.Depth - 2)));
                    if (side > p.wide / 2 + 8 || into < -1 || into > p.Depth + 1.2f) continue;
                    under |= side < p.wide / 2 + 2;
                    // Beside the face the cut runs out unevenly, and the rock over it rises higher here than there: from across the valley an even one is a square step.
                    float beside = Soft(p.wide / 2 + 1.5f, p.wide / 2 + 3.5f, side), uneven = beside * (Mathf.PerlinNoise(into / p.Slope / 6 + 80, X / 25 + 80) - 0.5f) * 7;
                    float crown = beside * Mathf.Max(0, Mathf.PerlinNoise(X / 6 + 160, Z / 6 + 160) - 0.3f) * 11;
                    float weight = 1 - Soft(p.wide / 2 + 1.5f, p.wide / 2 + 8, side + uneven), deep = Mathf.Lerp(1.35f, -0.5f, Soft(p.wide / 2 - 3.6f + cover, p.wide / 2 - 1.8f + cover, side));
                    float wall = p.foot.y + Mathf.Clamp((into - deep) / p.Slope, 0, p.high - 0.1f + crown);
                    y = Mathf.Lerp(y, wall, weight);
                    if (into < p.Depth + 0.4f) behind = Mathf.Max(behind, weight);
                }
                float most = float.MaxValue, least = float.MinValue, near = float.MaxValue, flat = 0, share = 0;
                float ragged = (Mathf.PerlinNoise(X / 5.3f + 70, Z / 5.3f + 70) - 0.5f) * 1.1f;
                // The outer edge of a ledge runs in and out, but never into the way, nor before a face. Cuts and falls are steeper here than there.
                float bulge = Mathf.Max(0, Mathf.PerlinNoise(X / 6.5f + 110, Z / 6.5f + 110) - 0.35f) * 4 * (1 - before);
                float steep = Mathf.Lerp(3.5f, 7, Mathf.PerlinNoise(X / 10 + 140, Z / 10 + 140));
                // Rounded where it begins: the grid turns a sharp kink into saw teeth.
                float Bent(float a) => a <= 0 ? 0 : under ? a * 8 : steep * a * a / (a + 1.3f);
                float mixed = 0, shares = 0;
                foreach (var (a, b, wa, wb) in level)
                {
                    Vector2 A = new(a.x, a.z), along = new Vector2(b.x, b.z) - A, q = new Vector2(x, z) - A;
                    float t = Mathf.Clamp01(Vector2.Dot(q, along) / Mathf.Max(0.01f, along.sqrMagnitude)), away = (q - along * t).magnitude - Mathf.Lerp(wa, wb, t) - ragged * 0.5f;
                    if (away > 26) continue;
                    // On the valley side nothing may stand between the ledge and the view.
                    bool outside = Vector2.Dot(q - along * t, rise) < 0;
                    float past = outside ? away - bulge : away;
                    // Cut and filled steeper than the mountain itself, so that both run out soon.
                    float here = Mathf.Lerp(a.y, b.y, t);
                    // Beyond the way the lip sags, here more, there less: seen from below it is the lip that draws the ledge, and a level one draws a ruled line.
                    if (outside) here -= Soft(0.15f, 1.6f, away) * Mathf.Max(0, Mathf.PerlinNoise(X / 4.3f + 170, Z / 4.3f + 170) - 0.25f) * 3.2f * (1 - before);
                    float above = here + (outside ? 0.25f * Mathf.Max(0, past) + 2.5f * Mathf.Max(0, past - 13) : Bent(past)), below = here - Bent(past) * 0.7f;
                    most = Mathf.Min(most, above);
                    if (behind < 0.5f || here < y + 1) least = Mathf.Max(least, below);
                    float pull = Mathf.Pow(Mathf.Max(0.05f, away), -3);
                    mixed += here * pull;
                    shares += pull;
                    near = Mathf.Min(near, away);
                    // Where two level pieces meet they run into each other.
                    float inside = Mathf.Max(0, 0.6f - away);
                    flat += here * inside * inside;
                    share += inside * inside;
                }
                // One ledge close above another: neither cut nor fill has room, so the rock goes evenly from one to the other. Else it would drop twenty metres in one cell.
                float between = least > most && !under ? mixed / shares : Mathf.Min(least, most);
                y = near <= 0 ? flat / share : Mathf.Max(Mathf.Min(y, most), between);
                if (near <= 0.5f) y += (Mathf.PerlinNoise(X / 2.7f, Z / 2.7f) - 0.5f) * 0.09f;
                walked[j, i] = Mathf.Clamp01(1 - near / 1.5f);
                loose[j, i] = near > 0.8f && apart < 45 && !under && own == 0;
                h[j, i] = Mathf.Lerp((y - Landscape.Bottom) / Landscape.Height, old, own);
            }
        });
        // The grid cannot follow the edges of a steep cut and makes flutes of them; a little weathering takes those away.
        for (int pass = 0; pass < 16; pass++)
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
            if (t.prototypeIndex >= 3 && data.GetSteepness(t.position.x, t.position.z) > GroundBuilder.StonesUpTo) return false; // steeper than before the cuts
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
                // Only the rock layers are laid on from the side; anything else smears on a wall, so a texel that touches one is rock.
                float wall = 0;
                for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) wall = Mathf.Max(wall, data.GetSteepness(u + a * 0.5f / res, v + b * 0.5f / res));
                float steep = Mathf.InverseLerp(40, 50, wall);
                float patch = Mathf.PerlinNoise((ax + i - Land.North.x * res / Landscape.Size) / 3.1f, (az + j - Land.North.y * res / Landscape.Size) / 3.1f), snow = level * Mathf.Clamp01(Soft(560, 800, y) * 1.3f - patch * 0.45f), stone = level * (1 - snow) * Mathf.Lerp(0.25f, 1, Soft(0.3f, 0.6f, patch)); // in patches, or a ledge would be drawn along the mountain as a line
                void Blend(float amount, int a, int b, float share)
                {
                    if (amount <= 0) return;
                    for (int k = 0; k < paint.GetLength(2); k++) paint[j, i, k] *= 1 - amount;
                    paint[j, i, a] += amount * share; paint[j, i, b] += amount * (1 - share);
                }
                Blend(steep * (1 - 0.7f * paint[j, i, 4]), 2, 5, 0.5f);
                Blend(stone / Mathf.Max(0.01f, 1 - snow), 2, 0, Mathf.Lerp(0.4f, 1, Mathf.Max(patch, Soft(700, 850, y)))); // the dark rock, and turf low down: the pale one shone from afar as a line
                Blend(snow, 4, 4, 1);
            }
        data.SetAlphamaps(ax, az, paint);
    }

    // ---- the faces ----

    internal static MeshCollider Shell(string name, Transform root, Vector3 at, Quaternion turn, float size)
    {
        var face = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"), root);
        face.name = (size == 1 ? "Face " : "Outcrop ") + name;
        face.transform.SetPositionAndRotation(at, turn);
        face.transform.localScale *= size;
        float[] until = { 0.85f, 0.45f, 0.2f, 0.06f, 0.012f };
        var lods = new LOD[5];
        MeshCollider solid = null;
        foreach (var r in face.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => Rock(m.name.Split('.')[0]));
            int level = r.name.EndsWith("_NEAR") ? 0 : r.name[^1] - '0' + 1; // see Rind
            lods[level] = new LOD(until[level], new Renderer[] { r });
            if (level > 2) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the mountain behind casts the same shadow
            if (level != 1) continue;
            // Hands touch the triangles that the near skin is stretched over.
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

    /// The same shells, smaller and sunk into the mountain beside the faces and along the ledges, so that a face is one broken place of many and not a square
    /// on a smooth cone. They stay clear of the way and of the faces.
    /// `spots` and `free` are for rock elsewhere: where to try, and what has to stay open.
    internal static IEnumerable<MeshCollider> Outcrops(Transform root, List<(Vector3 at, float reach)> spots = null, Func<Vector3, bool> free = null)
    {
        var chance = new System.Random(5);
        float Any(float a, float b) => a + (b - a) * (float)chance.NextDouble();
        bool own = spots == null;
        spots ??= new List<(Vector3 at, float reach)>();
        if (own) foreach (var p in Pitches)
            for (int k = 0; k < 4; k++) spots.Add((p.At((k % 2 * 2 - 1) * (p.wide / 2 + 5), p.high * (0.2f + 0.45f * (k / 2)), -p.Depth / 2), 4));
        if (own) foreach (var way in Ways)
            for (int i = 1; i < way.Length; i++)
                if (Vector3.Distance(way[i - 1], way[i]) > 5)
                {
                    Vector3 a = way[i - 1], mid = (a + (Vector3)way[i]) / 2, side = Vector3.Cross(Vector3.up, way[i] - way[i - 1]).normalized;
                    spots.Add((mid + side * 5.5f, 3));
                    spots.Add((mid - side * 5.5f, 3));
                }
        var taken = new List<(Vector3 at, float size)>();
        foreach (var (spot, reach) in spots)
            for (int attempt = 0; attempt < 14; attempt++)
            {
                var p = Pitches[chance.Next(12)]; // the tall bold ones are too large
                float size = Any(0.4f, 0.8f) * (1 - attempt * 0.025f), lean = 90 - p.lean;
                var at = On(spot + new Vector3(Any(-reach, reach), 0, Any(-reach, reach)));
                var rise = new Vector3(Y(at.x + 3, at.z) - Y(at.x - 3, at.z), 0, Y(at.x, at.z + 3) - Y(at.x, at.z - 3)) / 6;
                if (rise.magnitude < 1.3f || taken.Any(t => Vector3.Distance(t.at, at) < (t.size + size) * 6)) continue;
                // Leaning like the ground, its head a little further out than its foot.
                var turn = Quaternion.LookRotation(-rise.normalized) * Quaternion.Euler(0, Any(-8, 8), Any(-10, 10)) * Quaternion.Euler(-(90 - Mathf.Atan(rise.magnitude) * Mathf.Rad2Deg - lean) + 4, 0, 0);
                Vector3 Local(float side, float up) => new Vector3(side * p.wide / 2, up * p.high, -up * p.high * p.Slope) * size;
                for (float sink = 0; sink < 2.7f; sink += 0.2f)
                {
                    var foot = at - turn * Local(0, 0.5f) - turn * Vector3.forward * sink;
                    int open = 0, seen = 0;
                    bool clear = true;
                    for (int j = 0; j <= 10 && clear; j++)
                        for (int i = -5; i <= 5 && clear; i++)
                        {
                            var q = foot + turn * Local(i / 5f, j / 10f);
                            clear = (free ?? Clear)(q);
                            float above = q.y - Y(q.x, q.z);
                            if (j == 0 || Mathf.Abs(i) == 5) { if (above > 0.1f) open++; }
                            else if (above > 0) seen++;
                        }
                    if (!clear) break;
                    if (open > 0) continue; // a free edge of the shell would stand there as a blade
                    if (seen < 18) break;
                    taken.Add((at, size));
                    yield return Shell(p.name, root, foot, turn, size);
                    attempt = 99;
                    break;
                }
            }
        Debug.Log($"OUTCROPS {taken.Count} of {spots.Count}");
    }

    /// Nothing solid may be added here: the way and the room above it, the camps, and the faces with what lies before and above them.
    static bool Clear(Vector3 q)
    {
        foreach (var way in Ways)
            for (int i = 1; i < way.Length; i++)
            {
                Vector3 a = way[i - 1], b = way[i];
                Vector2 A = new(a.x, a.z), along = new Vector2(b.x, b.z) - A, to = new Vector2(q.x, q.z) - A;
                float t = Mathf.Clamp01(Vector2.Dot(to, along) / Mathf.Max(0.01f, along.sqrMagnitude)), over = q.y - Mathf.Lerp(a.y, b.y, t);
                if (over > -1 && over < 3.5f && (to - along * t).magnitude < Mathf.Lerp(way[i - 1].w, way[i].w, t) + 0.8f) return false;
            }
        foreach (var p in Pitches)
        {
            var off = q - p.foot;
            if (Mathf.Abs(Vector3.Dot(off, p.Right)) < p.wide / 2 + 1.2f && off.y > -1.5f && off.y < p.high + 3 && Vector3.Dot(off, p.into) is > -6 and < 16) return false;
        }
        return Camps.All(c => Vector3.Distance(c.at, q) > 6) && Vector2.Distance(new(q.x, q.z), Sites.Summit) > 14 && Vector2.Distance(new(q.x, q.z), Sites.Foot) > 24;
    }

    static readonly Dictionary<string, Material> rocks = new(); // set up once a build: every level of every shell saved all three to disk again, 5853 times

    static Material Rock(string scan)
    {
        if (rocks.TryGetValue(scan, out var m) && m) return m;
        string path = Art + scan + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("WildCamping/Rock")), path);
        // The practice cliff has set the same pictures up.
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Climb/{scan}_d.jpg"));
        m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Climb/{scan}_n.jpg"));
        // Whatever the mountain has, or the faces would stand out from it.
        foreach (var map in new[] { "_GroundNoise", "_GroundShape", "_GroundCrag" }) m.SetTexture(map, ground.materialTemplate.GetTexture(map));
        foreach (var layer in new[] { "Rock", "Cliff" })
            foreach (var map in new[] { "D", "N", "M" }) m.SetTexture($"_{layer}{map}", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Ground/{layer.ToLower()}_{map.ToLower()}.jpg"));
        foreach (var map in new[] { "D", "N", "M" }) m.SetTexture("_Hold" + map, AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Climb/hold_{map.ToLower()}.jpg"));
        m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_DoubleSidedEnable", 1); // the scans are open shells
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssetIfDirty(m);
        return rocks[scan] = m;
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

    /// Level distance from a walked line at about the same height.
    static float Apart(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 A = new(a.x, a.z), along = new Vector2(b.x, b.z) - A, q = new Vector2(p.x, p.z) - A;
        float t = Mathf.Clamp01(Vector2.Dot(q, along) / Mathf.Max(0.01f, along.sqrMagnitude));
        return Mathf.Abs(Mathf.Lerp(a.y, b.y, t) - p.y) > 4 ? 99 : (q - along * t).magnitude;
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
                    var at = mid + up * (half - R(0, 0.4f));
                    if (Y(at.x, at.z) > mid.y + 0.5f) continue; // that is the wall already
                    if (Mathf.Abs(Y(at.x + up.x * 0.5f, at.z + up.z * 0.5f) - Y(at.x - up.x * 0.5f, at.z - up.z * 0.5f)) > 0.7f) continue; // nothing would lie there
                    if (Pitches.Any(p => Vector3.ProjectOnPlane(at - p.foot, Vector3.up).magnitude < p.wide / 2 && Mathf.Abs(at.y - p.foot.y) < p.high + 3)) continue;
                    float size = 0.18f + Mathf.Pow(R(0, 1), 2.5f) * 0.75f;
                    if (Ways.Any(o => o.Skip(1).Where((e, k) => Apart(at, o[k], e) < Mathf.Max(1.35f, 0.95f + size)).Any())) continue; // large ones reach further into the way
                    Stone(root, On(at, -0.12f * size), size);
                }
                // Blocks on the lip, beyond the feet, break its line.
                for (float t = R(0, 4); t < length; t += R(2, 8))
                {
                    var mid = Vector3.Lerp(a, b, t / length);
                    float half = Mathf.Lerp(way[i - 1].w, way[i].w, t / length), size = 0.35f + Mathf.Pow(R(0, 1), 2) * 0.8f;
                    var down = Y(mid.x + side.x * (half + 2), mid.z + side.z * (half + 2)) < Y(mid.x - side.x * (half + 2), mid.z - side.z * (half + 2)) ? side : -side;
                    var at = On(mid + down * (half + size * 0.4f + R(-0.1f, 0.5f)), -0.2f * size);
                    if (at.y > mid.y + 0.6f || at.y < mid.y - 1.1f || Mathf.Abs(Y(at.x + down.x * 0.4f, at.z + down.z * 0.4f) - Y(at.x - down.x * 0.4f, at.z - down.z * 0.4f)) > 0.9f) continue;
                    if (Pitches.Any(p => Mathf.Abs(Vector3.Dot(at - p.foot, p.Right)) < p.wide / 2 + 0.5f && Vector3.Dot(at - p.foot, p.into) > -5 && Vector3.Dot(at - p.foot, p.into) < p.Depth + 4 && at.y > p.foot.y - 2 && at.y < p.foot.y + p.high + 3)) continue;
                    if (Camps.Any(c => Vector3.Distance(c.at, at) < 5) || Ways.Any(o => o.Skip(1).Where((e, k) => Apart(at, o[k], e) < Mathf.Max(1.35f, 0.95f + size)).Any())) continue;
                    Stone(root, at, size);
                }
            }
    }

    /// Blocks along the broken edges of the beds on the lowest 75 m, where one stands before the wall and looks up: a slope that is only painted has too smooth an outline there.
    static void Blocks(Transform root)
    {
        var data = ground.terrainData;
        var put = new List<(Vector3 at, float size)>();
        for (int i = 0; i < 6000 && put.Count < 110; i++)
        {
            var at = On(new Vector3(Sites.Foot.x + R(-65, 65), 0, Sites.Foot.y + R(9, 75)));
            float size = 0.6f + Mathf.Pow(R(0, 1), 2.2f) * 2.8f, bed = Mathf.Repeat(at.y + at.x * 0.13f + 3 * Mathf.PerlinNoise(at.x / 17, at.z / 17), 9.5f);
            if (bed > 1.8f && R(0, 1) > 0.05f || put.Any(b => Vector3.Distance(b.at, at) < (b.size + size) * 0.55f)) continue;
            if (Vector2.Distance(new(at.x, at.z), Sites.Foot) < 17 + size || Ways.Any(o => o.Skip(1).Where((e, k) => Apart(at, o[k], e) < 2.4f + size * 1.2f).Any())) continue;
            if (Pitches.Any(p => Vector3.Distance(p.foot + Vector3.up * p.high / 2, at) < p.high / 2 + p.wide / 2 + size)) continue;
            var up = data.GetInterpolatedNormal((at.x - ground.transform.position.x) / data.size.x, (at.z - ground.transform.position.z) / data.size.z);
            var block = Stone(root, at, size).transform;
            block.SetPositionAndRotation(at - 0.5f * size * up, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, R(0, 360), 0)); // it grows out of the slope: higher, the large ones hung over it
            foreach (var r in block.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = TarnBuilder.Of(r.sharedMaterial, "wall_", new Color(0.8f, 0.73f, 0.62f)); // of the wall's own brown
            put.Add((at, size));
        }
        // What broke off in one piece rolled furthest: the largest lie along the lower rim of the fan one walks up.
        int walls = put.Count, res = data.alphamapWidth;
        const int wide = 260;
        int left = Mathf.RoundToInt((Sites.Foot.x - wide / 2 - ground.transform.position.x) / data.size.x * res), low = Mathf.RoundToInt((Sites.Foot.y - 150 - ground.transform.position.z) / data.size.z * res), many = Mathf.RoundToInt(wide / data.size.x * res);
        var paint = data.GetAlphamaps(left, low, many, many);
        float Gravel(Vector3 at) => paint[Mathf.Clamp(Mathf.RoundToInt((at.z - ground.transform.position.z) / data.size.z * res) - low, 0, many - 1), Mathf.Clamp(Mathf.RoundToInt((at.x - ground.transform.position.x) / data.size.x * res) - left, 0, many - 1), 3];
        for (int i = 0; i < 9000 && put.Count < walls + 60; i++)
        {
            var at = On(new Vector3(Sites.Foot.x + R(-wide / 2 + 12, wide / 2 - 12), 0, Sites.Foot.y + R(-138, 0)));
            var up = data.GetInterpolatedNormal((at.x - ground.transform.position.x) / data.size.x, (at.z - ground.transform.position.z) / data.size.z);
            float size = 0.4f + Mathf.Pow(R(0, 1), 2.5f) * 1.7f;
            if (up.y > 0.99f || Gravel(at) < 0.4f || Gravel(at + 9 * new Vector3(up.x, 0, up.z).normalized) > 0.3f && R(0, 1) > 0.04f) continue;
            if (put.Any(b => Vector3.Distance(b.at, at) < (b.size + size) * 0.6f)) continue;
            var block = Stone(root, at, size).transform;
            block.SetPositionAndRotation(at - 0.25f * size * up, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, R(0, 360), 0)); // flat on the slope: upright, its lower end hung in the air
            foreach (var r in block.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = TarnBuilder.Of(r.sharedMaterial, "wall_", new Color(0.8f, 0.73f, 0.62f));
            put.Add((at, size));
        }
        if (put.Count < walls + 30) Debug.LogError($"WALL only {put.Count - walls} blocks at the foot of the fan");
        long Count(int level) => root.GetComponentsInChildren<LODGroup>().Where(g => g.name.StartsWith("rock_")).TakeLast(put.Count).Sum(g => (long)g.GetLODs()[level].renderers.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3));
        Debug.Log($"WALL blocks {walls} and {put.Count - walls}, triangles {Count(0)} {Count(1)} {Count(2)}");
    }

    /// Whoever was here before set up a few stones where the way leaves the foot of the wall and where each pitch begins.
    static void Waymarks(Transform root)
    {
        Vector3 start = Ways[0][0], on = Ways[0][1];
        foreach (var at in Pitches.Where(p => !p.bold).Select(p => p.At(p.wide / 2 - 5.2f, 0, 1.1f)).Append(start + Vector3.Cross(Vector3.up, (on - start).normalized) * 1.6f))
            for (int k = 0; k < 4; k++)
            {
                var s = Stone(root, at, 0.17f - 0.032f * k, 6 + rng.Next(7), false);
                s.transform.SetPositionAndRotation(On(at, 0.115f * k - 0.012f * k * k), Quaternion.Euler(R(-5, 5), R(0, 360), R(-5, 5)));
            }
    }

    public static readonly (string name, Vector3 at, float yaw)[] Camps =
    {
        ("low", North(66, 521, 1663), 182), ("shoulder", North(-46, 904.5f, 1931.4f), 335), ("summit", North(-62.3f, 1139, 1816.2f), 95),
    };

    /// A low wall against the wind, a bag, and a stone to sit on with the view ahead.
    internal static Transform Bivouac(Transform root, Vector3 at, float yaw)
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
        CampBuilder.Lay(bag.transform);
        bag.AddComponent<CampSpot>().kind = CampSpot.Kind.Bed;
        var seat = Stone(root, at + turn * new Vector3(0.2f, 0, -0.2f), 0.42f, 9);
        seat.transform.rotation = turn;
        Physics.SyncTransforms();
        float top = On(at).y + 0.3f;
        if (seat.GetComponent<Collider>().Raycast(new Ray(seat.transform.position + Vector3.up * 3, Vector3.down), out var hit, 5)) top = hit.point.y;
        var spot = seat.AddComponent<CampSpot>();
        spot.kind = CampSpot.Kind.Seat;
        spot.top = seat.transform.InverseTransformPoint(new Vector3(seat.transform.position.x, top, seat.transform.position.z));
        // Between the sleeper and the edge; the seat looks past it.
        for (int i = 0; i < 6; i++) Stone(root, at + turn * new Vector3(-3 + i * 0.4f, 0, 0.45f + R(-0.1f, 0.1f)), R(0.22f, 0.34f), 6 + rng.Next(7));
        for (int i = 0; i < 4; i++)
        {
            var s = Stone(root, at + turn * new Vector3(-2.8f + i * 0.45f, 0, 0.42f), R(0.18f, 0.26f), 6 + rng.Next(7));
            s.transform.position += Vector3.up * 0.2f;
        }
        return bag.transform;
    }

    static void Summit(Transform root, GameObject player)
    {
        // The one up there: seventeen beside the paths have the same name, and the stone had come to one of those.
        float Off(Component c) => new Vector2(c.transform.position.x - Sites.Summit.x, c.transform.position.z - Sites.Summit.y).sqrMagnitude;
        var cairn = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => c.name == "cairn").OrderBy(Off).First().gameObject;
        // It is as tall as a man: the stone goes on a step of its side, at the height of the chest, on the side where one arrives.
        var foot = cairn.transform.position;
        var top = foot + Vector3.up * 1.2f;
        float best = float.MinValue;
        var pile = cairn.GetComponent<Collider>();
        Physics.SyncTransforms();
        for (float r = 0.3f; r < 1.6f; r += 0.02f)
            for (int k = -15; k <= 15; k++)
            {
                var way = Quaternion.Euler(0, k * 4, 0) * Vector3.forward;
                if (!pile.Raycast(new Ray(foot + way * r + Vector3.up * 1.6f, Vector3.down), out var hit, 1) || hit.normal.y < 0.6f) continue;
                // Level and far out is best, with room behind and above for the stone and the hand on it, and rock under its outer half too.
                // Looked at from outside: a ray that starts within the pile meets steps in there as well.
                float worth = hit.normal.y + r * 0.6f - Mathf.Abs(hit.point.y - foot.y - 1.2f) * 0.8f;
                foreach (var (over, up, cost) in new[] { (0.04f, 0, 1.5f), (0.1f, 0, 1), (0.17f, 0, 1), (0.24f, 0, 0.5f), (0.15f, 0.6f, 0.5f) })
                {
                    var back = way + Vector3.up * up;
                    if (pile.Raycast(new Ray(hit.point + Vector3.up * over + back * 2, -back), out _, 2.05f * back.magnitude)) worth -= cost;
                }
                if (!pile.Raycast(new Ray(hit.point + way * 0.04f + Vector3.up * 0.05f, Vector3.down), out _, 0.09f)) worth -= 0.5f;
                if (worth <= best) continue;
                best = worth;
                top = hit.point;
            }
        var mine = cairn.AddComponent<SummitStone>();
        mine.player = player.transform;
        // On the snow beside whoever stands before that step.
        var out_ = Vector3.ProjectOnPlane(top - foot, Vector3.up).normalized;
        mine.stone = Stone(root, top + out_ * 1f + Vector3.Cross(Vector3.up, out_) * -0.75f, 0.11f, 7, false).transform;
        mine.stone.name = "My stone";
        // As large as a hand can hold from above.
        var size = mine.stone.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
        mine.stone.localScale = Vector3.one * (0.15f / Mathf.Max(size.x, size.y, size.z));
        mine.stone.position = On(mine.stone.position, 0.02f);
        // It rests on its lowest point, wherever its pivot is.
        var ground_ = mine.stone.rotation;
        mine.stone.rotation = Quaternion.Euler(3, 130, -4);
        mine.place = new Pose(top + Vector3.up * (mine.stone.position.y - mine.stone.GetComponentInChildren<Renderer>().bounds.min.y - 0.01f), mine.stone.rotation);
        mine.stone.rotation = ground_;
        Debug.Log($"SUMMIT stone laid {top.y - foot.y:0.00} m up, {Vector3.ProjectOnPlane(top - foot, Vector3.up).magnitude:0.00} m out, worth {best:0.00}");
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
        foreach (var (at, size, thick) in new[] { (North(-60, 985, 1860), new Vector3(330, 46, 300), 34f), (North(30, 905, 1985), new Vector3(420, 40, 170), 60f), (North(120, 800, 1700), new Vector3(300, 34, 260), 90f) })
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
